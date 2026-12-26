@echo off
cd /d "%~dp0..\Dependencies" || exit /b 1
Formats.exe
echo Exit code %errorlevel%
pause
