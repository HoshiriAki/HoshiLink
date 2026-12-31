using System.Buffers.Binary;
using System.Diagnostics;
using System.Net.Sockets;
using System.Net;
using System.Threading.Channels;

record Output(string Id,int Buffer,bool Solo);
sealed partial class Session {
    volatile int volume;
    public void SetVolume(int value)=>volume=value;
    public bool Listening=>Busy&&config?.Route=="listen";
    static void KillWorker(Process p){
        try{if(!p.HasExited)p.Kill();}catch(InvalidOperationException){}
    }
    async Task Relay(Process source,Stream output,CancellationToken token,string serial,int target){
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

            await foreach(var b in fifo.Reader.ReadAllAsync(token)){
                int level=volume;
                BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(8),level);
                int bytes=BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(12))*8;
                if(level==0)Array.Clear(b,Contract.SpeakerHeader,bytes);
                await output.WriteAsync(b.AsMemory(0,Contract.SpeakerHeader+bytes),token);
                EchoTap.Submit(serial,b,bytes/8,level,target);
            }
        }finally{
            EchoTap.End(serial);KillWorker(source);
            await producer;
        }
    }
    static async Task<string> ExitReason(Process p,string stage){
        try{await p.WaitForExitAsync().WaitAsync(TimeSpan.FromMilliseconds(500));}catch(TimeoutException){}
        return Loc.F($"接收端{stage}退出 · code {(p.HasExited?p.ExitCode:-1)}");
    }
    async Task<string> Downlink(Output spec,string serial,CancellationToken token){
        var access=await Access(serial);
        if(access!="device")return access;
        token.ThrowIfCancellationRequested();
        var jar=Path.Combine(Wire.Root,"hoshilink-speaker.jar");
        string id=Guid.NewGuid().ToString("N");
        Lease? lease=null;
        var remote=Contract.DevicePaths[Array.IndexOf(Contract.Channels,"speaker")].Replace(".jar","-"+id+".jar");
        try{
            await Devices.Adb("-s",serial,"push",jar,remote);
            token.ThrowIfCancellationRequested();
            using var android=Devices.Spawn("adb.exe",["-s",serial,"shell","-T",
                $"chmod 444 {remote} && export CLASSPATH={remote} && exec app_process / link.hoshi.Speaker {spec.Buffer} {id} 2>&1"]);
            using var guard=token.Register(()=>KillWorker(android));
            try{
                using var setup=CancellationTokenSource.CreateLinkedTokenSource(token);
                setup.CancelAfter(10000);
                try{
                    for(;;){
                        var intro=await android.StandardOutput.ReadLineAsync(setup.Token);
                        if(intro=="HLREADY")break;
                        if(intro==null)return await ExitReason(android,Loc.T("启动"));
                        if(intro.StartsWith("HLFAIL "))return Loc.T("接收端 · ")+intro[7..];
                        if(intro.Contains("ClassNotFoundException"))return Loc.T("接收端 · DEX 类加载失败");
                        if(intro.Contains("Permission denied"))return Loc.T("接收端 · Android 权限被拒绝");
                    }
                    lease=await Devices.Create(serial,Generation,"speaker",id);
                }catch(OperationCanceledException) when(!token.IsCancellationRequested){return Loc.T("接收端启动超时");}
                using var socket=new TcpClient{NoDelay=true};
                try{
                    await socket.ConnectAsync(IPAddress.Loopback,int.Parse(lease.Local[4..]),setup.Token);
                    byte[] hello=new byte[32];
                    await socket.GetStream().ReadExactlyAsync(hello,setup.Token);
                    if(System.Text.Encoding.ASCII.GetString(hello)!=id)return Loc.T("回传会话不匹配");
                }catch(SocketException){return Loc.T("ADB 回传通道未连接");}
                catch(OperationCanceledException) when(!token.IsCancellationRequested){return Loc.T("回传握手超时");}
                using var pc=Devices.Spawn("Speaker.exe",[spec.Id]);
                using var local=CancellationTokenSource.CreateLinkedTokenSource(token);
                using var abort=local.Token.Register(()=>KillWorker(pc));
                Process? guardMute=null;
                var bridge=Task.Run(()=>Relay(pc,socket.GetStream(),local.Token,serial,spec.Buffer));
                try{
                    var line=android.StandardOutput.ReadLineAsync(token).AsTask();
                    long report=Environment.TickCount64,last=report,previous=report;
                    while(true){
                        await Task.WhenAny(line,bridge,Task.Delay(Contract.PollMs,token));
                        token.ThrowIfCancellationRequested();

                        long now=Environment.TickCount64;
                        if(line.IsCompleted){
                            var data=await line;
                            if(data==null)return await ExitReason(android,Loc.T("播放"));
                            line=android.StandardOutput.ReadLineAsync(token).AsTask();
                            if(data.StartsWith("HLPLAY ")&&Telemetry.Parse(data,"HLPLAY",12,out var played)){
                                audioClock=new(Environment.TickCount64,played);EchoTap.Played(serial,played);continue;
                            }
                            if(data.StartsWith("HLFAIL "))return "AudioTrack · "+data[7..];
                            if(data.Split(' ') is ["HLSP",var frames,var underrun,var gaps,var dropped,var size,var gain]
                                &&int.TryParse(gain,out int confirmed)){
                                if(spec.Solo&&guardMute==null){
                                    guardMute=Devices.Spawn("Speaker.exe",[spec.Id,"mute"]);
                                    if(await guardMute.StandardOutput.ReadLineAsync(token).AsTask().WaitAsync(TimeSpan.FromSeconds(2),token)!="MUTED")
                                        return Loc.T("无法静音电脑端，请关闭仅远端输出");
                                    Log.Event("speaker local mute active");
                                }
                                if(firstSample==0)firstSample=now;
                                last=now;
                                Detail=(spec.Solo?Loc.T("仅远端 · "):"")+Loc.F($"48 kHz · Float32 · {frames} 帧 · 缓冲 {size} 帧 · 欠载 {underrun} / 跳包 {gaps} / 丢弃 {dropped} 帧");
                                State=confirmed==0?"Muted":"Playing";
                            }
                        }
                        if(guardMute?.HasExited==true)return Loc.T("电脑静音已解除或端点已切换");
                        if(bridge.IsCompleted)return pc.HasExited&&pc.ExitCode==4?Loc.T("播放设备变化"):Loc.T("回传中断，请检查播放端点与格式");
                        if(watch?.Failure is string disconnected)return disconnected;
                        if(now-report>=5000||now-previous>=750){
                            Log.Event($"Speaker attempt={Attempt} loop_ms={now-previous} age_ms={now-last} {Detail}");
                            report=now;
                        }
                        previous=now;
                        if(now-last>(firstSample==0?Contract.StartupMs:Contract.StallMs))return Loc.T("等待 AudioTrack 超时");
                    }
                }finally{
                    local.Cancel();socket.Close();KillWorker(android);
                    if(guardMute!=null){
                        using(guardMute){
                            guardMute.StandardInput.Close();
                            await guardMute.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));
                            Log.Event("speaker mute guard exit="+guardMute.ExitCode);
                        }
                    }
                    try{await bridge.WaitAsync(TimeSpan.FromSeconds(2));}catch(Exception) when(local.IsCancellationRequested){}
                }
            }finally{KillWorker(android);}
        }finally{
            if(lease!=null)try{await Devices.Release(lease,Generation);}catch{pending.Add(lease);}
            try{await Devices.Adb("-s",serial,"shell","rm","-f",remote);}catch(IOException){}catch(TimeoutException){}
        }
    }
}
