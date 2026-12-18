# Adventurers’ Guild · One working week

Open the `Unity` folder with Unity 6000.3.20f1. Open `Assets/Scenes/GuildWeek.unity`, press **Play** and use the Game view. The planner starts paused on Monday morning. For the local Windows player, launch `Unity/Builds/Windows/GuildWeek.exe` with its supporting files in place.

### Try two Tuesdays

1. Keep Milos on **Timber** on Tuesday morning. Click **Next block** to settle Monday morning. The two jobs bring the guild from 30 to 50 gold. Click **Finish week** to settle through Sunday night and pause at the next Monday.
2. Click **Replay plan**. This resets the clock, skills, scores and gold while keeping your assignments. Click Tuesday morning once to change **Timber** to **Shields**, then **Finish week** again. Compare week one against the previous run above the ledger.
3. Select Iva to try **Clinic** for pay or **Healing** for restoration practice. Clicking a cell cycles through work, practice and rest. An assignment already underway finishes as started. A change to that cell applies next week. The other four heroes and both recruiters are idle in this slice.
4. Use **1×**, **2×**, **5×** or **10×** for continuous play. Pause freezes the clock. Scroll the ledger for individual gains and missed shifts. Closing the player discards the session.

| Milos on Tuesday morning | Final gold | Strength | Progress toward 17 | Shield skill |
| --- | ---: | ---: | ---: | ---: |
| Timber | 90 | 16 (+3) | 21/160 | 48 |
| Shields | 78 | 16 (+3) | 27/160 | 64 |

In week one Milos fails at the gate and returns during Tuesday afternoon. The attempt earns six Strength progress once. The missed afternoon shift pays nothing and remains scheduled for week two. The names, scores, schedule, four-second blocks, wages and growth rates are test values in [Prototype.cs](Unity/Assets/Guild/Simulation/Prototype.cs). The base cap of 20 is confirmed.

### Run without Unity

From the repository root with the .NET 10 SDK, run the demo and then the checks.

~~~powershell
dotnet run --project Week
dotnet run --project Week -- test
~~~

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

