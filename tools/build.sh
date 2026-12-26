#!/bin/bash
# Linux x64, fresh dependencies as in docs/P02.md
set -euo pipefail
cd "$(dirname "$0")/.."
python tools/generate.py --check
dotnet run --project tests
dotnet publish apps/Host -o "$PWD/work/sim"
python -u tests/session.py "$PWD/work/sim"
python -u tests/audio.py "$PWD/work/sim"
python -u tests/dual.py "$PWD/work/sim"
(
 cd native
 mkdir -p obj
 source ./env
 python attrs.py
 python patch.py
 python test.py
 for target in build bbroker bvc bpat bprobe; do bash "$target"; done
)
bash tools/ui.sh "$PWD/dist"
dotnet publish apps/Host -r win-x64 --self-contained -o "$PWD/work/host"
cp -r work/host/LinkHost.* dist/
rm -f dist/*.pdb
cp native/{Broker.exe,Pattern.exe,Probe.exe,ScrcpySource.dll,scrcpy-mf.exe} dist/
cp native/scrcpy-win64-v5.2/{adb.exe,AdbWinApi.dll,AdbWinUsbApi.dll,SDL3.dll,av*.dll,swresample*.dll,scrcpy-server,*.png} dist/
cp packaging/* dist/
grep -q "$(sha256sum dist/ScrcpySource.dll|cut -d' ' -f1)" packaging/01-Register.cmd || { echo 'Review new DLL before updating registration pins'; exit 1; }
(cd native; source ./env; zig cc -target x86_64-windows-gnu -O2 -s launch.c -Wl,--subsystem,windows -luser32 -o ../dist/Launch.exe)
