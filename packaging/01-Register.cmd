@echo off
setlocal
set "PSModulePath="
cd /d "%~dp0..\Dependencies" || exit /b 1
set "D=%ProgramFiles%\ScrcpyMF52"
set "F=%ProgramData%\ScrcpyMF52-Frames"
set "K=HKLM\SOFTWARE\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}\InprocServer32"
set "PATH=%SystemRoot%\System32;%SystemRoot%\System32\WindowsPowerShell\v1.0"
if /i not "%PROCESSOR_ARCHITECTURE%"=="AMD64" goto fail
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $wp=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent()); if (-not $wp.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {throw 'Run as administrator'}; if((Get-FileHash -LiteralPath '.\ScrcpySource.dll').Hash -ne '910683f7e70810928117f0a37293086c83c2ce7fde4532c90641daf223e34c27'){throw 'DLL hash mismatch'}" || goto fail
reg query "%K%" /reg:64 >nul 2>&1 && goto exists
if exist "%D%" goto exists
if exist "%F%" goto exists
mkdir "%D%" || goto fail
mkdir "%F%" || goto cleand
for /f "delims=" %%S in ('powershell.exe -NoProfile -Command "[Security.Principal.WindowsIdentity]::GetCurrent().User.Value"') do set "OWNER_SID=%%S"
if not defined OWNER_SID goto clean
icacls "%F%" /inheritance:r /grant:r "*%OWNER_SID%:(OI)(CI)M" "*S-1-5-18:(OI)(CI)F" "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-19:(OI)(CI)RX" "*S-1-5-20:(OI)(CI)RX" || goto clean
copy /b "ScrcpySource.dll" "%D%\ScrcpySource.dll" || goto clean
powershell.exe -NoProfile -Command "if((Get-FileHash -LiteralPath ($env:D+'\ScrcpySource.dll')).Hash -ne '910683f7e70810928117f0a37293086c83c2ce7fde4532c90641daf223e34c27'){exit 1}" || goto clean
reg add "%K%" /ve /t REG_SZ /d "%D%\ScrcpySource.dll" /f /reg:64 || goto clean
reg add "%K%" /v ThreadingModel /t REG_SZ /d Both /f /reg:64 || goto unregister
echo Registration complete. Run HoshiLink.exe as a normal user.
pause
exit /b 0
:unregister
reg delete "%K%" /f /reg:64
:clean
del "%D%\ScrcpySource.dll" 2>nul
rd "%F%"
:cleand
rd "%D%"
:fail
echo Registration failed. Use Windows 11 x64 and Run as administrator.
pause
exit /b 1
:exists
echo Existing registration or folder found. No changes made. Check 99-Unregister.
pause
exit /b 2
