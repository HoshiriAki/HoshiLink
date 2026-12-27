using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using System.Security.Principal;

record Device(string Id,string Model,string State);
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
record Settings(string? DeviceId,string Mode,string Orientation,string? Source,string? Route,int Buffer,Capture Camera,string Direction,bool Solo=false,string Reader="record");
record Levels(string Route,double Peak,long Silent,long Skipped,long Gaps,double Rms=-120,double Raw=-120,long Limited=0,double AutoDb=0,string Direction="",long Frames=0,bool Protected=false,bool PanelAccepted=false,string Reader="record",long[]? CaptureStats=null,long[]? QueueStats=null);
record ChannelState(string State,long Generation,string Detail,int Attempt,Settings? Config=null,Levels? Meter=null,int Volume=0,int Voice=12,string? Map=null,int VideoFrames=0);
static class Selection {
    public static int Pick(Device[] devices,string? prior,bool pinned){
        var old=Array.FindIndex(devices,d=>d.Id==prior);
        if(pinned || old>=0&&devices[old].State=="device")return old;
        var ready=Array.FindIndex(devices,d=>d.State=="device");
        return ready>=0 && devices.Count(d=>d.State=="device")==1?ready:old;
    }
}
record Snapshot(string State,long Generation,string Detail,Device[] Devices,ChannelState? Camera=null,ChannelState? Mic=null,ChannelState? Speaker=null,Lens[]? Lenses=null);
static class Wire {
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
        if(!found.Select(x=>x.Id).SequenceEqual(Contract.Backends))throw new IOException("Backend contract");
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
