# Private web playtest

In Codex, use [`$prepare-for-itch`](../../.agents/skills/prepare-for-itch/SKILL.md) to prepare the browser ZIP and run the local checks. Specify Windows or both platforms if needed.

This build targets current desktop browsers with WebGL 2, gzip stream decompression, a mouse and a keyboard. It uses the GuildWeek scene and the same simulation as Windows. The browser loads local art into memory before the scene starts. The 21 art files are compressed separately to fit [itch.io’s HTML upload limits](https://itch.io/docs/creators/html5).

## Add browser play to an existing itch.io project

1. Edit the project and set **Kind of project** to **HTML**. Keep the existing Windows download.
2. Upload `Unity/Logs/WebPlaytest/Adventurers-Guild-Web-itch.zip`. If the older `Adventurers-Guild-Web.zip` is present, replace it. Check **This file will be played in the browser** on the new ZIP only.
3. Use **Click to launch in fullscreen** for desktop play. If embedding directly, use a wide viewport such as 1120 × 720, enable the fullscreen button and leave automatic launch off. Leave mobile support off.
4. Keep [visibility restricted](https://itch.io/docs/creators/access-control) and use the password or invite keys. Check the saved page in a signed-out browser before sending it. Browser assets are delivered to each tester’s device. Keep the existing art permissions in mind when granting access.
5. Choose **New game**, open the quest board and send a party. Use the pause menu to save. Reload the page and check **Continue**. Browser storage belongs to the browser profile and site. Private browsing, clearing site data, blocking storage and replacing a hosted build can make saves unavailable. Windows saves stay separate.

## Rebuild locally

[itch.io detects gzip by file content](https://itch.io/docs/creators/html5#compressed-file-types). The browser decodes those responses automatically. The loader checks the bytes before unpacking so a plain local server works too. Run `node tools/web_playtest/test-loader.cjs` with the Balance Lab dependencies installed and desktop Chrome available to check both response types without a Unity build or private art.

Use Unity 6000.3.20f1 with WebGL Build Support installed. Close the editor and run from the repository root in PowerShell. This uses the existing verified Windows runtime art under `Unity/Builds/Latest/LocalArt`. No Windows player is rebuilt. The active Unity target changes to WebGL.

```powershell
$project = (Resolve-Path Unity).Path
New-Item -ItemType Directory -Force Unity/Logs/WebPlaytest | Out-Null
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.20f1\Editor\Unity.exe'
$build = Start-Process -FilePath $editor -WindowStyle Hidden -PassThru -ArgumentList "-batchmode -nographics -quit -projectPath `"$project`" -buildTarget WebGL -executeMethod GuildWebBuild.Build -logFile `"$project\Logs\WebPlaytest\Build.log`""
$build.WaitForExit()
if ($build.ExitCode -ne 0) { throw 'See Unity/Logs/WebPlaytest/Build.log' }
python -I -B tools/web_playtest/package.py
python -m http.server 8080 --bind 127.0.0.1 --directory Unity/Logs/WebPlaytest/site
```

Open [the local test page](http://127.0.0.1:8080/). The ZIP includes only the generated game, the loader, the crest and the selected player art. Never upload the whole Logs, Builds or project folder.

## Check the browser ZIP

From the repository root, run these checks on the locally prepared package with Chrome and the Balance Lab dependencies installed.

```powershell
node tools/web_playtest/test-loader.cjs
if ($LASTEXITCODE -ne 0) { throw 'Loader check failed' }
$folder = "Unity/Logs/WebPlaytest/check-$([guid]::NewGuid().ToString('N'))"
python -m zipfile -e Unity/Logs/WebPlaytest/Adventurers-Guild-Web-itch.zip $folder
if ($LASTEXITCODE -ne 0) { throw 'Extraction failed' }
node tools/web_playtest/smoke.cjs $folder
if ($LASTEXITCODE -ne 0) { throw 'Browser check failed' }
```

The smoke test uses a temporary Chrome profile and a cross-site iframe on loopback. It serves the art with itch.io’s gzip header, checks startup and campaign storage, then reloads. Inspect the printed screenshot folder. Compare the names on the quest board, in the field and after **Continue**. Verify combat starts with that party. The test clicks a fixed 1120 × 720 canvas, so review the coordinates if menus change. Each fresh extraction uses about 364 MB. After reviewing, remove only the disposable extraction created for that run.
