# The old churchyard · G111

The [weapons and armor request](../../docs/planning/EQUIPMENT-ART.md) covers the whole cast. Milos's sword is fused to his glove. His buckler is a separate prop made for this round.

## The guild takes the field · G117

Open `Unity/Logs/Churchyard/Field/Final.blend`. Press Space for round one. Round camera cuts between the action and wider views. The Crossfire camera shows the full board. The four guild adventurers use the realistic G115 rigs. All five opponents retain their game figures and G113 actions.

| Frame | Beat |
| --- | --- |
| 249 | Mira releases Ice Lance from her focus. The lance misses Fizzle. |
| 380 | Wizbang's arrow hits Mira. She drops to one HP. |
| 495 | Iva's healing spell restores Mira to eight HP. |
| 600 | Milos misses Fizzle with a buckler strike. |
| 708 | Vuk braces beyond the boulder. |
| 780 | Fizzle lands a critical shield bash. Iva has two HP left. |

The replay uses the same simulation output as G113. Blender adds the gestures, planted steps, new prop, casting effects, impact positions and close shots. It preserves the original timeline and the tactical camera. All character keys are baked. The soundtrack and turn strip are in the MP4 only.

### Build and verify

Run from the guild root with the G113 replay, timing, sound and caption files and the G115 Party.blend in place. Use `test` for Fit.blend during development. The `final` command refuses to overwrite an existing Final.blend. The optional `proxy` argument simplifies Milos and Iva in render memory. Omit it to render the full meshes.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$yard = 'Unity/Logs/Churchyard'
dotnet run --project Art/Churchyard/Replay
& $blender --background --factory-startup --disable-autoexec "$yard/First-Round.blend" --python-exit-code 1 --python Art/Churchyard/field.py -- final
& $blender --background --factory-startup --disable-autoexec "$yard/Field/Final.blend" --python-exit-code 1 --python Art/Churchyard/check_field.py
& $blender --background --factory-startup --disable-autoexec "$yard/Field/Final.blend" --python-exit-code 1 --python Art/Churchyard/render_movement.py -- film 1280 8 proxy 1-914
Push-Location $yard
ffmpeg.exe -framerate 24 -start_number 1 -i Field/Film/field-%04d.png -i First-Round.wav -vf "pad=1280:896:0:0:color=0x151C21,ass=Round.ass" -c:v libx264 -crf 16 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart Field/Crossfire.mp4
Pop-Location
```

The saved-scene check compares turn results, route waypoints, projectile endpoints, foot plants, ground clearance and solid mesh contacts. It allows Fizzle's shield to contact Iva during the critical hit. It excludes costume self-intersections, decorative curves, magical particles and incidental gravel.

## Four in motion · G115

`Unity/Logs/Churchyard/Cast/Party.blend` contains four editable armatures. Use Space to play the five-second loop. Toggle overlays with Shift Alt Z to see the rigs through the character meshes. Select a controls object in the Outliner and enter Pose Mode. Body, arm and leg bones are grouped in Armature Data Properties. Duplicate the action to keep the take before editing it.

Milos raises his sword at frame 32 and cuts across his body. His glove and sword move as one. Iva raises both hands for a blessing, with separate cape and hem bones. Vuk evades with planted feet. His low-resolution cloak is welded to the calves and shares some leg weights. These three rigs pose the hands as units. Mira retains her full G108 rig including fingers, staff, cloth and timed ward effects. The illustrative actions are independent of the battle simulation.

The builder requires the packed G114 portrait and the G108 ward file. It writes Fit.blend for tests or Party.blend once with `final`. The checks reopen the saved file and inspect skin weights, the movement of each hand pair, planted feet, sword tip, lateral clearance and loop closure. They do not check self-intersections. The second movie overlays the main joints projected through the render camera. Gold indicates the character's right and mint indicates the left.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$cast = 'Unity/Logs/Churchyard/Cast'
& $blender --background --factory-startup --disable-autoexec "$cast/Company.blend" --python-exit-code 1 --python Art/Churchyard/rig_party.py -- final
& $blender --background --factory-startup --disable-autoexec "$cast/Party.blend" --python-exit-code 1 --python Art/Churchyard/check_party.py
& $blender --background --factory-startup --disable-autoexec "$cast/Party.blend" --python-exit-code 1 --python Art/Churchyard/render_party.py -- Motion 1920 16 1-120
& $blender --background --factory-startup --disable-autoexec "$cast/Party.blend" --python-exit-code 1 --python Art/Churchyard/show_joints.py
Push-Location $cast
ffmpeg.exe -framerate 24 -i Motion/cast-%04d.png -c:v libx264 -crf 15 -pix_fmt yuv420p -movflags +faststart Party.mp4
ffmpeg.exe -framerate 24 -i Motion/cast-%04d.png -vf "eq=brightness=-0.10:saturation=0.48,ass=Joints.ass" -c:v libx264 -crf 15 -pix_fmt yuv420p -movflags +faststart Joints.mp4
Pop-Location
```

