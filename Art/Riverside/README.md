# Riverside

Open **Riverside.blend** in Blender 5.3.1 and press Space. Frame 68 shows the ward extended. Frames 1–120 run for five seconds at 24 fps. The staff lands at 30. Mira braces at 47 and pushes at 62. The current and rig meet their opening pose at 121. The vegetation is static. F12 uses Cycles for the river reflections, foliage, morning haze and spell lighting. Solid shading is a modelling view.

The Riverbank camera is the default. Practice follows the full-body silhouette more closely. Overlook checks visibility from above. Crossing frames the bridge and the buildings together. These are fixed shots of the practice area. The terrain ends beyond them and the lodge has no interior. The layout and lighting are visual proposals. The river uses animated geometry and normal detail without a fluid simulation.

## Reproduction

Run from the repository root with Blender on PATH. The build reads the saved ward study and replaces its studio in memory. It never saves that source. Use `preview` for iteration. The `save` option creates the master only if it does not already exist.

```powershell
blender.exe --background --factory-startup --disable-autoexec Art/Figures/Mira/Mira-Ward.blend --python-exit-code 1 --python Art/Riverside/build.py -- preview
blender.exe --background --factory-startup --disable-autoexec Art/Riverside/Riverside.blend --python-exit-code 1 --python Art/Riverside/check.py
blender.exe --background --factory-startup --disable-autoexec Art/Riverside/Riverside.blend --python-exit-code 1 --python Art/Riverside/render.py -- Riverbank 1152 10 1-120
```

The render arguments specify the camera, width, samples, and frames or ranges. Local images go to `Unity/Logs/Riverside/<camera>/mira-####.png`. Save selected stills elsewhere before rendering the same frame again. The render script prefers OptiX and falls back to CPU.

## Sources

The [Mira ward study](../Figures/Mira/README.md) supplies the actor, gear, pose and spell. The environment uses original procedural meshes and the existing CC0 [Aerial Grass Rock](https://polyhaven.com/a/aerial_grass_rock) and [Rock Path](https://polyhaven.com/a/rock_path) textures from Poly Haven. The master contains no downloaded house geometry.

The separate local **Riverside-Bellac.blend** adds [Maisons médiévales, Bellac (87)](https://sketchfab.com/3d-models/maisons-medievales-bellac-87-d7ef3849a5a94e2aaa22d28c9cd96844) by Archéomatique under [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/). Reoriented, rescaled, shaded and lit as a background exterior. This variant and its Crossing render are for noncommercial review. The scan is kept out of the repository and game. To create this variant once, pass the original archive path as the sole argument to `bellac.py` after `--`, using the master as the background input. Its independent output is under `Unity/Logs/Riverside/`.
