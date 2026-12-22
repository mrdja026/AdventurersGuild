"""Project-local Codex JSON checkpoints. Python 3.10+, standard library."""
import hashlib
import json
import mmap
import os
import re
import sys
import tempfile
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "checkpoints"
BOOK = ROOT / "Game_Decisions.json"
CAPTURE_EXCERPTS = True  # False disables both transcript and agent excerpts.
SECRET = re.compile(r"password|credential|bearer\s|secret|token|api.?key|sk-[\w-]{12,}|https?://\S+\?|private key", re.I)


def reject(value):
    raise ValueError("Non-JSON number")


def parse(raw):
    return json.loads(raw, parse_constant=reject)


def dump(obj):
    return json.dumps(obj, ensure_ascii=True, allow_nan=False, sort_keys=True)


def digest(obj):
    return hashlib.sha256(dump(obj).encode()).hexdigest()


def now():
    return datetime.now(timezone.utc).isoformat()


def publish(folder, filename, record):
    if not folder.resolve().is_relative_to(ROOT):
        raise ValueError("Outside project")
    folder.mkdir(parents=True, exist_ok=True)
    target = folder / filename
    with tempfile.NamedTemporaryFile(dir=folder, delete=False) as f:
        tmp = Path(f.name)
    try:
        tmp.write_bytes((dump(record) + "\n").encode())
        try:
            if os.name == "nt":
                tmp.rename(target)
            else:
                os.link(tmp, target)
            return True
        except FileExistsError:
            return False
    finally:
        tmp.unlink(missing_ok=True)


def load_book():
    if not BOOK.resolve().is_relative_to(ROOT):
        raise ValueError("External register")
    book = parse(BOOK.read_text(encoding="utf-8-sig"))
    if book["schema_version"] != 1 or not isinstance(book["contributors"], dict):
        raise ValueError("Invalid register")
    rows = book["decisions"]
    if not isinstance(rows, list):
        raise ValueError("Invalid decisions")
    seen = set()
    for d in rows:
        for k in ("id", "topic", "decision", "status", "resolve_with"):
            if not isinstance(d[k], str) or not d[k].strip():
                raise ValueError("Missing field")
        if d["id"] in seen or d["status"] not in ("proposed", "accepted", "implemented", "superseded", "open"):
            raise ValueError("Duplicate ID or invalid status")
        seen.add(d["id"])
        for key in ("proposed_by", "decided_by", "implemented_by", "evidence"):
            if not isinstance(d[key], list) or not all(isinstance(v, str) and v.strip() for v in d[key]):
                raise ValueError("Expected list of strings")
            if key != "evidence" and any(v not in book["contributors"] for v in d[key]):
                raise ValueError("Unknown contributor")
        if d["resolve_with"] not in book["contributors"]:
            raise ValueError("Unknown owner")
        if d["status"] in ("accepted", "implemented") and not (d["decided_by"] and d["evidence"]):
            raise ValueError("Missing decision evidence")
        if d["status"] in ("proposed", "open") and d["decided_by"]:
            raise ValueError("Unsettled proposal has an approver")
        if d["status"] == "implemented" and not d["implemented_by"]:
            raise ValueError("Missing implementation credit")
    dump(book)
    return book


def excerpt(raw):
    if not CAPTURE_EXCERPTS or not isinstance(raw, str):
        return None
    s = " ".join(raw.split())
    if not s or s.startswith("<") or SECRET.search(s):
        return None
    return s[:600] + ("..." if len(s) > 600 else "")


