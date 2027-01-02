"""W13 #46 desktop acceptance. No raw audio, ADB identifiers or free-form logs in the ZIP."""
import argparse, json, os, platform, subprocess as sp, sys, time, uuid, zipfile
from pathlib import Path
import numpy as np

RATE=48000
BUILD="e98be27cf4b00077a7e266c4be0d013686cf0911"
STATES={"Mic":"Audio","Camera":"Live","Speaker":"Playing"}
class Gate(Exception): pass

def require(ok,label):
    if not ok: raise Gate(label)

def ps(script):
    cmd="[Console]::OutputEncoding=[Text.UTF8Encoding]::new();$ErrorActionPreference='Stop';"+script
    return sp.run(["powershell.exe","-NoProfile","-NonInteractive","-Command",cmd],
                  capture_output=True,timeout=35,check=True).stdout.decode("utf8").strip()

def endpoints():
    # A localized friendly name alone is insufficient. Match the parent container first.
    return json.loads(ps(r"""
    $dev=@(Get-PnpDevice -PresentOnly | Where-Object InstanceId -eq 'USB\VID_FFFE&PID_4813\HOSHIW13MIC01')
    $names=@()
    if ($dev.Count -eq 1 -and $dev[0].Status -eq 'OK') {
      $key='DEVPKEY_Device_ContainerId'
      $cid=(Get-PnpDeviceProperty -InstanceId $dev[0].InstanceId -KeyName $key).Data
      if ($cid -and $cid -ne [guid]::Empty) {
        $names=@(Get-PnpDevice -Class AudioEndpoint -PresentOnly | Where-Object {
          $_.Status -eq 'OK' -and $_.InstanceId -like 'SWD\MMDEVAPI\{0.0.1.*' -and
          (Get-PnpDeviceProperty -InstanceId $_.InstanceId -KeyName $key).Data -eq $cid
        } | ForEach-Object FriendlyName)
      }
    }
    @{count=$dev.Count;names=$names}|ConvertTo-Json -Compress
    """))

def marker():
    t=np.arange(4800)/RATE
    return (.04*np.hanning(len(t))*np.sin(2*np.pi*(500*t+15000*t*t))).astype('float32')

def estimate(x,ref):
    # Normalized, linear cross-correlation. Exclude low-energy or ambiguous peaks.
    n=1<<(len(x)+len(ref)-1).bit_length()
    y=np.fft.irfft(np.fft.rfft(x,n)*np.fft.rfft(ref[::-1],n),n)[len(ref)-1:len(x)]
    p=np.r_[0.,np.cumsum(x.astype('float64')**2)]
    score=np.abs(y)/np.sqrt(np.maximum(1e-10,(p[len(ref):]-p[:-len(ref)])*np.dot(ref,ref)))
    i=int(score.argmax()); peak=float(score[i])
    score[max(0,i-480):i+481]=0
    return (i,peak) if peak>.23 and peak>1.25*score.max() else (None,peak)

def select_input(devices,api,name):
    ids=[i for i,d in enumerate(devices) if d['hostapi']==api and d['max_input_channels'] and d['name']==name]
    require(len(ids)==1,"WASAPI_INPUT_AMBIGUOUS_OR_MISSING")
    return ids[0]

def snapshot(s,elapsed):
    m,c,p=s["Mic"],s["Camera"],s["Speaker"]
    v=m.get("Meter") or {}
    def data(a):return (a or {}).get("Data")
    return dict(t=round(elapsed,3),states=[s[k]["State"] for k in STATES],
        generation=[s[k]["Generation"] for k in STATES],attempts=[s[k]["Attempt"] for k in STATES],
        route=v.get("Route"),reader=v.get("Reader"),frames=v.get("Frames"),video=c.get("VideoFrames"),
        silent=v.get("Silent"),skipped=v.get("Skipped"),usb=data(v.get("Wave")),
        speaker=data(p.get("Clock")),aec=m.get("Aec"),micClock=data(m.get("Clock")))

