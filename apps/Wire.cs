using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using System.Security.Principal;

record Device(string Id,string Model,string State,string? Key=null,ulong Transport=0);
record Lens(string Id,string Facing,string[] Sizes,int[] Fps,Dictionary<string,int[]>? Limits=null){
    public int[] Rates(string size)=>Limits?.GetValueOrDefault(size)??Fps;
    public bool Supports(string size,int fps)=>Sizes.Contains(size)&&Rates(size).Contains(fps);
}
record VideoMode(string Size,int Fps,int Pixel){
    public override string ToString()=>$"{Size} · {Fps} fps · {Contract.VideoPixels[Pixel]}";
    public string Code=>$"{Size}@{Fps}/{Pixel}";
    public static int Area(string size){
        if(size.Split('x') is not [var a,var b]||!int.TryParse(a,out int w)||!int.TryParse(b,out int h)
            ||w<2||h<2||w>Contract.MaxAxis||h>Contract.MaxAxis||((w|h)&1)!=0||w*h>Contract.MaxPixels)return 0;
        return w*h;
    }
    public static VideoMode[] Plan(Capture c,Lens? lens){
        if(c.Policy=="compat")return (from size in Contract.VideoSizes from rate in Contract.VideoFps
            from pixel in Enumerable.Range(0,3) select new VideoMode(size,rate,pixel)).ToArray();
        var selected=new VideoMode(c.Size,c.Fps,0);
        if(c.Policy=="native"||lens==null)return [selected];
        return (from size in lens.Sizes.Prepend(c.Size).Distinct()
            from rate in lens.Rates(size).OrderByDescending(r=>r==c.Fps)
            from pixel in Enumerable.Range(0,3)
            select new VideoMode(size,rate,pixel)).Take(Contract.MaxModes).ToArray();
    }
}
record Capture(string Size="1920x1080",int Fps=30,int Profile=0,string Policy="compat"){
    public static int Count=>Contract.VideoSizes.Length*Contract.VideoFps.Length*Contract.VideoPixels.Length;
    public static int Index(int size,int fps,int pixel)=>(size*Contract.VideoFps.Length+fps)*Contract.VideoPixels.Length+pixel;
    public static int Match(string size,int fps)=>Index(Math.Max(0,Array.IndexOf(Contract.VideoSizes,size)),Math.Max(0,Array.IndexOf(Contract.VideoFps,fps)),0);
    public static string Describe(int id){
        int n=id/Contract.VideoPixels.Length;
        return $"{Contract.VideoSizes[n/Contract.VideoFps.Length]} · {Contract.VideoFps[n%Contract.VideoFps.Length]} fps · {Contract.VideoPixels[id%Contract.VideoPixels.Length]}";
    }
}
record Settings(string? DeviceId,string Mode,string Orientation,string? Source,string? Route,int Buffer,Capture Camera,string Direction,bool Solo=false,string Reader="record",bool Echo=false,string EchoMode="off");
record Levels(string Route,double Peak,long Silent,long Skipped,long Gaps,double Rms=-120,double Raw=-120,long Limited=0,double AutoDb=0,string Direction="",long Frames=0,bool Protected=false,bool PanelAccepted=false,string Reader="record",long[]? CaptureStats=null,long[]? QueueStats=null,DeviceSignal? Wave=null);
record EchoReport(int State,int DelayMs,int JitterMs,double ErleDb,int Flags,int FilterDelayMs,int ProcessingUs,int Resets,bool FarActive);
record ProbeSignal(long TimeMs,string State,long RoundTripMs);
record DeviceSignal(long TimeMs,long[] Data);
record ChannelState(string State,long Generation,string Detail,int Attempt,Settings? Config=null,Levels? Meter=null,int Volume=0,int Voice=12,string? Map=null,int VideoFrames=0,EchoReport? Aec=null,DeviceSignal? Clock=null,DeviceSignal? Power=null,ProbeSignal? Probe=null);
static class Selection {
    public static bool PendingUsb(Device d)=>d.Id.StartsWith("USB-")&&d.State is "offline" or "unauthorized";
    public static bool CanRetry(Device[] items)=>items.Count(PendingUsb)==1&&items.Count(d=>d.State!="device")==1;
    public static int Remembered(Device[] devices,string? preferred,string? prior,bool pinned){
        if(!Wireless.ValidKey(preferred))return Pick(devices,prior,pinned);
        var matches=devices.Where(d=>d.State=="device"&&d.Key==preferred).ToArray();
        if(matches.Length==1)return Array.IndexOf(devices,matches[0]);
        return Array.FindIndex(devices,d=>d.Id==prior&&d.Key==preferred);
    }
    public static int Pick(Device[] devices,string? prior,bool pinned){
        var old=Array.FindIndex(devices,d=>d.Id==prior);
        if(pinned || old>=0&&devices[old].State=="device")return old;
        var ready=Array.FindIndex(devices,d=>d.State=="device");
        return ready>=0 && devices.Count(d=>d.State=="device")==1?ready:old;
    }
}
record Snapshot(string State,long Generation,string Detail,Device[] Devices,ChannelState? Camera=null,ChannelState? Mic=null,ChannelState? Speaker=null,Lens[]? Lenses=null);
static class Wire {
    public const string BuildLabel="0.5.0-w13";
    public static string LogDir=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HoshiLink","Logs");
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern IntPtr GetStdHandle(int code);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool SetHandleInformation(IntPtr handle,uint mask,uint flags);
    public static readonly string Name="HoshiLink.v"+Contract.Protocol+"."+
        (OperatingSystem.IsWindows()?WindowsIdentity.GetCurrent().User!.Value:Environment.UserName);
    public static readonly string Root=AppContext.BaseDirectory;
    public static async Task<Snapshot> Send(string command){
        for(int n=0;;n++){
            using var pipe=new NamedPipeClientStream(".",Name,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
            try {await pipe.ConnectAsync(n==0?350:5000);}
            catch(TimeoutException) when(n==0){
                if(command is "stop" or "quit" || command.StartsWith("stop ")){
                    if(!Mutex.TryOpenExisting(Name+".owner",out var owner))return new("Idle",0,"No host",[]);
                    owner.Dispose();
                    continue;
                }
                // A background owner must not keep a calling shell's redirected pipes alive.
                if(OperatingSystem.IsWindows()){
                    foreach(int code in new[]{-10,-11,-12})SetHandleInformation(GetStdHandle(code),1,0);
                }
                Process.Start(new ProcessStartInfo(Path.Combine(Root,OperatingSystem.IsWindows()?"LinkHost.exe":"LinkHost"),"serve"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Root})!.Dispose();
                continue;
            }
            using var w=new StreamWriter(pipe,leaveOpen:true){AutoFlush=true};
            using var r=new StreamReader(pipe,leaveOpen:true);
            await w.WriteLineAsync(command);
            return JsonSerializer.Deserialize<Snapshot>(await r.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15))??"")!;
        }
    }
}

