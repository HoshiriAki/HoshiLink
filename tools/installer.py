"""Machine-wide app. VirtualCamera is an on-demand MSI feature managed from WinUI."""
from pathlib import Path as P
import hashlib,sys,uuid,zipfile,subprocess,xml.etree.ElementTree as ET
E=ET.SubElement
CLSID=r'Software\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}\InprocServer32'
STATE=r'Software\HoshiriAki\HoshiLink'
# Interactive users may create files but cannot inherit access to another user's pixels.
# The creator owns the new file. Services read frames. Feedback has its own protected DACL.
ACL='D:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;FRFX;;;LS)(A;OICI;FRFX;;;NS)(A;;0x1200ab;;;IU)(A;OIIO;FA;;;CO)'
def ident(path):
    return 'H'+hashlib.sha256(path.as_posix().casefold().encode()).hexdigest()[:32]
def author(root,version,file):
    wix=ET.Element('Wix',xmlns='http://wixtoolset.org/schemas/v4/wxs')
    pkg=E(wix,'Package',Name='HoshiLink',Manufacturer='HoshiriAki',Version=version,
          Scope='perMachine',InstallerVersion='500',UpgradeCode='6D50F522-B9F3-40A9-83AA-77B16D43DBA7',Compressed='yes')
    E(pkg,'MajorUpgrade',Schedule='afterInstallInitialize',DowngradeErrorMessage='A newer version of HoshiLink is already installed.')
    E(pkg,'MediaTemplate',EmbedCab='yes',CompressionLevel='high')
    E(pkg,'Icon',Id='AppIcon',SourceFile=str(P('assets/icons/HoshiLink-App.ico').resolve()))
    E(pkg,'Property',Id='ARPPRODUCTICON',Value='AppIcon')
    E(pkg,'Property',Id='INSTALLLEVEL',Value='1')
    E(pkg,'StandardDirectory',Id='ProgramMenuFolder')
    programs=E(pkg,'StandardDirectory',Id='ProgramFiles64Folder')
    dirs={P('.'):E(programs,'Directory',Id='INSTALLFOLDER',Name='HoshiLink')}
    feat=E(pkg,'Feature',Id='Main',Title='HoshiLink',Level='1',AllowAbsent='no',AllowAdvertise='no')
    for f in sorted(root.rglob('*')):
        path=f.relative_to(root)
        key=ident(path)
        if f.is_dir():
            dirs[path]=E(dirs[path.parent],'Directory',Id='D'+key,Name=f.name)
            continue
        guid=str(uuid.uuid5(uuid.NAMESPACE_URL,'HoshiLink/machine/x64/'+key))
        comp=E(dirs[path.parent],'Component',Id='C'+key,Guid=guid)
        item=E(comp,'File',Id=key,Source=str(f.resolve()),KeyPath='yes')
        if path==P('HoshiLink.exe'):
            E(item,'Shortcut',Id='LaunchApp',Directory='ProgramMenuFolder',Name='HoshiLink',Advertise='yes',WorkingDirectory='INSTALLFOLDER',Icon='AppIcon')
            for name,value in [('ProductCode','[ProductCode]'),('Location','[INSTALLFOLDER]')]:
                E(comp,'RegistryValue',Root='HKLM',Key=STATE,Name=name,Type='string',Value=value)
        E(feat,'ComponentRef',Id='C'+key)
    camera=E(pkg,'Feature',Id='VirtualCamera',Title='Virtual Camera',Level='2',AllowAdvertise='no')
    frames=E(E(pkg,'StandardDirectory',Id='CommonAppDataFolder'),'Directory',Id='CameraFrames',Name='ScrcpyMF52-Frames')
    comp=E(frames,'Component',Id='FrameStore',Guid='A15EEA61-9C29-4273-A1B2-259DC6D42E54',KeyPath='yes')
    E(E(comp,'CreateFolder'),'PermissionEx',Sddl=ACL)
    reg=E(dirs[P('.')],'Component',Id='CameraRegistration',Guid='4EAB23E9-C664-42DF-93D3-CA3B420E7311')
    server=r'[INSTALLFOLDER]Dependencies\ScrcpySource.dll'
    E(reg,'RegistryValue',Root='HKLM',Key=CLSID,Type='string',Value=server,KeyPath='yes')
    E(reg,'RegistryValue',Root='HKLM',Key=CLSID,Name='ThreadingModel',Type='string',Value='Both')
    E(reg,'RegistryValue',Root='HKLM',Key=STATE,Name='CameraPath',Type='string',Value=server)
    for name in ('CameraRegistration','FrameStore'):E(camera,'ComponentRef',Id=name)
    E(pkg,'Binary',Id='Guard',SourceFile='work/guard.dll')
    E(pkg,'CustomAction',Id='CheckCamera',BinaryRef='Guard',DllEntry='CheckCamera',Execute='immediate',Return='check')
    seq=E(pkg,'InstallExecuteSequence')
    E(seq,'Custom',Action='CheckCamera',Before='InstallInitialize')
    E(pkg,'Binary',Id='MicSetup',SourceFile='dist/MicSetup.exe')
    E(pkg,'CustomAction',Id='RemoveOwnedMic',BinaryRef='MicSetup',ExeCommand='remove',Execute='deferred',Impersonate='no',Return='check')
    E(seq,'Custom',Action='RemoveOwnedMic',Before='RemoveFiles',Condition='REMOVE="ALL" AND NOT UPGRADINGPRODUCTCODE')
    ET.indent(wix)
    ET.ElementTree(wix).write(file,encoding='utf-8',xml_declaration=True)

if __name__=='__main__':
    root=P('work/installer/HoshiLink')
    src=next(P('release').glob('*-win-x64.zip'))
    with zipfile.ZipFile(src) as z:z.extractall(root.parent)
    subprocess.run([sys.executable,'-m','ziglang','cc','-target','x86_64-windows-gnu','-O2','-shared','-s','tools/camera-guard.c','-lmsi','-ladvapi32','-o','work/guard.dll'],check=True)
    build=int(sys.argv[1])
    if not 1<=build<=65535:raise ValueError(build)
    target=src.with_suffix('.msi')
    for number,out in [(build-1,P('work/previous.msi')),(build,target)]:
        wx=P('work/installer.wxs')
        author(root,f'0.5.{number}',wx)
        subprocess.run([sys.argv[2],'build',wx,'-arch','x64','-o',out,'-pdbtype','none'],check=True)
    with P('release/SHA256SUMS.txt').open('a',encoding='ascii') as sums:
        sums.write(hashlib.sha256(target.read_bytes()).hexdigest()+'  '+target.name+'\n')
    for name in ('Windows11-Camera.ps1','mf-check.ps1'):
        test=P('release',name)
        test.write_bytes(P('tools',name).read_bytes())
        with P('release/SHA256SUMS.txt').open('a',encoding='ascii') as sums:
            sums.write(hashlib.sha256(test.read_bytes()).hexdigest()+'  '+name+'\n')
