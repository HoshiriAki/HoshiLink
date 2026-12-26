#!/bin/bash
set -eu
out="$(realpath -m "$1")"
cd "$(dirname "$0")/../apps/UI"
dotnet restore
d=obj/Release/net10.0-windows10.0.19041.0/win-x64
mkdir -p "$d/MsixContent"
unzip -oq "${NUGET_PACKAGES:-$HOME/.nuget/packages}/microsoft.windowsappsdk.runtime/1.8.260921001/tools/MSIX/win10-x64/Microsoft.WindowsAppRuntime.1.8.msix" -d "$d/MsixContent"
rm -f "$d/MsixContent/resources.pri"
# Cross-build only. Generate WinRT registration from the SDK. Keep the same PMv2 declaration on both platforms.
dotnet msbuild -t:CreateWinRTRegistration -p:Configuration=Release -p:AppxGeneratePriEnabled=false >"$d/generate.log" 2>&1 || grep -q 'mt.exe.*126' "$d/generate.log"
python - "$d/Manifests" <<'END'
import sys
from pathlib import Path
d=Path(sys.argv[1])
s=(d/'WindowsAppSDK.manifest').read_text(encoding='utf-8-sig')
app=Path('app.manifest').read_text().split('<application ',1)[1].split('</assembly>')[0]
(d/'app.manifest').write_text(s.replace('</assembly>','<application '+app+'</assembly>'))
END
dotnet publish --no-restore -p:AppxGeneratePriEnabled=false -o "$out"
python ../../tools/resources.py "$out"
