# Guild development handoff

## Starter state

The owner selected Unity, C#, URP and Blender. The design is v0.3. G13 caps all permanent base attributes at 20. The starter kit contains project instructions and design documents. No game implementation or live editor verification has yet occurred.

## Original task

Follow FIRST-MILESTONE.md. Start with the paid-work versus training choice in a deterministic guild week. Treat the scoring numbers as a fixture. Check the actual connected project before editor work.

## Open decisions

See section 16. Do not block the prototype on questions that can safely use temporary test values.


## 2026-12-18 / Phase 0

Copied the extracted kit to its permanent parent. Initialized Git. The local installer and register check passed (13 entries). python -I -B hook-kit/test_hook.py passed using temporary projects. Live trust is pending owner review. Blender MCP reported 5.3.1 and a default unsaved scene, left untouched. Unity Hub and its CLI are creating the local Universal 3D project. Verify the pinned connection before scene work.

## 2026-12-18 / Phase 1 underway

Unity Hub CLI created Unity with the local 3D URP template, 6000.3.20f1, no cloud link. A stdio unity mcp handshake returned the correct repository child, clean SampleScene and PC_RPAsset. Codex app launch requested for the parent, sidebar membership unconfirmed. Use background tools only. Lead owns integration, prototype, reports, playback controller and register. /root/rpg owns Hero and GuildWeek, /root/unity owns GuildBoard, /root/qa owns Checks. G14 is a test fixture proposal only.

## 2026-12-18 / Working week

- G01, G02, G11, G12, G13 implemented within milestone scope. See Game_Decisions.json for attribution and limitations. G14 stays proposed. G10 privacy checked without adding an effort model.
- Shared sources in Unity/Assets/Guild/Simulation contain a no-engine assembly, Prototype.cs, Hero.cs, GuildWeek.cs and Report.cs. Week/Week.csproj uses these same files. Week/Program.cs and Checks.cs exercise them.
- Unity/Assets/Guild/Presentation contains the UI and playback bridge. Assets/Scenes/GuildWeek.unity is the sole enabled build scene. The Hub template provided URP, settings, Pipeline and default packages. Git ignores machine-specific MCP configuration, hook configuration, checkpoints, generated project files, caches and Builds. Keep Assets metadata.
- Setup used unity projects create Unity --output-dir C:/Projects/AdventurersGuild --editor-version 6000.3.20f1 --template 3d --no-cloud --open --non-interactive. python -I -B hook-kit/install.py . created the project-local config. Leave hook trust and excerpt settings to the owner.
- dotnet run --project Week -- test passed ten checks. dotnet run --project Week --no-build ran the demo. Milos ends at Strength 16 with 21/160 and 48 shield skill for timber, 27/160 and 64 for shields. Total gold 90 vs 78. Iva has Wisdom 15 with 22/150 and 32 restoration skill. Both runs skip one shift.
- With UNITY_PROJECT_PATH set to the project child, unity recompile, unity command editor.playmode start, unity command script eval, unity command capture game_view, unity command console get --level warn and unity command editor.playmode stop were used. The Play Mode check called NextBlock, FinishWeek, Cycle(4), Restart, FinishWeek and ChangeSpeed. Gold and Strength matched the console. Verified real frame advancement at 10×. Inspected the rendered board and fixed a cropped heading. Final Play Mode console had zero errors or warnings. Tested methods directly without controlling the desktop.
- See README.md for reproduction. The owner asked to avoid desktop automation. The launcher requested the parent in Codex but the project list does not yet confirm it. Current chat started in FM&DND. No other project chats created.
- Open items remain GDD 16, including permanent balance, timing and saves. No art or Blender file edits. Stop here for owner playtesting. Request visual references or review licensed free assets before the Blender pass.

### Windows build

unity command build run --target StandaloneWindows64 --output-path Builds/Windows/GuildWeek.exe --confirm true succeeded. Build report and console showed zero errors and warnings. A temporary .NET 10 harness in Unity/Logs/PlayerCheck reran all ten tests against the packaged Guild.Simulation.dll and verified its hash. The player executable was left closed. The GUI was exercised in the Editor. The local Windows build is a convenience for this prototype, not a final platform decision.

## Codex registration follow-up

Codex project/list confirms AdventurersGuild rooted at the repository parent. thread/read confirmed the Technical Director chat's project assignment after thread/metadata/update. A fresh hooks/list confirms PostCompact and SubagentStop enabled and trusted here. The hook script matched the original kit. The active desktop session still reported FM&DND as the working folder and did not yet list the new project. Check the working folder on return before relying on project hooks. No live compaction tested.
