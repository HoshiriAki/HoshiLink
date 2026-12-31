using System.IO.Pipes;
using System.Text.Json;

if(args is ["access"]){
    static string Test(string dir){
        try{
            Directory.CreateDirectory(dir);
            using var f=new FileStream(Path.Combine(dir,Guid.NewGuid().ToString("N")),FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.DeleteOnClose);
            f.WriteByte(1);f.Flush(true);return "ok";
        }catch(Exception e){return e.HResult.ToString("X8");}
    }
    using var b=Devices.Spawn("Broker.exe",["--access"]);
    string code=(await b.StandardOutput.ReadToEndAsync()).Trim();
    await b.WaitForExitAsync();
    Console.WriteLine(JsonSerializer.Serialize(new{
        local=Test(Wire.LogDir),temp=Test(Path.GetTempPath()),
        portable=Test(Path.GetFullPath(Path.Combine(Wire.Root,"..","Logs"))),
        frame=System.Text.RegularExpressions.Regex.IsMatch(code,@"^HLACCESS frame [0-9a-fA-F]{8}$")?code[15..]:"unknown"}));
    return 0;
}
if(args is ["outputs"]){
    try{Console.WriteLine(JsonSerializer.Serialize(await Playback.List()));return 0;}
    catch(Exception e){Console.Error.WriteLine(e.Message);return 2;}
}
if(args is ["backends"]){
    try{Console.WriteLine(JsonSerializer.Serialize(await Endpoint.Scan()));return 0;}
    catch(Exception e){Console.Error.WriteLine(e.Message);return 2;}
}
if(args is ["analyze",var path])return Measure.Analyze(path);
bool harness=!OperatingSystem.IsWindows() && args.SequenceEqual(new[]{"simulate"});
if(!harness&&(args.Length!=1||args[0]!="serve")){
    try{
        var reply=await Wire.Send(args.Length>0?string.Join(" ",args):"status");
        Console.WriteLine(JsonSerializer.Serialize(reply));
        return reply.State is "Failed" or "Error"?1:0;
    }catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name);return 2;}
}
using var mutex=new Mutex(false,Wire.Name+".owner"+(harness?"."+Environment.ProcessId:""),out bool first);
if(!first)return 0;
Log.Event("host start "+Wire.BuildLabel);
var camera=new Session();
var audio=new Session();
var speaker=new Session();
Session last=camera;
bool exit=false;
var catalog=new Dictionary<string,Lens[]>();
static bool ValidVoice(int c)=>c>=0&&c<2048&&((c&1024)==0||(c&256)!=0)&&(c&255)<=Contract.GainLimit+12;
async Task<Snapshot> Handle(string command){
    var a=command.Split(' ',StringSplitOptions.RemoveEmptyEntries);
    var session=a.FirstOrDefault() switch{"mic"=>audio,"speaker" or "volume"=>speaker,_=>camera};
    Snapshot Reply(Device[]? list=null,Session? selected=null){
        var c=camera.View();var m=audio.View();var s=speaker.View();
        int count=(camera.Busy?1:0)+(audio.Busy?1:0)+(speaker.Busy?1:0);
        if(selected==null&&count>1)return new(count==3?"Triple":"Dual",Math.Max(s.Generation,Math.Max(c.Generation,m.Generation)),"Concurrent",list??[],c,m,s);
        var current=selected??(camera.Busy?camera:audio.Busy?audio:speaker.Busy?speaker:last);
        var v=current==audio?m:current==speaker?s:c;
        return new(v.State,v.Generation,v.Detail,list??[],c,m,s);
    }
    Snapshot Reject(string why)=>new("Error",session.Generation,why,[],camera.View(),audio.View(),speaker.View());
    if(a is ["android"])return Reply() with{State="Android",Detail="HoshiLink.android.v1"};
    if(a is ["android",var alias]){
        if(Devices.Serial(alias) is not string serialId)return Reject(Loc.T("请选择已连接设备"));
        try{return Reply() with{State="Android",Detail=await AndroidRead.Snapshot(serialId)};}
        catch(Exception){return Reject(Loc.T("设备诊断暂不可用，请检查连接"));}
    }
    if(a is ["android", ..])return Reject("android [alias]");
    if(a.Length==0||!Contract.Commands.Contains(a[0]))return Reject("Unknown request");
    switch(a[0]){
        case "health":case "export":
            return new("Diagnostics",0,Log.Health(a[0]=="export"),[]);
        case "panel":
            if(a.Length!=2||a[1] is not ("off" or "on")||!audio.Panel(a[1]=="off"))return Reject(Loc.T("先启动麦克风，再申请显示控制"));
            return Reply(null,audio);
        case "cameras":
            if(a.Length!=2||Devices.Serial(a[1]) is not string serialId||camera.Busy)return Reject(Loc.T("无法扫描相机"));
            var lenses=await Cameras.Scan(serialId);
            if(lenses.Length==0)return Reject(Loc.T("未获取相机能力，可使用默认镜头"));
            catalog[a[1]]=lenses;
            return Reply() with{Lenses=lenses};
        case "voice":
            if(a.Length!=2||!int.TryParse(a[1],out int ctl)||!ValidVoice(ctl))return Reject("voice control");
            audio.SetVoice(ctl);return Reply(null,audio);
        case "devices":
            if(a is ["devices","retry"]){
                if(camera.Busy||audio.Busy||speaker.Busy)return Reject(Loc.T("请先停止会话"));
                var raw=await Devices.Adb("devices","-l");
                var before=Devices.Parse(raw);
                if(!Selection.CanRetry(before))return Reply(before);
                // reconnect offline acts on the whole server, including filtered transports.
                if(!Devices.SafeRetry(raw))return Reject(Loc.T("还有其他离线或未授权的连接，请先断开它们"));
                await Devices.Adb("reconnect","offline");
                await Task.Delay(650);
            }
            if(a is ["devices","discover",var preferred]&&!camera.Busy&&!audio.Busy&&!speaker.Busy)
                return Reply(await Devices.Browse(preferred));
            return Reply(await Devices.List());
        case "volume":
            if(a.Length!=2||!int.TryParse(a[1],out int level)||level<0||level>100||!speaker.Busy)return Reject("volume 0..100");
            speaker.SetVolume(level);return Reply(null,speaker);
        case "start":case "mic":case "speaker":
            if(session.Busy)return Reject("Already running");
            string policy="compat";
            Lens? lens=null;
            if(a[0]=="start"&&a.Length>=3&&a[^1].StartsWith("--policy=")){
                policy=a[^1][9..];a=a[..^1];
                if(!Contract.CameraPolicies.Contains(policy))return Reject(Loc.T("输出模式无效"));
            }
            int profile=-1;
            if(a[0]=="start"&&a.Length>=3&&a[^1].StartsWith("--profile=")){
                if(!int.TryParse(a[^1][10..],out profile)||profile<0||profile>=Capture.Count)return Reject(Loc.T("无效虚拟输出"));
                a=a[..^1];
            }
            string orientation=Contract.Orientations[0];
            if(a[0]=="start" && a.Length>=3 && a[^1].StartsWith("--orientation=")){
                orientation=a[^1].Split('=',2)[1];a=a[..^1];
                if(!Contract.Orientations.Contains(orientation) || a[1]=="pattern")return Reject("Invalid landscape orientation");
            }
            Capture capture=new();
            string direction="system";
            string reader="record";
            string? requested=null;
            if(a[0]=="mic"&&a[^1] is "--aec=on" or "--aec=off" or "--aec=auto" or "--aec=pc" or "--aec=music"){
                requested=a[^1][6..];a=a[..^1];
            }
            if(a[0]=="mic"&&a[^1].StartsWith("--reader=")){
                reader=a[^1][9..];a=a[..^1];
                if(!Contract.Readers.Contains(reader))return Reject(Loc.T("未知采集后端"));
            }
            int control=12;
            if(a[0]=="mic"&&a.Length==7){
                if(!Contract.Directions.Contains(a[5])||!int.TryParse(a[6],out control)||!ValidVoice(control))return Reject(Loc.T("无效麦克风参数"));
                direction=a[5];a=a[..5];
            }
            if(a[0]=="start"&&a.Length==5){
                if(!int.TryParse(a[4],out int rate)||!catalog.TryGetValue(a[2],out var options)||
                    (lens=options.FirstOrDefault(x=>x.Id==a[1]&&x.Supports(a[3],rate)))==null)return Reject(Loc.T("请重新扫描相机"));
                capture=new(a[3],rate);a=a[..3];
            }
            if(policy!="compat"&&lens==null)return Reject(Loc.T("原生与自动模式需要先扫描镜头"));
            capture=capture with{Policy=policy,Profile=policy=="compat"?(profile>=0?profile:Capture.Match(capture.Size,capture.Fps)):0};
            Mic? mic=null;
            Output? output=null;
            if(a[0]=="speaker"){
                bool solo=a.Length>=5&&a[^1]=="--solo";
                if(solo)a=a[..^1];
                if(audio.Listening)return Reject(Loc.T("请先关闭麦克风监听，避免数字回灌"));
                if(a.Length is not (4 or 5)||!Playback.Valid(a[1])||!int.TryParse(a[2],out int target)||
                    !Contract.SpeakerBuffers.Contains(target)||!int.TryParse(a[3],out int gain)||gain<0||gain>100)
                    return Reject("speaker OUTPUT BUFFER VOLUME [alias]");
                output=new(a[1],target,solo);speaker.SetVolume(gain);
                a=a.Length==5?["speaker","speaker",a[4]]:["speaker","speaker"];
            }else if(a[0]=="mic"){
                if(a.Length is not (4 or 5) || !Contract.Sources.Contains(a[1]) ||
                   !int.TryParse(a[2],out int ms) || !Contract.Buffers.Contains(ms) ||
                   !Contract.Routes.Contains(a[3]))return Reject("mic SOURCE BUFFER ROUTE [alias]");
                if(a[3]=="listen"&&speaker.Busy)return Reject(Loc.T("请先关闭扬声器，避免数字回灌"));
                if(reader=="aaudio"&&(a[1]!="mic"||direction!="system"||a[3]=="sample"))return Reject(Loc.T("AAudio 需要普通 mic、系统方向及实时输出"));
                bool supported=reader=="record"&&a[3]!="sample";
                if(requested=="on"&&!supported)return Reject(Loc.T("系统回声消除需要 AudioRecord 实时采集"));
                string ec=requested??(supported&&a[1]=="mic-voice-communication"?"on":"off");
                if(a[3]=="sample")ec="off";
                if(ec=="auto"&&!File.Exists(Path.Combine(Wire.Root,"HoshiAEC.dll"))&&!harness)ec=supported?"on":"off";
                bool echo=ec=="on";
                mic=new(a[1],ms,a[3],direction,reader,echo,ec);audio.SetVoice(control);
                a=a.Length==5?["mic","audio",a[4]]:["mic","audio"];
            }else if(a.Length>3||a.Length<2||(!Contract.Modes.Contains(a[1])&&!(a.Length==3&&catalog.TryGetValue(a[2],out var models)&&models.Any(x=>x.Id==a[1]))))return Reject("start 3|1 [alias] or start pattern");
            string? serial=null;
            if(a[1]!="pattern"){
                var devices=await Devices.List();
                var chosen=a.Length==3?devices.SingleOrDefault(d=>d.Id==a[2]):devices.Length==1?devices[0]:null;
                if(chosen==null||chosen.State!="device")return Reject(chosen?.State??Loc.T("请选择一台已授权设备，连接有变化时请手动刷新"));
                serial=Devices.Serial(chosen.Id);
            }
            session.Begin(a[1],serial,mic,orientation,output,capture,lens);last=session;return Reply(null,session);
        case "status":case "quit":case "stop":
            if(a.Length>2 || a.Length==2 && (a[0]=="quit"||!Contract.Channels.Contains(a[1])))
                return Reject("status [camera|mic|speaker], stop [camera|mic|speaker], quit");
            if(a.Length==2){
                var target=a[1]=="mic"?audio:a[1]=="speaker"?speaker:camera;
                if(a[0]=="stop")await target.Shutdown();
                return Reply(null,target);
            }
            if(a[0]!="status"){
                await Task.WhenAll(camera.Shutdown(),audio.Shutdown(),speaker.Shutdown());
                exit=a[0]=="quit";
            }
            break;
    }
    return Reply();
}
try{
 while(!exit){
    if(harness){
        string? line=Console.ReadLine();
        if(line==null)break;
        Console.WriteLine(JsonSerializer.Serialize(await Handle(line)));
        continue;
    }
    using var p=new NamedPipeServerStream(Wire.Name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
    await p.WaitForConnectionAsync();
    try{
        using var r=new StreamReader(p,leaveOpen:true);using var w=new StreamWriter(p,leaveOpen:true){AutoFlush=true};
        var input=await r.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(3));
        if(input==null)continue;
        Snapshot result;
        try{result=await Handle(input);}
        catch(Exception ex){result=new("Error",0,"Host: "+ex.GetType().Name,[]);}
        await w.WriteLineAsync(JsonSerializer.Serialize(result));
    }catch(IOException){}catch(TimeoutException){}
 }
}finally{await Task.WhenAll(camera.Stop(),audio.Stop(),speaker.Stop());Log.Event("host stop");await Log.Finish();}
return 0;
