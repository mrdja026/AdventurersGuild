"""Local Guild Balance Lab. Only the C# runner computes game outcomes."""
import base64
import hashlib
import json
import os
import sqlite3
import subprocess
import threading
import uuid
from contextlib import asynccontextmanager, closing
from pathlib import Path
from typing import Literal

from fastapi import FastAPI, HTTPException, Request
from fastapi.responses import JSONResponse
from fastapi.staticfiles import StaticFiles
from pydantic import BaseModel, ConfigDict, Field, model_validator

ROOT = Path(__file__).resolve().parent
UNITY = ROOT.parent / "Unity"
LOGS = UNITY / "Logs/BalanceLab"
PLAYER = UNITY / "Builds/Latest/GuildWeek.exe"
RUNNER = ROOT / "Runner/bin/Release/net10.0/Runner.dll"
HOST = "127.0.0.1:8765"
HOME = Path(os.environ["USERPROFILE"]) / "AppData/LocalLow/DefaultCompany/Unity/AdventurersGuild"
DATA = ROOT / ".local"
# Integration tests use a separate server process with no live actions.
TEST = os.environ.get("GUILD_LAB_TEST") == "1"
if TEST:
    DATA = LOGS / "tests" / uuid.uuid4().hex
    HOME = DATA / "campaign"
    HOST = "127.0.0.1:8766"


def invoke(mode, data, timeout=15):
    result = subprocess.run(["dotnet", RUNNER, mode], text=True, encoding="utf8",
                            input=data if isinstance(data, str) else json.dumps(data),
                            capture_output=True, timeout=timeout, creationflags=subprocess.CREATE_NO_WINDOW)
    if result.returncode:
        raise ValueError("Runner rejected the input")
    return json.loads(result.stdout)


OPTIONS = invoke("schema", {})
LIMITS = {x["key"]: x for x in OPTIONS}
BASE = {k: x["value"] for k, x in LIMITS.items()}
REVISION = hashlib.sha256(RUNNER.read_bytes()).hexdigest()[:12]


class Model(BaseModel):
    model_config = ConfigDict(extra="forbid", strict=True)


class Profile(Model):
    settings: dict[str, int]

    @model_validator(mode="after")
    def bounds(self):
        if self.settings.keys() != LIMITS.keys():
            raise ValueError("Expected a complete profile")
        for k, n in self.settings.items():
            if not LIMITS[k]["min"] <= n <= LIMITS[k]["max"]:
                raise ValueError(f"Invalid {k}")
        return self


class Option(Model):
    key: str
    label: str
    section: str
    min: int
    max: int
    value: int


class Plan(Profile):
    policy: Literal["Idle", "Casual", "Optimizer", "Adventurer", "Academy", "Custom"]
    posting: Literal["BrokenWall", "SplitPatrol", "Crossfire"]
    stance: Literal["Balanced", "Bold", "Cautious"]
    formation: Literal["ProtectCasters", "ShieldWall", "Spread"]
    frequency: Literal[0, 1, 2, 4]
    practices: int = Field(ge=0, le=3)
    paid: bool
    ranger: bool

    @model_validator(mode="after")
    def daytime(self):
        if self.paid and self.practices > 2:
            raise ValueError("Only three daytime slots")
        return self


class Preset(Model):
    name: str = Field(pattern=r"^[a-zA-Z0-9][a-zA-Z0-9 _.-]{0,39}$")
    schemaVersion: Literal[1]
    plan: Plan


class Version(Preset):
    version: int


class Comparison(Model):
    seed: int = Field(ge=0, le=2000000000)
    weeks: Literal[1, 4, 12, 26, 52]
    trials: Literal[100, 1000, 10000]
    a: Plan
    b: Plan


class Hero(Model):
    id: str
    name: str
    role: str
    level: int
    xp: int
    skill: int
    earned: int
    morale: int
    rank: int
    recovery: int
    perks: list[str]
    scores: list[int]
    progress: list[int]


class Series(Model):
    totals: list[dict[str, int]]
    sample: list[list[Hero]]


class Run(Model):
    id: int
    created: str
    revision: str
    state: Literal["running", "failed", "complete", "interrupted"]
    spec: Comparison


class Result(Run):
    results: list[Series]


class Library(Model):
    options: list[Option]
    presets: list[Version]
    runs: list[Run]
    revision: str


class Campaign(Profile):
    block: int
    phase: str
    digest: str


class Status(Model):
    defaults: dict[str, int]
    campaign: Campaign | None
    warning: str


