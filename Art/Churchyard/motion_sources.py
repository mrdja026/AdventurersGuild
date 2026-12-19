"""Extract only model, animation and texture data for the private Blender study."""
from pathlib import Path
import subprocess
import tarfile
import zipfile
import tempfile
import re

root = Path(__file__).resolve().parents[2]/'Unity/Logs/Churchyard'
src = root/'SourceModels'
dest = root/'Retarget/Inputs'
dest.mkdir(exist_ok=True,parents=True)


def copy(path,contents):
    name = Path(path).name
    if not re.fullmatch(r'[A-Za-z0-9 @_.()-]+\.(fbx|png|tga|blend)',name,re.I):
        raise ValueError(name)
    p = dest/name
    if p.exists():
        assert p.read_bytes()==contents,p
    else:
        with p.open('xb') as f:
            f.write(contents)


with tempfile.TemporaryDirectory(dir=dest) as temp:
    cmd = ['C:/Program Files/7-Zip/7z.exe','x','-so',str(src/'Unity_Viking_pack.rar'),'Unity_Viking_pack.unitypackage']
    paths = {}
    with subprocess.Popen(cmd,stdout=subprocess.PIPE) as proc:
        with tarfile.open(mode='r|gz',fileobj=proc.stdout) as tar:
            for member in tar:
                if not member.isfile():
                    continue
                key = Path(member.name).parent.name
                if not re.fullmatch('[0-9a-f]{32}',key):
                    continue
                if member.name.endswith('/pathname'):
                    paths[key] = tar.extractfile(member).read(512).decode().strip()
                if member.name.endswith('/asset') and member.size < 180_000_000:
                    (Path(temp)/key).write_bytes(tar.extractfile(member).read())
        proc.stdout.read()
        if proc.wait():
            raise RuntimeError('Viking package extraction failed')
    for key,path in paths.items():
        if path.lower().endswith(('.fbx','.png','.tga')) and '/Stand/' not in path:
            copy(path,(Path(temp)/key).read_bytes())
for name in ['textures_and_weapons.zip','Wizard3D_v2.zip']:
    with zipfile.ZipFile(src/name) as z:
        for member in z.namelist():
            if member.endswith(('.png','.fbx','.blend')) and not member.startswith('Wizard3D/fbx/'):
                copy(member,z.read(member))