## Clash at dusk and the realistic lineup · G113–G114

The private previews are in `Unity/Logs/Churchyard`. **First-Round.blend** contains the nine-unit performance on frames 1–914 at 24 fps. Round camera follows the exchanges. Crossfire keeps the whole board visible. **First-Round.mp4** adds a turn strip and an original effects track. The default solid viewport shows animation and simplified colors. Render with Cycles for shadows, light spill, ice and healing effects.

The first two mercenaries brace. Mira misses Fizzle with Ice Lance, then Wizbang's marked shot reduces her health from eight to one. Iva restores seven points. Milos misses Fizzle and Vuk braces. Fizzle lands a critical shield bash on Iva, leaving her at two health. Gnasher braces. The simulation supplies these results. The camera, timing, movement within each hex and reactions are staging choices.

**Cast/Company.blend** and **Cast/Company.png** show Milos, Iva, Vuk and Mira from left to right. The separate static study uses the supplied Iron Vagabond, Corrupted Fallen Priest and Hooded Wanderer, plus the detailed Mira from G105. Vuk's pose was relaxed on the preview copy. The three downloads had no skeletons. The animated study uses the game's existing class meshes.

### Reproduction

Run the G112 replay command below. It writes both moves.json and round.json. The following commands use the original G111 study. Use `rehearse` for iterations. The `combat` mode writes First-Round.blend once and emits the timing used by the video. The cast builder expects the three owner-supplied folders in Downloads. The effects track needs NumPy and SciPy. The MP4 uses FFmpeg with libass.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender --background --factory-startup --disable-autoexec Unity/Logs/Churchyard/Churchyard.blend --python-exit-code 1 --python Art/Churchyard/company.py -- combat
& $blender --background --factory-startup --disable-autoexec Unity/Logs/Churchyard/First-Round.blend --python-exit-code 1 --python Art/Churchyard/check_movement.py
& $blender --background --factory-startup --disable-autoexec Unity/Logs/Churchyard/First-Round.blend --python-exit-code 1 --python Art/Churchyard/render_movement.py -- film 1280 9 1-914
& $blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python Art/Churchyard/cast.py -- final
python -I -B Art/Churchyard/soundtrack.py
python -I -B Art/Churchyard/tracker.py
Push-Location Unity/Logs/Churchyard
ffmpeg.exe -n -framerate 24 -start_number 1 -i round-film1280/turn-%04d.png -i First-Round.wav -vf 'pad=1280:896:0:0:color=0x151A20,ass=Round.ass' -c:v libx264 -crf 16 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart First-Round.mp4
Pop-Location
```

## First round with the company · G112

Open `Unity/Logs/Churchyard/Crossfire.blend`. Play with Space or use the timeline markers to jump between turns. Mint paths belong to the guild and red paths to mercenaries. Gold outlines identify the three graves and two boulders. Hide collection 04 to watch with no guides. The default Crossfire camera shows the whole field. The alternate **Follow the turn** camera cuts to each mover in order.

The clip covers the movement in round one of Crossfire, seed 79, Balanced stance, Protect Casters. The simulation selects all 18 steps. The nine figures use the same class meshes as the game in `Art/Figures/Miniatures.blend`. The mercenaries wear the battle palette with brass in place of the runtime gold. Strides, timing, cloak motion, facing and camera cuts are Blender staging. Attack, healing and damage animations are omitted.

| Frames | Character | Movement |
| --- | --- | --- |
| 20–62 | Muffinax | Advances on the near side |
| 75–117 | Ogretta | Approaches the line of graves |
| 130–172 | Mira | Moves behind the graves |
| 185–227 | Wizbang | Turns around the far boulder |
| 240–282 | Iva | Passes between the near rock and the grave line |
| 295–337 | Milos | Takes the inside approach beside the rock |
| 350–410 | Vuk | Flanks around the outside of the same rock |
| 423–447 | Fizzle | Closes on the guild |
| 460–502 | Gnasher | Passes behind the far boulder |

Run these commands from the project root with the G111 scene already in place. The `save` command creates Crossfire.blend once. Use `test` for repeat builds and change the input for subsequent commands to Patrol-test.blend. Local scripts and renders use the ignored Logs directory.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
dotnet run --project Art/Churchyard/Replay
& $blender --background --factory-startup --disable-autoexec Unity/Logs/Churchyard/Churchyard.blend --python-exit-code 1 --python Art/Churchyard/company.py -- save
& $blender --background --factory-startup --disable-autoexec Unity/Logs/Churchyard/Crossfire.blend --python-exit-code 1 --python Art/Churchyard/check_movement.py
& $blender --background --factory-startup --disable-autoexec Unity/Logs/Churchyard/Crossfire.blend --python-exit-code 1 --python Art/Churchyard/render_movement.py -- wide 1280 9 1-526
& $blender --background --factory-startup --disable-autoexec Unity/Logs/Churchyard/Crossfire.blend --python-exit-code 1 --python Art/Churchyard/render_movement.py -- near 1280 10 233-415
```

