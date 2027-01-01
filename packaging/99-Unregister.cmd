@echo off
setlocal
set "PSModulePath="
set "PATH=%SystemRoot%\System32;%SystemRoot%\System32\WindowsPowerShell\v1.0"
set "D=%ProgramFiles%\ScrcpyMF52"
set "F=%ProgramData%\ScrcpyMF52-Frames"
set "K=HKLM\SOFTWARE\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}"
if /i not "%PROCESSOR_ARCHITECTURE%"=="AMD64" goto fail
if exist "%F%\live.nv12" goto fail
if exist "%F%\live35.nv12" goto fail
if exist "%F%\live35.stats" goto fail
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $k=Get-Item -LiteralPath ('Registry::HKEY_LOCAL_MACHINE'+$env:K.Substring(4)+'\InprocServer32'); if($k.GetValue('') -ne ($env:D+'\ScrcpySource.dll')){throw 'Registration mismatch'}; if((Get-FileHash -LiteralPath ($env:D+'\ScrcpySource.dll')).Hash -notin @('910683f7e70810928117f0a37293086c83c2ce7fde4532c90641daf223e34c27','f1ca1339f164f58f943b1df0fae1a669a297db2732af6285b44424d6e06d136d','a5d9cbc16d4a3e20e5cff053d7ca604cd5e5e7690e1f3357010cc7f29ae2956a')){throw 'DLL mismatch'}" || goto fail
del "%D%\ScrcpySource.dll"
if exist "%D%\ScrcpySource.dll" goto fail
reg delete "%K%\InprocServer32" /f /reg:64 || goto fail
powershell.exe -NoProfile -Command "$k=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($env:K.Substring(5)); if($k -and !$k.SubKeyCount -and !$k.ValueCount){$k.Dispose();[Microsoft.Win32.Registry]::LocalMachine.DeleteSubKey($env:K.Substring(5),$false)}"
rd "%D%"
rd "%F%"
echo Registration removed.
if /i not "%~1"=="--app" pause
exit /b 0
:fail
echo Close camera apps and producers. Check ownership and run as administrator. If DLL is busy, restart and retry.
if /i not "%~1"=="--app" pause
exit /b 1
