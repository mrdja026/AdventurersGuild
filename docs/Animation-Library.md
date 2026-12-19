# Reusable animation library

Use this catalog to choose a motion for a Blender shot. All frame numbers are inclusive at 24 fps. The game simulation supplies the outcome and timing. No Blender action determines whether an attack hits.

## Shared humanoid actions

Open the local `Unity/Logs/Churchyard/Retarget/Motion.blend`. In Blender's Nonlinear Animation editor, select the **Shared movements** track on **Viking | motion**, **Rogue | motion** or **Wizard | motion**. Each strip references an action for that character's skeleton. For example, use **Rogue | motion • Block** on the corrected Rogue rig.

| Strip | Study frames | Source | Reuse notes |
| --- | --- | --- | --- |
| Walk | 1–67 | Viking walk | In place. Match travel distance to the steps. |
| Run | 68–101 | Viking run | Two repetitions of a 17-frame cycle. |
| Strike | 102–141 | Viking attack2 | First 40 frames. Fit the weapon to the grip. |
| Block | 142–176 | Viking block | Shield orientation and visibility are separate keys. |
| Cast | 177–224 | [Procedural gesture](../Art/Churchyard/retarget.py) | Both hands gather and release. Place the effect between the palms. |

The study cuts between actions. Add transitions, foot plants, equipment and cloth checks for each new performance. The [retargeting code](../Art/Churchyard/retarget.py) maps joints, compensates for the bind pose and preserves the target limb lengths. The [study builder](../Art/Churchyard/motion_study.py) creates the actions, sets the floor height and equips the actors. Use the repaired Rogue from the study because its original FBX has two misplaced pivots.

## Performances fitted to specific rigs

These studies share the Crossfire timeline. Reuse their controls and timing together. Only the five actions above have been tested on all three skeletons.

| Local scene under Unity/Logs/Churchyard | Preview | Key moments | Source |
| --- | --- | --- | --- |
| Wizbang/Shot.blend | 331–403 | Stance 342, anchor 361, release 367, Mira hit 380 | [Rogue and bow](../Art/Churchyard/shot.py) |
| Fizzle/Bash.blend | 759–812 | Shield contacts Iva on 779–781 | [Armor and shield](../Art/Churchyard/fizzle.py) |
| Gnasher/Ward.blend | 815–906 | Staff and palm ward on 876 | [Wizard and staff](../Art/Churchyard/ward.py) |

For archery, keep **Rogue • Marked shot** and **Yew • Draw and release** synchronized with the Wizbang path, the **Wizbang | Serving** curve data and **Arrow | Broadhead**. The bow hand is the left hand. The right fingers release the string. A different archer needs new arm reach and grip checks. For a new target, recompute the launch direction and arc from the new strike point and travel time.

## Optional Kaede transformation

Open `Unity/Logs/Churchyard/Forms/Kaede.blend` and play frames 858–972. The **Kaede** checkbox in **Scene Properties → Custom Properties** turns the transformation on or off. Gnasher raises a seal, changes form and returns. Frame 914 shows Kaede holding the same seal. The local `Kaede.mp4` includes an original stereo cue.

The [builder](../Art/Churchyard/guise.py) uses `Gnasher/Ward.blend` and reads `source/114.glb` from `kannagi-kaede-taimanin-squad.zip` in Downloads. It excludes spare expressions and the detached outfit, fits an opaque underlayer, adds a 16-bone skeleton and keys **Kaede | Answer the ward**. The [saved-scene check](../Art/Churchyard/check_guise.py) tests both switch states. The [encoder](../Art/Churchyard/encode_guise.py) adds the sound. The seated model was set aside after a pose test and is unnecessary for this build.

Kaede's stance and upper-body gesture are a Blender experiment. Walking, strikes and equipment changes still need testing on this skeleton. No Unity research mechanic or progression cost is assigned.

## Source listings

The eight retained files are listed in `Unity/Logs/Churchyard/SourceModels/received.json`. The Rogue uses two downloads from one listing. Cast, the timing of each performance and the replay broadhead are project work.

