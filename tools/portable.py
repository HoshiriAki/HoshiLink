"""Assemble a private check build from a clean dist, matching Git tree and reviewed notices."""
import argparse,hashlib,shutil,subprocess,tempfile,zipfile
from pathlib import Path
p=argparse.ArgumentParser()
p.add_argument('dist',type=Path)
p.add_argument('notices',type=Path)
p.add_argument('zip',type=Path)
p.add_argument('--tree',default='HEAD')
a=p.parse_args()
root=Path(__file__).resolve().parents[1]
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
with tempfile.TemporaryDirectory() as temp:
    d=Path(temp)/'HoshiLink'
    shutil.copytree(a.dist,d,ignore=shutil.ignore_patterns('*.pdb','SourceTest.exe','*.log','*.wav','SHA256SUMS'))
    for n in ('HoshiLink.exe','LinkHost.exe','LinkHost.dll','HoshiLink.dll','scrcpy-mf.exe','Broker.exe','Probe.exe','Pattern.exe','ScrcpySource.dll','scrcpy-server','adb.exe','SDL3.dll','avcodec-63.dll','Microsoft.UI.Xaml.Controls.pri','resources.pri'):
        if not (d/n).is_file():raise SystemExit('Missing '+n)
    for n in ('LICENSE','THIRD_PARTY.md'):shutil.copy2(root/n,d/n)
    shutil.copytree(root/'packaging',d,dirs_exist_ok=True)
    for cmd in ('01-Register.cmd','99-Unregister.cmd'):
        if sha(d/'ScrcpySource.dll') not in (d/cmd).read_text():
            raise SystemExit('Camera registration pin mismatch. Review DLL before packaging.')
    for n in ('DotNet-Notices','DotNet','FFmpeg','PlatformTools','SDL','VCamSample','WinAppSDK-Notices','WinAppSDK','Zig','dav1d','scrcpy'):
        if not (a.notices/(n+'.txt')).is_file():raise SystemExit('Missing notice '+n)
    shutil.copytree(a.notices,d/'Notices')
    subprocess.run(['git','archive','--format=zip','-o',str(d/'Source.zip'),a.tree],cwd=root,check=True)
    files=sorted(x for x in d.rglob('*') if x.is_file())
    sums={f.relative_to(d).as_posix():sha(f) for f in files}
    if len({s.lower() for s in sums})!=len(files):raise SystemExit('Windows path collision')
    (d/'SHA256SUMS').write_text(''.join(h+'  ./'+n+'\n' for n,h in sums.items()),encoding='utf-8')
    with zipfile.ZipFile(a.zip,'x',zipfile.ZIP_DEFLATED,compresslevel=4) as z:
        for f in files+[d/'SHA256SUMS']:z.write(f,f.relative_to(d.parent))
    with zipfile.ZipFile(a.zip) as z:
        if z.testzip():raise SystemExit('ZIP failure')
        for n,h in sums.items():
            if hashlib.sha256(z.read('HoshiLink/'+n)).hexdigest()!=h:raise SystemExit(n)
    print(len(files),sha(a.zip),a.zip.stat().st_size)
