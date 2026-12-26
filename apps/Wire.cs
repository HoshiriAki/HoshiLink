using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using System.Security.Principal;

record Device(string Id,string Model,string State);
record ChannelState(string State,long Generation,string Detail,int Attempt);
record Snapshot(string State,long Generation,string Detail,Device[] Devices,ChannelState? Camera=null,ChannelState? Mic=null);
static class Wire {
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
