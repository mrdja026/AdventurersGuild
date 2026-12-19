# Adventurers’ Guild

**A fantasy guild management game · Playable prototype 0.2 · Windows**

Four adventurers can leave at dawn. Two have to stay behind. Do you send your best healer to recover the lantern, or keep her at the clinic to cover tonight’s wages?

[![Adventurers’ Guild crest and title. Watch the trailer on YouTube.](docs/media/trailer.jpg)](https://www.youtube.com/watch?v=9v-fAchqYy4)

<p align="center">
  <a href="https://www.youtube.com/watch?v=9v-fAchqYy4"><strong>▶ Watch the trailer</strong></a>
  &nbsp; · &nbsp; <a href="docs/Player-Guide.md">Player guide</a>
  &nbsp; · &nbsp; <a href="#getting-started">Getting started</a>
  &nbsp; · &nbsp; <a href="BalanceLab/README.md">Balance Lab</a>
</p>

## A week in Riverside

You manage six heroes and two recruiters. Every morning, afternoon and evening is a choice between paid work, practice and rest. The guild pays its bills every night, even when four heroes are away.

| The courtyard | The guild book |
| :--- | :--- |
| [![Heroes working and training beside the river](docs/prototype-0.2/g139/Riverside.webp)](docs/prototype-0.2/g139/Riverside.webp) | [![Turning from Mira’s Warding practice to her weekly orders](docs/media/guild-book.jpg)](docs/media/guild-book.jpg) |
| Follow a hero from the timber yard to the practice racks. | Give Mira a shift appraising relics or an afternoon to work on her wards. |
| **Departure at dawn** | **The battle at Crossfire** |
| [![Four heroes setting out across the bridge at dawn](docs/media/departure.jpg)](docs/media/departure.jpg) | [![Crossfire with combatants, cover and a movement route on the hex grid](docs/prototype-0.2/g139/CrossfireMove.webp)](docs/prototype-0.2/g139/CrossfireMove.webp) |
| Pick four heroes, set their formation and decide when they should retreat. | The heroes fight on their own. Watch the rolls, follow a rescue or go back to managing the hall. |

A failed expedition still earns experience. While the party recovers, the reserves can cover missed shifts. Open a hero’s chronicle to see who came to their aid, then follow their development from the first practice session to the next class perk.

## Getting started

| What you have | Where to start |
| :--- | :--- |
| Local Windows build | Run `Unity/Builds/Latest/GuildWeek.exe` with its supporting files alongside it. |
| Unity project | Open `Unity/` in Unity **6000.3.20f1**, load [GuildWeek.unity](Unity/Assets/Scenes/GuildWeek.unity) and press **Play**. |
| .NET 10 SDK | Run `dotnet run --project Week` from the repository root. Add `-- test` to run the simulation checks. |

Windows builds, private models and exported art kits stay local. A fresh checkout can run the standalone simulation. Reproducing the pictured environments requires the [local art assets](docs/planning/ENVIRONMENT-ASSETS.md).

**First expedition** · Open the quest board by the bridge, choose **Broken Wall**, review **Missed shifts** and **Seal for dawn**. Choose **Watch party** to follow the fight. The [player guide](docs/Player-Guide.md) covers controls, recruitment, training and saves.

## Guild Balance Lab

What changes if you send the same party every week instead of every other week? The lab runs both plans with matching seeds and the same C# rules as the game. Compare the treasury, missed jobs, injuries and levels across up to 10,000 campaigns per side, then inspect one hero week by week.

[![Balance Lab comparing Casual and Adventurer over twelve weeks with 100 matched seeds](docs/media/balance-lab.png)](BalanceLab/README.md)

Double-click [Launch Balance Lab.cmd](Launch%20Balance%20Lab.cmd) on Windows. The [lab guide](BalanceLab/README.md) lists prerequisites and explains presets, disposable campaigns and migration. **Stable cannot open tuned version 8 saves.**

## Behind the animations

| Run | Cast |
| :---: | :---: |
| ![Viking, Rogue and Wizard running in sync](docs/media/run.gif) | ![The same three characters gathering and releasing a spell together](docs/media/cast.gif) |

These Blender studies put three different skeletons through the same movements. The run repeats every 17 frames. The game blends parts of the motions with its own poses for weapons and equipment. See the [animation library and artist credits](docs/Animation-Library.md).

## Explore the project

- [Design document](docs/Guild-Game-Design.md) · [Playtest notebook](docs/Balancing.MD) · [Shared C# simulation](Unity/Assets/Guild/Simulation)
- [Original music](Music/README.md) · [Trailer production notes](Trailer/Dawn/README.md) · [Asset credits](Unity/Assets/Guild/Resources/Courtyard/Credits.txt)
- [Local development tools](docs/Local-Setup.md) · [Windows builds](AGENTS.md#windows-builds-g99) · [Private browser playtest on itch.io](tools/web_playtest/README.md)

Open `docs/prototype-0.2/index.html` in a browser to watch the local **Seal for Dawn** film and compare the Blender studies with Unity screenshots.
