"""Windows x64 native build. Start with a clean checkout."""
import os,sys,hashlib,subprocess,json,re,shutil,concurrent.futures
from pathlib import Path as P
import ziglang,zipfile
root=P(__file__).resolve().parents[1]
os.chdir(root/'native')
spec=json.loads((root/'contracts/native.json').read_text())
def run(*args):subprocess.run(args,check=True)
def get(item):
    name,url,pin=item
    run('curl.exe','-fsSL','--retry','3','-o',name,url)
    if hashlib.sha256(P(name).read_bytes()).hexdigest()!=pin:raise ValueError(name+' digest mismatch')
    run('tar.exe','-xf',name)
with concurrent.futures.ThreadPoolExecutor(4) as pool:list(pool.map(get,spec['sources']))
P('ffmpeg-9.1/libavutil/avconfig.h').write_text('#pragma once\n#define AV_HAVE_BIGENDIAN 0\n#define AV_HAVE_FAST_UNALIGNED 1\n')
Z=P(ziglang.__path__[0])
os.environ['H']=str(Z/'lib/libc/include/any-windows-any')
run(sys.executable,'attrs.py')
run(sys.executable,'patch.py')
zig=[str(Z/'zig.exe'),'cc','-target','x86_64-windows-gnu','-O2']
rn=json.loads((root/'contracts/rnnoise.json').read_text())
ref=rn['commit']
run('curl.exe','-fsSL','--retry','3','-o','rn.tar.gz','https://codeload.github.com/xiph/rnnoise/tar.gz/'+ref)
run('tar.exe','-xf','rn.tar.gz')
model=P('rnnoise-'+ref)
for path,h in rn['files'].items():
    if hashlib.sha256((model/path).read_bytes()).hexdigest()!=h:raise ValueError('RNNoise '+path)
inc=['-I'+str(model/'include'),'-I.' ,'-Iscrcpy-5.2/app/src','-ISDL-release-3.4.22/include','-Iffmpeg-9.1']
win=P('scrcpy-win64-v5.2')
out=root/'dist'
out.mkdir(exist_ok=True)
if not P('aec3/win/HoshiAEC.dll').is_file():
    with zipfile.ZipFile("aec3.zip") as z:z.extractall("aec3")
    try:
        run(str(Z/'zig.exe'),'version')
        subprocess.run([sys.executable,"build.py","win","4"],cwd="aec3",env={**os.environ,"ZIG":str(Z/"zig.exe")},check=True)
    except subprocess.CalledProcessError:
        for log in [p for p in P('aec3/win').glob('*.log') if p.stat().st_size][:3]:
            print(log.read_text(errors='replace')[:3000])
        raise
shutil.copy2("aec3/win/HoshiAEC.dll",out/"HoshiAEC.dll")
libs=[f for f in win.glob('*.dll') if f.name.startswith(('av','SDL','swres'))]
for f in [*libs,win/'adb.exe',*win.glob('Adb*.dll'),win/'scrcpy-server',*win.glob('*.png')]:shutil.copy2(f,out/f.name)
for dest,src,flags in spec['targets']:
    extra=['-std=c++17','-nostdlib++','-fno-exceptions','-fno-rtti'] if src.endswith('cpp') else inc+[win/'SDL3.dll']
    run(*zig,*extra,'-s',src,'-o',out/dest,*flags.split())
run(*zig,'-s','-municode','../driver/setup.c','-lsetupapi','-lnewdev','-ladvapi32','-o',out/'MicSetup.exe')
app=P('scrcpy-5.2/app')
sources=[model/x for x in rn['files'] if x.endswith('.c')]+[app/x for x in re.findall("'(src/[^']*\\.c)'",app.joinpath('meson.build').read_text().split('windows.compile_resources',1)[0])]+[P('sink.c'),P('wasapi.c')]
P('obj').mkdir(exist_ok=True)
def build(f):
    o=P('obj')/(f.as_posix().replace('/','_')+'.o')
    run(*zig,'-DNDEBUG','-D_GNU_SOURCE',*inc,'-c',f,'-o',o)
    return o
with concurrent.futures.ThreadPoolExecutor(3) as pool:objects=list(pool.map(build,sources))
run(*zig,'-s',*objects,*libs,'-lws2_32','-lshell32','-lole32','-lmfplat','-lavrt','-lsetupapi','-luuid','-o',out/'scrcpy-mf.exe')
run(sys.executable,'test.py')
print('PASS native targets',len(objects),'objects')
run(*zig,'-I.','-std=c++17','-nostdlib++','-fno-exceptions','-fno-rtti','-s',
    '../tests/source.cpp','-o',out/'SourceTest.exe','-lmfplat','-lmf','-lole32','-luuid')
run(*zig,'-s','launch.c','launch.rc','-Wl,--subsystem,windows','-luser32','-o',out/'Launch.exe')
run(*zig,'-I.','-ISDL-release-3.4.22/include','../tests/cable.c','-o','selector.exe')
run(str(P('selector.exe').resolve()))
run(*zig,'-I.','../tests/burst.c','-o','burst-test.exe')
run(str(P('burst-test.exe').resolve()))
# Same production decoder objects. Replace only the final endpoint for synthetic CI audio.
assert sources[-1]==P('wasapi.c')
fake=P('obj/wire.o')
run(*zig,*inc,'-c','../tests/wire.c','-o',fake)
run(*zig,'-s',*objects[:-1],fake,*libs,'-lws2_32','-lshell32','-lole32','-lmfplat','-o',root/'work/quality-wire.exe')
run(*zig,*inc,'../tests/voice.c',*objects[:6],'-o','voice-test.exe')
run(str(P('voice-test.exe').resolve()))
run(*zig,*inc,'-s','speaker.c',win/'swresample-7.dll',win/'avutil-61.dll','-lavrt','-lsetupapi','-luuid','-lole32','-o',out/'Speaker.exe')
run(*zig,'-I.','../tests/downlink.c','-o','downlink-test.exe')
run(str(P('downlink-test.exe').resolve()))
# Exercise soft compensation with the same DLLs that ship to end users.
run(*zig,*inc,'../tests/skew.c',win/'swresample-7.dll',win/'avutil-61.dll','-o',out/'SkewTest.exe')
run(out/'SkewTest.exe')
(out/'SkewTest.exe').unlink()
run(*zig,*inc,'../tests/drift.c',win/'swresample-7.dll',win/'avutil-61.dll','-o',out/'DriftTest.exe')
run(out/'DriftTest.exe')
(out/'DriftTest.exe').unlink()
run(*zig,*inc,'../tests/wave_clock.c',win/'swresample-7.dll',win/'avutil-61.dll','-o',out/'WaveClock.exe')
run(out/'WaveClock.exe')
(out/'WaveClock.exe').unlink()
