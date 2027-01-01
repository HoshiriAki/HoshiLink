using System.Diagnostics;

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
            if(UsbLease.Previous() is {} old)await link.Detach(old,token);
            link.pump=link.bus.Start();
            string service=link.bus.Port.ToString();
            link.address="usbip://127.0.0.1:"+service+"/"+link.bus.Id;
            UsbLease.Remember(link.address);
            string output=await link.Command(token,10000,"--tcp-port",service,"attach","-r","127.0.0.1","-b",link.bus.Id,"--serial",UsbLease.Serial,"--once","--terse","--receive-mode","low-latency");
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
    async Task Detach(string id,CancellationToken token){
        int n=UsbLease.Find(await Command(token,1800,"port"),id);
        if(n!=0){
            if(id==address&&port>0&&n!=port)throw new IOException("USB/IP owner changed");
            await Command(token,2500,"detach","-p",n.ToString());
            for(int i=0;i<4;i++){
                await Task.Delay(125,token);
                if(UsbLease.Find(await Command(token,1500,"port"),id)==0)break;
                if(i==3)throw new IOException("USB/IP removal pending");
            }
        }
        UsbLease.Forget();
    }
    public async ValueTask DisposeAsync(){
        try{
            if(address.Length!=0)await Detach(address,default);
        }catch{Log.Event("USB/IP detach via socket close");}
        finally{
            bus.Dispose();
            try{await pump;}catch{Log.Event("USB/IP socket closed");}
            owner.Dispose();
        }
    }
    public UsbSource Bind(){
        lock(gate){source=new UsbSource(Remove);return source;}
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
