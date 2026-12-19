"""Guard the G139 snapshot, then compile only the filming version of its presentation."""
from pathlib import Path
from hashlib import sha256
import subprocess,sys

here=Path(__file__).resolve().parent
unity=here.parents[1]/'Unity'
logs=unity/'Logs'
work=logs/'DawnTrailer'
work.mkdir(exist_ok=True)
paths=(logs/'CastRun/Testing-20261219-120831/Testing.sha256').read_text(encoding='utf-8-sig').splitlines()
assert len(paths)==206
for name in ('Latest','Testing'):
    folder=unity/'Builds'/name
    assert folder.resolve()==folder and len([p for p in folder.rglob('*') if p.is_file()])==206
    for row in paths:
        rel,digest=row.rsplit(' ',1)
        file=folder/rel.lstrip('\\')
        if not file.resolve().is_relative_to(folder) or sha256(file.read_bytes()).hexdigest().upper()!=digest:
            raise SystemExit('G139 manifest mismatch: '+str(file))
    print(name,'verified',len(paths))
if '--check' in sys.argv: sys.exit(0)
src=unity/'Assets/Guild/Presentation'
managed=folder/'GuildWeek_Data/Managed'
files=[]
for path in src.glob('*.cs'):
    code=path.read_text(encoding='utf8')
    if path.name=='PlayerCheck.cs':
        code=code.replace('void Start()', 'void OriginalTestStart()')
    if path.name=='CourtyardView.cs':
        code=code.replace('void LateUpdate()', 'void NormalCamera()')
    if path.name=='Playback.cs':
        code=code.replace('void Update()', 'void NormalPlayback()')
    if path.name=='RangerLook.cs':
        code=code.replace('Time.unscaledTime','(Time.time*.5f)')
    if path.name=='GuildBoard.cs':
        code=code.replace('void OnGUI()\n    {','void OnGUI()\n    {\n        if (!showPaper) return;')
    target=work/path.name
    target.write_text(code,encoding='utf8')
    files.append(target)
sdk=subprocess.check_output(['dotnet','--version'],text=True).strip()
csc=Path('C:/Program Files/dotnet/sdk')/sdk/'Roslyn/bincore/csc.dll'
ref=[p for p in managed.glob('*.dll') if p.name.startswith('UnityEngine.') or p.name in {
    'Unity.InputSystem.dll','Guild.Simulation.dll','mscorlib.dll','System.dll','System.Core.dll','netstandard.dll',
    'Unity.Collections.dll','Unity.Mathematics.dll','System.IO.Compression.dll'}]
subprocess.run(['dotnet',csc,'-noconfig','-nostdlib','-nologo','-target:library','-optimize+',
    '-define:UNITY_STANDALONE,UNITY_STANDALONE_WIN','-out:'+str(work/'Guild.Unity.dll'),
    *['-r:'+str(p) for p in ref],*files,here/'Dawn.cs'],check=True)