| Public source | Local filename | Use |
| --- | --- | --- |
| [ArtHiraeth · Viking warrior](https://www.cgtrader.com/free-3d-models/character/fantasy-character/viking-9eb5fbdd-e083-470c-9b79-6359a097e9f2) | `Unity_Viking_pack.rar` | Viking, axe, shield and the four source clips for Walk, Run, Strike and Block |
| [Khempavee · Rogue Character Model](https://www.fab.com/listings/15e2afd1-11c0-4679-832c-ebbfb6162583) | `rogue_all.fbx` and `textures_and_weapons.zip` | Rogue rig, maps, knife and shield |
| [hrudmy · Realistic Wizard](https://hrudmy.itch.io/wizard-rigged-3d-character) | `Wizard3D_v2.zip` | Third rig in the shared motion study |
| [vw249 · Rigged Bow & Arrow](https://sketchfab.com/3d-models/rigged-bow-arrow-88a6a146bdda4540b89cb14c6ff2a2a8) | `rigged-bow-arrow.zip` | Wizbang's bow and limb motion |
| [henrryShayne · Chubby magic girl](https://blendswap.com/blend/31852) | `Gnasher/Chubby magic girl.blend` | Gnasher's base character |
| [IronRealm-Forge · Arcanexus](https://www.fab.com/listings/364f1d9e-1d3a-49d4-8578-54847ae7c9fe) | `gift_arcanexus_arcane_magic_staff_blender.zip` | Gnasher's staff |
| [Tramicful · Masked priestess](https://www.fab.com/listings/449bb465-ee0b-499c-aaa2-31acb1dad130?lang=en) | `masked_priestess.zip` | Candidate for Ogretta. The supplied FBX imported without bones. |

Fizzle's armor matches the six pieces in [Jhon Panesso's Modular Medieval Armor](https://sketchfab.com/3d-models/modular-medieval-armor-f4156f249ea34c19afb57519f6b032af). The likely shield source is [Kirhl's Medieval Shield on Sketchfab](https://sketchfab.com/3d-models/medieval-shield-471f1dfb2d1d40d6994be92047de3645), also [listed on Fab](https://www.fab.com/listings/22301630-1c93-4fca-b0db-ac5e207a13e3). The title and approximate face count match the 4,484-face GLB. The deleted archive prevents confirmation of the exact listing.

The two additional transformation archives are in Downloads. These [Crimson](https://sketchfab.com/3d-models/sexy-milf-with-sexy-position-19770df21ad94525aa3ab9b419f8ea30) and [Kannagi Kaede](https://sketchfab.com/3d-models/kannagi-kaede-taimanin-squad-9b28871b03334baa8a0f81bae0b21acd) links use the Sketchfab model IDs from the download metadata. Both public pages remain unverified. The GLBs contain posed geometry without skeletons or animation clips.

See also the [churchyard scenery sources](../Art/Churchyard/README.md#source-credit-and-limits) and [Mira's portrait sources](../Art/Figures/Mira/README.md).

## What Git can reproduce

Keep the catalog, Python sources and [build instructions](../Art/Churchyard/README.md) in Git. The [motion check](../Art/Churchyard/check_motion.py) tests the three skeletons. The [field check](../Art/Churchyard/check_field.py) tests replay timing, contacts and the fitted shot.

The existing private models, downloaded animation clips, packed Blender files, audio and renders stay under ignored `Unity/Logs/Churchyard/`. A fresh clone alone cannot restore those files. The local `SourceModels/received.json` lists filenames and SHA-256 hashes for the eight retained originals.

- To rebuild shared motion, retain `Unity_Viking_pack.rar`, `rogue_all.fbx`, `textures_and_weapons.zip` and `Wizard3D_v2.zip` in `SourceModels`. Run the [shared motion steps](../Art/Churchyard/README.md#shared-motion--g121).
- To rebuild the shot, retain the shared motion study, its extracted Rogue head map, `Gnasher/Ward.blend`, `SourceModels/rigged-bow-arrow.zip` and `Replay/timing.json`. The matching soundtrack is `First-Round.wav`.
- Keep the packed `Fizzle/Bash.blend` and `Gnasher/Ward.blend` even if the preview movies are replaced. The original loose armor and shield downloads are incomplete. The packed scenes preserve the fitted equipment.
