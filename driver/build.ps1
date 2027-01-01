$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
New-Item -ItemType Directory -Force work | Out-Null
$rev='bc620750290b6bd463a8168ade5e54255ab9cac7'
curl.exe -fsSL --retry 3 "https://codeload.github.com/microsoft/Windows-driver-samples/zip/$rev" -o work/sample.zip
python driver/prepare.py work/sample.zip
$v='10.0.26100.6584'
curl.exe -fsSL --retry 3 "https://api.nuget.org/v3-flatcontainer/microsoft.windows.wdk.x64/$v/microsoft.windows.wdk.x64.$v.nupkg" -o work/wdk.zip
if((Get-FileHash work/wdk.zip).Hash -ne 'c393d03dfb640b5c92f546b32f6770ef68cd3aaf691956e7d66d8e2c28a1b55e'){throw 'WDK digest'}
[IO.Compression.ZipFile]::ExtractToDirectory("$pwd\work\wdk.zip","$pwd\work\wdk",$true)
$vs=& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
Import-Module "$vs\Common7\Tools\Microsoft.VisualStudio.DevShell.dll"
Enter-VsDevShell -VsInstallPath $vs -SkipAutomaticLocation -DevCmdArguments '-arch=x64 -host_arch=x64 -winsdk=10.0.26100.0'
$k="$pwd\work\wdk\c"
$s='10.0.26100.0'
cl.exe /nologo /O2 /Inative tests/feed.c /Fework/feed.exe
./work/feed.exe
$sources=(Get-ChildItem work/wave/*/*.cpp).FullName
cl.exe /nologo /c /kernel /O2 /GS /Zl /GR- /W3 /D_AMD64_ /DAMD64 /D_WIN64 /D_WIN32_WINNT=0x0A00 /DNTDDI_VERSION=0x0A00000B /D_KERNEL_MODE /DUNICODE /D_UNICODE /DPC_IMPLEMENTATION /D_USE_WAVERT_ /D_USE_IPortClsRuntimePower /D_NEW_DELETE_OPERATORS_ /DDEBUG_LEVEL=DEBUGLVL_TERSE /I"$k\Include\$s\km" /I"$k\Include\$s\km\crt" /I"$k\Include\wdf\kmdf\1.33" /Iwork/wave/Inc /Iwork/wave/Main /Iwork/wave/Filters /Iwork/wave/Utilities /Iwork/wave /Idriver /Inative /Fowork/wave/ $sources
link.exe /nologo /driver /subsystem:native /machine:x64 /entry:FxDriverEntry /nodefaultlib /dynamicbase /nxcompat /integritycheck /opt:ref /out:work/unsigned/HoshiLinkMic.sys /libpath:"$k\Lib\$s\km\x64" /libpath:"$k\Lib\wdf\kmdf\x64\1.33" ($sources | ForEach-Object { "work/wave/"+[IO.Path]::GetFileNameWithoutExtension($_)+".obj" }) WdfDriverEntry.lib WdfLdr.lib ntoskrnl.lib hal.lib wmilib.lib portcls.lib stdunk.lib libcntpr.lib ks.lib BufferOverflowFastFailK.lib
& "$k\tools\$s\x64\infverif.exe" /w work/unsigned/HoshiLinkMic.inf
& "$k\bin\$s\x86\Inf2Cat.exe" "/driver:$pwd\work\unsigned" /os:10_CO_X64
Get-ChildItem work/unsigned | Get-FileHash