The checker compares source hashes, the saved simulation data and route waypoints. At each output frame it samples foot contact and tests nearby character meshes for intersections with one another and the five marked obstacles. Grass, incidental gravel and self-intersection of clothing are outside this test.

## Original guide study · G111

Local Blender study only. Keep the packed file, extracted textures and views in ignored Unity/Logs/Churchyard. Do not ship the map fragment or use these files in Unity.

Open Churchyard.blend and play frames 1–96 at 24 fps. The mint ring steps around the graves. Toggle collection 04 to hide the guide. The solid viewport uses simple material colors. Use F12 for textures and lighting. Churchyard.png shows the opening position and Memorial.png shows the graves without guides.

The layout follows Crossfire with Protect Casters in Unity/Assets/Guild/Simulation/HexField.cs and HexBattle.cs, with 1.56 m center spacing from Presentation/BattleHex.cs. Gold marks blocked cells. The three graves replace the log visually and grant adjacent cover under the existing rules. Two boulders block movement and sight. Mint and coral rings mark the guild and opposing deployment. The illustrative move assumes an unpinned rogue at the front. It is a legal three-step path, not a replay or a change to AI, combat, or player controls. Marginal graves and stones sit outside the board.

## Source credit and limits

- [re4 village (8mb)](https://sketchfab.com/3d-models/re4-village-8mb-a64e0a46c080463a8b45aef51981f38c) by [cemal](https://sketchfab.com/cemalozcan). The supplied archive lists Sketchfab Standard. We cropped, rescaled and relit a row of buildings from the supplied scene. Rights in the original game art remain unverified. This study carries no clearance for distribution.
- [Grave Stones](https://sketchfab.com/3d-models/grave-stones-743bddbaca8e4a2caabd08c727be51ed) by AO-INTERACTIVE, [CC BY](https://creativecommons.org/licenses/by/4.0/). We isolated, resized and arranged stones from the supplied DAE and rebuilt the material using its supplied maps. The attribution matches the listing by mesh count and date. The local archive lacks its own license notice. Verify the exact source and license before any reuse outside this study.

## Reproduction

From the guild root with the owner's two supplied downloads under Downloads/re4-village-map and Downloads/grave-stones. The finish run replaces this generated local study and renders both cameras using OptiX.

```powershell
python -I -B Art/Churchyard/layout.py
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python Art/Churchyard/build.py -- finish
& $blender --background --factory-startup --disable-autoexec --python-exit-code 1 Unity/Logs/Churchyard/Churchyard.blend --python Art/Churchyard/check.py
```

The layout check covers connectivity, deployment, occupancy and guard adjacency. The saved-scene check samples blocker vertices above 9 cm, excludes foliage from clearance sampling and checks all 96 positions of the moving ring. These are geometry and route checks against the layout snapshot. They do not run the Unity simulation.