def judge(rows,triple,reader):
    problems=[]
    if len(rows)<3:return ["INSUFFICIENT_SAMPLES"]
    for r in rows:
        if r["states"][0]!="Audio" or r['route']!='usbmic' or r['reader']!=reader:problems.append("MIC_ROUTE")
        if triple and r['states'][1:]!=['Live','Playing']:problems.append('TRIPLE_STATE')
        if r['generation']!=rows[0]['generation'] or r['attempts']!=rows[0]['attempts']:problems.append('SESSION_RESTART')
        if not r['usb'] or r['usb'][3]!=1:problems.append('NO_CAPTURE_READER')
    for key in ['frames']+(['video'] if triple else []):
        if any((b[key] or 0)<=(a[key] or 0) for a,b in zip(rows,rows[1:])):problems.append(key.upper()+'_STALL')
    if triple:
        played=[r['speaker'][2] for r in rows if r['speaker'] and len(r['speaker'])>=3 and r['speaker'][2]>=0]
        reports=[r['speaker'] for r in rows if r['speaker'] and len(r['speaker'])>=10]
        if len(reports)>=2 and reports[-1][6:10]!=reports[0][6:10]:problems.append('SPEAKER_DISCONTINUITY')
        if len(played)<2 or played[-1]<=played[0]:problems.append("NO_PLAYBACK_PROGRESS")
    for k in ['silent','skipped']:
        if (rows[-1][k] or 0)>(rows[0][k] or 0):problems.append(k.upper())
    if rows[0]['usb'] and rows[-1]['usb'] and rows[0]['usb'][1:3]!=rows[-1]['usb'][1:3]:problems.append('USB_SILENCE_OR_LATE')
    return sorted(set(problems))

class Session:
    def __init__(self,args,report):
        self.args=args;self.report=report;self.root=args.root.resolve()/'Dependencies'
        self.proc=None;self.owned={};self.epoch=time.monotonic()
    def call(self,*args):
        require(self.proc.poll() is None,'HOST_EXIT')
        out=sp.run([self.root/'LinkHost.exe',*args],cwd=self.root,capture_output=True,timeout=24)
        require(out.stdout,'HOST_NO_REPLY')
        s=json.loads(out.stdout)
        require(self.proc.poll() is None,'HOST_REPLACED')
        return s
    def sample(self):
        s=self.call('status')
        row=snapshot(s,time.monotonic()-self.epoch)
        self.report['samples'].append(row)
        return row
    def begin(self,key,*args):
        s=self.call(*args)
        require(s['State'] not in ('Error','Failed') and s[key]['Config'] and
                s[key]['Config']['DeviceId']==self.alias,'START_'+key)
        self.owned[key]=s[key]['Generation']
    def wait(self,keys,limit=45):
        end=time.monotonic()+limit
        while time.monotonic()<end:
            r=self.sample()
            if all(r['states'][i]==STATES[k] for i,k in enumerate(STATES) if k in keys):return
            for i,k in enumerate(STATES):
                if k in keys and r['states'][i]=='Failed':raise Gate(k+'_FAILED')
            time.sleep(1)
        raise Gate('START_TIMEOUT')
    def start(self):
        require(sys.platform=='win32' and sys.getwindowsversion().build>=22000,'WINDOWS_11_REQUIRED')
        import ctypes
        require(ps("(Get-CimInstance Win32_OperatingSystem).ProductType")=='1','WINDOWS_CLIENT_REQUIRED')
        require(not ctypes.windll.shell32.IsUserAnAdmin(),'USE_STANDARD_DESKTOP')
        require((self.root/'LinkHost.exe').exists(),'MISSING_HOST')
        require(ps("if(Get-Process LinkHost,HoshiLink -ErrorAction SilentlyContinue){'busy'}else{'free'}")=='free','EXIT_HOSHILINK_FIRST')
        version=ps("([Diagnostics.FileVersionInfo]::GetVersionInfo('"+str(self.root/'LinkHost.dll').replace("'","''")+"')).ProductVersion")
        require(version.startswith('0.5.0-w13'),'WRONG_BUILD')
        self.report['buildVerified']=BUILD in version
        require(self.report['buildVerified'] or self.args.allow_version_only,'VERIFY_BUILD_46')
        require(endpoints()['count']==0,'EXISTING_USB_DEVICE')
        self.proc=sp.Popen([self.root/'LinkHost.exe','serve'],cwd=self.root,stdout=sp.DEVNULL,stderr=sp.DEVNULL,stdin=sp.DEVNULL)
        time.sleep(1)
        s=self.call('devices')
        devices=[d for d in s['Devices'] if d['State']=='device' and d['Model'].replace('_','-')=='SM-X820' and d['Id'].startswith(self.args.transport+'-')]
        require(len(devices)==1,'EXPECTED_ONE_MATCHING_SM_X820')
        self.alias=devices[0]['Id']
        self.begin('Mic','mic','mic','33','usbmic',self.alias,'system','12','--reader='+self.args.reader,'--aec='+self.args.aec)
        self.wait(['Mic'])
        for _ in range(4):
            e=endpoints()
            if e['count']==1 and len(e['names'])==1:return e['names'][0]
            time.sleep(2)
        raise Gate('CHECK_USB_DEVICE_CONTAINER')
    def close(self):
        if self.proc is None:return
        if self.proc.poll() is not None:
            self.report['cleanup']='HOST_EXITED_CHECK_REQUIRED';return
        for k,g in reversed(self.owned.items()):
            s=self.call('status')
            require(s[k]['Generation']==g,'OWNER_CHANGED')
            self.call('stop',k.lower())
        s=self.call('status')
        require(all(s[k]['State'] in ('Idle','Failed') for k in STATES),'OTHER_SESSION_ACTIVE')
        self.call('quit')
        self.proc.wait(timeout=18)
        for _ in range(4):
            if endpoints()['count']==0:
                self.report['cleanup']='DEVICE_REMOVED';return
            time.sleep(2)
        raise Gate('USB_DEVICE_REMAINS')

