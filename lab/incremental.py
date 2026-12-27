# SPDX-License-Identifier: Apache-2.0
"""A04.3 isolated incremental checks. No uploads or system setting changes."""
import wave, array, argparse, csv, json, math, os, re, subprocess as sp, time, zipfile
from pathlib import Path
from time import monotonic as now

root=Path(__file__).resolve().parent
dep=root/'Dependencies'
def check(ok,why):
    if not ok: raise ValueError(why)

def grade(rows,seconds):
    check(len(rows)>1 and rows[-1][0]==seconds*48000,'frames')
    d={}
    for i,scale in [(1,1e6),(2,1000)]:
        x=sorted((b[i]-a[i])/scale for a,b in zip(rows,rows[1:]))
        check(x[0]>=0,'clock regression')
        d['device' if i==1 else 'pc']=dict(p99=x[math.ceil(.99*len(x))-1],late=sum(t>=120 for t in x),maximum=x[-1])
    d['ok']=all(v['p99']<40 and not v['late'] for v in d.values())
    return d

def power():
    x=sp.run([dep/'adb.exe','-d','shell','dumpsys power'],capture_output=True,timeout=6)
    m=re.search(rb'mWakefulness=(\w+)',x.stdout)
    return m[1].decode() if m else 'unknown'

def valid(states,awake):
    return bool(states) and all(s in (('Awake',) if awake else ('Dozing','Asleep')) for s in states)

def spectrum(path):
    # Relative energy. Non-overlapping 10 ms windows with a Hann taper.
    with wave.open(str(path)) as w:
        check(w.getparams()[:4]==(2,2,48000,576000),'comparison format')
        pcm=array.array('h',w.readframes(576000))
    out={}
    for f in [100,200,400,800,1600,3200,6400,10000,14000,18000]:
        c=2*math.cos(2*math.pi*f/48000)
        weights=[.5-.5*math.cos(2*math.pi*j/479) for j in range(480)]
        powers=[]
        for left,right in [(0,2),(2,9),(9,12)]:
            total=0
            for i in range(48000*left,48000*right,1920):
                a=b=0
                for j,v in enumerate(weights):a,b=v*pcm[(i+j)*2]/32768+c*a-b,a
                total+=a*a+b*b-c*a*b
            powers.append(round(10*math.log10(max(1e-14,total/((right-left)*25*120**2))),2))
        out[str(f)]=powers
    return out

def lab(mode):
    steam=mode=='steam'
    cmd=['return','steam'] if steam else ['compare-input',mode]
    item=dict(mode=mode)
    result['runs'].append(item)
    old=set((root/'Results').glob('*'))
    print('Steam loop' if steam else 'Input '+mode,flush=True)
    with sp.Popen([dep/'MicLab.exe',*cmd,'--yes'],stdout=sp.DEVNULL if steam else None) as p:
        try:p.wait(timeout=75)
        finally:
            if p.poll() is None:p.kill()
    item['exit']=p.returncode
    folders=sorted(set((root/'Results').glob('*-'+str(p.pid)))-old)
    if not folders:return False
    folder=folders[-1]
    if steam:
        if not (folder/'return.json').exists():return False
        r=json.loads((folder/'return.json').read_bytes())
        item['trace']=r['output']
        if p.returncode==3:result['warnings'].append('timing')
        if 'TAP_RESULT mix PASS' not in item['trace']:result['warnings'].append('mix unavailable or weak')
        return p.returncode in (0,3) and 'TAP_RESULT submit PASS' in item['trace'] and 'waveform=PASS' in item['trace']
    if p.returncode:return False
    start=json.loads((folder/'input.device.json').read_bytes())
    take=json.loads((folder/'input.take.json').read_bytes())
    end=take['end']
    def dev(d):return d.get('device',d.get('route',{}).get('id'))
    item.update(metrics=take['metrics'],spectrum=spectrum(folder/'input.wav'),modeActual=start.get('mode'),
                routeKnown=dev(start) not in (None,0),stable=dev(start)==dev(end),xruns=end.get('xruns'))
    if not item['routeKnown'] or abs(item['metrics']['corr'])>.9999:result['warnings'].append('review channels and route')
    return item['metrics']['usable'] and item['stable'] and not end.get('overflow') and not end.get('xruns')