record Endpoint(string Id,bool Playback,bool Recording,int RenderHz,int RenderChannels,int CaptureHz,int CaptureChannels,int RenderBits,int CaptureBits){
    public static async Task<Endpoint[]> Scan(){
        var info=new ProcessStartInfo(Path.Combine(Wire.Root,"scrcpy-mf.exe"),"--hl-audio-probe"){
            WorkingDirectory=Wire.Root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true
        };
        using var p=Process.Start(info)!;
        var output=p.StandardOutput.ReadToEndAsync();
        try{await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));}
        catch(TimeoutException){if(!p.HasExited)p.Kill();throw;}
        if(p.ExitCode!=0)throw new IOException("WASAPI probe");
        var found=new List<Endpoint>();
        foreach(var line in (await output).Split('\n')){
            if(line.Trim().Split(' ') is ["HLPAIR",var id,var play,var rec,var hz,var ch,var rhz,var rch,var bits,var rbits])
                found.Add(new(id,play=="1",rec=="1",int.Parse(hz),int.Parse(ch),int.Parse(rhz),int.Parse(rch),int.Parse(bits),int.Parse(rbits)));
        }
        if(!found.Select(x=>x.Id).SequenceEqual(Contract.Backends.Prepend("hoshi")))throw new IOException("Backend contract");
        return found.ToArray();
    }
}

record Playback(string Id,string Name){
    public static bool Valid(string id)=>id=="default"||id.Length==16&&id.All(char.IsAsciiHexDigit);
    public static async Task<Playback[]> List(){
        var info=new ProcessStartInfo(Path.Combine(Wire.Root,"Speaker.exe"),"list"){
            WorkingDirectory=Wire.Root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
            StandardOutputEncoding=System.Text.Encoding.UTF8
        };
        using var p=Process.Start(info)!;
        var output=p.StandardOutput.ReadToEndAsync();
        try{await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(4));}
        catch(TimeoutException){if(!p.HasExited)p.Kill();throw;}
        if(p.ExitCode!=0)throw new IOException("WASAPI list");
        var result=new List<Playback>();
        foreach(var line in (await output).Split('\n')){
            if(line.Trim().Split(' ',4) is [var key,var hz,var ch,var name]&&Valid(key))
                result.Add(new(key,$"{name} · {hz} Hz / {ch} ch"));
        }
        return result.ToArray();
    }
}

