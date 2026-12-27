using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Security.Cryptography;

record Mic(string Source,int Buffer,string Route,string Direction,string Reader);
sealed partial class Session {
    bool legacyCapture,nativeFailed;
    volatile int voice=12;
    public void SetVoice(int value)=>voice=value;
    async Task<string> Microphone(Mic mic,string serial,CancellationToken token){
        var access=await Access(serial);
        if(access!="device")return access;
        string file="";
        if(mic.Route=="sample"){
            var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HoshiLink","Samples");
            Directory.CreateDirectory(folder);
            file=Path.Combine(folder,$"{mic.Source}-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.wav");
        }
        token.ThrowIfCancellationRequested();
        string id=RandomNumberGenerator.GetInt32(1,int.MaxValue).ToString("x8");
        var lease=await Devices.Create(serial,Generation,"microphone",id);
        try{
            token.ThrowIfCancellationRequested();
            string name="Local\\HoshiVoice-"+Guid.NewGuid().ToString("N");
            using var map=OperatingSystem.IsWindows()?MemoryMappedFile.CreateNew(name,4):null;
            using var control=map?.CreateViewAccessor();
            int applied=voice;control?.Write(0,applied);
            bool focus=mic.Direction!="system";
            bool aa=mic.Reader=="aaudio"&&!nativeFailed;
            string reader=aa?"pending":nativeFailed?"fallback":"record";
            long[]? stats=null,queueStats=null;
            bool guarded=focus||(!legacyCapture&&mic.Route!="sample");
            Log.Event("mic reader="+(aa?"aaudio":guarded?"blocking":"original"));
            bool haveOutput=false;
            double rms=-120,peak=-120,automatic=0;long limited=0;
            string direction=aa?"AAudio 等待回执":nativeFailed?"AAudio 不可用 · 已回退 AudioRecord":focus?"方向请求中":"";
            using var p=Devices.Spawn("scrcpy-mf.exe",["-s",serial,"--force-adb-forward",
                "--no-window","--no-video","--no-control","--require-audio","--audio-codec=raw",
                "--audio-source="+mic.Source,"--audio-buffer="+mic.Buffer,"--audio-output-buffer="+Contract.OutputMs],
                new(){["HOSHI_MIC"]=mic.Route,["HOSHI_AA"]=aa?"1":"0",["HOSHI_VOICE"]=name,["HOSHI_DIRECTION"]=guarded?mic.Direction:"",
                      ["SCRCPY_SERVER_PATH"]=Path.Combine(Wire.Root,aa?"hl-aaudio":guarded?"hoshilink-speaker.jar":"scrcpy-server"),["HOSHI_SCID"]=id,["HOSHI_FORWARD"]=lease.Local[4..],
                      ["HOSHI_WAV"]=file,["ADB"]=Path.Combine(Wire.Root,"adb.exe")});
            try{
                bool virtualMic=mic.Route=="auto"||Contract.Backends.Contains(mic.Route);
                string active=mic.Route,bound=mic.Route;
                long last=Environment.TickCount64,report=last,previous=last,frames=0;
                string rejected="",protection="",calibration="";
                var line=p.StandardOutput.ReadLineAsync(token).AsTask();
                while(true){
                    await Task.WhenAny(line,Task.Delay(Contract.PollMs,token));
                    token.ThrowIfCancellationRequested();
                    long now=Environment.TickCount64;
                    if(applied!=voice){applied=voice;control?.Write(0,applied);}
                    if(now-last>(frames==0?Contract.StartupMs:Contract.StallMs)){
                        if(aa)nativeFailed=true;
                        return frames==0?"no PCM":"PCM stalled";
                    }
                    if(line.IsCompleted){
                        var data=await line;
                        if(data==null)break;
                        line=p.StandardOutput.ReadLineAsync(token).AsTask();
                        if(data.StartsWith("HLAA ")&&aa){
                            if(Telemetry.Parse(data,"HLAA",12,out var reportAA)){
                                reader="aaudio";stats=reportAA;
                                direction=$"AAudio · 模式 {reportAA[1]} · xrun {reportAA[2]} · 长间隔 {reportAA[4]}";
                                if(reportAA[0]%500==0)Log.Event(data);
                            }
                            continue;
                        }
                        if(data.StartsWith("HLQUEUE ")){
                            if(Telemetry.Parse(data,"HLQUEUE",11,out var values)){queueStats=values;Log.Event(data);}
                            continue;
                        }
                        if(data.StartsWith("HLREAD ")){Log.Event(data);continue;}
                        if(data=="HLSAVED" && mic.Route=="sample")
                            return File.Exists(file)&&new FileInfo(file).Length==1920044?"Saved "+Path.GetFileName(file):"PCM error · WAV length";
                        if(data.StartsWith("HLBOUND ") && data.Split(' ') is [_,var idBound,var hz,var channels]){
                            var index=Array.IndexOf(Contract.Backends,idBound);
                            if(idBound!="steam")calibration="";
                            if(index<0 || (mic.Route!="auto" && idBound!=mic.Route))return "PCM error · backend";
                            bound=idBound;
                            active=rejected+$"{mic.Route} → {Contract.Labels[index]} · capture {hz}Hz/{channels}ch";
                            continue;
                        }
                        if(data.Split(' ') is ["HLGAIN",var known,var playback,var capture,var trim,var muted]){
                            calibration=known=="1"?$"Steam 播放 {playback} / 录音 {capture} / 补偿 {trim} dB"+(muted=="1"?" · 已静音":""):"Steam 增益未知 · 保护 "+trim+" dB";
                            Log.Event(data);continue;
                        }
                        if(data.Split(' ') is ["HLBURST",var state,var ms,var gap]){
                            protection=state=="1"?" · 突发保护 "+ms+" ms":state=="2"?" · 恢复低延迟":"";
                            Log.Event($"mic guard={state} target_ms={ms} native_gap_ms={gap}");
                            continue;
                        }
                        if(data.StartsWith("HLREJECT ")){rejected+=data[9..]+" ";continue;}
                        if(data.StartsWith("HLERR endpoint"))return active+" · WASAPI 请检查两端 48k 双声道与位深 "+rejected+data[6..];
                        if(data.StartsWith("HLERR "))return data=="HLERR write"?"PCM error · WAV write":"PCM error · format";
                        if(data.StartsWith("HLLEVEL",StringComparison.Ordinal)){
                            if(Telemetry.Parse(data,"HLLEVEL",4,out var level)){
                                haveOutput=true;peak=level[0]/10d;rms=level[1]/10d;limited=level[2];automatic=level[3]/10d;
                            }
                            continue;
                        }
                        if(data.Split(' ') is ["HLDIR",var accept,var field,var count]){
                            direction=(accept=="true"?"方向已接受":"方向未接受")+(field=="true"?" · 聚焦已接受":"")+" · 活动麦克风 "+(count=="-1"?"未知":count);continue;
                        }
                        if(data.StartsWith("HLPCM",StringComparison.Ordinal)&&Telemetry.Parse(data,"HLPCM",11,out var v)){
                            if(v[0]>frames){
                                if(firstSample!=0&&now-last>200)Log.Event($"mic delivery_ms={now-last} frames={v[0]} pts_count={v[4]} silence={v[5]} skip={v[6]}");
                                if(firstSample==0)firstSample=now;
                                frames=v[0];last=now;
                                var route=virtualMic||mic.Route=="listen"?$" · {mic.Buffer}+{Contract.OutputMs}ms target · output {v[8]}Hz/{v[9]}ch/{v[10]}f · silence {v[5]} skip {v[6]} drift {v[7]}":"";
                                Detail=$"{mic.Source} · {active} · 48k S16LE ×2 · {frames/48000.0:F1}s · peak {v[1]/10.0:F1} RMS {v[2]/10.0:F1} dBFS · clips {v[3]} gaps {v[4]}{route}{protection} {calibration}";
                                meter=new(bound,!haveOutput?v[1]/10.0:peak,v[5],v[6],v[4],rms,v[1]/10d,limited,automatic,(direction+" "+calibration+" "+watch?.PanelState).Trim(),frames,protection.Length!=0,watch?.PanelAccepted==true,reader,stats,queueStats);
                                State="Audio";
                            }
                        }
                    }
                    if(watch?.Failure is string disconnected)return disconnected;
                    if(now-report>=5000||now-previous>=750){
                        Log.Event($"Microphone voice={applied} auto_db={automatic:F1} limited={limited} attempt={Attempt} loop_ms={now-previous} age_ms={now-last} {Detail}");
                        report=now;
                    }
                    previous=now;

                }
                await p.WaitForExitAsync(token).WaitAsync(TimeSpan.FromSeconds(2),token);
                access=await Access(serial);if(access!="device")return access;
                if(mic.Route=="sample")return "PCM error · incomplete sample";
                if(aa&&access=="device"){
                    nativeFailed=true;Log.Event($"mic native exit={p.ExitCode} frames={frames}");
                    return "AAudio 中断 · 回退 AudioRecord";
                }
                if(guarded&&!focus&&frames==0&&access=="device"){
                    legacyCapture=true;return "采集兼容回退";
                }
                if(virtualMic && frames==0)return active+" · 音频输出启动失败";
                return p.ExitCode switch{0 when frames>0=>"ended",1 or 0=>"startup error",2=>"disconnected",_=>"worker crash"};
            }finally{await Close(p,false);}
        }finally{
            try{await Devices.Release(lease,Generation);}
            catch{pending.Add(lease);}
        }
    }
}
