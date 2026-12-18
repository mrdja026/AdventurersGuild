"""Read one local Codex thread's usage and compactions without printing conversation text."""
import argparse
import json
import mmap
import os
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
LIMIT = 3


def locate(base, thread):
    if thread and not re.fullmatch(r"[a-zA-Z0-9-]+", thread):
        raise ValueError("Invalid thread ID")
    pattern = f"rollout-*-{thread}.jsonl" if thread else "rollout-*.jsonl"
    files = base.rglob(pattern)
    if not thread:
        files = sorted(files, key=lambda p: p.stat().st_mtime_ns, reverse=True)
    for path in files:
        if not path.resolve().is_relative_to(base):
            continue
        try:
            with path.open("rb") as f:
                header = json.loads(f.readline(1024 * 1024))
            meta = header["payload"]
            source = meta.get("source")
            if header["type"] != "session_meta" or Path(meta["cwd"]).resolve() != ROOT:
                continue
            if not thread and (isinstance(source, dict) or source == "subagent"):
                continue
            if thread and meta["id"] != thread:
                continue
            return path, meta["id"]
        except (ValueError, KeyError, TypeError, OSError):
            continue
    raise ValueError("No matching local guild thread found")


def measure(path):
    count, sample = 0, None
    with path.open("rb") as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as data:
        start = 0
        while start < len(data):
            end = data.find(b"\n", start)
            if end < 0:  # The host may still be writing the last event.
                break
            head = data[start:min(start + 512, end)]
            size, start = end - start, end + 1
            # Replacement histories may be huge and contain other event names.
            if re.match(rb'^\s*\{(?:\s*"(?:timestamp|ordinal)"\s*:\s*(?:"[^"]*"|\d+)\s*,)*\s*"type"\s*:\s*"compacted"', head):
                count += 1
                sample = None
            elif size <= 65536 and b'"token_count"' in head:
                try:
                    row = json.loads(data[end-size:end])
                    payload = row["payload"]
                    if row["type"] != "event_msg" or payload["type"] != "token_count":
                        continue
                    info = payload["info"]
                    used = info["last_token_usage"]["total_tokens"]
                    window = info["model_context_window"]
                    if isinstance(used, int) and isinstance(window, int) and used >= 0 and window > 0:
                        sample = (used, window)
                except (ValueError, KeyError, TypeError):
                    continue
    return count, sample


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--thread", default=os.environ.get("CODEX_THREAD_ID"))
    args = parser.parse_args()
    base = (Path(os.environ.get("CODEX_HOME") or Path.home()/".codex")/"sessions").resolve()
    path, thread = locate(base, args.thread)
    count, usage = measure(path)
    label = "Thread" if args.thread else "Most recently updated local guild thread"
    print(f"{label} {thread}")
    status = "Context estimate pending"
    if usage:
        used, window = usage
        status = f"Context ~{100*used/window:.1f}% used ({used:,} / {window:,} tokens at last sample)"
    sent = ROOT / "checkpoints" / f"handoff_{thread}.sent"
    action = "handoff recorded" if sent.is_file() else "handoff due" if count >= LIMIT else "continue"
    print(f"{status} | Compactions {count}/{LIMIT} | {action}")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError) as exc:
        sys.exit(f"Context unavailable. {exc}")
