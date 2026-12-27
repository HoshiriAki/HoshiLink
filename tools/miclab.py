"""Assemble an isolated lab using Windows CI's verified upstream objects."""
import os,sys,json,subprocess,shutil,hashlib,zipfile
from pathlib import Path as P
import ziglang
from voice_notices import voice_notices
def run(*args,**kw):subprocess.run(args,check=True,**kw)
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
run(sys.executable,"lab/incremental.py","--selftest")
run(sys.executable,"-B","tests/incremental.py")
plan=json.loads(P("contracts/miclab.json").read_text())
session=json.loads(P("contracts/session.json").read_text())
for key in ["sources","directions"]:plan[key]=session[key]
assert session["pcmHz"]==48000 and plan["voiceSeconds"]==12 and plan["spaceSeconds"]==9
assert len(plan["bands"])==8 and all(0<hz<24000 for hz in plan["bands"])
assert all(s in plan["sources"] and d in plan["directions"] and -1<=z<=1 for s,d,z in plan["profiles"])
root=P("work/HoshiLink-MicLab").resolve()
out=root/"Dependencies"
out.mkdir(exist_ok=True,parents=True)
(out/"plan.json").write_text(json.dumps(plan,indent=2))
rn=json.loads(P("contracts/rnnoise.json").read_text())
model=P("native/rnnoise-"+rn["commit"])
objects=[P("native/obj")/((model.name+"/"+f).replace("/","_")+".o") for f in rn["files"] if f.endswith(".c")]
assert len(objects)==6
zig=P(ziglang.__path__[0])/"zig.exe"
av=[P("dist")/s for s in ("avutil-61.dll","swresample-7.dll")]
for dll in av:shutil.copy2(dll,out/dll.name)
run(zig,"cc","-target","x86_64-windows-gnu","-O2","-s","-Inative","-I"+str(model/"include"),"lab/engine.c",*objects,"native/obj/wasapi.c.o",*av,"-lole32","-luuid","-lavrt","-o",out/"Engine.exe")
shutil.copy2("work/hl-aaudio",out/"hl-aaudio")
for name in ["adb.exe","AdbWinApi.dll","AdbWinUsbApi.dll","hoshilink-speaker.jar"]:
    shutil.copy2(P("dist")/name,out/name)
with zipfile.ZipFile(out/"hoshilink-speaker.jar") as z:
    assert b"Llink/hoshi/MicLab;" in z.read("classes.dex")
    assert b"Lcom/genymobile/scrcpy/audio/AudioDirectCapture;" in z.read("classes2.dex")
for doc in ("GUIDE.md","CODEX.md","A041.md","A042.md","A043.md","incremental.py","Collect.ps1"):shutil.copy2(P("lab")/doc,root/doc)
(root/"Start.cmd").write_bytes(b'@echo off\r\nchcp 65001 >nul\r\n"%~dp0Dependencies\\MicLab.exe" %*\r\nset "rc=%errorlevel%"\r\nif "%~1"=="" pause\r\nexit /b %rc%\r\n')
lic=root/"Licenses";lic.mkdir(exist_ok=True)
cache=P(os.getenv("NUGET_PACKAGES",P.home()/".nuget/packages"))
runtime=cache/"microsoft.netcore.app.runtime.win-x64/10.0.16"
voice_notices(model,lic)
shutil.copyfile("native/ffmpeg-9.1/COPYING.LGPLv2.1",lic/"FFmpeg.txt")
shutil.copyfile("THIRD_PARTY.md",lic/"THIRD_PARTY.md")
for label,path in {"DotNet":runtime/"LICENSE.TXT","DotNet-Notices":runtime/"THIRD-PARTY-NOTICES.TXT","scrcpy":P("native/scrcpy-5.2/LICENSE"),"HoshiLink":P("LICENSE")}.items():shutil.copy2(path,lic/(label+".txt"))
platform=P("work/platform.zip")
run("curl.exe","-fsSL","--retry","3","-o",platform,"https://dl.google.com/android/repository/platform-tools_r37.0.4-win.zip")
assert sha(platform)=="03970b47fa3fa4115287c1ed1a47226bbee4d7af467abf42b31ddcdbac02722a"
with zipfile.ZipFile(platform) as z:
    for name in ("adb.exe","AdbWinApi.dll","AdbWinUsbApi.dll"):assert z.read("platform-tools/"+name)==(out/name).read_bytes()
    (lic/"PlatformTools.txt").write_bytes(z.read("platform-tools/NOTICE.txt"))
