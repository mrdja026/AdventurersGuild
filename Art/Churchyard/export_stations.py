"""Split local ARKKANE and forge props into a shared-texture player kit.

Run with Python, NumPy and Pillow after export_yard_additions.py.
"""
import io
import json
from pathlib import Path
import struct
import zipfile

import numpy as np
from PIL import Image

folder = Path(__file__).resolve().parents[2] / 'Unity/Logs/EnvironmentIntake/Yard'
archive = Path.home() / 'Downloads/arkkane-the-forgotten-realms-asset-collection.zip'


def read_model(stream):
    def integer():
        return struct.unpack('<i', stream.read(4))[0]
    vertices = np.frombuffer(stream.read(integer()*32), '<f4').reshape(-1, 8)
    groups = []
    for _ in range(integer()):
        faces = np.frombuffer(stream.read(integer()*4), '<i4').reshape(-1, 3)
        stream.read(16)
        groups.append((faces, stream.read(integer())))
    return vertices, groups


def write(stream, vertices, faces, texture, image=b''):
    indices, remap = np.unique(faces, return_inverse=True)
    vertices = vertices[indices].copy()
    lo, hi = vertices[:, :3].min(0), vertices[:, :3].max(0)
    assert len(indices) < 250000 and faces.size < 2000000 and np.all(hi > lo)
    assert np.isfinite(vertices).all() and len(image) < 8388608
    print(len(indices), len(faces), hi-lo)
    vertices[:, :3] -= (lo+hi)*.5
    stream.write(struct.pack('<i', len(indices)))
    stream.write(vertices.astype('<f4').tobytes())
    stream.write(struct.pack('<ii', 1, faces.size))
    stream.write(remap.astype('<i4').tobytes())
    stream.write(struct.pack('<fffii', 1, 1, 1, texture, len(image)))
    stream.write(image)


def forge_bench(stream):
    with (folder/'YardAdditions.bin').open('rb') as source:
        assert source.read(8) == b'YARD134!'
        read_model(source)
        vertices, groups = read_model(source)
    faces, image = groups[10]  # Timber. Exclude furnace, tools and anvil.
    bench = faces[vertices[faces, 0].max(1) < -.06]
    assert len(bench) == 5536
    write(stream, vertices, bench, 0, image)


def relics(stream):
    with zipfile.ZipFile(archive) as z:
        data = z.read(next(n for n in z.namelist() if n.endswith('.glb')))
    length = struct.unpack_from('<I', data, 12)[0]
    model = json.loads(data[20:20+length])
    start = 28+length

    def array(i, size, dtype='<f4'):
        a = model['accessors'][i]
        view = model['bufferViews'][a['bufferView']]
        return np.frombuffer(data, dtype, a['count']*size,
                             start+view['byteOffset']+a['byteOffset']).reshape(-1, size)

    xyz, uv, normals = array(0, 3), array(1, 2).copy(), array(2, 3)
    faces = array(3, 1, '<i4').reshape(-1, 3)[:, ::-1]
    assert xyz.shape == (711321, 3) and len(faces) == 1276036
    uv[:, 1] = 1-uv[:, 1]
    vertices = np.column_stack((xyz, normals, uv))
    vertices[:, [2, 5]] *= -1
    # The GLB is one sheet of disconnected meshes. Select its individual
    # objects in front elevation, in thousandths of a source unit.
    xy = 1000 + xyz[:, :2]*[1000, -1000]
    centers = xy[faces].mean(1)
    view = model['bufferViews'][model['images'][0]['bufferView']]
    offset = start+view['byteOffset']
    atlas = Image.open(io.BytesIO(data[offset:offset+view['byteLength']]))
    encoded = io.BytesIO()
    atlas.save(encoded, 'JPEG', quality=89)
    image = encoded.getvalue()
    for name, x0, y0, x1, y1 in [
        ('Crate', 490, 851, 622, 955), ('Plinth', 65, 120, 192, 417),
        ('Flask', 1012, 267, 1120, 419), ('Lantern', 1012, 420, 1130, 638),
        ('Crystal', 995, 127, 1100, 266), ('Cask', 232, 835, 360, 975),
        ('Lock', 1252, 262, 1362, 425), ('Jug', 630, 1188, 729, 1310),
    ]:
        print(name, end=' ')
        chosen = faces[((centers > [x0, y0]) & (centers < [x1, y1])).all(1)]
        write(stream, vertices, chosen, 1, image)
        image = b''


with (folder/'Stations.bin').open('wb') as destination:
    destination.write(b'STAT138!')
    forge_bench(destination)
    relics(destination)
    destination.write(b'END')
