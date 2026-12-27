# SPDX-License-Identifier: Apache-2.0
"""A04.2 isolated incremental checks. No uploads or system setting changes."""
import argparse, csv, json, math, os, re, subprocess as sp, time, zipfile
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

def lab(mode):
    cmd=['return','steam'] if mode=='steam' else ['clock',mode,'mic','60']
    states=[] if mode=='steam' else [power()]
    if states:check(valid(states,False),'need screen off')
    item=dict(mode=mode,power=states)
    result['runs'].append(item)
    old=set((root/'Results').glob('*'))
    with sp.Popen([dep/'MicLab.exe',*cmd,'--yes'],stdout=sp.DEVNULL,stderr=sp.DEVNULL) as p:
        try:
            end=now()+110
            while p.poll() is None:
                check(now()<end,'lab timeout')
                if states:states.append(power())
                try:p.wait(timeout=3)
                except sp.TimeoutExpired:pass
        finally:
            if p.poll() is None:p.kill()
    item['exit']=p.returncode
    folders=sorted(set((root/'Results').glob('*-'+str(p.pid)))-old)
    if not folders:return False
    folder=folders[-1]
    for name in ['return','clock.device','clock.take','clock.timing','error']:
        f=folder/(name+'.json')
        if f.exists():item[name]=json.loads(f.read_bytes())
    if mode=='steam':
        return p.returncode==0 and item.get('return',{}).get('code')==0
    if p.returncode or 'clock.take' not in item:return False
    with (folder/'clock.csv').open(encoding='utf-8-sig') as f:
        rows=[list(map(int,r)) for r in list(csv.reader(f))[1:]]
    item['delivery']=grade(rows,60)
    tail=item['clock.take']['end']
    head=item['clock.device']
    clock=tail.get('clock',{})
    device_ok=(not head.get('silenced') and not tail.get('silenced') and
               head.get('route',{}).get('id')==tail.get('route',{}).get('id') and
               clock.get('offBlocks')==clock.get('blocks') and not clock.get('positionBackwards'))
    return (device_ok and valid(states,False) and item['delivery']['ok'] and not tail.get('overflow')
            and (mode!='aaudio' or tail.get('xruns')==0))

def host(s):
    p=sp.run([exe,*s.split()],capture_output=True,timeout=25)
    r=json.loads(p.stdout)
    check(r['State']!='Error','command '+s)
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
                 guard=m.get('Protected',False),panel=m.get('PanelAccepted',False))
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
        if first is None:first=row
        elif args.case=='panel' and row['t']-first['t']>=9 and not row['panel']:
            raise ValueError('panel not acknowledged')
        else:
            check(first['ids']==row['ids'],'worker restart')
            if cam:check(row['frame']>prev['frame'],'video stalled')
            if mic:
                if row['guard']:result['warnings'].append('burst protection active')
                check(row['audio']>prev['audio'],'audio stalled')
                if first['counters']!=row['counters']:result['warnings'].append('counter delta')
        prev=row
        if row['t']-first['t']>=duration:return row
        time.sleep(3)

def main():
    case=args.case
    jobs=sp.check_output(['tasklist','/FO','CSV','/NH']).lower()
    check(b'"linkhost.exe"' not in jobs and b'"hoshilink.exe"' not in jobs,'exit tray first')
    if case in ('steam','screen'):
        outcomes=[lab(k) for k in (['steam']*5 if case=='steam' else ['compact','aaudio'])]
        check(all(outcomes),'inspect individual results')
        return
    check(exe.is_file(),'supply --app')
    x=host('status')
    check(all(x[k]['State']=='Idle' for k in ['Mic','Camera','Speaker']),'busy')
    try:
        time.sleep(.5)
        h=json.loads(host('health')['Detail'])
        result['initial']=h
        check(h['location'] in ('local','temp'),'log target')
        check(h['version']=='0.4.2-a04.2.1' and h['written']>0,'log startup')
        mic='mic mic 33 steam'
        if case=='camera':
            for reverse in [False,True]:
                result['runs'].append(dict(order='camera-first' if reverse else 'mic-first'))
                try:
                    host('start 3' if reverse else mic)
                    one=observe(not reverse,reverse,6,True)
                    host(mic if reverse else 'start 3')
                    both=observe(True,True,60,True)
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
            last=observe(True,False,600,case!='off')
            if case=='panel':check(last['panel'],'panel not acknowledged')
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
                           else Path(os.environ['TEMP'])/('HoshiLink-'+h2['run']))
                check(('run='+h['run']+' ').encode() in (directory/'session.log').read_bytes(),'log file missing run')
                if h2['errors'] or h2['drops'] or h2['malformed']:result['warnings'].append('diagnostics')
            finally:host('quit')

if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('--case',choices=['steam','screen','camera','awake','off','panel'])
    ap.add_argument('--app',type=Path,default=Path('.'))
    ap.add_argument('--confirm',action='store_true')
    ap.add_argument('--selftest',action='store_true')
    args=ap.parse_args()
    if args.selftest:
        rows=[[480*i,i*10000000,i*10000] for i in range(1,101)]
        check(grade(rows,1)['ok'],'positive')
        rows[-1][1]+=190000000
        check(not grade(rows,1)['ok'] and not valid(['Awake','Asleep'],True),'negative')
        print('PASS A042 incremental gates')
        raise SystemExit
    if not args.case or not args.confirm:ap.error('read A042.md first, require --case and --confirm')
    exe=args.app.resolve()/'Dependencies/LinkHost.exe'
    begin=now()
    result=dict(case=args.case,utc=time.strftime('%FT%TZ',time.gmtime()),runs=[],warnings=[],status='FAIL')
    out=root/'Results'/('A042-'+args.case+'-'+str(time.time_ns())+'.zip')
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
