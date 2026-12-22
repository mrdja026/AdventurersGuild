"""Install from the extracted folder. Scheme is intentionally additive."""
import json
import os
import re
from pathlib import Path
import sys
import shlex

def configure():
    if len(sys.argv) not in (2,3) or (len(sys.argv)==3 and sys.argv[2]!="--guild"):
        return {"error":"Usage: python -I -B install.py PROJECT_DIRECTORY [--guild]"}
    src = Path(__file__).resolve().parent
    root = Path(sys.argv[1]).resolve(strict=True)
    if not root.is_dir() or root == src:
        return {"error":"Use an existing project directory outside the kit"}
    script = root/"tools/post_compact.py"
    config = root/".codex/hooks.json"
    book = root/"Game_Decisions.json"
    agents = root/"AGENTS.md"
    for p in (script,config,book,agents):
        if not p.resolve().is_relative_to(root) or p.is_symlink():
            return {"error":"Check destination paths"}
    def quote(s):
        if os.name == "nt":
            if any(k in s for k in '"%!`$\r\n'):
                raise ValueError("Use simple paths")
            return '"'+s.replace("\\","/")+'"'
        return shlex.quote(s)
    program = quote(sys.executable)
    if os.name == "nt":
        # PowerShell treats a quoted command in first position as a string.
        bare = sys.executable.replace("\\", "/")
        program = bare if re.fullmatch(r"[A-Za-z]:/[A-Za-z0-9_./-]+", bare) else "& " + program
    cmd = program+" -I -B "+quote(str(script))
    hook = {"type":"command","command":cmd,"timeout":15}
    conf={"hooks":{"PreCompact":[{"matcher":"^(auto|manual)$","hooks":[hook]}],
                   "PostCompact":[{"matcher":"^(auto|manual)$","hooks":[hook]}],
                   "Stop":[{"hooks":[hook]}],
                   "SubagentStop":[{"hooks":[hook]}]}}
    additions={script:(src/"tools/post_compact.py").read_bytes(),
               config:(json.dumps(conf,indent=2)+"\n").encode()}
    if not book.exists():
        additions[book]=(src.parent/"Game_Decisions.json" if "--guild" in sys.argv else src/"empty.json").read_bytes()
    if not agents.exists():
        additions[agents]=(src/"AGENTS.snippet.md").read_bytes()
    conflicts=[str(p) for p in additions if p.exists() and p.read_bytes()!=additions[p]]
    if conflicts:
        return {"error":"Conflicts. No changes made. Merge manually.", "files":conflicts,"config_to_merge":conf}
    written=[]
    for p,raw in additions.items():
        if not p.exists():
            p.parent.mkdir(parents=True,exist_ok=True)
            with p.open("xb") as f:
                f.write(raw)
            written.append(str(p))
    return {"created":written,"review":"Check AGENTS.md, validate the register and review the hooks in Codex. Ignore /checkpoints/ in Git."}

if __name__=="__main__":
    try:
        result=configure()
    except Exception as exc:
        result={"error":type(exc).__name__,"review":"Check any partially written files before retrying."}
    print(json.dumps(result))
    sys.exit(1 if "error" in result else 0)