def transcript_rows(path, end=None, tail=0):
    # Compaction records can be tens of MB because they contain replacement
    # history. Skip that payload without decoding images or hidden content.
    with path.open("rb") as f:
        size = f.seek(0, 2)
        if not size:
            return
        with mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as data:
            stop = min(size, end) if end is not None else size
            start = max(0, stop-tail) if tail else 0
            if start and data[start-1] != 10:
                start = data.find(b"\n", start, stop)+1 or stop
            while start < stop:
                pos = data.find(b"\n", start, stop)
                pos = pos+1 if pos >= 0 else stop
                head = data[start:min(start+512, pos)]
                if re.match(rb'^\s*\{(?:\s*"(?:timestamp|ordinal)"\s*:\s*(?:"[^"]*"|\d+)\s*,)*\s*"type"\s*:\s*"compacted"', head):
                    yield pos, {"type":"compacted"}
                elif pos-start <= 1024*1024 and b'"response_item"' in head:
                    try:
                        yield pos, parse(data[start:pos])
                    except (ValueError, UnicodeError, RecursionError):
                        pass
                start = pos


def window(event, end=None, before_compaction=False):
    # Best effort only. Never read a path outside this session's Codex rollout.
    if not CAPTURE_EXCERPTS or not event.get("transcript_path"):
        return [], None, "unavailable_or_disabled"
    path = Path(event["transcript_path"]).resolve()
    base = (Path(os.environ.get("CODEX_HOME") or Path.home()/".codex")/"sessions").resolve()
    if not path.is_relative_to(base) or not path.name.endswith("-" + event["session_id"] + ".jsonl"):
        return [], None, "path_rejected"
    current, previous, marker = [], [], None
    for offset, row in transcript_rows(path, end, 128*1024*1024):
        if not isinstance(row, dict):
            continue
        if row.get("type") == "compacted":
            marker = offset
            previous, current = current, []
            continue
        item = row.get("payload")
        if row.get("type") != "response_item" or not isinstance(item, dict) or item.get("type") != "message":
            continue
        role = item.get("role")
        if role not in ("user", "assistant") or not isinstance(item.get("content"), list):
            continue
        if role == "assistant" and item.get("phase") not in ("commentary", "final_answer"):
            continue
        for b in item["content"]:
            if not isinstance(b, dict) or b.get("type") != ("input_text" if role == "user" else "output_text"):
                continue
            t = b.get("text")
            texts = [t]
            if isinstance(t, str) and t.startswith("<send_user_message_question_reply>"):
                try:
                    texts = [a["question"]+" "+a["answer"] for a in parse(t.split(">",1)[1].split("</",1)[0])]
                except (ValueError, KeyError, TypeError, IndexError):
                    texts = []
            for part in texts:
                if s := excerpt(part):
                    current.append({"who": role, "what": s, "status": "review_required"})
                    current = current[-40:]
    return (current if before_compaction else previous if marker is not None else current), marker, "bounded_draft"


