# Mira · Blender character study

## Ward practice · G107–G108

Open `Mira-Ward.blend` in Blender 5.3. Play frames 1–120 at 24 fps. Frame 121 repeats the starting pose and stays outside the playback range. Pick camera 05 for the standing view or 06 for an elevated orthographic view. The timeline marks the staff plant at 30, brace at 47 and drive at 62. Render frame 68 with F12 to inspect the ward, light spill and particles. Solid shading shows the underlying curves.

The rig uses baked poses. Select **Mira | controls** in the Outliner and switch to Pose Mode to examine the skeleton. The arm and leg chains were solved before keying. The cloth and hair follow keyed controls. This is an animation study in a studio scene. No game event, animation controller or runtime export is attached.

To verify or render the saved scene from the repository root, run these commands in PowerShell. The renders go to `Unity/Logs/MiraWard`.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$mira = 'Art/Figures/Mira'
$ward = "$mira/Mira-Ward.blend"
& $blender --background --factory-startup --disable-autoexec $ward --python-exit-code 1 --python "$mira/check_ward.py"
& $blender --background --factory-startup --disable-autoexec $ward --python-exit-code 1 --python "$mira/render_ward.py" -- Follow 1280 14 1-120
& $blender --background --factory-startup --disable-autoexec $ward --python-exit-code 1 --python "$mira/render_ward.py" -- Guild 1024 10 1-120
```

For a new preview build, run the generator against the static study. It uses `fingers.py` for the gloves, `drape.py` for the skirt and cloak, and `ward.py` for the eightfold seal. The preview goes to `Unity/Logs/MiraWard/preview.blend`. The original build used `-- save`, which refuses to overwrite the master.

```powershell
& $blender --background --factory-startup --disable-autoexec "$mira/Mira.blend" --python-exit-code 1 --python "$mira/motion.py" -- preview
```

## Static model · G105

Open `Mira.blend` in Blender 5.3. The file contains the posed character, materials, studio lights and four cameras. Render with F12 for the full material treatment. The study has no skeleton or game export. The original miniature remains in `../Miniatures.blend`.

From the repository root, run a preview in a fresh background process.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --factory-startup --disable-autoexec --python-exit-code 1 --python Art/Figures/Mira/study.py -- fit
```

The previews go to `Unity/Logs/MiraReview`. The `face` option checks the portrait. The `final` option renders at full size and saves a new Blender file. If the master exists, the rebuild goes into the preview folder.

## Source

The portrait uses a cropped, fitted derivative of MakeHuman's [hm08 base mesh](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/3dobjs/base.obj) and four [female shape targets](https://github.com/makehumancommunity/makehuman/tree/master/makehuman/data/targets/macrodetails) released under CC0 according to their source headers. Original contributors include Manuel Bastioni, Data Collection AB, Joel Palmius, Jonas Hauquier and other MakeHuman contributors. The compact `portrait.json` contains the head and neck vertices and face indices only. The fit uses 0.53 caucasian-female-young, 0.13 asian-female-young, 0.18 african-female-young and 0.16 caucasian-female-old. The Blender scripts shape the expression and add the eyes, hair, skin shading, costume and props.

The left figure in the local comparison is a linked instance scaled to 86.9% for a similar apparent height. The comparison and the original are separate from this file.
