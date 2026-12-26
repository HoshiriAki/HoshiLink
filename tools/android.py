"""Build the receiver without Gradle, signing keys, an APK or an installation step."""
import os,subprocess,zipfile
from pathlib import Path as P
sdk=P(os.environ['ANDROID_HOME'])
jar=max((x for x in sdk.glob('platforms/android-*/android.jar') if x.parent.name[8:].isdigit()),key=lambda x:int(x.parent.name[8:]))
d8=max(x for x in sdk.glob('build-tools/*/d8.bat') if '-' not in x.parent.name)
out=P('work/android');out.mkdir(parents=True,exist_ok=True)
def run(*cmd):subprocess.run([str(x) for x in cmd],check=True)
run('javac','--release','8','-encoding','UTF-8','-cp',jar,'-d',out,*P('apps/android').glob('*.java'))
run('javac','--release','8','-cp',out,'-d','work','tests/PacketTest.java')
run('java','-cp',str(out)+os.pathsep+'work','link.hoshi.PacketTest')
run(d8,'--min-api','26','--lib',jar,'--output',out,*out.rglob('*.class'))
with zipfile.ZipFile('dist/scrcpy-server') as src,zipfile.ZipFile('dist/hoshilink-speaker.jar','w',zipfile.ZIP_DEFLATED) as dst:
    dex=src.read('classes.dex')
    assert b'Lcom/genymobile/scrcpy/Workarounds;' in dex
    dst.write(out/'classes.dex','classes.dex')
    dst.writestr('classes2.dex',dex)
print('PASS Android receiver + original scrcpy compatibility classes',jar,d8)