def handle(e, recovery_offset=None):
    name = e.get("hook_event_name")
    # Stop is intentionally silent. AGENTS.md assigns review to the lead before replying.
    if name not in ("PreCompact", "PostCompact", "SubagentStop"):
        return {}
    if recovery_offset is None and name in ("PreCompact", "PostCompact") and e.get("trigger") not in ("manual", "auto"):
        return {}
    if not Path(e["cwd"]).resolve().is_relative_to(ROOT):
        return {}
    if not OUT.resolve().is_relative_to(ROOT):
        raise ValueError("Outside project")
    session = e["session_id"]
    if not isinstance(session, str) or not session.strip():
        raise ValueError("Missing session")
    info = {"session_id": session, "turn_id": e.get("turn_id")}
    folder = OUT / "agents" / digest(session)
    if not folder.resolve().is_relative_to(ROOT):
        raise ValueError("Outside project")
    if name == "SubagentStop":
        item = dict(info, agent_id=e["agent_id"], agent_type=e.get("agent_type"),
                    report=excerpt(e.get("last_assistant_message")), status="reported")
        key = digest(item)
        publish(folder, key+".json", dict(item, recorded_utc=now(), report_id=key))
        return {}

    warnings, work = [], []
    try:
        book = load_book()
    except Exception as exc:
        warnings.append("Register unavailable or invalid: "+type(exc).__name__)
        book = {"decisions": [], "contributors": {}}
    try:
        drafts, marker, source = window(e, recovery_offset, before_compaction=name == "PreCompact")
    except Exception as exc:
        drafts, marker, source = [], None, "unavailable"
        warnings.append("Transcript unavailable: "+type(exc).__name__)
    for file in sorted(folder.glob("*.json")):
        try:
            if file.is_symlink():
                raise ValueError()
            entry = parse(file.read_bytes())
            if entry["session_id"] != session:
                raise ValueError()
            work.append(entry)
        except Exception:
            warnings.append("Unreadable agent report")
    state = dict(info, schema_version=1, trigger=e["trigger"], marker_offset=marker,
                 status="draft", source=source, warnings=warnings, work=work,
                 decisions=book["decisions"], contributors=book["contributors"],
                 review_candidates=drafts,
                 next=["Check evidence and open decisions. Use resolve_with for follow-up."])
    if recovery_offset is not None:
        state.update(marker_offset=recovery_offset, source="recovered_from_transcript")
        warnings.append("Recovered after the event. Decisions reflect the register at recovery time. Original trigger unknown.")
    key = digest(state)
    state.update(recorded_utc=now(), snapshot_key=key)
    # Codex gives no unique compaction ID. Preserve each delivery, flag equivalent snapshots.
    prefix = "precompaction" if name == "PreCompact" else "compaction"
    number, prior = 0, None
    for p in OUT.glob(prefix + "_*.json"):
        if m := re.fullmatch(prefix + r"_(\d+)\.json", p.name):
            number = max(number, int(m[1]))
    while True:
        if number and prior is None:
            prev = OUT / f"{prefix}_{number:04d}.json"
            try:
                if not prev.is_symlink() and parse(prev.read_bytes()).get("snapshot_key") == key:
                    prior = prev.name
            except Exception:
                pass
        number += 1
        filename = f"{prefix}_{number:04d}.json"
        if publish(OUT, filename, dict(state, checkpoint=number, equivalent_to=prior)):
            break
    note = " Review warnings." if warnings else ""
    return {"systemMessage": "Saved checkpoints/"+filename+"."+note+" Check decisions and agent reports."}


def recover():
    """Explicit local recovery only. Never overwrite an existing checkpoint."""
    session = os.environ["CODEX_THREAD_ID"]
    if not re.fullmatch(r"[a-zA-Z0-9-]+", session):
        raise ValueError("Invalid session")
    base = (Path(os.environ.get("CODEX_HOME") or Path.home()/".codex")/"sessions").resolve()
    path, = base.rglob("rollout-*-" + session + ".jsonl")
    if not path.resolve().is_relative_to(base):
        raise ValueError("Outside sessions")
    if not OUT.resolve().is_relative_to(ROOT):
        raise ValueError("Outside project")
    seen = set()
    for file in OUT.glob("compaction_*.json"):
        if file.is_symlink():
            continue
        existing = parse(file.read_bytes())
        if existing.get("session_id") == session:
            seen.add(existing.get("marker_offset"))
    event = dict(cwd=str(ROOT), session_id=session, hook_event_name="PostCompact",
                 trigger="unknown", transcript_path=str(path))
    created = []
    for offset, row in transcript_rows(path):
        if row.get("type") == "compacted" and offset not in seen:
            created.append(handle(event, offset)["systemMessage"])
    return {"recovered": created}


if __name__ == "__main__":
    try:
        if sys.argv[1:] == ["--check"]:
            reply = {"valid": True, "count": len(load_book()["decisions"])}
        elif sys.argv[1:] == ["--recover"]:
            reply = recover()
        else:
            reply = handle(parse(sys.stdin.buffer.read()))
        print(dump(reply))
    except Exception as exc:
        print(dump({"systemMessage": "Decision hook failed: "+type(exc).__name__+". Check project files."}))
        if sys.argv[1:]:
            sys.exit(1)

