"""Drive the real Host, including native Windows IPC on CI. No physical devices."""
import sys,shutil,tempfile,os,subprocess,json,time
from pathlib import Path as P
win=os.name=='nt'
root=P(__file__).resolve().parents[1]
from contextlib import contextmanager
@contextmanager
def scratch():
    here=P.cwd()
    with tempfile.TemporaryDirectory() as temp:
        try:yield temp
        finally:os.chdir(here)
with scratch() as temp:
    folder=P(temp)
    for f in P(sys.argv[1]).resolve().glob('*' if win else 'LinkHost*'):
        if f.is_file():shutil.copy(f,folder)
    os.chdir(folder)
    cc=[sys.executable,'-m','ziglang','cc','-target','x86_64-windows-gnu'] if win else ['gcc']
    subprocess.run(cc+[str(root/'tests/device.c'),*(['-lws2_32'] if win else []),'-o','adb.exe'],check=True)
    for f in ('Broker.exe','scrcpy-mf.exe','Speaker.exe'):shutil.copy('adb.exe',f)
    P("hoshilink-speaker.jar").touch()
    host=subprocess.Popen([str(folder/'LinkHost.exe'),'serve'] if win else ['./LinkHost','simulate'],stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)
    def send(cmd):
        if win:
            r=subprocess.run([str(folder/'LinkHost.exe'),*cmd.split()],capture_output=True,timeout=25)
            assert r.stdout, (cmd,r.returncode,r.stderr)
            return json.loads(r.stdout)
        print(cmd,file=host.stdin,flush=True)
        return json.loads(host.stdout.readline())
    def wait(c,m,t=20):
        until=time.monotonic()+t
        while time.monotonic()<until:
            x=send('status')
            if (x['Camera']['State'],x['Mic']['State'])==(c,m):return x
            time.sleep(.08)
        raise AssertionError((c,m,x))
    def links():return sorted(f.read_text() for f in folder.glob('*.link'))
    def drop(name):P(name).touch()
    def resume(name):P(name).unlink()
    def same(x,y,k):
        assert x[k]['Generation']==y[k]['Generation'] and x[k]['Attempt']==y[k]['Attempt']
        assert x[k]['Detail']!=y[k]['Detail'],(x,y)
    start={'camera':'start 3','mic':'mic mic-unprocessed 33 listen'}
    def both(order):
        for key in order:assert send(start[key])['State']=='Starting'
        x=wait('Live','Audio');n=3 if x["State"]=="Triple" else 2;assert len(links())==n and len({l.split()[-1] for l in links()})==n
        return x
    try:
        wait('Idle','Idle')
        import hashlib
        key="W-"+hashlib.sha256(b"adb-unittest-123").hexdigest().upper()
        drop("roam")
        assert len(send("devices discover -")["Devices"])==1
        devices=send("devices discover "+key)["Devices"]
        assert len(devices)==2 and devices[1]["Key"]==key and devices[1]["Transport"]==17
        assert not P("wrong.addr").exists()
        resume("roam");resume("attached")
        print("PASS paired endpoint change with same-model decoy",flush=True)
        drop("revoked");drop("extra")
        assert send("devices retry")["State"]=="Error" and P("revoked").exists()
        resume("extra")
        assert send("devices retry")["Devices"][0]["State"]=="device"
        drop("wifi")
        wifi=send("devices")["Devices"][0]["Id"]
        assert wifi.startswith("WiFi-")
        assert send("mic mic 33 meter "+wifi)["State"]=="Starting"
        assert wait("Idle","Audio")["Mic"]["Config"]["DeviceId"]==wifi
        assert send("devices retry")["State"]=="Error"
        send("stop");wait("Idle","Idle");assert not links()
        for state in ("已启用","设备不可用"):
            if state=="设备不可用":drop("no.aec")
            assert send("mic mic-voice-communication 33 meter "+wifi)["State"]=="Starting"
            assert state in wait("Idle","Audio")["Mic"]["Meter"]["Direction"]
            send("stop");wait("Idle","Idle")
        resume("no.aec")
        for source in ("mic","mic-voice-recognition","mic-unprocessed","mic-voice-communication"):
            for mode in ("on","off"):
                assert send(f"mic {source} 33 meter {wifi} front 12 --aec={mode}")["State"]=="Starting"
                mic=wait("Idle","Audio")["Mic"]
                assert mic["Config"]["Source"]==source and mic["Config"]["Echo"]==(mode=="on")
                assert ("系统回声消除 · 已启用" in mic["Meter"]["Direction"])==(mode=="on")
                send("stop");wait("Idle","Idle")
        assert send("mic mic 33 meter --reader=aaudio --aec=on")["State"]=="Error"
        assert send("mic mic 33 sample --aec=on")["State"]=="Error"
        print("PASS four AEC modes, off, unavailable, AAudio and sample guards",flush=True)
        for source,reader in [("mic","aaudio"),("mic","record"),("mic-voice-communication","record"),("mic-unprocessed","record"),("mic-voice-recognition","record")]:
            for mode in ("auto","pc","music"):
                assert send(f"mic {source} 33 meter {wifi} system 12 --reader={reader} --aec={mode}")["State"]=="Starting"
                m=wait("Idle","Audio")["Mic"]
                assert not m["Config"]["Echo"] and m["Config"]["EchoMode"]==mode,m
                assert m["Aec"]["ErleDb"]==15.4 and m["Clock"]["Data"] is not None,m
                assert send("android")["Detail"]=="HoshiLink.android.v1"
                send("stop");wait("Idle","Idle")
        assert send("android bad")["State"]=="Error"
        print("PASS W10 music/PC/auto propagation, AAudio, 4 record modes, metrics and diagnostics")
        resume("wifi")
        print("PASS USB recovery guard, wireless mic routing and cleanup",flush=True)
        drop("malformed")
        send("mic mic 33 meter")
        wait("Idle","Audio");time.sleep(.6)
        h=json.loads(send("health")["Detail"])
        assert send("status")["Mic"]["Meter"]["Frames"]>0
        assert h["written"]>0 and h["malformed"]>=2,h
        assert "badvalue" not in send("export")["Detail"]
        drop("broker.fail");send("start 3")
        assert "80070005" in wait("Failed","Audio")["Camera"]["Detail"]
        send("stop camera");resume("broker.fail");resume("malformed")
        drop("broker.chat");send("start 3");assert wait("Live","Audio")["Camera"]["VideoFrames"]>0
        send("stop");wait("Idle","Idle");resume("broker.chat")
        print("PASS A042 telemetry isolation, log health, broker stage, recovery",flush=True)
        assert send("mic mic-unprocessed 33 meter --reader=aaudio")["State"]=="Error"
        for fallback in (False,True):
            if fallback:drop("aa.fail")
            send("mic mic 33 meter --reader=aaudio")
            active=wait("Idle","Audio")
            m=active["Mic"]["Meter"]
            assert m["Reader"]==("fallback" if fallback else "aaudio"),m
            if not fallback:assert m["CaptureStats"][1]==12
            send("stop");wait("Idle","Idle")
            if fallback:resume("aa.fail")
        print("PASS A043 reader selection, stats, fallback and invalid request")
        usb=send("devices")["Devices"][0]["Id"]
        assert send("cameras "+usb)["Lenses"][0]["Sizes"]==["1280x720","1440x1440"]
        assert send("start 4 "+usb+" 1280x720 120 --orientation=0")["State"]=="Error"
        assert send("start 4 "+usb+" 1280x720 24 --orientation=0 --profile=84")["State"]=="Error"
        assert send("start 4 "+usb+" 1280x720 24 --orientation=0 --profile=13")["State"]=="Starting"
        assert wait("Live","Idle")["Camera"]["Config"]["Camera"]["Fps"]==24
        assert send("status")["Camera"]["Config"]["Camera"]["Profile"]==13
        send("stop camera")
        assert send("start 4 "+usb+" 1440x1440 30 --policy=native")["State"]=="Error"
        assert send("start 4 "+usb+" 1440x1440 24 --policy=native")["State"]=="Starting"
        assert wait("Live","Idle")["Camera"]["Config"]["Camera"]["Policy"]=="native"
        send("stop camera")
        drop("switch.cam")
        for reject in [False,True]:
            if reject:drop("deny.square")
            send("start 4 "+usb+" 1280x720 30 --policy=auto")
            initial=wait("Live","Idle")["Camera"]
            deadline=time.monotonic()+18
            while time.monotonic()<deadline:
                state=send("status")["Camera"]
                if state["State"]=="Live" and state["Attempt"]>=(3 if reject else 2):break
                time.sleep(.12)
            assert state["State"]=="Live" and state["Attempt"]>=(3 if reject else 2),state
            assert state["Generation"]==initial["Generation"] and "1440x1440" in state["Detail"],state
            assert P("square.active").exists()!=reject,state
            send("stop camera")
            resume("deny.square" if reject else "square.active")
        resume("switch.cam")
        print("PASS native selection, auto retarget, telemetry, fallback on capture failure",flush=True)
        assert send("mic mic 33 meter "+usb+" front 800")["State"]=="Starting"
        assert wait("Idle","Audio")["Mic"]["Config"]["Direction"]=="front"
        assert send("voice 1023")["State"]=="Error"
        assert send("voice 1036")["State"]=="Error"
        assert send("voice 1804")["Mic"]["Voice"]==1804
        assert send("voice 812")["Mic"]["Voice"]==812
        send("stop mic")
        print("PASS camera negotiation and combined voice controls",flush=True)
        assert send('start 3 --orientation=90')['State']=='Error'
        transforms=iter(json.loads((root/'contracts/session.json').read_text())['orientations'])
        for order in [('camera','mic'),('mic','camera')]:
            for first in order:
                start['camera']='start 3 --orientation='+next(transforms)
                x=both(order)
                assert send('stop typo')['State']=='Error'
                assert send(start[first])['State']=='Error'
                assert send('stop '+first)['State']=='Idle'
                time.sleep(.4)
                y=wait('Idle','Audio') if first=='camera' else wait('Live','Idle')
                same(x,y,'Mic' if first=='camera' else 'Camera')
                assert len(links())==1
                send('stop');wait('Idle','Idle');assert not links()
                print('PASS',order,'stop',first,flush=True)
        x=both(start)
        for fault,k,other in [('cam.fail','Camera','Mic'),('mic.fail','Mic','Camera'),('frozen','Camera','Mic'),('silent','Mic','Camera')]:
            drop(fault)
            y=wait('Retry','Audio') if k=='Camera' else wait('Live','Retry')
            resume(fault)
            z=wait('Live','Audio')
            assert z[k]['Attempt']>x[k]['Attempt']
            same(x,z,other);x=z
            print('PASS isolated recovery',fault,flush=True)
        before=wait('Live','Audio')
        drop('probe.fail');time.sleep(2.3);resume('probe.fail')
        drop('probe.once');time.sleep(4.2);assert not P('probe.once').exists()
        assert P('power.flag').exists()
        after=wait('Live','Audio')
        for key in ('Mic','Camera'):same(before,after,key)
        print('PASS transient ADB failure and one missing device snapshot without restart')
        drop('unplug')
        wait('Retry','Retry');resume('unplug');wait('Live','Audio')
        drop('revoked');wait('Failed','Failed');resume('revoked');assert not links()
        print('PASS unplug, other device ignored, recovery, revoke',flush=True)
        start['mic']='mic mic-unprocessed 33 auto'
        x=both(start);assert 'Steam Streaming Microphone' in x['Mic']['Detail']
        assert x['Mic']['Meter']['Route']=='steam' and x['Mic']['Config']['Route']=='auto'
        assert x['Mic']['Config']['DeviceId']==x['Camera']['Config']['DeviceId']
        drop('no.steam');wait('Live','Retry')
        y=wait('Live','Audio');same(x,y,'Camera')
        assert 'VB-CABLE' in y['Mic']['Detail']
        assert y['Mic']['Meter']['Route']=='cable' and y['Mic']['Meter']['Peak']==-6
        resume('no.steam');time.sleep(.6)
        assert 'VB-CABLE' in wait('Live','Audio')['Mic']['Detail']
        send('stop mic');wait('Live','Idle')
        assert send('mic mic 24 steam')['State']=='Starting'
        x=wait('Live','Audio');drop('no.steam');wait('Live','Retry')
        time.sleep(2.6)
        assert send('status mic')['State'] in ('Starting','Retry')
        resume('no.steam')
        y=wait('Live','Audio');same(x,y,'Camera')
        assert 'Steam Streaming Microphone' in y['Mic']['Detail']
        print('PASS auto Steam to VB-CABLE, sticky session, manual Steam recovery and camera continuity',flush=True)
        send('stop');wait('Idle','Idle')
        both(start);drop('mic.fail');wait('Live','Retry');send('stop mic');resume('mic.fail')
        time.sleep(2.2);wait('Live','Idle')
        send("stop");wait("Idle","Idle")
        def speaker(state):
            until=time.monotonic()+18
            while time.monotonic()<until:
                r=send('status speaker')
                if r['Speaker']['State']==state:return r
                time.sleep(.08)
            raise AssertionError(r)
        assert send('speaker default 30 60 --solo')['State']=='Starting'
        assert speaker('Playing')['Speaker']['Config']['Solo'] and P('muted.flag').exists()
        send('stop speaker');speaker('Idle');assert not P('muted.flag').exists()
        print("PASS solo mute lifetime and restore")
        assert send('speaker default 30 60')['State']=='Starting'
        speaker('Playing')
        assert send('mic mic 33 listen')['State']=='Error'
        assert send('volume 101')['State']=='Error'
        assert send('volume 0')['State']!='Error'
        speaker('Muted')
        send('volume 100');speaker('Playing')
        for fault in ('switch.output','speaker.fail'):
            drop(fault);speaker('Retry');resume(fault);speaker('Playing')
        start["mic"]="mic mic-unprocessed 33 hoshi"
        live=both(start)
        assert live['Mic']['Meter']['Route']=='hoshi' and live['Mic']['Meter']['Wave']['Data']==[240,2,3,1],live
        print('PASS WaveRT route and monitor in simulated triple session')
        assert live['State']=='Triple'  and live['Speaker']['State']=='Playing'
        send('stop speaker');speaker('Idle')
        time.sleep(.35)
        result=wait('Live','Audio')
        for k in ('Mic','Camera'):same(live,result,k)
        send('stop');wait('Idle','Idle')
        send('mic mic 33 listen');wait('Idle','Audio')
        assert send('speaker default 30 60')['State']=='Error'
        send('stop mic')
        assert send('speaker default 1 60')['State']=='Error'
        assert send('speaker default 30 60')['State']=='Starting'
        speaker('Playing')
        drop('unplug');speaker('Retry');resume('unplug');speaker('Playing')
        drop('revoked');speaker('Failed');resume('revoked')
        print('PASS P04 float transfer, mute, volume, route exclusion both orders, output change, three channels, unplug, revoke',flush=True)
        send('quit');assert host.wait(timeout=10)==0 and not links() and not P("power.flag").exists()
        print('PASS stop during retry, quit, no residual leases',flush=True)
    finally:
        if host.poll() is None:
            try:send('quit');host.wait(timeout=12)
            except Exception:host.kill()