def run_audio(s,name):
    import sounddevice as sd
    import psutil
    from collections import deque
    a=s.args;report=s.report
    devices=sd.query_devices()
    api=next(i for i,x in enumerate(sd.query_hostapis()) if x['name']=='Windows WASAPI')
    src=select_input(devices,api,name)
    dst=sd.query_hostapis(api)['default_output_device']
    require(dst>=0 and devices[dst]['max_output_channels']>=2,'DEFAULT_STEREO_OUTPUT_REQUIRED')
    samples=deque(maxlen=8000)
    collecting=False
    capture={'frames':0,'errors':0,'clipped':0,'active':0,'peak':0.,'energy':0.}
    def audio(data,n,stamp,status):
        x=data[:,0].copy()
        if collecting:samples.append((time.perf_counter(),x))
        peak=float(np.max(np.abs(x)))
        capture['frames']+=n;capture['errors']+=int(bool(status))
        capture['peak']=max(capture['peak'],peak)
        capture['clipped']+=int(np.count_nonzero(np.abs(x)>=.9999))
        capture['energy']+=float(x@x)
        if peak>.0003:capture['active']+=n
    ref=marker()
    output={'at':None,'errors':0,'offset':len(ref)}
    def render(data,n,stamp,status):
        data.fill(0);output['errors']+=int(bool(status))
        pos=output['offset']
        if pos<len(ref):
            if pos==0:output['at']=time.perf_counter()
            size=min(len(ref)-pos,n)
            data[:size,:]=ref[pos:pos+size,None]
            output['offset']=pos+size
    host=psutil.Process(s.proc.pid)
    def cpu():
        total=0.;rss=0
        for p in [host,*host.children(recursive=True)]:
            try:
                info=p.cpu_times();total+=info.user+info.system;rss+=p.memory_info().rss
            except psutil.NoSuchProcess:pass
        return total,rss
    def phase(label,seconds,triple):
        print(label,seconds,'s',flush=True)
        rows=[];metrics={'rows':len(report['samples'])};report[label]=metrics
        start=dict(capture);base,_=cpu();origin=time.monotonic()
        while time.monotonic()-origin<seconds:
            rows.append(s.sample());time.sleep(1)
        duration=time.monotonic()-origin
        end,rss=cpu()
        issues=judge(rows,triple,a.reader)
        frames=capture['frames']-start['frames']
        metrics.update(duration=round(duration,3),frames=frames,
            activeFrames=capture['active']-start['active'],xruns=capture['errors']-start['errors'],
            clips=capture['clipped']-start['clipped'],issues=issues,
            rmsDbfs=round(10*np.log10(max(1e-12,(capture['energy']-start['energy'])/max(1,frames))),2),
            processCpuCores=round((end-base)/duration,3) if end>=base else None,rssMiB=round(rss/1048576,1))
        if not .94<=frames/(duration*RATE)<=1.06:issues.append('CAPTURE_RATE')
        if not metrics['activeFrames']:issues.append('NO_SIGNAL')
        if metrics['xruns'] or metrics['clips']:issues.append('XRUN_OR_CLIP')
    with sd.InputStream(device=src,channels=1,dtype='float32',samplerate=RATE,callback=audio,latency='low'):
        print('请在平板前正常说话，随后保持镜头前有运动。',flush=True)
        time.sleep(2);phase('mic',10,False)
        with sd.OutputStream(device=dst,channels=2,dtype='float32',samplerate=RATE,callback=render,latency='low'):
            s.begin('Speaker','speaker','default','30','20',s.alias)
            s.wait(['Mic','Speaker'])
            s.begin('Camera','start',a.camera,s.alias)
            s.wait(list(STATES))
            try:
                probe=sp.run([s.root/'Probe.exe'],cwd=s.root,capture_output=True,timeout=35)
                report['mfExit']=probe.returncode
            except sp.TimeoutExpired:report['mfExit']='TIMEOUT'
            time.sleep(2)
            phase('triple',a.seconds,True)
            if a.chirp:
                report['markers']=[]
                for _ in range(3):
                    samples.clear();collecting=True;output.update(at=None,offset=0);time.sleep(1.7);collecting=False
                    parts=list(samples);at=output['at']
                    require(parts and at is not None,'NO_MARKER_IO')
                    wave=np.concatenate([x for _,x in parts])
                    require(len(wave)>len(ref),'SHORT_CAPTURE')
                    idx,score=estimate(wave,ref)
                    lag=None
                    if idx is not None:
                        for stamp,x in parts:
                            if idx<len(x):
                                lag=round(1000*(stamp-at-(len(x)-idx)/RATE),2);break
                            idx-=len(x)
                    report['markers'].append(dict(callbackRoundTripMs=lag,correlation=round(score,3)))
            if a.reconnect:
                print('现在请在平板关闭无线调试，约 5 秒后重新打开。',flush=True)
                before=s.sample();deadline=time.monotonic()+70;lost=None
                report['reconnect']='NO_LOSS_OBSERVED'
                while time.monotonic()<deadline:
                    r=s.sample()
                    if lost is None and (r['states']!=list(STATES.values()) or r['attempts']!=before['attempts']):
                        lost=time.monotonic();report['reconnect']='NOT_RECOVERED'
                        report['activeAtLoss']=capture['active']
                        report['lostChannels']=[k for i,k in enumerate(STATES) if r['states'][i]!=STATES[k] or r['attempts'][i]!=before['attempts'][i]]
                    if lost and r['states']==list(STATES.values()) and r['attempts']!=before['attempts']:
                        report['recoverySeconds']=round(time.monotonic()-lost,3)
                        time.sleep(2);phase('afterReconnect',10,True)
                        if (not report['afterReconnect']['issues'] and r['generation']==before['generation']
                            and all(x>y for x,y in zip(r['attempts'],before['attempts']))):
                            report['reconnect']='RECOVERED'
                        break
                    time.sleep(.7)
            report['outputErrors']=output['errors']
            report['inputTotals']=capture.copy()
            samples.clear()

