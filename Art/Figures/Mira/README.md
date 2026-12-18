# Mira · Blender character study

Open `Mira.blend` in Blender 5.3. The file contains the posed character, materials, studio lights and four cameras. Render with F12 for the full material treatment. The study has no skeleton or game export. The original miniature remains in `../Miniatures.blend`.

From the repository root, run a preview in a fresh background process.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --factory-startup --disable-autoexec --python-exit-code 1 --python Art/Figures/Mira/study.py -- fit
```

The previews go to `Unity/Logs/MiraReview`. The `face` option checks the portrait. The `final` option renders at full size and saves a new Blender file. If the master exists, the rebuild goes into the preview folder.

## Source

The portrait uses a cropped, fitted derivative of MakeHuman's [hm08 base mesh](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/3dobjs/base.obj) and four [female shape targets](https://github.com/makehumancommunity/makehuman/tree/master/makehuman/data/targets/macrodetails) released under CC0 according to their source headers. Original contributors include Manuel Bastioni, Data Collection AB, Joel Palmius, Jonas Hauquier and other MakeHuman contributors. The compact `portrait.json` contains the head and neck vertices and face indices only. The fit uses 0.53 caucasian-female-young, 0.13 asian-female-young, 0.18 african-female-young and 0.16 caucasian-female-old. The Blender scripts shape the expression and add the eyes, hair, skin shading, costume and props.

The left figure in the local comparison is a linked instance scaled to 86.9% for a similar apparent height. The comparison and the original are separate from this file.
