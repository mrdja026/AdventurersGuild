"""Build only the camera assembly in a disposable copy of the Skills player."""
from pathlib import Path
import shutil, subprocess

here = Path(__file__).resolve().parent
repo = here.parent
work = here/'work'
build = work/'camera'
src = work/'source'
src.mkdir(exist_ok=True, parents=True)
if not (build/'GuildWeek.exe').exists():
    skills = repo/'Unity/Builds/Testing'
    if not (skills/'GuildWeek.exe').is_file():
        raise SystemExit('Build the Skills revision f99153e in Unity/Builds/Testing for this trailer.')
    shutil.copytree(skills, build, dirs_exist_ok=True,
                    ignore=shutil.ignore_patterns('*.mp4','Walkthrough','*DoNotShip*'))
managed = build/'GuildWeek_Data/Managed'
rev = 'f99153e'
def git(*args):
    return subprocess.check_output(['git',*args],cwd=repo).decode('utf8')
files = []
for path in git('ls-tree','-r','--name-only',rev,'Unity/Assets/Guild/Presentation').splitlines():
    if not path.endswith('.cs') or path.endswith('PlayerCheck.cs'):
        continue
    data = git('show',rev+':'+path)
    if path.endswith('CourtyardView.cs'):
        data = data.replace('void LateUpdate()', 'void NormalCamera()')
    if path.endswith('Playback.cs'):
        data = data.replace('void Update()', 'void NormalPlayback()')
    if path.endswith('GuildBoard.cs'):
        data = data.replace('void OnGUI()\n    {','void OnGUI()\n    {\n        if (!hud) return;')
    dest = src/Path(path).name
    dest.write_text(data,encoding='utf8')
    files.append(dest)
sdk = subprocess.check_output(['dotnet','--version'],text=True).strip()
csc = Path('C:/Program Files/dotnet/sdk')/sdk/'Roslyn/bincore/csc.dll'
ref = [p for p in managed.glob('*.dll') if p.name.startswith('UnityEngine.') or p.name in {
    'Unity.InputSystem.dll','Guild.Simulation.dll','mscorlib.dll','System.dll','System.Core.dll','netstandard.dll'}]
subprocess.run(['dotnet',csc,'-noconfig','-nostdlib','-nologo','-target:library','-optimize+',
    '-define:UNITY_STANDALONE,UNITY_STANDALONE_WIN','-out:'+str(managed/'Guild.Unity.dll'),
    *['-r:'+str(p) for p in ref],*files,here/'Shot.cs'],check=True)
