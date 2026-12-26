@echo off
setlocal
cd /d "%~dp0..\Dependencies" || exit /b 1
echo HoshiLink - virtual microphone return test
echo Stop capture and leave calls first. The chosen virtual mic will carry a test tone.
echo This test reads the paired virtual recording endpoint for four seconds.
echo No recording is saved or uploaded.
LinkHost.exe backends
choice /C SVQ /N /M "[S] Steam  [V] VB-CABLE  [Q] Quit "
if errorlevel 3 exit /b 0
if errorlevel 2 (set "route=cable") else (set "route=steam")
scrcpy-mf.exe --hl-audio-check %route%
set "result=%ERRORLEVEL%"
echo Test exit code %result%
pause
exit /b %result%