static class Wireless {
    public static string Key(string name,bool wifi=true)=>(wifi?"W-":"U-")+
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(name)));
    public static bool ValidKey(string? key)=>key is {Length:66}&&(key.StartsWith("W-")||key.StartsWith("U-"))&&key[2..].All(char.IsAsciiHexDigit);
    public static string? GuidKey(string text){
        var m=System.Text.RegularExpressions.Regex.Match(text,@"\[guid=([a-zA-Z0-9_.-]+)\]");
        return m.Success?Key(m.Groups[1].Value):null;
    }
    public static string? SerialKey(string serial)=>Endpoint(serial)?null:Mdns(serial)?
        Key(serial[..serial.IndexOf("._adb-tls-connect.",StringComparison.Ordinal)]):Key(serial,false);
    public static IEnumerable<(string Key,string Address)> Services(string text){
        foreach(var line in text.Split('\n')){
            if(line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries) is not [var name,var type,var address]||
                type.TrimEnd('.')!="_adb-tls-connect._tcp"||!Endpoint(address)||!Mdns(name+"._adb-tls-connect._tcp"))continue;
            yield return (Key(name),address);
        }
    }
    public static string? Resolve(string rows,string? key){
        if(!ValidKey(key)||!key!.StartsWith("W-"))return null;
        var all=Services(rows).Distinct().ToArray();
        var found=all.Where(x=>x.Key==key).ToArray();
        return found.Length==1&&all.Count(x=>x.Address==found[0].Address)==1?found[0].Address:null;
    }

    public static bool Endpoint(string value){
        if(value.Split(':') is not [var host,var port] || host.Split('.') is not [_,_,_,_])return false;
        return host.Split('.').All(s=>byte.TryParse(s,out var n)&&n.ToString()==s)
            && ushort.TryParse(port,out var p)&&p>0&&p.ToString()==port;
    }
    public static bool Mdns(string value)=>System.Text.RegularExpressions.Regex.IsMatch(value,
        @"\A[A-Za-z0-9_][A-Za-z0-9_.-]*\._adb-tls-connect\._tcp\.?\z");
    public static bool Code(string value)=>value.Length==6&&value.All(char.IsAsciiDigit);
    public static bool Discover(bool enabled,bool ready,bool active,bool editing)=>enabled&&!ready&&!active&&!editing;
    public static async Task<bool> Run(string endpoint,string? code,Action<string>? onPaired=null){
        if(!Endpoint(endpoint)||code!=null&&!Code(code))return false;
        return await Execute(endpoint,code,CancellationToken.None,onPaired);
    }
    internal static string? MatchService(string rows,string name){
        var matches=rows.Split('\n').Select(row=>row.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries))
            .Where(a=>a.Length==3&&a[0]==name&&a[1].TrimEnd('.')=="_adb-tls-pairing._tcp"&&Endpoint(a[2]))
            .Select(a=>a[2]).Distinct().Take(2).ToArray();
        return matches.Length==1?matches[0]:null;
    }
    public static async Task<bool> PairQr(string name,string secret,CancellationToken token,Action<string>? onPaired=null){
        while(true){
            token.ThrowIfCancellationRequested();
            var info=new ProcessStartInfo(Path.Combine(Wire.Root,"adb.exe")){
                WorkingDirectory=Wire.Root,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardOutput=true,RedirectStandardError=true
            };
            info.ArgumentList.Add("mdns");info.ArgumentList.Add("services");
            string? endpoint;
            using(var p=Process.Start(info)!){
                try{
                    var stdout=p.StandardOutput.ReadToEndAsync(token);
                    var stderr=p.StandardError.ReadToEndAsync(token);
                    await p.WaitForExitAsync(token).WaitAsync(TimeSpan.FromSeconds(6),token);
                    await stderr;
                    if(p.ExitCode!=0)throw new IOException();
                    endpoint=MatchService(await stdout,name);
                }finally{if(!p.HasExited)p.Kill();}
            }
            if(endpoint!=null)return await Execute(endpoint,secret,token,onPaired);
            await Task.Delay(1250,token);
        }
    }
    static async Task<bool> Execute(string endpoint,string? code,CancellationToken cancel,Action<string>? onPaired){
        cancel.ThrowIfCancellationRequested();
        var info=new ProcessStartInfo(Path.Combine(Wire.Root,"adb.exe")){
            WorkingDirectory=Wire.Root,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
        };
        info.ArgumentList.Add(code==null?"connect":"pair");
        info.ArgumentList.Add(endpoint);
        using var process=Process.Start(info)!;
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try{
            var stdout=process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr=process.StandardError.ReadToEndAsync(timeout.Token);
            if(code!=null)await process.StandardInput.WriteLineAsync(code.AsMemory(),timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            var result=(await stdout)+"\n"+(await stderr);
            if(process.ExitCode!=0)return false;
            if(code!=null){
                if(!result.Contains("Successfully paired to "+endpoint,StringComparison.OrdinalIgnoreCase))return false;
                if(GuidKey(result) is {} key)onPaired?.Invoke(key);
                return true;
            }
            return
                result.Split('\n').Any(line=>line.Trim()=="connected to "+endpoint||line.Trim()=="already connected to "+endpoint);
        }finally{if(!process.HasExited)process.Kill();}
    }
}

static class UsbComponent {
    public const string Package="USBip-0.9.8.1-x64.exe";
    public const string Digest="38cad6d4432b52d5bb9409d9ad03b72fdffc4ada4cd3a48fbeca1a2752a8518a";
    public static string? Cli(){
        if(!OperatingSystem.IsWindows())return null;
        var root=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var dir=Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{199505b0-b93d-4521-a8c7-897818e0205a}_is1","InstallLocation",null) as string;
        var path=Path.Combine(string.IsNullOrWhiteSpace(dir)?Path.Combine(root,"USBip"):dir,"usbip.exe");
        return File.Exists(path)?path:null;
    }
}
