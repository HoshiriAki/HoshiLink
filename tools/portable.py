"""Assemble a private check build from a clean dist, matching Git tree and reviewed notices."""
from layout import stage
import argparse,hashlib,shutil,subprocess,tempfile,zipfile
from pathlib import Path
p=argparse.ArgumentParser()
p.add_argument('dist',type=Path)
p.add_argument('notices',type=Path)
p.add_argument('zip',type=Path)
p.add_argument('--cable',type=Path)
p.add_argument('--tree',default='HEAD')
a=p.parse_args()
root=Path(__file__).resolve().parents[1]
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
with tempfile.TemporaryDirectory() as temp:
    d=Path(temp)/'HoshiLink'
    deps=stage(a.dist,d)
    usb=root/'work/USBip-0.9.8.1-x64.exe'
    if sha(usb)!='38cad6d4432b52d5bb9409d9ad03b72fdffc4ada4cd3a48fbeca1a2752a8518a':raise SystemExit('USBip package mismatch')
    shutil.copy2(usb,d/'Drivers'/usb.name)
    if a.cable:
        if sha(a.cable)!='bc44e8974191a5a2427d6c979e2dab08dbb09925f3f435dfa2f0ba3e45b6eb90':
            raise SystemExit('Unexpected VB-CABLE archive')
        shutil.copyfile(a.cable,d/'Drivers/VBCABLE_Driver_Pack46.zip')
    for n in ('HoshiLink.exe','LinkHost.exe','LinkHost.dll','HoshiLink.dll','scrcpy-mf.exe','HoshiAEC.dll','QRCoder.dll','Speaker.exe','hoshilink-speaker.jar','Broker.exe','Probe.exe','Formats.exe','Pattern.exe','ScrcpySource.dll','scrcpy-server','adb.exe','SDL3.dll','avcodec-63.dll','Microsoft.UI.Xaml.Controls.pri','resources.pri'):
        if not (deps/n).is_file():raise SystemExit('Missing '+n)
    assert len(list((d/'Docs').glob('START-HERE.*.md')))==16
    assert not any((deps/f).exists() for f in ('DirectML.dll','onnxruntime.dll'))
    for n in ('LICENSE','THIRD_PARTY.md'):shutil.copy2(root/n,d/"Docs"/n)
    (d/'Source').mkdir()
    for cmd in ('01-Register.cmd','99-Unregister.cmd'):
        if sha(deps/'ScrcpySource.dll') not in (d/'Drivers'/cmd).read_text():
            raise SystemExit('Camera registration pin mismatch. Review DLL before packaging.')
    for n in ('RNNoise','RNNoise-Files','DotNet-Notices','DotNet','FFmpeg','PlatformTools','SDL','VCamSample','WinAppSDK-Notices','WinAppSDK','Zig','dav1d','scrcpy'):
        if not (a.notices/(n+'.txt')).is_file():raise SystemExit('Missing notice '+n)
    shutil.copytree(a.notices,d/'Notices')
    shutil.copy2(root/'packaging/notices/QRCoder.txt',d/'Notices/QRCoder.txt')
    shutil.copy2(root/"packaging/notices/WebRTC-AEC3.txt",d/"Notices/WebRTC-AEC3.txt")
    subprocess.run(['git','archive','--format=zip','-o',str(d/'Source/Source.zip'),a.tree],cwd=root,check=True)
    files=sorted(x for x in d.rglob('*') if x.is_file())
    sums={f.relative_to(d).as_posix():sha(f) for f in files}
    if len({s.lower() for s in sums})!=len(files):raise SystemExit('Windows path collision')
    (d/'Tools/SHA256SUMS').write_text(''.join(h+'  ./'+n+'\n' for n,h in sums.items()),encoding='utf-8')
    with zipfile.ZipFile(a.zip,'x',zipfile.ZIP_DEFLATED,compresslevel=4) as z:
        for f in files+[d/'Tools/SHA256SUMS']:z.write(f,f.relative_to(d.parent))
    with zipfile.ZipFile(a.zip) as z:
        if z.testzip():raise SystemExit('ZIP failure')
        for n,h in sums.items():
            if hashlib.sha256(z.read('HoshiLink/'+n)).hexdigest()!=h:raise SystemExit(n)
    print(len(files),sha(a.zip),a.zip.stat().st_size)
