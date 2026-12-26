#!/usr/bin/env python3
import os,sys,time,pathlib
P=pathlib.Path
name=P(sys.argv[0]).name
args=sys.argv[1:]
if name=='adb.exe':
    if args==['devices','-l']:print(P('devices').read_text())
    else:
        assert args[:3]==['-s','FAKE','forward']
        f=P('links')
        if args[3]=='--list':print(f.read_text())
        elif args[3]=='--no-rebind':
            assert 'tcp:31020' not in f.read_text()
            with f.open('a') as w:print('FAKE tcp:31020',args[5],file=w)
            print(31020)
        elif args[3:]==['--remove','tcp:31020']:
            f.write_text(''.join(l for l in f.read_text().splitlines(True) if l.startswith('FAKE tcp:31020 localabstract:scrcpy_')==False))
        else:raise AssertionError()
elif name=='Broker.exe':
    print('ready',flush=True);i=0
    for line in sys.stdin:
        if line.startswith('q'):break
        state=P('mode').read_text()
        if line.startswith('c'):i=0
        elif state!='stall':i+=2
        print(i,int(state=='black'),flush=True)
elif name=='scrcpy-mf.exe':
    assert os.environ['HOSHI_SCID'] in P('links').read_text()
    assert os.environ['HOSHI_FORWARD']=='31020'
    if "HOSHI_MIC" in os.environ:
        assert {"--no-video","--no-window","--no-control","--require-audio","--audio-codec=raw","--audio-output-buffer=5"}<=set(args)
        assert not any("camera" in x for x in args)
        assert os.environ["SDL_AUDIO_DRIVER"]=="wasapi"
        opts=dict(x[2:].split("=",1) for x in args if "=" in x)
        route=os.environ['HOSHI_MIC']
        P("request").write_text("mic "+opts["audio-source"]+" "+opts["audio-buffer"]+" "+route)
        if route=="sample":
            P(os.environ["HOSHI_WAV"]).write_bytes(P("ref.wav").read_bytes())
            print("HLSAVED",flush=True)
        elif P("mode").read_text()=="badmic":print("HLERR format",flush=True)
        else:
            i=0
            while not P("mode").read_text().isnumeric():
                if not i or P("mode").read_text()!="stallmic":
                    i+=12000;print("HLPCM",i,"-60 -90 0 0 0 0 0 48000 2 240",flush=True)
                time.sleep(.05)
    while True:
        mode=P('mode').read_text()
        if mode.isnumeric():sys.exit(int(mode))
        time.sleep(.05)
else:time.sleep(90)
