# Environment assets for prototype 0.2

The owner wants a realistic medieval fantasy guild with a readable training ground, journal and battles. The listings below include both supplied assets and additional candidates. See the G132 scratchpad entry for integration and verification.

## Existing studies

- `Art/Riverside/Riverside.blend` is the original riverside and training study. `Unity/Logs/Riverside/Riverside.mp4` shows the animated version and `Riverbank.png` is a still. The lodge and bridge are procedural. The project has CC0 ground textures packed into the scene.
- `Unity/Logs/Riverside/Riverside-Bellac.blend` uses the [Bellac medieval buildings scan](https://sketchfab.com/3d-models/maisons-medievales-bellac-87-d7ef3849a5a94e2aaa22d28c9cd96844) by Archéomatique, CC BY-NC. The packed study remains local even if the original download was deleted.
- `Unity/Logs/Churchyard/Churchyard.blend` and `Field/Final.blend` retain the churchyard and Crossfire studies. They contain the [AO-INTERACTIVE gravestones](https://sketchfab.com/3d-models/grave-stones-743bddbaca8e4a2caabd08c727be51ed), CC BY, and a village crop from a Resident Evil 4 map whose underlying rights remain unverified. Avoid relying on the village crop for a shared build until its rights are resolved.
- `Unity/Logs/BookRun/Final/Journal.png`, `Training.png` and `Riverside.png` are saved screenshots of the existing prototype. They document the current game, rather than the original concept images. The original chat attachments have not been identified on disk.

## Recommended downloads

| Priority | Listing | Best use | Listing terms and fit |
| --- | --- | --- | --- |
| 1 | [Medieval Training Grounds](https://sketchfab.com/3d-models/medieval-training-grounds-game-environment-fb33049c7eb948a8ba5ce7a33603b902) by heathermichno | Training stations, fencing, dummy and target | CC BY, 9.3k triangles. The listing describes a set of camp props. Check the downloaded archive for individual pieces. |
| 2 | [Ruined Medieval Church / Chapel & Cemetery](https://sketchfab.com/3d-models/ruined-medieval-church-chapel-cemetery-scan-551830f907804d1ab8e98105247d4b32) by Cryptic3D | Alternative churchyard backdrop | CC BY-NC-SA, 98.4k triangles. A single real-world scan, so check its ground shape, collision and edges against the battle board. |
| 3 | [Medieval Combat Dummy](https://sketchfab.com/3d-models/medieval-combat-dummy-0b3ab64360374a0e9ee3a5923c437995) by CaptainHC | Independent melee practice target | CC BY, 4.8k triangles. Useful if the training set's dummy does not fit. |
| 4 | [Old Book](https://sketchfab.com/3d-models/old-book-84145cf4a3984ff59867f8abfe9138ad) by Mike Rowley | Leather cover and page reference | CC BY, Blender source, 19.4k triangles. Inspect whether pages can be separated and animated. Existing journal interactions need adapting to any imported book. |
| 5 | [Medieval Village House](https://sketchfab.com/3d-models/medieval-village-house-2a24bbb8c0df482b888652e12b02a8eb) by landout | Guild surroundings | CC BY, 9.8k triangles. The listing calls it suitable for top-down games. |
| 6 | [Wooden Fence](https://sketchfab.com/3d-models/wooden-fence-game-ready-asset-1514b58714ba4532af673b69804a1755) by Aparicio Silva 3D | Yard fencing and barriers | CC BY, 14.5k triangles for the pieces. |
| 7 | [Blacksmith Forge](https://sketchfab.com/3d-models/blacksmith-forge-a3cbc571e03f4a788a7c048770e20d42) by Bagadanga | Workshop props | CC BY, 70.7k triangles. Includes a furnace, bench and tools. Test whether objects are detachable. |
| 8 | [Forest Ground 01](https://polyhaven.com/a/forrest_ground_01) by Rob Tuytel | Natural battlefield and yard ground | CC0 texture. Choose 2K maps for a first performance test. |

An optional [medieval engraved book scan](https://sketchfab.com/3d-models/medieval-book-b00f3e1ac6174060b4331a7b83f49ccb) is CC BY-NC-SA and 1.3 million triangles. It may work as a visual reference or decimated cover. Check its pages and performance before using it in the journal.

CC BY requires attribution. CC BY-NC-SA additionally limits use to noncommercial purposes and includes share-alike terms for adaptations. Check the exact download license and source files before integration or distribution. The owner has authorized noncommercial candidates for this prototype.

## Additional yard options

- [Medieval house](https://sketchfab.com/3d-models/medieval-house-a8ad9d2723444b1b8ac054c232e61f12) by DoniTodorov. A 27.8k-triangle game-ready building. CC BY.
- [Blacksmith Forge](https://sketchfab.com/3d-models/blacksmith-forge-a3cbc571e03f4a788a7c048770e20d42) by Bagadanga. A 70.7k-triangle workshop with tools and a furnace. CC BY.
- [Natural campfire in grass](https://sketchfab.com/3d-models/natural-campfire-in-grass-43744e5495e345b1be0277e2ea78fb46) by matousekfoto. A 311k-triangle photogrammetry base with large textures. CC BY. Optimize for the player and supply the animated flame separately.

## Files received

The owner supplied five ZIPs in Downloads. They remain there. Inspection used Blender in a background process with embedded scripts disabled and a temporary directory.

- **Medieval Training Grounds** contains a single FBX with separate dummy, archery target, barrel, axe and palisade meshes and their maps. It is a useful starting point for the yard.
- **Ruined Medieval Church / Chapel & Cemetery** contains an OBJ, material file and color and normal maps within an inner ZIP. It needs scaling and a collision test for the battle map.
- [ARKKANE // The Forgotten Realms Asset Collection](https://sketchfab.com/3d-models/arkkane-the-forgotten-realms-asset-collection-f7f87bb0205b46b2a07a5cadca66d71b) contains a GLB with one mesh node and no animations. The listing says CC BY and approximately 1.3 million triangles. Separating useful props and optimizing them is likely necessary for the player.
- **Old Book** includes a Blender file with separate cover and pages and no saved actions. Use its materials and shape as the physical-book reference.
- [Gravity Falls Mystery Journal](https://sketchfab.com/3d-models/gravity-falls-mystery-journal-low-poly-cc9103af71924bddb5b30b89b74ebd56) has an FBX with individual pages and cover parts. Blender imported many single-frame actions but no multi-frame page-turn action in the audit. The owner wants the animated presentation as a reference. Build and test the page turns rather than assuming the ZIP contains a finished animation. Keep the game's own text, illustrations and identity.
- The owner subsequently supplied the medieval house, blacksmith forge and natural campfire ZIPs. Their sources are linked under Additional yard options above. The house contains a Collada file. The forge GLB is one combined workshop mesh with 13 materials. The campfire scan includes roughly 12 m of surrounding grass. All supplied archives remain in Downloads.

## G134 archive

The G134 player added the three yard downloads. `Art/Churchyard/export_yard_additions.py` reads the house geometry and transforms directly from Collada, fits the combined forge and crops the campfire. The three records in `Unity/Logs/EnvironmentIntake/Yard/YardAdditions.bin` supplement Yard.bin. The house serves as the clinic, the workshop sits by timber work, and the fire is visible during the night block. The forge floor and iron use materials assigned in Unity.

The battle scenes also need `Unity/Logs/Churchyard/Runtime/ChurchDetail.bin` alongside Church.bin. Run the background Blender exporter `Art/Churchyard/export_church.py` with the local Churchyard.blend and `-- --detail-only` to generate the vegetation and gravel. The original village crop is excluded. The scanned chapel, stones, rebuilt geometry, shaders and tactical marks are combined at runtime. Copy the private kits into LocalArt for a local player. See the G134 log for the comparison files and status.

## G139 approved battlefields

Open [Crossfire](../prototype-0.2/index.html#field), [Broken Wall](../prototype-0.2/index.html#wall139) or [Split Patrol](../prototype-0.2/index.html#patrol139). Each left frame is a new Blender render with hex curves. Each right frame comes from the Windows player captured in Testing and promoted unchanged to Latest on 19 December 2026. The previous approved G134 player is preserved in Stable. The [original study](../prototype-0.2/index.html#original139) remains available for comparison. Its old village crop is excluded from every new render and player kit.

Use the G138 private kits below. In background Blender 5.3, open the local Churchyard.blend with auto-execution disabled. Run `--python Art/Churchyard/export_fields.py -- Crossfire` from the repository root. Repeat with `BrokenWall` and `SplitPatrol`. The exporter removes the old skyline before evaluating the scene, imports the corresponding dressing script, then produces three files per encounter under `Unity/Logs/Churchyard/Fields`. The original scenes stay untouched.

| Output | Use |
| --- | --- |
| `<mission>.bin` | Editor kit with meshes, obstacle coordinates, lantern position and surface lighting. Copy to the local player's `LocalArt/<mission>Field.bin`. |
| `<mission>Light.png` | Oversized Cycles lighting render for the fixed-angle projection, embedded in the kit. Keep local. |
| `<mission>.png` | Separate 1920 × 1200 Blender render for the gallery. |

Crossfire uses the supplied house, guild lodge and a new tiled gate. Broken Wall has a ruined arch and ivy-covered cover. Split Patrol uses the yard palisade, barrels and two banners. The camera can pan and zoom at the Blender angle. Unity renders the tactical inlay, lantern, moving characters, their shadows and effects. Filtering, moving shadows and edge details differ between the engines. The R cameras have been retired. **Home** still restores the overview.

## G138 archive

The [G138 gallery](../prototype-0.2/index.html#field138) includes Riverbank practice and Bridge from the two former cameras. The close camera cut away the back of the posting board. The overview hides the two near tree canopies to keep the stations visible.

Repack the private player with the G134 kits plus the following local exports. Use background Blender 5.3 with embedded scripts disabled. Keep the original files and generated kits outside the gallery.

| Source | Export | Player file under LocalArt |
| --- | --- | --- |
| `Unity/Logs/Churchyard/Churchyard.blend` | `Art/Churchyard/export_church.py -- --crossfire` | `Crossfire.bin` from Churchyard/Runtime |
| `Art/Riverside/Riverside.blend` | `Art/Riverside/export_architecture.py`, `export_banks.py`, `export_practice.py` | `Riverside.bin`, `Banks.bin`, `Practice.bin` from EnvironmentIntake/Yard |
| Supplied forge and ARKKANE collection | Run `Art/Churchyard/export_stations.py` in Python after the yard additions export | `Stations.bin` from EnvironmentIntake/Yard |
| `Unity/Logs/Churchyard/Cast/Party.blend` | `Art/Churchyard/export_party.py -- --riverside` | Use the glove-inclusive `Churchyard/Runtime/Riverside/Mira.bin` as `Mira.bin` in this player |

Crossfire uses the approved alternate skyline of the supplied house and guild lodge. The Cycles ground bake and original flints, graves and plants share the tactical board with live units. The chapel remains in the other two encounters. The Riverside bridge is 78 cm wider for passing walkers. The real-time water reflections, illumination, spell curves, materials and animated characters differ from the offline renders.

The forge supplied the bench. The ARKKANE collection supplied the crate, plinth, flask, lantern, crystal, cask, lock and jug. The chopping blocks, opening chest and some small tools still use separately modelled parts. A bark-covered chopping stump with split logs, a chest with a separate hinged lid and a bowyer’s tool set would allow further replacements without losing the individual animations.
