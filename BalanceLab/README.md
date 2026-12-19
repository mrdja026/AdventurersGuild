# Guild Balance Lab

Compare two strategies over the same set of campaigns, follow an individual hero and take a balance profile into a disposable game.

![Strategy comparison for Casual and Adventurer across 100 seeds](../docs/media/balance-lab.png)

## Launch on Windows

Double-click [Launch Balance Lab.cmd](../Launch%20Balance%20Lab.cmd) from the project root. The launcher builds the dashboard and shared simulation, starts a loopback-only server at [127.0.0.1:8765](http://127.0.0.1:8765) and opens your browser. Leave the terminal open. Ctrl+C stops the lab. Let comparisons finish before closing it.

Windows prerequisites are .NET 10 SDK, Node 22.21 or compatible, pnpm 10 and uv. The launcher also looks for uv in `%USERPROFILE%\.local\bin`. First setup needs registry access. The game buttons use the local Latest player with G149 support. Players and private art stay outside Git.

## Run a comparison

The first visit runs Casual against Adventurer for 12 weeks on seeds 1–100 using the prototype rules. Subsequent visits show local history. No changes are applied to the game.

1. Pick strategies A and B, weeks, trials and first seed. Use the sliders beside either strategy to change rules. For a one-variable trial, copy A to B, adjust one value and run.
2. Click a summary tile or change the weekly metric. The large figure is B. The change is B minus A. Every point uses the same cohort through that week. Expedition win rate uses completed trips only. Pending includes sealed and travelling parties.
3. Open **Heroes** and select a row to compare the same hero across both strategies. Names and results here belong to the first seed. The other seeds contribute to aggregate results. Class XP, total skill points, rank in the primary subject and attribute progress are distinct.
4. **Presets** stores a named strategy and its full tuning profile as versioned JSON in SQLite. Reuse a name, download a version, load it into either side or roll it back by creating another version. **History** reopens the saved inputs, seed range, runner fingerprint and results without re-running them. The database is `BalanceLab/.local/history.sqlite`.
5. For analysis in chat ask `$balance-lab` with the run number and question. Changes to game defaults require a separate explicit action.

### Follow one hero

The chart below follows Glimp, the Fighter on seed 1. Switch between A and B to inspect his attributes and perks at the end of a particular week. The chart keeps both campaigns in view.

![Glimp’s week 12 character sheet and XP history across both strategies](../docs/media/heroes.png)

## What the runner does

Every seed starts a new standard six-hero campaign with the same C# sources as Unity. Each week settles 28 real blocks. Trips use class priorities and retreat with one left. When heroes return the manager takes the first offered perk. The runner never hires, shops or assigns a mentor. Its policy names describe provisional experiments.

| Policy | Weekly decisions |
|---|---|
| Idle | Keep the starting schedule at home. |
| Casual | Starting schedule, attempt a dispatch every other Monday starting week one. |
| Adventurer | Starting schedule, attempt a dispatch each Monday. |
| Optimizer | Allocate the six highest-paying posted openings in roster order each morning, train once and rest. This is a heuristic. |
| Academy | Three specialty practices per day and nightly rest. |
| Custom | Choose work, practice count, dispatch interval and whether the Ranger replaces the Wizard. |

For trips you can change posting, stance and formation. The simulation decides whether a party may leave. A sealed company departs the next dawn. The board’s fixed estimate stays separate from actual turn duration. Wall XP and the second Wall mercenary apply only to Broken Wall. Skill scaling changes practice gains while rank thresholds stay fixed.

## Play and save safely

- **Play isolated trial** creates a separate campaign and display settings under `Unity/Logs/BalanceLab/play/<id>`. Each launch starts fresh on the selected seed. You control the orders. Trial files remain available for inspection. **Launch GuildWeek** opens normal play.
- **Apply to new campaigns** writes the selected rules beside the regular campaign in `balance.rules`. **Restore original defaults** resets that file to the prototype profile. Both affect future campaigns only.
- **Migrate existing campaign** requires the player closed and the party home. Review the settings first. The server verifies the save digest, checks that the new save loads and writes a verified `before-lab-<id>.guild` backup beside the campaign before replacement. The opening treasury and settled outcomes stay intact. Updated worker shares apply at the next nightly settlement. Use a backup to undo progress as well as rule changes.
- Untuned games still write version 7. Tuned saves use provisional version 8 and retain the previous trip profile for battle replay. **Stable cannot load version 8.** Keep a separate copy before using an older player, which may offer recovery from an older backup.

## Developer checks

From `BalanceLab` in PowerShell with the prerequisites on PATH, run

```powershell
uv sync --frozen
pnpm.cmd install --frozen-lockfile
dotnet build Runner -c Release
dotnet Runner/bin/Release/net10.0/Runner.dll test
uv run --frozen server.py --schema
pnpm.cmd generate
uv run --frozen python -m unittest -v test_server
pnpm.cmd test
dotnet run --project ../Week -- test
```

Playwright uses installed Chrome and the real launcher on isolated port 8766. Test mode suppresses browser handoff and player launch. Test profiles, captures and the frontend build log live under `Unity/Logs/BalanceLab`. Generated `openapi.json` and `src/api.ts` belong in Git. Regenerate both when changing the API.

For a saved run with the server open, read `GET /api/runs/{id}`. The `spec` object is the input to `dotnet Runner/bin/Release/net10.0/Runner.dll run` on standard input. The two result series hold cumulative totals across trials and the first seed’s weekly roster. Match the revision before comparing an older run. Local writes require JSON, the dashboard header and the correct host and origin. Keep the server on loopback.
