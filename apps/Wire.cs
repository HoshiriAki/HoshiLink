using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using System.Security.Principal;

record Device(string Id,string Model,string State);
record Snapshot(string State,long Generation,string Detail,Device[] Devices);
static class Wire {
    public static readonly string Name="HoshiLink.v"+Contract.Protocol+"."+
        (OperatingSystem.IsWindows()?WindowsIdentity.GetCurrent().User!.Value:Environment.UserName);
    public static readonly string Root=AppContext.BaseDirectory;
    public static async Task<Snapshot> Send(string command){
        for(int n=0;;n++){
            using var pipe=new NamedPipeClientStream(".",Name,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
            try {await pipe.ConnectAsync(n==0?350:5000);}
            catch(TimeoutException) when(n==0){
                if(command is "stop" or "quit"){
                    if(!Mutex.TryOpenExisting(Name+".owner",out var owner))return new("Idle",0,"No host",[]);
                    owner.Dispose();
                    continue;
                }
                Process.Start(new ProcessStartInfo(Path.Combine(Root,OperatingSystem.IsWindows()?"LinkHost.exe":"LinkHost"),"serve"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Root})!.Dispose();
                continue;
            }
            using var w=new StreamWriter(pipe){AutoFlush=true};
            using var r=new StreamReader(pipe);
            await w.WriteLineAsync(command);
            return JsonSerializer.Deserialize<Snapshot>(await r.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15))??"")!;
        }
    }
}