class Action(Profile):
    action: Literal["launch", "trial", "defaults", "restore", "migrate"]
    confirm: str
    seed: int = Field(ge=0, le=2000000000)


class Receipt(Model):
    message: str


def db():
    return sqlite3.connect(DATA / "history.sqlite", isolation_level=None)


@asynccontextmanager
async def lifespan(_):
    DATA.mkdir(parents=True, exist_ok=True)
    with closing(db()) as conn:
        conn.executescript("""
            CREATE TABLE IF NOT EXISTS presets(name TEXT, version INTEGER, document TEXT,
                                                PRIMARY KEY(name,version));
            CREATE TABLE IF NOT EXISTS runs(id INTEGER PRIMARY KEY, created TEXT, revision TEXT,
                                            state TEXT, spec TEXT, results TEXT);
            UPDATE runs SET state='interrupted' WHERE state='running';
        """)
    yield


app = FastAPI(title="Guild Balance Lab", version="1", lifespan=lifespan, docs_url=None, redoc_url=None)


@app.middleware("http")
async def protect(request: Request, call_next):
    # Exact authority blocks DNS rebinding. No CORS, cross-origin writes or form submissions.
    h = request.headers
    if (h.get("host") != HOST or h.get("sec-fetch-site") == "cross-site" or
            h.get("origin", "http://" + HOST) != "http://" + HOST or
            request.method not in ("GET", "HEAD") and
            (h.get("x-guild-lab") != "1" or h.get("content-type", "").split(";")[0] != "application/json")):
        return JSONResponse({"detail": "Local requests only"}, 403)
    response = await call_next(request)
    response.headers["Content-Security-Policy"] = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'none'"
    response.headers["Cache-Control"] = "no-store"
    return response


def row(data):
    i, created, revision, state, spec = data[:5]
    return dict(id=i, created=created, revision=revision, state=state, spec=json.loads(spec))


@app.get("/api/library", operation_id="library")
def library() -> Library:
    with closing(db()) as conn:
        presets = [json.loads(v) for v, in conn.execute("SELECT document FROM presets ORDER BY rowid DESC")]
        runs = [row(r) for r in conn.execute("SELECT id,created,revision,state,spec FROM runs ORDER BY id DESC")]
    return Library(options=OPTIONS, presets=presets, runs=runs, revision=REVISION)


@app.post("/api/presets", operation_id="savePreset")
def save_preset(preset: Preset) -> Version:
    with closing(db()) as conn:
        conn.execute("BEGIN IMMEDIATE")
        n, = conn.execute("SELECT count(*) FROM presets WHERE name=?", (preset.name,)).fetchone()
        version = Version(**preset.model_dump(), version=n+1)
        conn.execute("INSERT INTO presets VALUES (?,?,?)", (preset.name, n+1, version.model_dump_json()))
        conn.commit()
    return version


def calculate(i, spec):
    try:
        result = [Series.model_validate(x).model_dump() for x in invoke("run", spec, 7200)]
        state = "complete"
    except (ValueError, subprocess.SubprocessError, OSError):
        state, result = "failed", []
    with closing(db()) as conn:
        conn.execute("UPDATE runs SET state=?, results=? WHERE id=?", (state, json.dumps(result), i))


@app.post("/api/runs", operation_id="compare")
def compare(spec: Comparison) -> Run:
    with closing(db()) as conn:
        conn.execute("BEGIN IMMEDIATE")
        if conn.execute("SELECT 1 FROM runs WHERE state='running'").fetchone():
            raise HTTPException(409, "A comparison is already running.")
        data = conn.execute("""INSERT INTO runs(created,revision,state,spec,results)
            VALUES(datetime('now'),?,'running',?,'[]') RETURNING *""", (REVISION, spec.model_dump_json())).fetchone()
        conn.commit()
    threading.Thread(target=calculate, args=(data[0], spec.model_dump()), daemon=True).start()
    return Run(**row(data))


@app.get("/api/runs/{run_id}", operation_id="result")
def result(run_id: int) -> Result:
    with closing(db()) as conn:
        data = conn.execute("SELECT * FROM runs WHERE id=?", (run_id,)).fetchone()
    if not data:
        raise HTTPException(404, "No such run")
    return Result(**row(data), results=json.loads(data[5]))


def payload(content):
    return {"save": base64.b64encode(content).decode(), "settings": BASE}


