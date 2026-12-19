@echo off
setlocal
cd /d "%~dp0BalanceLab" || exit /b 1
set "PATH=%USERPROFILE%\.local\bin;%PATH%"
title Guild Balance Lab
echo Starting Guild Balance Lab...
if not exist node_modules\.bin\vite.cmd (
  call pnpm.cmd install --frozen-lockfile || goto failed
)
if not exist ..\Unity\Logs\BalanceLab mkdir ..\Unity\Logs\BalanceLab
call pnpm.cmd run build > ..\Unity\Logs\BalanceLab\web-build.log 2>&1 || goto failed
dotnet build Runner -c Release --nologo -p:NuGetAudit=false || goto failed
uv run --frozen server.py --open
if errorlevel 1 goto failed
exit /b 0
:failed
echo Could not start the lab. Check the message above and BalanceLab\README.md.
if not "%GUILD_LAB_TEST%"=="1" pause
exit /b 1
