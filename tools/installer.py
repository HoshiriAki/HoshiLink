"""Generate one per-user MSI from the exact tested portable payload."""
from pathlib import Path as P
import hashlib,sys,uuid,zipfile,subprocess,xml.etree.ElementTree as ET
E=ET.SubElement
def ident(path):
    return 'H'+hashlib.sha256(str(path).replace('\\','/').casefold().encode()).hexdigest()[:32]
def author(root,version,file):
    wix=ET.Element('Wix',xmlns='http://wixtoolset.org/schemas/v4/wxs')
    pkg=E(wix,'Package',Name='HoshiLink',Manufacturer='HoshiriAki',Version=version,
          Scope='perUser',UpgradeCode='02B7C080-1DD1-41B9-A115-F02652B34DF9',Compressed='yes')
    E(pkg,'MajorUpgrade',DowngradeErrorMessage='A newer version of HoshiLink is already installed.')
    E(pkg,'MediaTemplate',EmbedCab='yes',CompressionLevel='high')
    E(pkg,'Icon',Id='AppIcon',SourceFile=str(P('assets/icons/HoshiLink-App.ico').resolve()))
    E(pkg,'Property',Id='ARPPRODUCTICON',Value='AppIcon')
    E(pkg,'StandardDirectory',Id='ProgramMenuFolder')
    programs=E(E(pkg,'StandardDirectory',Id='LocalAppDataFolder'),'Directory',Id='ProgramsDir',Name='Programs')
    dirs={P('.'):E(programs,'Directory',Id='INSTALLFOLDER',Name='HoshiLink')}
    feat=E(pkg,'Feature',Id='Main',Title='HoshiLink',Level='1')
    for f in sorted(root.rglob('*')):
        path=f.relative_to(root)
        key=ident(path)
        if f.is_dir():
            dirs[path]=E(dirs[path.parent],'Directory',Id='D'+key,Name=f.name)
            continue
        guid=str(uuid.uuid5(uuid.NAMESPACE_URL,'HoshiLink/user/x64/'+key))
        comp=E(dirs[path.parent],'Component',Id='C'+key,Guid=guid)
        E(comp,'RegistryValue',Root='HKCU',Key=r'Software\HoshiriAki\HoshiLink\Installer',Name=key,Type='integer',Value='1',KeyPath='yes')
        E(comp,'File',Id=key,Source=str(f.resolve()))
        if path==P('HoshiLink.exe'):
            E(comp,'Shortcut',Id='LaunchApp',Directory='ProgramMenuFolder',Name='HoshiLink',Target='[INSTALLFOLDER]HoshiLink.exe',WorkingDirectory='INSTALLFOLDER',Icon='AppIcon')
            E(comp,'RemoveFolder',Id='RemovePrograms',Directory='ProgramsDir',On='uninstall')
        if not any(x.tag=='RemoveFolder' and x.get('Directory') is None for c in dirs[path.parent] for x in c):
            E(comp,'RemoveFolder',Id='R'+key,On='uninstall')
        E(feat,'ComponentRef',Id='C'+key)
    ET.indent(wix)
    ET.ElementTree(wix).write(file,encoding='utf-8',xml_declaration=True)

if __name__=='__main__':
    root=P('work/installer/HoshiLink')
    src=next(P('release').glob('*-win-x64.zip'))
    with zipfile.ZipFile(src) as z:z.extractall(root.parent)
    wx=P('work/installer.wxs')
    build=int(sys.argv[1])
    if not 1<=build<=65535:raise ValueError(build)
    author(root,f'0.5.{build}',wx)
    target=src.with_suffix('.msi')
    subprocess.run([sys.argv[2],'build',wx,'-arch','x64','-o',target,'-pdbtype','none'],check=True)
    with P('release/SHA256SUMS.txt').open('a',encoding='ascii') as sums:
        sums.write(hashlib.sha256(target.read_bytes()).hexdigest()+'  '+target.name+'\n')
