@echo off
setlocal
cd /d "%~dp0"
set "D=%LOCALAPPDATA%\HoshiLink\Samples"
if not exist "%D%\*.wav" (
    echo No samples yet. Select the 10-second WAV option in HoshiLink.
    pause
    exit /b 1
)
for %%F in ("%D%\*.wav") do (
    echo %%~nxF
    "..\Dependencies\LinkHost.exe" analyze "%%~fF"
)
explorer.exe "%D%"
pause
