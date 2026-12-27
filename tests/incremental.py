"""Run the actual acceptance controller on a virtual clock without device access."""
from pathlib import Path
from types import SimpleNamespace
from tempfile import TemporaryDirectory
import sys,json
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'lab'))
import incremental as i

with TemporaryDirectory() as d:
    root=Path(d)
    i.os.environ['LOCALAPPDATA']=d
    log=root/'HoshiLink'/'Logs'/'session.log'
    log.parent.mkdir(parents=True)
    log.write_text('run=abc sample')
    i.exe=Path(__file__)
    i.sp.check_output=lambda *x:b''
    i.now=lambda:t
    i.begin=0
    def sleep(seconds):
        global t
        t+=seconds
    i.time.sleep=sleep
    i.power=lambda:'Asleep' if case=='off' else 'Awake'
    def host(s):
        global a,b,panel
        if s.startswith('start'):b=True
        if s.startswith('mic'):a=True
        if s in ('stop','stop mic'):a=False
        if s in ('stop','stop camera'):b=False
        if s.startswith('panel'):panel=s.endswith('off')
        h=dict(version='0.4.3-a04.3',location='local',run='abc',alive=True,written=int(t)+1,drops=0,errors=0,malformed=0)
        if s in ('health','export'):return dict(Detail=json.dumps(h if s=='health' else dict(report=h,events=[])))
        def channel(state,detail):
            return dict(State=state,Detail=detail,Generation=1,Attempt=1,VideoFrames=int(t*30),Meter=dict(Frames=int(t*48000),Reader="aaudio",CaptureStats=[int(t*100),12,0,0,0,0,0,0,0,128,4096,12],QueueStats=[0]*10+[int(t*100)],PanelAccepted=panel,Route='steam',Silent=0,Skipped=0,Gaps=0,Direction='黑屏请求已接受 · 触摸仍有效' if panel else ''))
        return dict(Camera=channel('Live' if b else 'Idle',f'Camera 3 · frame {int(t)*30} '),
                    Mic=channel('Audio' if a else 'Idle',f' · {t:.1f}s · peak 0'),Speaker=channel('Idle',''))
    i.host=host
    for case in ['camera','panel','awake','off']:
        i.args=SimpleNamespace(case=case)
        i.result=dict(warnings=[],runs=[])
        t=0;a=b=panel=False
        i.main()
        assert not a and not b and not panel and not i.result['warnings']
        assert t>=(600 if case=="camera" else i.duration_for(case))
        print('PASS A043 scripted fixture',case,len(i.result['runs']))
