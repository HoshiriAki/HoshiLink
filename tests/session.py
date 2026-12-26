"""Runs a published Linux host over stdin in a throwaway folder. No devices used."""
import os,sys,shutil,tempfile,time,json,subprocess,socket
from pathlib import Path
T=Path(__file__).resolve().parent
with tempfile.TemporaryDirectory() as tmp:
    shutil.copytree(sys.argv[1],tmp,dirs_exist_ok=True)
    os.chdir(tmp)
    for exe in ['adb.exe','Broker.exe','scrcpy-mf.exe','Pattern.exe']:
        shutil.copy(T/'fixture.py',exe);os.chmod(exe,0o755)
    def setfile(name,s):
        Path('tmp').write_text(s);os.replace('tmp',name)
    def send(command):
        print(command,file=proc.stdin,flush=True);return json.loads(proc.stdout.readline())
    def expect(state,timeout=10):
        until=time.monotonic()+timeout
        while time.monotonic()<until:
            r=send('status')
            if r['State']==state:return r
            time.sleep(.12)
        raise AssertionError((state,r))
    def mode(s):setfile('mode',s)
    def device(s):setfile('devices','FAKE '+s+' model:Tablet usb:1\n')
    base='FAKE tcp:101 tcp:202\nOTHER tcp:303 tcp:404\n'
    setfile('links',base);mode('live');device('device')
    proc=subprocess.Popen(['./LinkHost','simulate'],stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)
    try:
        dev=send('devices')['Devices'][0]['Id']
        assert 'FAKE' not in dev
        for s in ['offline','unauthorized']:
            device(s);assert send('start 3')['Detail']==s
        device('device');setfile('devices',Path('devices').read_text()+'OTHER device model:Two\n')
        assert send('start 3')['State']=='Error'
        print('PASS selection, aliases, offline, revoked')
        # Track unrelated listeners and real in-flight streams alongside each fake mapping.
        for order in ('CDS','DSC','SCD'):
            streams={}
            for k in order:
                if k=='C':send('start 3 '+dev);expect('Live')
                else:
                    streams[k]=socket.socketpair()
                    streams[k][0].sendall(k.encode())
                    if k=='D':setfile('links',Path('links').read_text()+'FAKE tcp:801 tcp:802\n')
                    else:setfile('reverse','host-1 localabstract:external tcp:803')
            assert send('start 1 '+dev)['State']=='Error'
            before=Path('links').read_text()
            assert len(before.splitlines())==4
            for k in order:
                if k=='C':
                    assert send('stop')['State']=='Idle'
                else:
                    a,b=streams[k]
                    assert b.recv(1)==k.encode()
                    a.close();b.close()
                    if k=='D':setfile('links',Path('links').read_text().replace('FAKE tcp:801 tcp:802\n',''))
                    else:setfile('reverse','')
                for j in order[order.index(k)+1:]:
                    if j=='C':
                        assert send('status')['State']=='Live'
                        assert 'tcp:31020' in Path('links').read_text()
                    else:
                        assert ('tcp:801' in Path('links').read_text() if j=='D' else Path('reverse').read_text()=='host-1 localabstract:external tcp:803')
                        a,b=streams[j];b.sendall(b'x');assert a.recv(1)==b'x'
                assert Path('links').read_text().startswith(base)
            assert Path('links').read_text()==base and not Path('reverse').read_text()
            print('PASS',order,'stop in order, other endpoints survive')
            setfile('links',base)
        for order in ('CDS','DSC','SCD'):
            streams={}
            for k in order:
                if k=='C':send('start 3 '+dev);expect('Live')
                else:
                    streams[k]=socket.socketpair()
                    streams[k][0].sendall(k.encode())
                    if k=='D':setfile('links',Path('links').read_text()+'FAKE tcp:801 tcp:802\n')
                    else:setfile('reverse','host-1 localabstract:external tcp:803')
            before=Path('links').read_text()
            assert send('stop')['State']=='Idle'
            assert Path('links').read_text()==base+'FAKE tcp:801 tcp:802\n'
            assert Path('reverse').read_text()=='host-1 localabstract:external tcp:803'
            for k,(a,b) in streams.items():
                assert b.recv(1)==k.encode();b.sendall(b'x');assert a.recv(1)==b'x';a.close();b.close()
            print('PASS',order,'forward',len(before.splitlines()),'-> 3, reverse unchanged, two socketpairs alive')
            setfile('links',base)
        device('device');send('start 1');expect('Live');mode('black');expect('Dark');mode('stall');expect('Retry');mode('live');expect('Live')
        device('unauthorized');assert expect('Failed')['Detail'].startswith('unauthorized')
        print('PASS dark frames, stale sequence, recovery, permission revoked')
        device('device')
        for code,final in [('0','Idle'),('1','Failed'),('2','Retry'),('17','Retry')]:
            mode(code);assert send('start 3')['State']!='Error';expect(final);send('stop')
            assert Path('links').read_text()==base
            print('PASS exit',code,final)
        mode('live');send('start 3');expect('Live')
        setfile('devices','OTHER device model:Two\n');expect('Retry');device('device');expect('Live')
        setfile('links',base+'FAKE tcp:31020 localabstract:replacement\n')
        send('stop');assert 'replacement' in Path('links').read_text()
        print('PASS unplug, same device restore, replacement preserved')
        setfile('links',base);send('start 3');expect('Live')
        setfile('links','');setfile('devices','FAKE offline\n');expect('Retry');device('device');expect('Live')
        send('stop');assert Path('links').read_text()==''
        print('PASS simulated ADB table reset, offline and restore')
        send('start pattern');expect('Pattern');send('quit');assert proc.wait(timeout=6)==0
        print('PASS pattern lifecycle, quit')
    finally:
        if proc.poll() is None:
            try:send('quit');proc.wait(timeout=4)
            except Exception:proc.kill()
