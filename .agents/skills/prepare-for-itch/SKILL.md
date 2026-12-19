---
name: prepare-for-itch
description: Prepare and verify Adventurers' Guild private itch.io playtest ZIPs for WebGL or Windows. Use for packaging, pre-upload checks, and browser launch failures involving itch.io delivery.
---

# Prepare for itch.io

Work from the Guild repository root. For an unqualified preparation request, prepare the browser build and leave the existing Windows download alone. Honor a request for Windows, both platforms, or verification only. For a reported failure, identify the affected archive and reproduce the symptom before replacing it.

Read [project rules](../../../AGENTS.md), the latest G99 and G152 notes in [the scratchpad](../../../docs/planning/SCRATCHPAD.md), and the [playtest guide](../../../tools/web_playtest/README.md). Record the revision and relevant working tree changes. Keep the work local unless the owner explicitly requests an upload or a visibility change. Use hidden builds, fresh test profiles and ignored output folders.

## Browser

1. Check the Unity project path, editor version, active target, WebGL support and private kits under `Unity/Builds/Latest/LocalArt`. Verify the build inputs against [package.py](../../../tools/web_playtest/package.py). Use runtime exports only. Preserve any known-good ZIP before replacing it.
2. For changed player code, assets or uncertain build provenance, follow **Rebuild locally** in the guide. Run one build at a time. Check the exit code and build log before packaging so an old build cannot silently ship. Return to the previous editor target after testing and review any generated settings diffs. Preserve unrelated work. For a loader-only change, reuse verified Unity output and run `python -I -B tools/web_playtest/package.py --reuse-art`. If the kits changed, omit the flag to refresh them.
3. Use the guide's **Check the browser ZIP** commands on the final archive. The loader test covers plain and HTTP-decoded gzip. itch.io detects gzip by content even for `.pack` files. Double decoding produced Firefox's AbortError and Chrome's Failed to fetch. Test both paths after any loader change.
4. Inspect the smoke test screenshots for readable names and tabs, the same expedition after Continue, and combat. Report missing or failed checks and withhold a readiness claim until resolved. Distinguish a local iframe test from a live itch.io check. For additional hosted failures, capture the failing asset, HTTP status and content encoding without sharing private URLs or credentials.
5. Deliver `Unity/Logs/WebPlaytest/Adventurers-Guild-Web-itch.zip` with root `index.html`. The older `Adventurers-Guild-Web.zip` predates the gzip fix. Use the guide's HTML, fullscreen and restricted-access steps. Only the web archive gets the browser flag.

## Windows when requested

Follow G99 for a new build. Package one verified player from `Unity/Builds/Latest` under a single `Adventurers Guild/` directory. Include `GuildWeek.exe`, `GuildWeek_Data`, `UnityPlayer.dll`, `UnityCrashHandler64.exe`, `D3D12`, `MonoBleedingEdge`, the player’s runtime `LocalArt` kits, credits and short start instructions. Check the current build for changed runtime requirements. Exclude debug symbols, DoNotShip folders, developer files, saves, settings and source art. Preserve previous archives and use an accurate build identifier in `Unity/Logs/PrivatePlaytest/Adventurers-Guild-<revision>-Windows.zip`. Verify ZIP integrity and compare its entries to the intended player. Mark it as a Windows download.

## Handoff

Check `git check-ignore -v -- <archive>`, `git ls-files -ci --exclude-standard` and `git status -sb -uall`. Keep private uploads, profiles and raw art out of Git while keeping source, asset metadata, tests and the skill visible. Report the exact local ZIP links, sizes, checks, any outstanding issues and the next itch.io action. Browser saves belong to the site and browser profile. Keep passwords, invite keys and live saves out of reports.
