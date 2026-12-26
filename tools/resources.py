"""Restore the SDK's combined resource index for a code-only WinUI app."""
from pathlib import Path
from zipfile import ZipFile
import os,sys,hashlib
cache=Path(os.getenv('NUGET_PACKAGES',Path.home()/'.nuget/packages'))
msix=cache/'microsoft.windowsappsdk.runtime/1.8.260921001/tools/MSIX/win10-x64/Microsoft.WindowsAppRuntime.1.8.msix'
with ZipFile(msix) as z:
    blob=z.read('resources.pri')
if hashlib.sha256(blob).hexdigest()!='3541c7b9e02456b550e69c278a5796b539e4832dcd2ffb6eab6e4739fd7cd3a6':
    raise SystemExit('Unexpected SDK resource index')
(Path(sys.argv[1])/'resources.pri').write_bytes(blob)
print('PASS WinUI merged resource index',len(blob))