run("git","archive","--format=zip","-o",root/"Source.zip","HEAD")
for f in out.glob("*.pdb"):f.unlink()
def validate(base):
    tool=base/"Dependencies/MicLab.exe"
    run(tool,"selftest",timeout=60)
    results=base/"Results"
    d=next(results.iterdir())
    with zipfile.ZipFile(d/"Summary.zip") as z:
        assert "test.comparison.json" in z.namelist() and all(f.endswith((".json",".csv")) for f in z.namelist())
    run(tool,"analyze",d/"test.wav")
    run("pwsh","-NoProfile","-File",base/"Collect.ps1","-Since","2000-01-01")
    with zipfile.ZipFile(next(results.glob("Reports-*.zip"))) as bundle:
        assert bundle.namelist() and all(f.endswith((".json",".csv")) for f in bundle.namelist())
    run(tool,"mix",d/"test.wav",d/"test-input.wav",timeout=60)
    run(tool,"tune",d/"test.wav","6")
    assert subprocess.run([tool,"analyze",d/"Summary.zip"]).returncode!=0
    shutil.rmtree(results)
    print("PASS lab CLI offline comparison, malformed WAV rejection, report audio exclusion")
validate(root)
# Exercise the actual process boundary without connecting to any microphone.
fixture=P("work/Lab fixture").resolve()
shutil.copytree(root,fixture)
fake=fixture/"Dependencies"
(fake/"adb.exe").unlink()
run(zig,"cc","-target","x86_64-windows-gnu","-O2","tests/lab_device.c","-o",fake/"adb.exe")
run(fake/"MicLab.exe","voice","--yes",timeout=60)
d=next((fixture/"Results").iterdir())
assert (d/"voice.wav").stat().st_size==48_000*4*12+44
m=json.loads((d/"voice.take.json").read_text())
assert m["metrics"]["identical"] and m["maxDeviceReadGapMs"]==10
results=json.loads((d/"voice.comparison.json").read_text())["report"]
assert [(row["mode"],row["name"]) for row in results]==[(code,"voice-"+tag+"-0") for code,tag in [(0,"bypass"),(256,"rnnoise"),(512,"agc"),(768,"both"),(1280,"dynamic"),(1792,"dynamic-agc")]]
run(fake/"MicLab.exe","replay",d/"voice.wav",timeout=60)
replay=next((fixture/"Results").rglob("replay.comparison.json"))
assert json.loads(replay.read_text())["report"]==[dict(item,name=item["name"].replace("voice-","replay-")) for item in results]
assert replay.with_name("replay.wav").read_bytes()==(d/"voice.wav").read_bytes()
run(fake/"MicLab.exe","review",d/"voice.wav",timeout=60)
review=next((fixture/"Results").rglob("review.json"))
assert json.loads(review.read_text())["rows"][0]["oldMetrics"]==6
assert len(review.with_suffix(".csv").read_text().splitlines())==7
for policy in ["legacy","lock","paced","compact"]:
    run(fake/"MicLab.exe","clock",policy,"mic","12","--yes",timeout=30)
times=[json.loads(p.read_text()) for p in (fixture/"Results").rglob("clock.timing.json")]
assert len(times)==4 and sorted(t["periodic200"] for t in times)==[0,0,0,58]
assert sorted(t["shared"]+t["deviceOnly"] for t in times)==[0,0,0,59]
assert all(t["intervals"]==1199 for t in times)
assert subprocess.run([fake/"MicLab.exe","clock","invalid","mic","12","--yes"]).returncode==1
print("PASS A04.2 matched replay, six modes, paired report and 4 timing policies including 200ms batches")
assert subprocess.run([fake/"MicLab.exe","voice","mic","back","0.5","--yes"],timeout=30).returncode==1
assert len(list((fixture/"Results").rglob("voice.wav")))==1
print("PASS ADB fixture: active metadata, 1200 blocks, 12s, six comparisons, truncated PCM rejection")
dest=P("lab-release");dest.mkdir(exist_ok=True)
files=sorted(f for f in root.rglob("*") if f.is_file())
(root/"SHA256SUMS.txt").write_text("".join(sha(f)+"  "+f.relative_to(root).as_posix()+"\n" for f in files),encoding="ascii")
assert not any(f.suffix.lower() in [".log",".wav",".pdb"] for f in files)
name="HoshiLink-MicLab-"+plan["version"]+"-win-x64.zip"
archive=dest/name
with zipfile.ZipFile(archive,"w",zipfile.ZIP_DEFLATED,compresslevel=5) as z:
    for f in [*files,root/"SHA256SUMS.txt"]:z.write(f,f.relative_to(root.parent))
with zipfile.ZipFile(archive) as z:
    assert z.testzip()==None
    z.extractall("work/Lab Portable")
copy=P("work/Lab Portable")/root.name
for f in files:assert sha(f)==sha(copy/f.relative_to(root))
validate(copy.resolve())
(dest/"SHA256SUMS.txt").write_bytes((sha(archive)+"  "+name+"\n").encode())
print("PASS Lab archive",len(files),sha(archive),archive.stat().st_size)
