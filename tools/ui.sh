#!/bin/bash
set -eu
out="$(realpath -m "$1")"
cd "$(dirname "$0")/../apps/UI"
dotnet restore
d=obj/Release/net10.0-windows10.0.19041.0/win-x64
mkdir -p "$d/MsixContent"
unzip -oq "${NUGET_PACKAGES:-$HOME/.nuget/packages}/microsoft.windowsappsdk.runtime/1.8.260921001/tools/MSIX/win10-x64/Microsoft.WindowsAppRuntime.1.8.msix" -d "$d/MsixContent"
rm -f "$d/MsixContent/resources.pri"
# Cross-build only. Generate WinRT registration from the SDK. There is no second manifest to merge.
dotnet msbuild -t:CreateWinRTRegistration -p:Configuration=Release -p:AppxGeneratePriEnabled=false >"$d/generate.log" 2>&1 || grep -q 'mt.exe.*126' "$d/generate.log"
cp "$d/Manifests/WindowsAppSDK.manifest" "$d/Manifests/app.manifest"
dotnet publish --no-restore -p:AppxGeneratePriEnabled=false -o "$out"
python ../../tools/resources.py "$out"