@app.get("/api/game", operation_id="game")
def game() -> Status:
    path = HOME / "campaign.guild"
    rules = HOME / "balance.rules"
    defaults, campaign, warning = BASE, None, ""
    try:
        if rules.exists():
            defaults = invoke("decode", rules.read_text())
    except (ValueError, OSError):
        warning = "Unreadable defaults. Restore the original profile."
    try:
        if path.exists():
            data = path.read_bytes()
            campaign = Campaign(**invoke("inspect", payload(data)), digest=hashlib.sha256(data).hexdigest())
    except (ValueError, OSError):
        warning += " Campaign unavailable or incompatible. Migration disabled."
    return Status(defaults=defaults, campaign=campaign, warning=warning)


def atomic(path: Path, data: bytes):
    path.parent.mkdir(parents=True, exist_ok=True)
    temp = path.with_suffix("." + uuid.uuid4().hex + ".tmp")
    with temp.open("xb") as f:
        f.write(data)
        f.flush()
        os.fsync(f.fileno())
    temp.replace(path)


action_lock = threading.Lock()


@app.post("/api/actions", operation_id="perform")
def perform(request: Action) -> Receipt:
    with action_lock:
        try:
            return Receipt(message=execute(request))
        except (OSError, ValueError, subprocess.SubprocessError):
            raise HTTPException(409, "Action failed. Check the player, campaign and file access.") from None


def execute(req):
    action = req.action
    if action == "migrate":
        if not TEST:
            tasks = subprocess.check_output(["tasklist.exe", "/FI", "IMAGENAME eq GuildWeek.exe", "/FO", "CSV"],
                                            creationflags=subprocess.CREATE_NO_WINDOW)
            if b"guildweek.exe" in tasks.lower():
                raise HTTPException(409, "Close GuildWeek before migrating.")
        path = HOME / "campaign.guild"
        data = path.read_bytes()
        if hashlib.sha256(data).hexdigest() != req.confirm:
            raise HTTPException(409, "Campaign changed. Refresh before confirming.")
        migrated = invoke("migrate", {**payload(data), "settings": req.settings})
        backup = HOME / ("before-lab-" + uuid.uuid4().hex + ".guild")
        atomic(backup, data)
        if backup.read_bytes() != data or path.read_bytes() != data:
            raise HTTPException(409, "Campaign changed. No replacement made.")
        atomic(path, base64.b64decode(migrated))
        return "Campaign migrated. Previous save preserved as " + backup.name
    if req.confirm != action:
        raise HTTPException(409, "Explicit confirmation required.")
    if action in ("restore", "defaults"):
        settings = BASE if action == "restore" else req.settings
        atomic(HOME / "balance.rules", invoke("encode", {"settings": settings}).encode())
        return "New campaign defaults saved. Existing saves remain unchanged."
    if TEST:
        raise HTTPException(409, "Player launch disabled in server tests.")
    args = [PLAYER]
    if action == "trial":
        trial = uuid.uuid4().hex
        folder = LOGS / "play" / trial
        atomic(folder / "balance.rules", invoke("encode", {"settings": req.settings}).encode())
        args.extend(["-guildTrial", trial, str(req.seed), "-logFile", folder / "player.log"])
    subprocess.Popen(args, cwd=PLAYER.parent)
    return "Started isolated trial." if action == "trial" else "Started GuildWeek."


if (ROOT / "dist").exists():
    app.mount("/", StaticFiles(directory=ROOT / "dist", html=True))

if __name__ == "__main__":
    import sys
    import uvicorn
    if "--schema" in sys.argv:
        (ROOT / "openapi.json").write_text(json.dumps(app.openapi(), indent=2) + "\n")
    else:
        import socket
        import webbrowser
        from urllib.request import urlopen

        url = "http://" + HOST
        sock = socket.socket()
        try:
            sock.bind(("127.0.0.1", int(HOST.split(":")[1])))
        except OSError:
            if "--open" in sys.argv and not TEST and json.load(urlopen(url + "/openapi.json", timeout=2)) == app.openapi():
                webbrowser.open(url)
                sys.exit(0)
            raise
        if "--open" in sys.argv and not TEST:
            def open_browser():
                import time
                for _ in range(40):
                    try:
                        with urlopen(url + "/api/library", timeout=1):
                            webbrowser.open(url)
                            return
                    except OSError:
                        time.sleep(.2)
            threading.Thread(target=open_browser, daemon=True).start()
        print('Balance Lab at ' + url + '  |  Ctrl+C to stop', flush=True)
        uvicorn.Server(uvicorn.Config(app, access_log=False)).run(sockets=[sock])
