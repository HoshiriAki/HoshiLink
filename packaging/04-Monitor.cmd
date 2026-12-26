@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -File ".\Monitor.ps1"
echo Exit code %errorlevel%
pause
