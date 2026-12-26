using System.Diagnostics;
using System.Threading.Channels;

// One monitor per USB device, independent of the three media read loops.
sealed class UsbWatch {
    static readonly Dictionary<string,UsbWatch> active=[];
    readonly CancellationTokenSource stop=new();
    readonly string serial;
    int users;
    public volatile string? Failure;
    readonly Task worker;
    UsbWatch(string id){
        serial=id;
        worker=Task.Run(()=>Monitor(stop.Token));
    }
    public static UsbWatch Join(string id){
        lock(active){
            if(!active.TryGetValue(id,out var watch))active[id]=watch=new(id);
            watch.users++;return watch;
        }
    }
    public async Task Leave(){
        lock(active){
            if(--users>0)return;
            active.Remove(serial);
        }
        stop.Cancel();
        try{await worker;}catch(OperationCanceledException){}
        stop.Dispose();
    }
    async Task Monitor(CancellationToken token){
        var power=Power(token);
        try{
            int missed=0;
            while(true){
                await Task.Delay(Contract.UsbProbeMs,token);
                long then=Environment.TickCount64;
                string state;
                try{state=(await Devices.List().WaitAsync(token)).FirstOrDefault(d=>d.Id==Devices.Alias(serial))?.State??"unplugged";}
                catch(OperationCanceledException){throw;}
                catch{state="probe_error";}
                long ms=Environment.TickCount64-then;
                if(state!="device"||missed!=0||ms>200)Log.Event($"usb state={state} probe_ms={ms}");
                // A failing ADB command alone does not revoke a live stream.
                if(state=="device"||state=="probe_error"){missed=0;Failure=null;}
                else if(state=="unauthorized"||++missed>=2)Failure=state;
            }
        }finally{await power;}
    }
    async Task Power(CancellationToken token){
        string path="/data/local/tmp/hoshi-power-"+Guid.NewGuid().ToString("N")+".jar";
        string jar=Path.Combine(Wire.Root,"hoshilink-speaker.jar");
        if(!File.Exists(jar))return;
        try{
            await Devices.Adb("-s",serial,"push",jar,path);
            token.ThrowIfCancellationRequested();
            using var p=Devices.Spawn("adb.exe",["-s",serial,"shell","-T",
                $"chmod 444 {path} && export CLASSPATH={path} && exec app_process / link.hoshi.Power"]);
            p.OutputDataReceived+=(_,e)=>{
                if(e.Data is string s && System.Text.RegularExpressions.Regex.IsMatch(s,@"^HLPOWER [01] [01] [01]$"))
                    Log.Event("screen/idle/lock "+s[8..]);
            };
            p.BeginOutputReadLine();
            try{
                while(!p.HasExited){
                    await p.StandardInput.WriteLineAsync("1".AsMemory(),token);
                    await p.StandardInput.FlushAsync();
                    await Task.Delay(5000,token);
                }
                Log.Event("power exit="+p.ExitCode);
            }finally{
                try{p.StandardInput.Close();await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(1));}
                catch{if(!p.HasExited)p.Kill();}
            }
        }catch(OperationCanceledException){}
        catch(Exception e){Log.Event("power unavailable "+e.GetType().Name);}
        finally{try{await Devices.Adb("-s",serial,"shell","rm","-f",path);}catch{}}
    }
}

static class Log {
    static readonly Channel<string> events=Channel.CreateBounded<string>(256);
    static readonly Task writer=Task.Run(Write);
    public static void Event(string text)=>events.Writer.TryWrite($"{DateTime.UtcNow:O} t={Environment.TickCount64} {text}");
    public static async Task Finish(){events.Writer.TryComplete();await writer;}
    static async Task Write(){
        var dir=Wire.LogDir;
        var path=Path.Combine(dir,"session.log");
        await foreach(var line in events.Reader.ReadAllAsync()){
            try{
                Directory.CreateDirectory(dir);
                if(File.Exists(path)&&new FileInfo(path).Length>=2097152)
                    File.Move(path,Path.Combine(dir,"previous.log"),true);
                await File.AppendAllTextAsync(path,line+Environment.NewLine);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
