using System.Diagnostics;
using System.Security.Cryptography;

sealed partial class Session {
    public volatile string State="Idle", Detail="Ready";
    public long Generation;
    public volatile int Attempt;
    string? preview;
    UsbWatch? watch;
    public bool Panel(bool off){
        var w=watch;
        if(w==null||State!="Audio")return false;
        w.PanelOff=off;return true;
    }
    Capture format=new();
    Settings? config;
    volatile Levels? meter;
    volatile int videoFrames;
    volatile DeviceSignal? audioClock;
    volatile EchoReport? echoReport;
    public ChannelState View()=>new(Busy && (State is "Failed" or "Idle")?"Closing":State,Generation,Detail,Attempt,config,State=="Audio"?meter:null,volume,voice,State is "Live" or "Dark"?preview:null,videoFrames,State=="Audio"?echoReport:null,Busy?audioClock:null,Busy?watch?.PowerData:null,Busy?watch?.Probe:null);
    public async Task Shutdown(){await Stop();await Reconcile();}
    public Task Running=Task.CompletedTask;
    CancellationTokenSource? stop;
    public bool Busy=>!Running.IsCompleted;
    string orientation="0";
    long firstSample;
    public void Begin(string mode,string? serial,Mic? mic,string transform,Output? speaker,Capture camera,Lens? lens){
        if(Busy)throw new InvalidOperationException();
        if(mic==null&&speaker==null)Plan(camera,lens);
        preview=null;format=camera;orientation=transform;
        config=new(serial==null?null:Devices.Alias(serial),mode,transform,mic?.Source,speaker?.Id??mic?.Route,speaker?.Buffer??mic?.Buffer??0,format,mic?.Direction??"system",speaker?.Solo??false,mic?.Reader??"record",mic?.Echo??false,mic?.Mode??"off");
        meter=null;videoFrames=0;
        stop?.Dispose();stop=new();
        Generation++;legacyCapture=false;nativeFailed=false;Attempt=0;State="Starting";Detail=mic?.Source??(speaker!=null?"Speaker":mode=="pattern"?"Pattern":"Camera "+mode);
        Running=Run(mode,serial,stop.Token,mic,speaker);
    }
    public async Task Stop(){
        if(!Busy){State="Idle";Detail="Stopped";return;}
        stop!.Cancel(); await Running; State="Idle"; Detail="Stopped";
    }
    static async Task Close(Process p,bool owner){
        if(p.HasExited)return;
        if(owner || OperatingSystem.IsWindows()){
            try {await p.StandardInput.WriteLineAsync("quit");await p.StandardInput.FlushAsync();
                 await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(2));return;}catch{}
        }
        if(!p.HasExited)try{p.Kill();}catch(InvalidOperationException){}
        await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));
    }
    static async Task<string?> Handshake(Process p,CancellationToken token){
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        try{
            while(true){
                var line=await p.StandardOutput.ReadLineAsync(timeout.Token);
                if(line=="ready")return null;
                if(line==null)return "eof"+(p.HasExited?" exit="+p.ExitCode:"");
                if(System.Text.RegularExpressions.Regex.IsMatch(line,@"^HLMF [a-z_]+ [a-fA-F0-9]{8}$"))return line;
            }
        }catch(OperationCanceledException) when(!token.IsCancellationRequested){return "timeout";}
        catch(IOException e){return "pipe "+e.HResult.ToString("X8");}
    }
    static async Task<string> Ask(Process p,string request,CancellationToken token){
        try{
            await p.StandardInput.WriteLineAsync(request);await p.StandardInput.FlushAsync();
            return await p.StandardOutput.ReadLineAsync(token).AsTask().WaitAsync(TimeSpan.FromSeconds(3),token)??throw new EndOfStreamException();
        }catch(Exception ex) when(ex is IOException or TimeoutException or InvalidOperationException){
            Log.Event($"broker {request} failure={ex.GetType().Name} hr={ex.HResult:X8} exited={p.HasExited}");
            throw;
        }
    }
    static async Task<string> Access(string serial){
        try{return (await Devices.List()).FirstOrDefault(d=>d.Id==Devices.Alias(serial))?.State??"unplugged";}
        catch{return "adb unavailable";}
    }
    async Task<string> Capture(Process broker,string map,string serial,string mode,CancellationToken token){
        var access=await Access(serial);if(access!="device")return access;
        token.ThrowIfCancellationRequested();
        string id=RandomNumberGenerator.GetInt32(1,int.MaxValue).ToString("x8");
        var lease=await Devices.Create(serial,Generation,"camera",id);
        try{
            token.ThrowIfCancellationRequested();
            using var p=Devices.Spawn("scrcpy-mf.exe",["-s",serial,"--virtual-camera","--force-adb-forward","--video-source=camera","--capture-orientation="+orientation,"--camera-id="+mode,"--camera-size="+input.Size,"--camera-fps="+input.Fps,"--video-codec=h264","--video-bit-rate="+Math.Clamp((long)VideoMode.Area(input.Size)*input.Fps/3,24000000L,100000000L),"--stay-awake","--no-audio","--no-clipboard-autosync","--no-window"],
                new(){["HOSHI_MAP"]=map,["HOSHI_MODES"]=offer,["HOSHI_CAPACITY"]=capacity,["HOSHI_SCID"]=id,["HOSHI_FORWARD"]=lease.Local[4..],["ADB"]=Path.Combine(Wire.Root,"adb.exe")});
            try{
                void CameraMessage(object sender,DataReceivedEventArgs line){
                    if(line.Data?.Contains("Camera disconnected")==true)Log.Event("camera android_disconnect");
                    else if(line.Data?.Contains("Camera capture failed")==true)Log.Event("camera capture_failed");
                }
                p.OutputDataReceived+=CameraMessage;p.ErrorDataReceived+=CameraMessage;
                p.BeginOutputReadLine();
                long last=Environment.TickCount64,report=last,previous=last;
                var measurement=new Measurement();
                int seq=0,black=0;
                while(!p.HasExited){
                    await Task.Delay(Contract.PollMs,token);
                    if(p.HasExited)break;
                    long now=Environment.TickCount64;
                    if(watch?.Failure is string disconnected)return disconnected;
                    if(now-report>=5000||now-previous>=750){
                        Log.Event($"Session attempt={Attempt} loop_ms={now-previous} age_ms={now-last} {Detail}");
                        report=now;
                    }
                    previous=now;
                    var fields=(await Ask(broker,"sample",token)).Split(' ');
                    if(fields.Length is not (2 or 10)||!int.TryParse(fields[0],out int current)
                       ||fields.Skip(1).Any(x=>!uint.TryParse(x,out _))){
                        Log.Invalid("MF",fields.Length,-1);return "broker telemetry";
                    }
                    if(current>0&&current!=seq){
                        if(firstSample==0)firstSample=now;
                        last=now;seq=current;videoFrames=seq/2;black=fields[1]=="1"?black+1:0;
                        var (line,change)=measurement.Observe(this,fields,seq,now);
                        if(change)return "renegotiate";
                        if(format.Policy=="native"&&fields.Length==10&&$"{fields[2]}x{fields[3]}"!=input.Size)
                            return Loc.T("原生尺寸与请求不匹配");
                        State=black>=8?"Dark":"Live";Detail=$"Camera {mode} · frame {seq/2} "+line;
                    }
                    if(now-last>(seq==0?Contract.StartupMs:Contract.StallMs))return seq==0?"no first frame":"stalled";
                }
                access=await Access(serial);if(access!="device")return access;
                return p.ExitCode switch{0=>"ended",1=>"startup error",2=>"disconnected",_=>"worker crash"};
            }finally{await Close(p,false);}
        }finally{
            try{await Devices.Release(lease,Generation);}
            catch{pending.Add(lease);}
        }
    }
    readonly List<Lease> pending=[];
    public async Task Reconcile(){
        foreach(var lease in pending.ToArray()){
            try{await Devices.Release(lease,lease.Generation);pending.Remove(lease);}catch{}
        }
    }
    async Task Run(string mode,string? serial,CancellationToken token,Mic? mic,Output? speaker){
        try{
            if(mode=="pattern"){
                using var bars=Devices.Spawn("Pattern.exe",[],new(){["HOSHI_MAP"]="",["HOSHI_PROFILE"]=format.Profile.ToString()});
                try{var output=bars.StandardOutput.ReadToEndAsync(token);State="Pattern";Detail="Open Probe.exe";
                    await bars.WaitForExitAsync(token);
                    var diagnostic=(await output).Split('\n').FirstOrDefault(x=>x.StartsWith("HLMF "));
                    State="Failed";Detail=$"Pattern exited {bars.ExitCode} {diagnostic?.Trim()}";Log.Event("broker "+Detail);}
                finally{await Close(bars,false);}
                return;
            }
            string map="Local\\HoshiLink-"+Guid.NewGuid().ToString("N");
            preview=map;
            using var broker=mic!=null||speaker!=null?null:Devices.Spawn("Broker.exe",[],new(){["HOSHI_MAP"]=map,["HOSHI_MODES"]=offer,["HOSHI_CAPACITY"]=capacity,["HOSHI_PROFILE"]=format.Profile.ToString()});
            UsbBridge? usbMic=null;
            try{
                if(broker!=null){
                    var failure=await Handshake(broker,token);
                    if(failure!=null){
                        Detail="Broker "+failure+(failure=="HLMF frame_file 80070005"?Loc.T(" · 帧目录拒绝访问，请在桌面普通权限运行诊断"):"");Log.Event("broker "+failure);State="Failed";return;
                    }
                    Log.Event("broker ready modes="+choices.Length+" bytes="+capacity);
                }
                for(int n=0;;n++){
                    token.ThrowIfCancellationRequested();
                    if(mic?.Route=="usbmic"&&(usbMic==null||usbMic.Offline)){
                        if(usbMic!=null){await usbMic.DisposeAsync();usbMic=null;}
                        State="Starting";Detail="USB/IP · usbip-win2";
                        for(int retry=0;;retry++){
                            try{usbMic=await UsbBridge.Open(token);break;}
                            catch(Exception ex) when(retry<2&&(ex is TimeoutException||ex is IOException and not FileNotFoundException)){
                                Log.Event("USB/IP attach retry "+(retry+1));
                                await Task.Delay(500*(retry+1),token);
                            }
                        }
                    }
                    await Reconcile();
                    firstSample=0;audioClock=null;echoReport=null;Attempt++;State="Starting";Detail=$"{mic?.Source??(speaker!=null?"Speaker":"Camera "+mode)} · attempt {Attempt}";
                    string reason;
                    string channel=mic!=null?"mic":speaker!=null?"speaker":"camera";
                    Log.Event($"{channel} gen={Generation} attempt={Attempt} start profile={format.Profile} solo={speaker?.Solo} voice={voice}");
                    watch=UsbWatch.Join(serial!);
                    try{
                        reason=speaker!=null?await Downlink(speaker,serial!,token):mic!=null?await Microphone(mic,serial!,token,usbMic):await Capture(broker!,map,serial!,mode,token);
                    }
                    catch(IOException) when(broker?.HasExited!=true){reason="transport error";}
                    catch(TimeoutException) when(broker?.HasExited!=true){reason="timeout";}
                    finally{
                        if(firstSample!=0)Log.Event($"{channel} gen={Generation} last {Detail}");
                        if(mic!=null)await watch.Restore();
                        await watch.Leave();watch=null;
                    }
                    Log.Event($"{channel} gen={Generation} attempt={Attempt} end="+(reason.StartsWith("Saved ")?"saved":reason));
                    token.ThrowIfCancellationRequested();
                    if(broker!=null)await Ask(broker,"clear",token);
                    if(reason=="renegotiate"){
                        Log.Event($"MF switch {input.Code}");n=-1;continue;
                    }
                    if(broker!=null&&previousInput!=null&&firstSample==0&&reason is "startup error" or "no first frame" or "worker crash" or "ended"){
                        refused.Add(input);input=previousInput;previousInput=null;
                        Log.Event($"MF fallback {input.Code}");n=-1;continue;
                    }
                    if(reason.StartsWith("Saved ")){Detail=reason;State="Idle";break;}
                    if(firstSample!=0 && Environment.TickCount64-firstSample>=Contract.StableMs)n=0;
                    Detail=reason;
                    if(reason=="ended"){State="Idle";break;}
                    if(reason.Equals(Loc.T("原生尺寸与请求不匹配"))||reason.Equals(Loc.T("电脑静音已解除或端点已切换"))||reason.Equals(Loc.T("无法静音电脑端，请关闭仅远端输出"))||mic?.Route=="sample"||reason.StartsWith("PCM error")||reason=="unauthorized"||n>=Contract.RetrySeconds.Length||reason=="startup error"&&Attempt==1){State="Failed";break;}
                    State="Retry";Detail=reason+" · "+Contract.RetrySeconds[n]+"s";
                    await Task.Delay(TimeSpan.FromSeconds(Contract.RetrySeconds[n]),token);
                }
            }finally{if(usbMic!=null)await usbMic.DisposeAsync();if(broker!=null)await Close(broker,true);}
        }catch(OperationCanceledException){State="Idle";Detail="Stopped";}
        catch(Exception ex) when(mic?.Route=="usbmic"){State="Failed";Detail="USB/IP · "+Loc.T("操作未完成")+" · "+ex.GetType().Name+" · Steam / VB-CABLE";Log.Event(Detail);}
        catch(Exception ex){Log.Event($"worker failure={ex.GetType().Name} hr={ex.HResult:X8} method={ex.TargetSite?.Name}");State="Failed";Detail=(speaker!=null?"Speaker · ":mic==null?"Check registration and files · ":"Microphone failed · ")+ex.GetType().Name;}
        finally{Log.Event($"session {config?.Mode} gen={Generation} state={State}");if(pending.Count!=0)Detail+=" · cleanup pending";}
    }
}
