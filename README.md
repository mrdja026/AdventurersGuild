# Adventurers’ Guild · The riverside courtyard

Launch `Unity/Builds/Roster/GuildWeek.exe` with its supporting files in place. The 24-second preview `FullGuild.mp4` is beside the executable. Earlier builds remain under `Unity/Builds`, including `Motion`. In Unity 6000.3.20f1, open the `Unity` folder, open `Assets/Scenes/GuildWeek.unity` and press **Play**. The courtyard is assembled at runtime.

### Try the courtyard

Click **Watch** and use the number keys to follow a hero up close. Everyone works on Monday morning and trains that afternoon, including the reserves. The gold ring follows the selected adventurer. **Home** returns to the wide view.

| Key | Adventurer | Paid work | Practice | Focus |
| --- | --- | --- | --- | --- |
| 1 | Milos, Fighter | Cut timber | Shield strikes | Strength |
| 2 | Iva, Cleric | Prepare remedies | Healing | Wisdom |
| 3 | Vuk, Rogue | Repair locks | Pick a chest lock | Dexterity |
| 4 | Mira, Wizard | Appraise relics | Cast a ward | Intelligence |
| 5 | Tara, Ranger | Fletch arrows | Archery | Dexterity |
| 6 | Bora, Barbarian | Lift freight | Heavy axe | Strength |
| 7 | Rada or Dara, after hiring | Cut timber | Shield strikes | Strength |

**Watch** gives each block 12 seconds. **Next block** advances once and previews the transition while the clock stays paused. Use **Paused** to stop that preview. Faster speeds shorten the walk. Gold and skill gains follow the schedule even if you skip an animation.

| Control | Action |
| --- | --- |
| Hover, left click | Identify a figure, select an adventurer or open a recruiter’s screen |
| WASD, arrows, middle or right drag | Pan and leave follow mode |
| Wheel, Home | Zoom, reset the view |
| F, Space | Toggle follow, pause or resume |
| Tab, Esc | Switch between courtyard and weekly plan, close a panel or leave follow mode |

Select **Weekly plan** for assignments, the ledger, **Finish week** and **Replay plan**. **Recruit** opens scouting. Return to the courtyard during a trip to see the scout on the bridge. **View shortlist** lights up on their return.

Editable Blender files and generation scripts live in [Art](Art). The player animates jointed FBX parts in C# and uses a shared paint palette and base-color textures. See [Credits](Unity/Assets/Guild/Resources/Courtyard/Credits.txt) or choose **Credits** in the courtyard for third-party models, adaptations, ground textures and licenses.

### Try both hires

1. Start paused on Monday morning. Click **Recruit**, select **Sena** or **Oleg**, then send them to **Riverside**. Both scouts cover the same route in this test.
2. Choose **2×** and stay on the scouting screen. The game pauses when the report arrives two blocks later. You can also press **Next block** twice. If you leave the scouting screen, time keeps running at the chosen speed. Open **Compare candidates** when ready.
3. With the opening jobs unchanged, you have 88 gold. Compare the six scores, estimated potential, ambitions and observations. Rada costs 18 gold. Dara costs 42. One signing fills the opening for this run. If short of gold, complete more paid work and reopen the report.
4. Hire one Fighter. Their reserve slot and blank weekly plan are selected. Click **Monday evening** once for Timber. Click **Monday night** twice for Shields, then **Tuesday morning** twice for Shields. Press **Next block** three times. Read the wage and drill entries in the ledger and check the recruit’s Strength progress and shield skill. Milos keeps his own plan.
5. **Finish week**, then **Replay plan**. Replay keeps the original six schedules and resets hires, scouting, gold and growth. Hire the other Fighter and give them the same three assignments. Finish the week and move the pointer off the grid to compare wages, drills, skill and guild gold. Closing the player discards the session.

The trip, fees, candidates and repeatable practice patterns are temporary tests in [Prototype.cs](Unity/Assets/Guild/Simulation/Prototype.cs). Reports stay as originally written. Ambitions describe the candidates. Morale, mentoring, staff and a full motivation model are deferred.

### Try two Tuesdays

1. From a fresh run, open **Weekly plan**. Keep Milos on **Timber** on Tuesday morning. Click **Next block** to settle Monday morning. The six jobs bring the guild from 30 to 88 gold. Click **Finish week** to settle through Sunday night and pause at the next Monday.
2. Click **Replay plan**. This resets the clock, skills, scores and gold while keeping your assignments. Click Tuesday morning once to change **Timber** to **Shields**, then **Finish week** again. Compare week one against the previous run above the ledger.
3. Select any hero. Clicking a cell cycles through work, practice and rest. An assignment already underway finishes as started. A change to that cell applies next week.
4. Use **1×**, **2×**, **5×** or **10×** for continuous play. Pause freezes the clock. Scroll the ledger for individual gains and missed shifts. Closing the player discards the session.

| Milos on Tuesday morning | Final gold | Strength | Progress toward 17 | Shield skill |
| --- | ---: | ---: | ---: | ---: |
| Timber | 204 | 16 (+3) | 21/160 | 48 |
| Shields | 192 | 16 (+3) | 27/160 | 64 |

In week one Milos fails at the gate and returns during Tuesday afternoon. The attempt earns six Strength progress once. The missed afternoon shift pays nothing and remains scheduled for week two. The names, scores, schedule, four-second blocks, wages and growth rates are test values in [Prototype.cs](Unity/Assets/Guild/Simulation/Prototype.cs). The base cap of 20 is confirmed.

### Run without Unity

From the repository root with the .NET 10 SDK, run the demo and then the checks.

~~~powershell
dotnet run --project Week
dotnet run --project Week -- test
dotnet run --project Week -- balance
~~~

The `balance` command compares opening recruitment and week-one results across six schedules. See the [balance notes](docs/planning/BALANCE.md) for the baseline and proposed cross-class playtest.

The console project compiles the same plain C# files as the Unity assembly `Guild.Simulation`. The separate `Guild.Unity` assembly handles input and presentation. The simulation accepts explicit elapsed milliseconds. It never reads the wall clock.

### Local tools

Open the **parent** directory in Codex. This machine has a project-local Unity MCP entry pinned to its Unity child. Check `unity status` before editor work. For the local checkpoint installer and privacy notes, see below. Only the owner should trust the two hook commands after review. No trust is needed to play.

---

## Optional hook setup

Run from this project root in PowerShell. The installer uses absolute paths, so run it after choosing a permanent location.

~~~powershell
python -I -B hook-kit/install.py .
python -I -B tools/post_compact.py --check
~~~

The installer preserves the project instructions and existing decision register. It writes the project’s Python hook and local .codex/hooks.json. The latter stays out of Git because it contains local paths. If files conflict, inspect the proposed merge. Keep the current files intact. Review the code before granting trust. Short excerpts of user and agent messages can be written to local checkpoints. To disable excerpts set CAPTURE_EXCERPTS to False in tools/post_compact.py before trusting the hooks.

See hook-kit/Codex-Decision-Hook.md for the event format, optional privacy setting and troubleshooting. The generic guide explains standalone use. The register already exists here, so no --guild switch is needed.

## References

- [Unity Universal 3D template](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/creating-a-new-project-with-urp.html)
- [Codex project instructions](https://learn.chatgpt.com/docs/agent-configuration/agents-md)
- [Codex hook events and trust](https://learn.chatgpt.com/docs/hooks)

