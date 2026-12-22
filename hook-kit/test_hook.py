"""Exercises real stdin/stdout against temporary projects only."""
import json, os, sys, subprocess, tempfile, shlex
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor

src = Path(__file__).resolve().parent
py = [sys.executable, "-I","-B"]
def call(cmd, data=b"", fail=False):
    p = subprocess.run(cmd, input=data, capture_output=True, env=env)
    assert p.returncode == int(fail), (p.returncode,p.stdout,p.stderr)
    assert not p.stderr, p.stderr
    result = json.loads(p.stdout)
    assert isinstance(result, dict)
    return result

with tempfile.TemporaryDirectory() as tmp:
    base = Path(tmp)
    env = dict(os.environ, CODEX_HOME=str(base/"codex"))
    root = base/"Guild Play Test"
    root.mkdir()
    install = py+[str(src/"install.py"),str(root)]
    assert len(call(install)["created"])==4
    assert call(install)["created"]==[]
    cfg=json.loads((root/".codex/hooks.json").read_bytes())["hooks"]
    assert set(cfg)=={"PreCompact","PostCompact","Stop","SubagentStop"}
    command=cfg["PostCompact"][0]["hooks"][0]["command"]
    assert all(event[0]["hooks"][0]["command"]==command for event in cfg.values())
    script=["powershell.exe","-NoProfile","-NonInteractive","-Command",command] if os.name=="nt" else shlex.split(command)
    cli=py+[str(root/"tools/post_compact.py")]
    register = (src.parent/"Game_Decisions.json").read_bytes()
    (root/"Game_Decisions.json").write_bytes(register)
    assert call(cli+["--check"])["count"] == len(json.loads(register)["decisions"])
    e=dict(cwd=str(root),hook_event_name="PostCompact",trigger="manual",session_id="abc",turn_id="T1")
    def run(**changes):
        return call(script,json.dumps(dict(e,**changes)).encode())
    out=root/"checkpoints"
    def read(i):
        return json.loads((out/f"compaction_{i:04d}.json").read_bytes())
    assert run(cwd=tmp)=={} and run(trigger="other")=={} and not out.exists()
    assert "systemMessage" in call(script,b"{invalid")
    transcript=base/"codex/sessions/rollout-2026-12-18-abc.jsonl"
    transcript.parent.mkdir(parents=True)
    def message(role,t):
        return {"type":"response_item","payload":{"type":"message","role":role,"phase":"final_answer",
          "content":[{"type":"input_text" if role=="user" else "output_text","text":t}]}}
    rows=[message("user","Use four blocks."),message("assistant","Tested Éowyn and Živa."),
          message("user","password: sensitive"),message("developer","hidden"),
          {"type":"response_item","payload":{"type":"function_call","name":"tool_event_sentinel","arguments":"tool_event_sentinel"}},
          {"type":"compacted"}, message("user","Recent decision before compaction.")]
    transcript.write_bytes(b"broken\n"+b"".join((json.dumps(r)+"\n").encode() for r in rows))
    e["transcript_path"]=str(transcript)
    agent=dict(hook_event_name="SubagentStop",agent_id="agent-real-example",agent_type="worker",
               last_assistant_message="mentoring G04. Proposed shared drills.")
    assert run(**agent)=={} and run(**agent)=={} and run(**agent,session_id="def")=={}
    def project_files():
        return {p.relative_to(root):p.read_bytes() for p in root.rglob('*') if p.is_file()}
    before_stop=project_files()
    for reply in ("Here is the build link.", "Approved G04 and updated the register."):
        assert run(hook_event_name="Stop",stop_hook_active=False,last_assistant_message=reply)=={}
    assert run(hook_event_name="Stop",stop_hook_active=True)=={}
    assert run(hook_event_name="Stop")=={}
    assert run(hook_event_name="Stop",stop_hook_active=False,agent_id="worker")=={}
    assert call(script,b'{"hook_event_name":"Stop"}')=={}
    assert project_files()==before_stop
    assert "precompaction_0001" in run(hook_event_name="PreCompact")["systemMessage"]
    pre=json.loads((out/"precompaction_0001.json").read_bytes())
    assert pre["review_candidates"][-1]["what"]=="Recent decision before compaction."
    assert "tool_event_sentinel" not in json.dumps(pre)
    assert "0001" in run()["systemMessage"]
    r=read(1)
    assert len(r["work"])==1 and r["work"][0]["agent_id"]==agent["agent_id"]
    assert len(r["review_candidates"])==2 and "sensitive" not in str(r) and "Živa" in str(r)
    assert "tool_event_sentinel" not in json.dumps(r)
    by_id={d["id"]:d for d in r["decisions"]}
    assert by_id["G04"]["decided_by"]==[] and by_id["G01"]["decided_by"]==["user"]
    run()
    assert read(2)["equivalent_to"]=="compaction_0001.json"
    with transcript.open("ab") as f:
        f.write(b'{"type":"compacted"}\n')
    run()
    assert read(3)["equivalent_to"] is None
    run(trigger="auto",transcript_path=None)
    assert read(4)["trigger"]=="auto" and not read(4)["review_candidates"]
    run(transcript_path=str(base/"rollout-abc.jsonl"))
    assert read(5)["source"]=="path_rejected"
    with ThreadPoolExecutor(max_workers=4) as pool:
        list(pool.map(lambda n: run(turn_id=str(n)),range(8)))
    assert {read(i)["turn_id"] for i in range(6,14)}=={str(i) for i in range(8)}
    book=root/"Game_Decisions.json"
    book.write_text('{"bad":true}')
    assert "systemMessage" in call(cli+["--check"],fail=True)
    run()
    assert read(14)["warnings"] and not read(14)["decisions"]
    book.write_bytes(register)
    with transcript.open("ab") as f:
        f.write(json.dumps(message("user","Before a large compaction.")).encode()+b"\n")
        f.write(b'{"timestamp":"example","ordinal":10,"type":"compacted","payload":"' + b"x"*5000000 + b'"}\n')
    run()
    assert read(15)["marker_offset"]==transcript.stat().st_size
    assert read(15)["review_candidates"][-1]["what"]=="Before a large compaction."
    env["CODEX_THREAD_ID"]="abc"
    with transcript.open("ab") as f:
        f.write(b'{"type":"compacted"}\n')
    assert len(call(cli+["--recover"])["recovered"]) == 1
    assert read(16)["source"] == "recovered_from_transcript" and read(16)["trigger"] == "unknown"
    assert call(cli+["--recover"])["recovered"] == []
    (root/".codex/hooks.json").write_text("{}")
    assert call(install,fail=True)["error"] and (root/".codex/hooks.json").read_text()=="{}"
    other=base/"blank"
    other.mkdir()
    call(py+[str(src/"install.py"),str(other)])
    assert call(py+[str(other/"tools/post_compact.py"),"--check"])["count"]==0
    print(json.dumps({"passed":True,"checkpoints":16,"concurrent_writers":8,"live_codex":False}))

