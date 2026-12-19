"""Assemble the private itch.io ZIP without copying saves, logs or source art."""
from pathlib import Path
import gzip
import json
import shutil
import zipfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "Unity/Logs/WebPlaytest"
BUILD = OUT / "Guild/Build"
ART = ROOT / "Unity/Builds/Latest/LocalArt"
SITE = OUT / "site"
KITS = """Actions Banks BrokenWallField Church ChurchDetail Crossfire CrossfireField
Gear Iva Milos Mira Practice Ranger Riverside SplitPatrolField Stations Viking Vuk
Wizard Yard YardAdditions""".split()


def prepare_art():
    (SITE / "Art").mkdir(parents=True, exist_ok=True)
    for name in KITS:
        source = ART / (name + ".bin")
        target = SITE / "Art" / (source.name + ".pack")
        target.write_bytes(gzip.compress(source.read_bytes(), compresslevel=5, mtime=0))


def package():
    (SITE / "Build").mkdir(parents=True, exist_ok=True)
    include = ["index.html", "crest.jpg"]
    for suffix in ("data", "loader.js", "framework.js", "wasm"):
        file = "Guild." + suffix
        shutil.copyfile(BUILD / file, SITE / "Build" / file)
        include.append("Build/" + file)
    manifest = []
    for name in KITS:
        file = name + ".bin"
        packed = "Art/" + file + ".pack"
        raw = (ART / file).read_bytes()
        if gzip.decompress((SITE / packed).read_bytes()) != raw:
            raise ValueError("Refresh the packaged art for " + file)
        include.append(packed)
        manifest.append([file, len(raw)])
    template = (HERE / "index.html").read_text(encoding="utf-8")
    (SITE / "index.html").write_text(template.replace("__KITS__", json.dumps(manifest)), encoding="utf-8")
    shutil.copyfile(ROOT / "docs/media/trailer.jpg", SITE / "crest.jpg")
    sizes = [(SITE / item).stat().st_size for item in include]
    if max(sizes) >= 200_000_000 or sum(sizes) >= 500_000_000:
        raise ValueError("Over itch.io limits")
    archive = OUT / "Adventurers-Guild-Web-itch.zip"
    temp = archive.with_suffix(".tmp")
    with zipfile.ZipFile(temp, "w") as z:
        for name in include:
            method = zipfile.ZIP_STORED if name.endswith(".pack") else zipfile.ZIP_DEFLATED
            z.write(SITE / name, name, compress_type=method)
    with zipfile.ZipFile(temp) as z:
        if z.testzip() or set(include) != set(z.namelist()):
            raise ValueError("Invalid ZIP")
    temp.replace(archive)
    print(f"{archive.name}  {archive.stat().st_size:,} bytes, {sum(sizes):,} extracted, {max(sizes):,} largest")


if __name__ == "__main__":
    import sys
    if "--reuse-art" not in sys.argv:
        prepare_art()
    if "--art-only" not in sys.argv:
        package()
