using System.Buffers.Binary;
using System.Diagnostics;
using System.Threading.Channels;

record Output(string Id,int Buffer);
sealed partial class Session {
    volatile int volume;
    public void SetVolume(int value)=>volume=value;
    public bool Listening=>Busy&&config?.Route=="listen";
    static void KillWorker(Process p){
        try{if(!p.HasExited)p.Kill();}catch(InvalidOperationException){}
    }
    async Task Relay(Process source,Process sink,CancellationToken token){
        var fifo=Channel.CreateBounded<byte[]>(new BoundedChannelOptions(8){
            SingleReader=true,SingleWriter=true,FullMode=BoundedChannelFullMode.DropOldest
        });
        var producer=Task.Run(async ()=>{
            var input=source.StandardOutput.BaseStream;
            try{
                for(int i=0;;i++){
                    var b=new byte[Contract.SpeakerHeader+Contract.SpeakerFrames*8];
                    await input.ReadExactlyAsync(b.AsMemory(0,Contract.SpeakerHeader),token);
                    int n=BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(12));
                    if(BinaryPrimitives.ReadInt32LittleEndian(b)!=Contract.SpeakerMagic||
                        BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(4))!=i||n<0||n>Contract.SpeakerFrames)
                        throw new IOException("frame");
                    await input.ReadExactlyAsync(b.AsMemory(Contract.SpeakerHeader,n*8),token);
                    fifo.Writer.TryWrite(b);
                }
            }finally{fifo.Writer.TryComplete();}
        });
        try{
            var output=sink.StandardInput.BaseStream;
            await foreach(var b in fifo.Reader.ReadAllAsync(token)){
                int level=volume;
                BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(8),level);
                int bytes=BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(12))*8;
                if(level==0)Array.Clear(b,Contract.SpeakerHeader,bytes);
                await output.WriteAsync(b.AsMemory(0,Contract.SpeakerHeader+bytes),token);
            }
        }finally{
            KillWorker(source);
            await producer;
        }
    }
    async Task<string> Downlink(Output spec,string serial,CancellationToken token){
        var access=await Access(serial);
        if(access!="device")return access;
        token.ThrowIfCancellationRequested();
        var jar=Path.Combine(Wire.Root,"hoshilink-speaker.jar");
        var remote=Contract.DevicePaths[Array.IndexOf(Contract.Channels,"speaker")].Replace(".jar","-"+Guid.NewGuid().ToString("N")+".jar");
        try{
            await Devices.Adb("-s",serial,"push",jar,remote);
            token.ThrowIfCancellationRequested();
            using var android=Devices.Spawn("adb.exe",["-s",serial,"shell","-T",
                $"chmod 444 {remote} && CLASSPATH={remote} exec app_process / link.hoshi.Speaker {spec.Buffer}"]);
            using var guard=token.Register(()=>KillWorker(android));
            try{
                using var pc=Devices.Spawn("Speaker.exe",[spec.Id]);
                using var local=CancellationTokenSource.CreateLinkedTokenSource(token);
                using var abort=local.Token.Register(()=>KillWorker(pc));
                var bridge=Task.Run(()=>Relay(pc,android,local.Token));
                try{
                    var line=android.StandardOutput.ReadLineAsync(token).AsTask();
                    long check=Environment.TickCount64,last=check;
                    while(true){
                        await Task.WhenAny(line,bridge,Task.Delay(Contract.PollMs,token));
                        token.ThrowIfCancellationRequested();
                        if(bridge.IsCompleted)return pc.HasExited&&pc.ExitCode==4?"播放设备变化":"输出不可用，请检查播放设备与格式";
                        long now=Environment.TickCount64;
                        if(line.IsCompleted){
                            var data=await line;
                            if(data==null)return "Android 播放端已关闭";
                            line=android.StandardOutput.ReadLineAsync(token).AsTask();
                            if(data.StartsWith("HLFAIL "))return "AudioTrack · "+data[7..];
                            if(data.Split(' ') is ["HLSP",var frames,var underrun,var gaps,var dropped,var size,var gain]
                                &&int.TryParse(gain,out int confirmed)){
                                if(firstSample==0)firstSample=now;
                                last=now;
                                Detail=$"48 kHz · Float32 · {frames} 帧 · 缓冲 {size} 帧 · 欠载 {underrun} / 跳包 {gaps} / 丢弃 {dropped} 帧";
                                State=confirmed==0?"Muted":"Playing";
                            }
                        }
                        if(now-check>=1500){
                            check=now;access=await Access(serial);if(access!="device")return access;
                        }
                        if(now-last>(firstSample==0?Contract.StartupMs:Contract.StallMs))return "等待 AudioTrack 超时";
                    }
                }finally{
                    local.Cancel();KillWorker(android);
                    try{await bridge.WaitAsync(TimeSpan.FromSeconds(2));}catch(Exception) when(local.IsCancellationRequested){}
                }
            }finally{KillWorker(android);}
        }finally{
            try{await Devices.Adb("-s",serial,"shell","rm","-f",remote);}catch(IOException){}catch(TimeoutException){}
        }
    }
}
