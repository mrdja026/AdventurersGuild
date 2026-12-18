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

## 2026-12-18 / First recruitment playtest

- Started in the guild parent. No existing checkpoints or commits. Recorded the existing working week as local baseline 82e6013. The original ten tests and demo passed before work (90 vs 78 gold). The Windows fallback in Unity/Builds/Windows is untouched. Its executable SHA-256 matched before and after.
- G15 implemented. G16 remains a proposal. In Unity/Assets/Guild/Simulation, identity changed Hero.cs, GuildWeek.cs and Report.cs to use individual IDs for schedules, gate absence, skills and earnings. Lead added Recruitment.cs and updated Prototype.cs. Both recruiters visit Riverside for two whole blocks, starting at the next boundary if already underway. Original report scores stay fixed. One signing per replay.
- In Unity/Assets/Guild/Presentation, board changed GuildBoard.cs, Playback.cs and added RecruitmentBoard.cs. Lead integrated a pause on return while watching the trip, week-one hire comparison and PlayerCheck.cs. Added .meta files for each new script. Checks added five cases in Week/Checks.cs. Lead extended Week/Program.cs, README.md and Game_Decisions.json. No changes to the scene, Blender or approved balance.
- Run `dotnet run --project Week -- test` (15 passed) and `dotnet run --project Week` (original two Tuesdays plus both hires). One timber shift and two practices give Rada 12 wages, 18 drills and 18 skill, ending at 84 guild gold. Dara earns 12, completes 9 drills and gains 27 skill, ending at 60 gold. The fee difference is 24. Practice varies by completed session using a fixed sequence. Ambitions are shown, with motivation, morale, staff and mentoring still deferred.
- `unity status` and the Unity MCP status tool showed no connected editor. The prior batch log showed shutdown assertions and a console-control stack. The lock file was free and no editor process remained. No definitive cause. Direct invocation of the installed 6000.3.20f1 editor from a hidden process succeeded repeatedly with `-batchmode -nographics -quit -projectPath C:\Projects\AdventurersGuild\Unity -logFile C:\Projects\AdventurersGuild\Unity\Logs\RecruitmentBuild.log -buildWindows64Player C:\Projects\AdventurersGuild\Unity\Builds\Recruitment\GuildWeek.exe`. Wait for the editor process itself with WaitForExit. Start-Process -Wait left the first wrapper waiting after the editor exited. Closed only that wrapper.
- Launch Unity/Builds/Recruitment/GuildWeek.exe normally to play. Used `-batchmode -force-d3d11 -guildSmoke -guildScreens` with a dedicated log for the hidden player check. Batch captures were black and a test waiting for the splash stalled. Stopped that test, disabled batch screenshots and bounded the splash wait. Final batch run exited 0. Also ran `-force-d3d12 -screen-fullscreen 0 -screen-width 1280 -screen-height 760 -guildSmoke -guildScreens` on an isolated, noninteractive Windows desktop. Verified rendered frames in Unity/Logs/RecruitmentRun/Final and both hires, scheduling, pay, 10× auto-pause and reset through board methods. No desktop input, manual click-through or Editor Play Mode test this session. `dotnet run --project Unity/Logs/RecruitmentCheck -- test` passed all 15 using the packaged Guild.Simulation.dll with matching SHA-256. Builds, logs and temporary harness are ignored.
- Codex app-server hooks/list confirmed both project hooks enabled and trusted. `python -I -B tools/post_compact.py --check` validated 16 decisions. Updated hook-kit/test_hook.py to derive the expected count from its input instead of assuming 13. `python -I -B hook-kit/test_hook.py` passed 14 synthetic checkpoints and eight concurrent writers. No live compaction verified. `git diff --check` passed.
- Next, play both hires on the same schedule. Ask whether the scout notes justify the extra fee and whether the second practice gives enough evidence to reconsider the plan. Keep all GDD 16 questions open, especially timing, fees and progression. No save persistence. Get visual references before the art pass.