def main():
    p=argparse.ArgumentParser()
    p.add_argument('--root',type=Path,default=Path(os.getenv('ProgramFiles','C:/Program Files'))/'HoshiLink')
    p.add_argument('--transport',choices=['USB','WiFi'],default='USB')
    p.add_argument('--camera',choices=['3','1'],default='3')
    p.add_argument('--reader',choices=['record','aaudio'],default='aaudio')
    p.add_argument('--aec',choices=['off','auto','pc','music'],default='off')
    p.add_argument('--seconds',type=int,default=90)
    p.add_argument('--chirp',action='store_true')
    p.add_argument('--reconnect',action='store_true')
    p.add_argument('--allow-version-only',action='store_true')
    p.add_argument('--run',action='store_true')
    a=p.parse_args()
    if not a.run or not 10<=a.seconds<=3600 or (a.reconnect and a.transport!='WiFi') or (a.chirp and a.aec!='off'):
        p.error('Require --run, 10..3600 seconds, WiFi for reconnect and AEC off for chirp')
    r=dict(target=BUILD,osBuild=platform.version(),options={k:v for k,v in vars(a).items() if k!='root'},
           samples=[],result='INCOMPLETE')
    s=Session(a,r)
    try:
        name=s.start()
        run_audio(s,name)
        issues=r['mic']['issues']+r['triple']['issues']
        if r['mfExit']!=0 or r['outputErrors']:issues.append('MF_OR_OUTPUT')
        if a.reconnect and r.get('reconnect')!='RECOVERED':issues.append('RECONNECT')
        if a.chirp and any(not 0<(m['callbackRoundTripMs'] or 0)<1500 for m in r['markers']):issues.append('MARKER_INCONCLUSIVE')
        if not r['buildVerified']:issues.append('UNVERIFIED_REVISION')
        r['issues']=sorted(set(issues));r['result']='REVIEW' if issues else 'SCENARIO_PASS'
    except (Exception,KeyboardInterrupt) as e:
        print('Local diagnostic:',e,file=sys.stderr)
        r['error']=str(e) if isinstance(e,Gate) else type(e).__name__
    finally:
        try:s.close()
        except Exception as e:
            r['cleanup']=str(e) if isinstance(e,Gate) else type(e).__name__
        if r.get('cleanup')!='DEVICE_REMOVED':r['result']='INCOMPLETE'
        out=Path('U10-'+a.transport+'-'+uuid.uuid4().hex[:10]+'.zip')
        with zipfile.ZipFile(out,'x',zipfile.ZIP_DEFLATED) as z:
            z.writestr('diagnostics.json',json.dumps(r,ensure_ascii=False,indent=2,allow_nan=False))
        print(r['result'],out.resolve())
    return 0 if r['result']=='SCENARIO_PASS' else 1

if __name__=='__main__':sys.exit(main())
