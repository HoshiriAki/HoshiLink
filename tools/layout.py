"""One portable layout for Windows smoke tests and the hardware kit."""
from pathlib import Path
import shutil,sys

root=Path(__file__).resolve().parents[1]
def stage(src,d):
    d.mkdir(parents=True)
    deps=d/'Dependencies'
    shutil.copytree(src,deps,ignore=shutil.ignore_patterns('*.pdb','SourceTest.exe','*.log','*.wav','SHA256SUMS','Launch.exe'))
    shutil.copy2(src/'Launch.exe',d/'HoshiLink.exe')
    for icon in (root/'assets/icons').glob('*.ico'):
        assert (deps/'Icons'/icon.name).read_bytes()==icon.read_bytes()
    import struct
    raw=(root/'assets/icons/HoshiLink-App.ico').read_bytes()
    count=struct.unpack_from('<H',raw,4)[0]
    assert count==17
    for exe in [d/'HoshiLink.exe',deps/'HoshiLink.exe']:
        image=exe.read_bytes()
        for n in range(count):
            length,start=struct.unpack_from('<II',raw,14+n*16)
            assert raw[start:start+length] in image,(exe,n)
    print('PASS 17 embedded app frames per executable and matching tray resources')
    # W11 uses WebRTC and RNNoise, never the WinML inference provider.
    # Keep MUI beside the DLL so first launch needs no writes or copies.
    locales=set("zh-cn zh-tw en-us ja-jp ko-kr fr-fr de-de es-es pt-br it-it ru-ru pl-pl tr-tr id-id vi-vn th-th".split())
    removed=0
    for filename in ("DirectML.dll","onnxruntime.dll"):
        lib=deps/filename
        if lib.exists():
            removed+=lib.stat().st_size
            lib.unlink()
    for locale in list(deps.iterdir()):
        if locale.is_dir() and any(locale.glob("*.mui")):
            assert all(f.name.endswith(".mui") for f in locale.iterdir())
            if locale.name.lower() not in locales:
                removed+=sum(f.stat().st_size for f in locale.iterdir())
                shutil.rmtree(locale)
    assert locales <= {p.name.lower() for p in deps.iterdir() if p.is_dir()}
    print("Removed unused runtime bytes:",removed)
    for name in ('Drivers','Tools','Docs'): (d/name).mkdir()
    (d/'Sponsor').mkdir()
    shutil.copy2(root/'packaging/Sponsor/README.txt',d/'Sponsor/README.txt')
    for name in ('wechat.png','alipay.png','kofi.png'):
        asset=root/'assets/sponsor'/name
        if asset.is_file():shutil.copy2(asset,d/'Sponsor'/name)
    for f in (root/'packaging').iterdir():
        if not f.is_file():continue
        dst='Docs' if f.suffix=='.md' else 'Drivers' if 'Register' in f.name or 'Unregister' in f.name else 'Tools'
        shutil.copy2(f,d/dst/f.name)
    shutil.copy2(root/'packaging/START-HERE.md',d/'START-HERE.md')
    (d/'Docs/START-HERE.md').unlink()
    guide=d/'START-HERE.md'
    guide.write_text(guide.read_text(encoding='utf-8').replace('](CAMERA.md)','](Docs/CAMERA.md)').replace('](A04.md)','](Docs/A04.md)'),encoding='utf-8')
    for guide in (root/'docs/guides').glob('*.md'):
        shutil.copyfile(guide,d/'Docs'/('START-HERE.'+guide.name))
    shutil.copy2(root/'docs/AudioBackends.md',d/'Docs/AudioBackends.md')
    shutil.copy2(root/"docs/P04.md",d/"Docs/P04.md")
    return deps
if __name__=='__main__':stage(Path(sys.argv[1]),Path(sys.argv[2]))
