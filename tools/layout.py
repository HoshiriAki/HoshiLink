"""One portable layout for Windows smoke tests and the hardware kit."""
from pathlib import Path
import shutil,sys

root=Path(__file__).resolve().parents[1]
def stage(src,d):
    d.mkdir(parents=True)
    deps=d/'Dependencies'
    shutil.copytree(src,deps,ignore=shutil.ignore_patterns('*.pdb','SourceTest.exe','*.log','*.wav','SHA256SUMS','Launch.exe'))
    shutil.copy2(src/'Launch.exe',d/'HoshiLink.exe')
    langs=d/'Languages'
    langs.mkdir()
    for locale in list(deps.iterdir()):
        if locale.is_dir() and any(locale.glob('*.mui')):
            assert all(f.name.endswith('.mui') for f in locale.iterdir())
            locale.rename(langs/locale.name)
    assert any(p.name.lower()=='en-us' for p in langs.iterdir())
    for name in ('Drivers','Tools','Docs'): (d/name).mkdir()
    for f in (root/'packaging').iterdir():
        if not f.is_file():continue
        dst='Docs' if f.suffix=='.md' else 'Drivers' if 'Register' in f.name or 'Unregister' in f.name else 'Tools'
        shutil.copy2(f,d/dst/f.name)
    shutil.copy2(root/'packaging/START-HERE.md',d/'START-HERE.md')
    (d/'Docs/START-HERE.md').unlink()
    shutil.copy2(root/'docs/AudioBackends.md',d/'Docs/AudioBackends.md')
    shutil.copy2(root/"docs/P04.md",d/"Docs/P04.md")
    return deps
if __name__=='__main__':stage(Path(sys.argv[1]),Path(sys.argv[2]))
