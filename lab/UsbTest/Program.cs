using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using static System.Buffers.Binary.BinaryPrimitives;
static void Check(bool pass){if(!pass)throw new Exception("USB contract");}
static void Put(byte[] b,int i,int n)=>WriteInt32BigEndian(b.AsSpan(i),n);
static int Get(byte[] b,int i)=>ReadInt32BigEndian(b.AsSpan(i));
if(args is ["relay"]){
    using var source=new UsbSource(_=>{});
    Console.WriteLine(source.Name);
    if(Console.ReadLine()!="start")throw new Exception();
    var pcm=new short[384];
    int received=0,nonzero=0;
    var watch=Stopwatch.StartNew();
    for(int i=1;i<=120;i++){
        if(source.Fill(pcm)){
            received++;
            if(pcm.Any(x=>Math.Abs((int)x)>100))nonzero++;
        }
        int wait=8*i-(int)watch.ElapsedMilliseconds;
        if(wait>0)Thread.Sleep(wait);
    }
    Console.WriteLine($"USB PCM acknowledgements={received} nonzero={nonzero}");
    Check(received>60&&nonzero>20);
    source.Reset();
    Thread.Sleep(100);
    for(int i=0;i<10;i++){
        if(!source.Fill(pcm))continue;
        Check(pcm.All(x=>x==0));
        Console.WriteLine("PASS W13 native DSP, mono IPC, reset and clean restart");
        return;
    }
    throw new Exception("reset failed");
}
var id="usbip://127.0.0.1:51800/13-ABCDEF0123456789ABCDEF01";
var listing=$"Port 04: device in use at high speed\r\n -> {id}\r\n -> remote bus/dev: 013/001\r\n -> serial: {UsbLease.Serial}\r\n";
Check(UsbLease.Find(listing,id)==4&&UsbLease.Find(listing,id+"A")==0);
Check(UsbLease.Find(listing.Replace("013/001","013/002"),id)==0);
Check(UsbLease.Find(listing.Replace(UsbLease.Serial,"OTHER"),id)==0);
Check(UsbLease.Find(listing.Replace("51800","51801"),id)==0);
foreach(bool invalid in new[]{true,false}){
    var feed=new Feed();
    using var bus=new UsbBus(feed);
    var task=bus.Start();
    using var client=new TcpClient("127.0.0.1",bus.Port){NoDelay=true,ReceiveTimeout=3000};
    using var stream=client.GetStream();
    byte[] Read(int n){byte[] b=new byte[n];stream.ReadExactly(b);return b;}
    var req=new byte[40];Put(req,0,0x01118003);
    Encoding.ASCII.GetBytes(invalid?"wrong":bus.Id,req.AsSpan(8));
    stream.Write(req,0,5);stream.Write(req,5,35);
    if(!invalid){
        var info=Read(320);Check(Get(info,0)==0x01110003&&Get(info,304)==3&&info[319]==2);
        byte[] Control(byte type,byte code,int v,int index,int len,params byte[] payload){
            byte[] h=new byte[48];Put(h,0,1);Put(h,4,42);Put(h,12,type>>7);Put(h,24,len);Put(h,32,-1);
            h[40]=type;h[41]=code;WriteUInt16LittleEndian(h.AsSpan(42),(ushort)v);
            WriteUInt16LittleEndian(h.AsSpan(44),(ushort)index);WriteUInt16LittleEndian(h.AsSpan(46),(ushort)len);
            stream.Write(h);stream.Write(payload);
            var r=Read(48);Check(Get(r,0)==3&&Get(r,4)==42&&Get(r,20)==0);
            return Read(type>=128?Get(r,24):0);
        }
        void Iso(int seq,int count){
            var h=new byte[48+count*16];Put(h,0,1);Put(h,4,seq);Put(h,12,1);Put(h,16,1);
            Put(h,24,count*98);Put(h,32,count);
            for(int i=0;i<count;i++){Put(h,48+i*16,i*98);Put(h,52+i*16,98);}
            stream.Write(h);
        }
        Check(Control(128,6,256,0,8).Length==8);
        var config=Control(128,6,512,0,512);
        Check(config.Length==config[2]&&config.Length==109);
        int end=0;
        while(end<config.Length){Check(config[end]>1);end+=config[end];}
        Check(end==config.Length);
        Control(0,9,1,0,0);Control(1,11,1,1,0);
        Check(feed.Active&&Control(129,10,0,1,1)[0]==1);
        Control(34,1,256,129,3,128,187,0);
        var watch=Stopwatch.StartNew();
        for(int i=0;i<8;i++)Iso(i,8);
        for(int i=0;i<8;i++){
            var b=Read(48+8*112);
            Check(Get(b,4)==i&&Get(b,24)==768&&Get(b,32)==8&&Get(b,48+768+8)==96);
            Check(ReadInt16LittleEndian(b.AsSpan(48))==12000);
        }
        Check(watch.ElapsedMilliseconds>=55);
        Console.WriteLine("W13 64 ms scheduled in "+watch.ElapsedMilliseconds+" ms");
        Control(33,1,256,512,1,1);Iso(11,4);Check(Read(496).AsSpan(48,384).IndexOfAnyExcept((byte)0)<0);
        Control(33,1,256,512,1,0);Control(33,1,512,512,2,0,250);
        Iso(12,4);Check(ReadInt16LittleEndian(Read(496).AsSpan(48)) is >5900 and <6100);
        var shortIso=new byte[80];Put(shortIso,0,1);Put(shortIso,4,19);Put(shortIso,12,1);Put(shortIso,16,1);
        Put(shortIso,24,103);Put(shortIso,32,2);Put(shortIso,52,5);Put(shortIso,64,5);Put(shortIso,68,98);
        stream.Write(shortIso);var packed=Read(180);
        Check(Get(packed,24)==100&&Get(packed,156)==4&&Get(packed,172)==96);
        Iso(13,128);
        byte[] cancel=new byte[48];Put(cancel,0,2);Put(cancel,4,14);Put(cancel,20,13);
        stream.Write(cancel);Check(Get(Read(48),20)==-104);
        stream.Write(cancel);Check(Get(Read(48),20)==0);
        Control(1,11,0,1,0);Check(!feed.Active);
        Iso(15,1);Check(Get(Read(48),20)==-32);
        Control(1,11,1,1,0);feed.Value=0;Iso(16,1);
        Check(ReadInt16LittleEndian(Read(160).AsSpan(48))==0);
        feed.Value=2400;Iso(17,1);Check(ReadInt16LittleEndian(Read(160).AsSpan(48)) is >1190 and <1210);
        byte[] bad=new byte[48];Put(bad,0,1);Put(bad,24,int.MaxValue);stream.Write(bad);
    }
    try{await task.WaitAsync(TimeSpan.FromSeconds(3));throw new Exception("malformed import/size");}
    catch(IOException e) when(e.InnerException is InvalidDataException){}
}
Console.WriteLine("PASS W13 loopback USB/IP, UAC1, ISO cadence, gain, mute, unlink, silence, resume, bounds");
sealed class Feed:IUsbSamples {
    public volatile bool Active;
    public short Value=12000;
    public void Stream(bool active)=>Active=active;
    public void Read(Span<short> samples)=>samples.Fill(Value);
}
