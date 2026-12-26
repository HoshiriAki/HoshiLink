"""Windows-only scrcpy protocol test. Substitute the device, not the production decoder."""
from pathlib import Path as P
import os,sys,socket,struct,subprocess,tempfile,wave,time
root=P(__file__).resolve().parents[1]
dist=root/'dist'
with tempfile.TemporaryDirectory() as temp,socket.socket() as sock:
    tmp=P(temp)
    # The test double recognizes its own basename.
    adb=tmp/'adb.exe'
    subprocess.run([sys.executable,'-m','ziglang','cc','-target','x86_64-windows-gnu',root/'tests/device.c','-o',adb],check=True)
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

    # A dummy SDL driver has no matching endpoints. The production client must not
    # substitute its default output even if a playback device exists.
    probe=subprocess.check_output([dist/'scrcpy-mf.exe','--hl-audio-probe'],env=dict(env,SDL_AUDIO_DRIVER='dummy'))
    for key in (b'steam',b'cable'):assert b'HLPAIR '+key+b' 0 0 ' in probe,probe
    print('PASS standalone endpoint probe without device or Host')
    for route in ['auto','steam','cable']:
        env.update(HOSHI_MIC=route,SDL_AUDIO_DRIVER='dummy')
        proc=subprocess.Popen(proc.args,cwd=tmp,env=env,stdin=subprocess.PIPE,stdout=subprocess.PIPE)
        try:
            conn,_=sock.accept()
            with conn:
                conn.sendall(b'\0'+b'Tablet'.ljust(64,b'\0')+b'\0raw'+struct.pack('>QI',0,len(chunk))+chunk)
                time.sleep(1)
            out,_=proc.communicate(timeout=12)
            assert b'HLERR endpoint unavailable' in out and b'HLPCM' not in out,out
            print('PASS missing endpoint, no speaker fallback',route)
        finally:
            if proc.poll() is None:proc.kill();proc.wait()
