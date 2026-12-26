@echo off
setlocal
cd /d "%~dp0..\Dependencies" || exit /b 1
echo HoshiLink - virtual microphone timing check
echo Stop capture and leave calls first. A tone and soft noise will reach the selected mic.
echo No recording is saved or uploaded.
LinkHost.exe backends
choice /C SVQ /N /M "[S] Steam  [V] VB-CABLE  [Q] Quit "
if errorlevel 3 exit /b 0
if errorlevel 2 (set "route=cable") else (set "route=steam")
choice /C ALQ /N /M "[A] Compare readers 4+6 s  [L] Event soak 60 s  [Q] Quit "
if errorlevel 3 exit /b 0
if errorlevel 2 goto soak
set "HOSHILINK_CHECK=baseline"
scrcpy-mf.exe --hl-audio-check %route%
set "base=%ERRORLEVEL%"
set "HOSHILINK_CHECK=event"
goto check
:soak
set "HOSHILINK_CHECK=long"
set "base=skipped"
:check
scrcpy-mf.exe --hl-audio-check %route%
set "result=%ERRORLEVEL%"
echo Baseline=%base%   Event=%result%   [0 PASS, 3 WARN, 1 FAIL]
echo Compare the tone counters across runs. Duration and code differ.
pause
exit /b %result%
