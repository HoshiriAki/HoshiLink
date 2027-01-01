"""Windows-only scrcpy protocol test. Substitute the device, not the production decoder."""
from pathlib import Path as P
import os,sys,socket,struct,subprocess,tempfile,wave,time
root=P(__file__).resolve().parents[1]
dist=root/'dist'
with tempfile.TemporaryDirectory() as temp,socket.socket() as sock:
    tmp=P(temp)
    # The test double recognizes its own basename.
    adb=tmp/'adb.exe'
    subprocess.run([sys.executable,'-m','ziglang','cc','-target','x86_64-windows-gnu',root/'tests/device.c','-lws2_32','-o',adb],check=True)
    sock.bind(('127.0.0.1',0));sock.listen();sock.settimeout(15)
    target=tmp/'sample.wav'
    env=dict(os.environ,ADB=str(adb),HOSHI_FORWARD=str(sock.getsockname()[1]),HOSHI_SCID='00007777',HOSHI_MIC='sample',HOSHI_WAV=str(target))
    proc=subprocess.Popen([dist/'scrcpy-mf.exe','-s','FAKE','--force-adb-forward','--no-window','--no-video','--no-control','--require-audio','--audio-codec=raw','--audio-source=mic-unprocessed','--audio-buffer=33','--audio-output-buffer=5'],cwd=tmp,env=env,stdin=subprocess.PIPE)
    try:
        conn,_=sock.accept()
        with conn:
            conn.settimeout(10)
            conn.sendall(b'\0'+b'Tablet'.ljust(64,b'\0')+b'\0raw')
            chunk=struct.pack('<hh',-12345,6789)*1024
            for i in range(469):
                conn.sendall(struct.pack('>QI',i*1024*1000000//48000,len(chunk))+chunk)
                time.sleep(.004)
            for _ in range(100):
                if target.exists() and target.stat().st_size==1920044:break
                time.sleep(.05)
            with wave.open(str(target)) as f:
                assert f.getnframes()==480000 and f.readframes(480000)==(chunk*469)[:1920000]
            print('PASS scrcpy loopback 469 packets, 480000 stereo frames',flush=True)
            proc.communicate(b'quit\n',timeout=8)
    finally:
        if proc.poll() is None:proc.kill();proc.wait()

    # Drive the production Host MMF client and the production decoder together.
    relay=subprocess.Popen(['dotnet',root/'lab/UsbTest/bin/Release/net10.0/UsbTest.dll','relay'],
        stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)
    try:
        key=relay.stdout.readline().strip()
        assert key.startswith('Local\\HoshiUSB-'),key
        trace=tempfile.TemporaryFile()
        worker=subprocess.Popen(proc.args,cwd=tmp,env=dict(env,HOSHI_USB=key,HOSHI_MIC='usbmic'),
            stdin=subprocess.PIPE,stdout=trace)
        try:
            conn,_=sock.accept()
            with conn:
                conn.sendall(b'\0'+b'Tablet'.ljust(64,b'\0')+b'\0raw')
                import math
                block=b''.join(struct.pack('<hh',v,v) for v in
                    (int(6000*math.sin(i*math.pi/24)) for i in range(480)))
                clock=time.monotonic()
                for i in range(150):
                    conn.sendall(struct.pack('>QI',i*10000,len(block))+block)
                    if i==20:
                        relay.stdin.write('start\n');relay.stdin.flush()
                    time.sleep(max(0,clock+(i+1)*.01-time.monotonic()))
                report=relay.communicate(timeout=5)[0]
                print(report,flush=True)
                assert relay.returncode==0 and 'PASS W13' in report
                worker.communicate(b'quit\n',timeout=8);trace.seek(0);output=trace.read()
                assert b'HLBOUND usbmic 48000 1' in output and b'HLPCM' in output,output
        finally:
            if worker.poll() is None:worker.kill();worker.wait()
            trace.close()
    finally:
        if relay.poll() is None:relay.kill();relay.wait()

    # Hosted Windows runner has no Steam or VB endpoints. Never feed a real device in CI.
    probe=subprocess.check_output([dist/'scrcpy-mf.exe','--hl-audio-probe'],env=dict(env))
    for key in (b'steam',b'cable'):assert b'HLPAIR '+key+b' 0 0 ' in probe,probe
    print('PASS standalone endpoint probe without device or Host')
    assert b'HLPAIR hoshi 0 0 ' in probe
    for route in ['auto','steam','cable','hoshi','usbmic']:
        env.update(HOSHI_MIC=route)
        proc=subprocess.Popen(proc.args,cwd=tmp,env=env,stdin=subprocess.PIPE,stdout=subprocess.PIPE)
        try:
            conn,_=sock.accept()
            with conn:
                conn.sendall(b'\0'+b'Tablet'.ljust(64,b'\0')+b'\0raw'+struct.pack('>QI',0,len(chunk))+chunk)
                time.sleep(1)
            out,_=proc.communicate(timeout=12)
            assert (b'HLERR WaveRT' if route=='hoshi' else b'HLERR USBIP' if route=='usbmic' else b'HLERR endpoint unavailable') in out and b'HLPCM' not in out,out
            print('PASS missing endpoint, no speaker fallback',route)
        finally:
            if proc.poll() is None:proc.kill();proc.wait()

    import math
    env['HOSHI_MIC']='auto'
    env['SCRCPY_SERVER_PATH']=str(dist/'hl-aaudio')
    env['HOSHI_AA']='1'
    env['PATH']=str(dist)+os.pathsep+os.environ['PATH']
    # Metering can fill a Windows anonymous stdout pipe before the peer
    # finishes sending. Drain immediately, like Host, and use a frame barrier.
    import threading
    proc=subprocess.Popen([root/'work/quality-wire.exe',*proc.args[1:]],cwd=tmp,env=env,stdin=subprocess.PIPE,stdout=subprocess.PIPE)
    lines=[]
    complete=threading.Event()
    def collect():
        for line in proc.stdout:
            lines.append(line)
            if line.startswith(b'HLPCM 196800 '):complete.set()
    reader=threading.Thread(target=collect,daemon=True)
    reader.start()
    try:
        conn,_=sock.accept()
        with conn:
            conn.sendall(b'\0'+b'Tablet'.ljust(64,b'\0')+b'\0raw')
            for i in range(410):
                samples=[round(4096*math.sin(2*math.pi*997*k/48000)) if 24000<=k<120000 else 0 for k in range(i*480,(i+1)*480)]
                chunk=struct.pack('<960h',*(v for x in samples for v in (x,x)))
                conn.sendall(struct.pack('>QI',i*10000,len(chunk))+chunk)
            assert complete.wait(12),lines[-5:]
        proc.stdin.close()
        proc.wait(timeout=12)
        reader.join(timeout=3)
        assert not reader.is_alive()
        out=b''.join(lines)
        assert b'HLQUALITY PASS' in out,out[-800:]
        assert b'HLTEST live peer' in out,out[:500]
        print('PASS A043 scid, forward, AAudio push and live command with USB double')
        print('PASS 997 Hz through RAW socket, production decoder, event FIFO and test sink')
    finally:
        if proc.poll() is None:proc.kill();proc.wait()
