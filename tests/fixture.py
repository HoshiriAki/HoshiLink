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
    while True:
        mode=P('mode').read_text()
        if mode.isnumeric():sys.exit(int(mode))
        time.sleep(.05)
else:time.sleep(90)
