"""Compile production PCM helpers, verify every sample and exercise the actual supervisor."""
import json,os,shutil,subprocess,sys,tempfile,time,wave,struct
from pathlib import Path as P
T=P(__file__).resolve().parent
with tempfile.TemporaryDirectory() as tmp:
    shutil.copytree(sys.argv[1],tmp,dirs_exist_ok=True)
    os.chdir(tmp)
    os.environ['XDG_DATA_HOME']=tmp
    subprocess.run(['gcc','-O2','-I',T.parent/'native',T/'pcm.c','-lm','-o','pcm'],check=True)
    with open('ref.wav','wb') as f:subprocess.run(['./pcm'],stdout=f,check=True)
    with wave.open('ref.wav') as w:
        assert (w.getframerate(),w.getnchannels(),w.getsampwidth(),w.getnframes())==(48000,2,2,480000)
        data=w.readframes(480000)
        for i,(l,r) in enumerate(struct.iter_unpack('<hh',data)):
            assert l==(0 if i<96000 else 16384) and r==i%65536-32768
    a=json.loads(subprocess.check_output(['./LinkHost','analyze','ref.wav']))
    assert not a['IdenticalChannels'] and a['Left']['First2sDbFS']==-120 and a['Left']['Last8sDbFS']==-6.02
    assert a['Right']['FullScaleSamples']==15
    P('bad.wav').write_bytes(data)
    assert subprocess.run(['./LinkHost','analyze','bad.wav'],stderr=subprocess.DEVNULL).returncode==2
    print('PASS 480000 stereo frames, WAV, dBFS, gaps, clipping, invalid file')
    for name in ['adb.exe','scrcpy-mf.exe']:
        shutil.copy(T/'fixture.py',name);os.chmod(name,0o755)
    base='FAKE tcp:101 tcp:202\n'
    P('links').write_text(base);P('devices').write_text('FAKE device model:Test\n')
    P('mode').write_text('live')
    proc=subprocess.Popen(['./LinkHost','simulate'],stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)
    def send(s):
        print(s,file=proc.stdin,flush=True);return json.loads(proc.stdout.readline())
    def expect(state,limit=10):
        until=time.monotonic()+limit
        while time.monotonic()<until:
            result=send('status')
            if result['State']==state:return result['Detail']
            time.sleep(.04)
        raise AssertionError((state,result))
    try:
        spec=json.loads((T.parent/'contracts/session.json').read_text())
        for s in ['mic output 24 meter','mic mic 11 listen','mic mic 24 spy','mic','mic mic 24 listen fake']:
            assert send(s)['State']=='Error'
        print('PASS reject 5 invalid requests')
        for src in spec['sources']:
            for ms in spec['buffers']:
                for route in ['auto',*[x['id'] for x in json.loads((T.parent/'contracts/backends.json').read_text())],*spec['routes']]:
                    cmd=f'mic {src} {ms} {route}'
                    assert send(cmd)['State']=='Starting'
                    if route=='sample':
                        assert expect('Idle').startswith('Saved ')
                    else:
                        detail=expect('Audio');assert 'peak -6.0' in detail and src in detail
                        assert ('output 48000Hz' in detail)==(route in ('auto','steam','listen','cable'))
                        assert send(cmd)['State']=='Error'
                    assert send('stop')['State']=='Idle' and P('links').read_text()==base
                    assert P('request').read_text()==cmd
        print('PASS 96 generated configurations, no camera binary or Broker, clean leases')
        for mode,target in [('stallmic','Retry'),('badmic','Failed'),('2','Retry')]:
            P('mode').write_text(mode);send('mic mic 24 listen');expect(target)
            send('stop');assert P('links').read_text()==base
        P('mode').write_text('live');send('mic mic 24 meter');expect('Audio')
        P('devices').write_text('FAKE unauthorized\n');assert expect('Failed')=='unauthorized'
        assert P('links').read_text()==base
        print('PASS stalled PCM, invalid format, exit 2, cancellation, revoke')
        send('quit');assert proc.wait(timeout=5)==0
    finally:
        if proc.poll()==None:proc.kill()