def host(s):
    p=sp.run([exe,*s.split()],capture_output=True,timeout=25)
    r=json.loads(p.stdout)
    check(r.get('State')!='Error','command '+s)
    return r

def observe(mic,cam,duration,awake=None):
    deadline=now()+35
    first=None
    while True:
        x=host('status')
        a,b=x['Mic'],x['Camera']
        m=a['Meter'] or {}
        row=dict(t=round(now()-begin,2),mic=a['State'],cam=b['State'],
                 audio=m.get('Frames',0),frame=b.get('VideoFrames',0),
                 ids=[[c['Generation'],c['Attempt']] for c in (a,b)],
                 counters=[m.get(k) for k in ('Silent','Skipped','Gaps')],route=m.get('Route'),
                 reader=m.get('Reader'),device=m.get('CaptureStats'),queue=m.get('QueueStats'),guard=m.get('Protected',False),panel=m.get('PanelAccepted',False))
        result['runs'].append(row)
        if awake is not None:
            row['power']=power()
            check(valid([row['power']],awake),'mixed or unknown screen state')
        check('Failed' not in (row['mic'],row['cam']),'worker failed')
        if (row['mic'],row['cam'])!=('Audio' if mic else 'Idle','Live' if cam else 'Idle'):
            check(first is None and now()<deadline,'startup or session interrupted')
            time.sleep(.5)
            continue
        if mic:check(row['route']=='steam','unexpected route')
        if mic:
            if row['reader']=='fallback':raise ValueError('AAudio fallback')
            if row['reader']!='aaudio' or not row['device'] or not row['queue']:
                check(first is None and now()<deadline,'missing telemetry')
                time.sleep(.5)
                continue
            d,q=row['device'],row['queue']
            if d[1]!=12 or d[2]!=0 or d[3] or d[4] or q[9]:result['warnings'].append('capture or delivery')
            if d[11]>=20 or q[8]>=20:result['warnings'].append('P99 bin >=20ms')
        if first is None:first=row
        elif args.case=='panel' and duration==60 and row['t']-first['t']>=9 and not row['panel']:
            raise ValueError('panel not acknowledged')
        else:
            check(first['ids']==row['ids'],'worker restart')
            if cam:check(row['frame']>prev['frame'],'video stalled')
            if mic:
                if row['guard']:result['warnings'].append('burst protection active')
                check(row['audio']>prev['audio'],'audio stalled')
                if first['counters']!=row['counters']:result['warnings'].append('counter delta')
        prev=row
        if row['t']-first['t']>=duration:
            if mic:
                check(row['device'][0]>first['device'][0] and row['queue'][10]>first['queue'][10],'stale counters')
                if (row['queue'][10]-first['queue'][10])<(duration-4)*100:result['warnings'].append('queue stats stale')
            return row
        time.sleep(3)

def first_block(result):
    return next(x['device'][0] for x in result['runs'] if x.get('device'))
def duration_for(case):
    return {'off':1800,'panel':60,'awake':600}[case]

