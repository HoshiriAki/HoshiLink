using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
using static System.Buffers.Binary.BinaryPrimitives;

interface IUsbSamples {
    void Stream(bool active);
    void Read(Span<short> samples);
}

// A single private import. No export listing, remote listeners or persistent ports.
sealed class UsbBus(IUsbSamples samples):IDisposable {
    public readonly string Id="13-"+Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
    readonly TcpListener listener=new(IPAddress.Loopback,0);
    readonly CancellationTokenSource stop=new();
    readonly UsbAudio audio=new();
    readonly TaskCompletionSource connected=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Connected=>connected.Task;
    public int Port=>((IPEndPoint)listener.LocalEndpoint).Port;
    public Task Start(){
        listener.Start(1);
        return Task.Factory.StartNew(Run,CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
    }
    public void Dispose(){stop.Cancel();listener.Stop();}
    static int Get(ReadOnlySpan<byte> b,int i)=>ReadInt32BigEndian(b[i..]);
    static void Put(Span<byte> b,int i,int value)=>WriteInt32BigEndian(b[i..],value);
    static void Send(Socket s,ReadOnlySpan<byte> b){
        while(!b.IsEmpty){int n=s.Send(b);if(n<=0)throw new EndOfStreamException();b=b[n..];}
    }
    static void Receive(Socket s,Span<byte> b){
        while(!b.IsEmpty){int n=s.Receive(b);if(n<=0)throw new EndOfStreamException();b=b[n..];}
    }
    void Run(){
        try{
            using var s=listener.AcceptSocket();
            using var registration=stop.Token.Register(()=>{try{s.Shutdown(SocketShutdown.Both);}catch(SocketException){}s.Dispose();});
            listener.Stop();
            s.NoDelay=true;s.ReceiveTimeout=3000;s.SendTimeout=2000;
            byte[] req=new byte[40],reply=new byte[320];
            Receive(s,req);
            Encoding.ASCII.GetBytes(Id,reply.AsSpan(264));
            if(Get(req,0)!=0x01118003||Get(req,4)!=0||!req.AsSpan(8).SequenceEqual(reply.AsSpan(264,32)))
                throw new InvalidDataException();
            Put(reply,0,0x01110003);
            Encoding.ASCII.GetBytes("/hoshilink/"+Id,reply.AsSpan(8));
            Put(reply,296,13);Put(reply,300,1);Put(reply,304,3);
            WriteUInt16BigEndian(reply.AsSpan(308),UsbAudio.Vendor);
            WriteUInt16BigEndian(reply.AsSpan(310),UsbAudio.Product);
            reply[312]=1;reply[317]=1;reply[318]=1;reply[319]=2;
            Send(s,reply);connected.TrySetResult();
            Pump(s);
        }catch(Exception ex){
            connected.TrySetCanceled();
            if(!stop.IsCancellationRequested)throw new IOException("USB/IP transport",ex);
        }finally{samples.Stream(false);}
    }
    sealed class Transfer {
        public readonly byte[] Reply=new byte[48+128*112];
        public int Seq,Count,Bytes;
        public long Due;
    }
    readonly List<Transfer> pending=new(32);
    readonly Stack<Transfer> pool=new(32);
    static void Header(Span<byte> b,int type,int seq,int status=0){
        b[..48].Clear();Put(b,0,type);Put(b,4,seq);Put(b,20,status);
    }
    void Abort(Socket s){
        foreach(var t in pending){
            Header(t.Reply,3,t.Seq,-108);Send(s,t.Reply.AsSpan(0,48));pool.Push(t);
        }
        pending.Clear();
    }
    void Pump(Socket s){
        byte[] h=new byte[48],data=new byte[65536],outgoing=new byte[512];
        long tick=Stopwatch.Frequency/1000,tail=0;
        while(true){
            if(pending.Count!=0){
                var t=pending[0];
                long left=t.Due-Stopwatch.GetTimestamp();
                if(left<=0){
                    var pcm=MemoryMarshal.Cast<byte,short>(t.Reply.AsSpan(48,t.Count*96));
                    samples.Read(pcm);audio.Apply(pcm);
                    if(t.Bytes!=t.Count*96){
                        int cursor=48;
                        for(int i=0;i<t.Count;i++){
                            int n=Get(t.Reply,48+t.Count*96+i*16+8);
                            t.Reply.AsSpan(48+i*96,n).CopyTo(t.Reply.AsSpan(cursor));
                            cursor+=n;
                        }
                        t.Reply.AsSpan(48+t.Count*96,t.Count*16).CopyTo(t.Reply.AsSpan(cursor));
                    }
                    Send(s,t.Reply.AsSpan(0,48+t.Bytes+t.Count*16));
                    pending.RemoveAt(0);pool.Push(t);continue;
                }
                if(!s.Poll((int)Math.Clamp(left*1000000/Stopwatch.Frequency,1,200000),SelectMode.SelectRead))continue;
            }else if(!s.Poll(-1,SelectMode.SelectRead))continue;
            Receive(s,h);
            int type=Get(h,0),seq=Get(h,4),dir=Get(h,12),ep=Get(h,16);
            if(type==2){
                int target=Get(h,20),i=pending.Count-1;
                while(i>=0&&pending[i].Seq!=target)i--;
                if(i>=0){
                    var t=pending[i];pending.RemoveAt(i);pool.Push(t);
                    for(int j=i;j<pending.Count;j++)pending[j].Due-=t.Count*tick;
                    tail=pending.Count==0?0:pending[^1].Due;
                }
                Header(outgoing,4,seq,i>=0?-104:0);Send(s,outgoing.AsSpan(0,48));continue;
            }
            int size=Get(h,24),count=Get(h,32);
            if(type!=1||dir is <0 or >1||size<0||size>data.Length||count is <-1 or >128)
                throw new InvalidDataException();
            if(dir==0)Receive(s,data.AsSpan(0,size));
            if(count<=0){
                bool active=audio.Active;
                var answer=ep==0&&dir==(h[40]>>7)?audio.Control(h.AsSpan(40),data.AsSpan(0,dir==0?size:0)):null;
                if(active!=audio.Active){
                    Abort(s);tail=0;samples.Stream(audio.Active);
                }
                Header(outgoing,3,seq,answer==null?-32:0);
                int n=answer==null?0:dir==0?size:Math.Min(Math.Min(size,ReadUInt16LittleEndian(h.AsSpan(46))),answer.Length);
                Put(outgoing,24,n);
                if(n>0&&dir==1)answer!.AsSpan(0,n).CopyTo(outgoing.AsSpan(48));
                Send(s,outgoing.AsSpan(0,48+(dir==1?n:0)));continue;
            }
            if(ep!=1||dir!=1||pending.Count>=32)throw new InvalidDataException();
            var item=pool.TryPop(out var cached)?cached:new Transfer();
            var b=item.Reply;
            Header(b,3,seq);Put(b,24,count*96);Put(b,28,Get(h,28));Put(b,32,count);
            var iso=b.AsSpan(48+count*96,count*16);
            Receive(s,iso);
            int end=0;item.Bytes=0;
            for(int i=0;i<iso.Length;i+=16){
                int offset=Get(iso,i),length=Get(iso,i+4);
                if(offset<end||length<0||length>size||offset>size-length)throw new InvalidDataException();
                end=offset+length;
                int actual=Math.Min(96,length)&~1;item.Bytes+=actual;
                Put(iso,i+8,actual);Put(iso,i+12,0);
            }
            Put(b,24,item.Bytes);
            if(!audio.Active){Header(b,3,seq,-32);Send(s,b.AsSpan(0,48));pool.Push(item);continue;}
            long now=Stopwatch.GetTimestamp();
            if(tail<now-2*tick)tail=now;
            tail+=count*tick;
            item.Seq=seq;item.Count=count;item.Due=tail;pending.Add(item);
        }
    }
}
