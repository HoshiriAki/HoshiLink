"""Build from the tested Windows dist. Keep corresponding source archives next to it."""
from voice_notices import voice_notices
import hashlib,os,shutil,subprocess,sys,zipfile
from pathlib import Path as P
root=P(__file__).resolve().parents[1]
os.chdir(root)
release=P('release')
release.mkdir(exist_ok=True)
notices=P('work/notices')
notices.mkdir(parents=True,exist_ok=True)
cache=P(os.getenv('NUGET_PACKAGES',P.home()/'.nuget/packages'))
runtime=cache/'microsoft.netcore.app.runtime.win-x64/10.0.16'
app=cache/'microsoft.windowsappsdk.runtime/1.8.260921001'
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def download(url,path,digest):
    subprocess.run(['curl.exe','--fail','--location','--silent','--show-error','--retry','3','-o',path,url],check=True)
    if sha(path)!=digest:raise ValueError(path)
platform=P('work/platform.zip')
download('https://dl.google.com/android/repository/platform-tools_r37.0.4-win.zip',platform,'03970b47fa3fa4115287c1ed1a47226bbee4d7af467abf42b31ddcdbac02722a')
with zipfile.ZipFile(platform) as z:
    for name in ('adb.exe','AdbWinApi.dll','AdbWinUsbApi.dll'):
        assert z.read('platform-tools/'+name)==P('dist',name).read_bytes()
    (notices/'PlatformTools.txt').write_bytes(z.read('platform-tools/NOTICE.txt'))
voice_notices(next(P('native').glob('rnnoise-*/COPYING')).parent,notices)
for label,file in {'DotNet':runtime/'LICENSE.TXT','DotNet-Notices':runtime/'THIRD-PARTY-NOTICES.TXT',
    'WinAppSDK':app/'license.txt','WinAppSDK-Notices':app/'NOTICE.txt',
    'FFmpeg':'native/ffmpeg-9.1/COPYING.LGPLv2.1','SDL':'native/SDL-release-3.4.22/LICENSE.txt',
    'scrcpy':'native/scrcpy-5.2/LICENSE'}.items():
    shutil.copyfile(file,notices/(label+'.txt'))
for f in P('packaging/notices').glob('*.txt'):shutil.copyfile(f,notices/f.name)
dav=P('work/dav1d-1.5.5.tar.xz')
download('https://downloads.videolan.org/pub/videolan/dav1d/1.5.5/dav1d-1.5.5.tar.xz',dav,'ca96b1d0ba3f01f55de7231d775892b64994ba061aaeeaaa4f662a390b3abf9e')
with zipfile.ZipFile(release/'HoshiLink-0.4.2-a04.2.1-library-sources.zip','w') as z:
    for path,name in [('native/rn.tar.gz','rnnoise-0.1.tar.gz'),('native/ffmpeg.tar.xz','ffmpeg-9.1.tar.xz'),('native/sdl.tar.gz','SDL-3.4.22.tar.gz'),
                      ('native/scrcpy.tar.gz','scrcpy-5.2.tar.gz'),(dav,dav.name)]:
        z.write(path,name)
out=release/'HoshiLink-0.4.2-a04.2.1-win-x64.zip'
subprocess.run([sys.executable,'tools/portable.py','dist',notices,out],check=True)
with zipfile.ZipFile(out) as z:
    for line in P('dist/SHA256SUMS').read_text(encoding='utf-8-sig').splitlines():
        digest,name=line.split()
        data=z.read('HoshiLink/'+('HoshiLink.exe' if name=='Launch.exe' else 'Dependencies/'+name))
        assert hashlib.sha256(data).hexdigest()==digest,name
    assert not any(n.endswith(('.pdb','.wav','.log','SourceTest.exe')) for n in z.namelist())
lab=next(P("lab-release").glob("HoshiLink-MicLab-*.zip"))
assert (lab.parent/"SHA256SUMS.txt").read_text().split()[0]==sha(lab)
with zipfile.ZipFile(lab) as a,zipfile.ZipFile(out) as b:
    for name in ("RNNoise.txt","RNNoise-Files.txt"):
        assert a.read("HoshiLink-MicLab/Licenses/"+name)==b.read("HoshiLink/Notices/"+name)
shutil.copyfile(lab,release/lab.name)
checks=''.join(sha(f)+'  '+f.name+'\n' for f in sorted(release.glob('*.zip')))
(release/'SHA256SUMS.txt').write_text(checks,encoding='ascii')
print('PASS Windows portable contents and corresponding sources',checks)