def main():
    case=args.case
    jobs=sp.check_output(['tasklist','/FO','CSV','/NH']).lower()
    check(b'"linkhost.exe"' not in jobs and b'"hoshilink.exe"' not in jobs,'exit tray first')
    if case=='access':
        result['access']=host('access')
        if result['access']['frame']!='00000000':result['warnings'].append('frame access')
        if any(result['access'][k]!='ok' for k in ('local','temp','portable')):result['warnings'].append('log access')
        return
    if case in ('steam','quality'):
        outcomes=[lab(k) for k in (['steam']*20 if case=='steam' else ['record','aaudio'])]
        check(all(outcomes),'inspect individual results')
        return
    check(exe.is_file(),'supply --app')
    x=host('status')
    check(all(x[k]['State']=='Idle' for k in ['Mic','Camera','Speaker']),'busy')
    try:
        time.sleep(.5)
        h=json.loads(host('health')['Detail'])
        result['initial']=h
        check(h['location'] in ('local','temp','portable'),'log target')
        check(h['version']=='0.4.4-a04.4' and h['written']>0,'log startup')
        mic='mic mic 33 steam --reader=aaudio'
        if case=='camera':
            for reverse in [False,True]:
                result['runs'].append(dict(order='camera-first' if reverse else 'mic-first'))
                try:
                    host('start 3' if reverse else mic)
                    one=observe(not reverse,reverse,6,True)
                    host(mic if reverse else 'start 3')
                    both=observe(True,True,300,True)
                    host('stop mic' if reverse else 'stop camera')
                    last=observe(not reverse,reverse,6,True)
                    i=int(reverse)
                    check(one['ids'][i]==both['ids'][i]==last['ids'][i],'survivor restart')
                    host('stop')
                except ValueError as ex:
                    result.setdefault('cameraFailures',[]).append(dict(cameraFirst=reverse,error=str(ex)))
                    host('stop')
            check(not result.get('cameraFailures'),'camera order failure')
        else:
            host(mic)
            if case=='panel':
                observe(True,False,6,True)
                host('panel off')
            last=observe(True,False,duration_for(case),case!='off')
            if case=='panel':
                check(last['panel'],'panel not acknowledged')
                host('panel on')
                final=observe(True,False,15,True)
                check(not final['panel'],'restore acknowledgement')
                if final['counters']!=last['counters']:result['warnings'].append('restore counters')
            if last['device'][0]-first_block(result)<(duration_for(case)-5)*100:
                result['warnings'].append('device stats stale')
    finally:
        try:
            if case=='panel' and host('status')['Mic']['State']=='Audio':
                host('panel on')
                time.sleep(1)
        finally:
            try:
                host('stop')
                data=json.loads(host('export')['Detail'])
                result['diagnostics']=data
                h2=data['report']
                check(h2['run']==h['run'] and h2['written']>h['written'] and h2['alive'],'stale logs')
                directory=(Path(os.environ['LOCALAPPDATA'])/'HoshiLink'/'Logs' if h2['location']=='local'
                           else exe.parent.parent/'Logs' if h2['location']=='portable' else Path(os.environ['TEMP'])/('HoshiLink-'+h2['run']))
                check(('run='+h['run']+' ').encode() in (directory/'session.log').read_bytes(),'log file missing run')
                if h2['errors'] or h2['drops'] or h2['malformed']:result['warnings'].append('diagnostics')
            finally:host('quit')

if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('--case',choices=['steam','quality','access','camera','awake','off','panel'])
    ap.add_argument('--app',type=Path,default=Path('.'))
    ap.add_argument('--confirm',action='store_true')
    ap.add_argument('--selftest',action='store_true')
    args=ap.parse_args()
    if args.selftest:
        rows=[[480*i,i*10000000,i*10000] for i in range(1,101)]
        check(grade(rows,1)['ok'],'positive')
        rows[-1][1]+=190000000
        check(not grade(rows,1)['ok'] and not valid(['Awake','Asleep'],True),'negative')
        print('PASS A043 incremental gates')
        raise SystemExit
    if not args.case or not args.confirm:ap.error('read A043.md first, require --case and --confirm')
    exe=args.app.resolve()/'Dependencies/LinkHost.exe'
    begin=now()
    result=dict(case=args.case,utc=time.strftime('%FT%TZ',time.gmtime()),runs=[],warnings=[],status='FAIL')
    out=root/'Results'/('A043-'+args.case+'-'+str(time.time_ns())+'.zip')
    out.parent.mkdir(exist_ok=True)
    try:
        main()
        result['status']='WARN' if result['warnings'] else 'PASS'
    except Exception as exc:
        result['failure']=str(exc) if type(exc)==ValueError else type(exc).__name__
    finally:
        result['warnings']=sorted(set(result['warnings']))
        with zipfile.ZipFile(out,'x',zipfile.ZIP_DEFLATED) as z:z.writestr('report.json',json.dumps(result,ensure_ascii=False,indent=2))
        print(result['status'],out)
    raise SystemExit({'PASS':0,'WARN':3,'FAIL':1}[result['status']])
