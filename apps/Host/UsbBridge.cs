using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Text.RegularExpressions;

sealed class UsbBridge:IUsbSamples,IAsyncDisposable {
    readonly object gate=new();
    readonly UsbBus bus;
    readonly EventWaitHandle owner;
    readonly string cli;
    Task pump=Task.CompletedTask;
    string address="";
    int port;
    UsbSource? source;
    bool streaming;
    long silence,late;
    public bool Offline=>pump.IsCompleted;
    UsbBridge(string path){
        cli=path;
        owner=new(false,EventResetMode.ManualReset,@"Global\HoshiLink.UsbMic.W13",out bool created);
        if(!created){owner.Dispose();throw new IOException("USB/IP busy");}
        bus=new(this);
    }
    public static async Task<UsbBridge> Open(CancellationToken token){
        var link=new UsbBridge(UsbComponent.Cli()??throw new FileNotFoundException("usbip-win2"));
        try{
            link.pump=link.bus.Start();
            string service=link.bus.Port.ToString();
            link.address="usbip://127.0.0.1:"+service+"/"+link.bus.Id;
            string output=await link.Command(token,10000,"--tcp-port",service,"attach","-r","127.0.0.1","-b",link.bus.Id,"--once","--terse","--receive-mode","low-latency");
            if(!int.TryParse(output.Trim(),out link.port)||link.port<=0)throw new IOException("USB/IP port");
            await link.bus.Connected.WaitAsync(TimeSpan.FromSeconds(3),token);
            return link;
        }catch{await link.DisposeAsync();throw;}
    }
    async Task<string> Command(CancellationToken token,int timeout,params string[] args){
        var start=new ProcessStartInfo(cli){WorkingDirectory=Path.GetDirectoryName(cli)!,UseShellExecute=false,
            CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(string arg in args)start.ArgumentList.Add(arg);
        using var p=Process.Start(start)??throw new IOException();
        using var budget=CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(timeout);
        try{
            var output=p.StandardOutput.ReadToEndAsync(budget.Token);
            var error=p.StandardError.ReadToEndAsync(budget.Token);
            await p.WaitForExitAsync(budget.Token);await error;
            if(p.ExitCode!=0){Log.Event("USB/IP exit="+p.ExitCode);throw new IOException();}
            return await output;
        }catch(OperationCanceledException) when(!token.IsCancellationRequested){throw new TimeoutException();}
        finally{if(!p.HasExited)try{p.Kill(true);}catch{}}
    }
    public async ValueTask DisposeAsync(){
        try{
            if(port>0&&!Offline){
                string ports=await Command(default,1500,"port");
                foreach(var section in Regex.Split(ports,@"(?m)^Port ")){
                    if(int.TryParse(section.Split(':')[0],out int number)&&number==port&&
                        section.Split('\n').Any(line=>line.Trim()=="-> "+address)){
                        await Command(default,2000,"detach","-p",port.ToString());break;
                    }
                }
            }
        }catch{Log.Event("USB/IP detach via socket close");}
        finally{
            bus.Dispose();
            try{await pump;}catch{Log.Event("USB/IP socket closed");}
            owner.Dispose();
        }
    }
    public UsbSource Bind(){
        lock(gate){source=new UsbSource(this);return source;}
    }
    public void Remove(UsbSource input){lock(gate)if(input==source)source=null;}
    public void Stream(bool active){
        lock(gate){streaming=active;source?.Reset();}
    }
    public void Read(Span<short> samples){
        lock(gate){
            if(source!=null&&source.Fill(samples))return;
            samples.Clear();silence+=samples.Length;
            if(source!=null)late++;
        }
    }
    public DeviceSignal Stats(long now){
        lock(gate)return new(now,[source?.Depth??0,silence,late,streaming?1:0]);
    }
}

// One producer per Android attempt. The bus survives attempts, the PCM mapping never does.
sealed class UsbSource:IDisposable {
    public readonly string Name=@"Local\HoshiUSB-"+Guid.NewGuid().ToString("N");
    readonly MemoryMappedFile map;
    readonly MemoryMappedViewAccessor view;
    readonly EventWaitHandle ask,done;
    readonly UsbBridge bridge;
    readonly short[] pcm=new short[6144];
    int serial;
    bool reset=true;
    public int Depth {get;private set;}
    public UsbSource(UsbBridge parent){
        bridge=parent;
        map=MemoryMappedFile.CreateNew(Name,16+pcm.Length*2);
        view=map.CreateViewAccessor();
        ask=new(false,EventResetMode.AutoReset,Name+"-ask");
        done=new(false,EventResetMode.AutoReset,Name+"-done");
    }
    public void Dispose(){
        bridge.Remove(this);done.Dispose();ask.Dispose();view.Dispose();map.Dispose();
    }
    bool Request(int frames){
        if(view.ReadInt32(8)!=serial)return false;
        done.Reset();
        view.Write(4,frames);view.Write(0,++serial);ask.Set();
        long end=Environment.TickCount64+6;
        do{
            if(view.ReadInt32(8)==serial)return true;
            int remaining=(int)(end-Environment.TickCount64);
            if(remaining<=0)return false;
            done.WaitOne(remaining);
        }while(true);
    }
    public void Reset(){reset=true;Depth=0;Request(0);}
    public bool Fill(Span<short> target){
        if(reset){if(!Request(0))return false;reset=false;}
        if(!Request(target.Length))return false;
        Thread.MemoryBarrier();
        Depth=view.ReadInt32(12);
        view.ReadArray(16,pcm,0,target.Length);
        pcm.AsSpan(0,target.Length).CopyTo(target);return true;
    }
}
