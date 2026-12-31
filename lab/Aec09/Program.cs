using System.Runtime.InteropServices;
using System.IO.MemoryMappedFiles;
using System.Diagnostics;
using System.Buffers.Binary;
class Sim {
 [DllImport("sim")]static extern int process(nint m,[In,Out]short[] pcm,long time,[Out]double[] stats);
 static unsafe void Main(){
  using var map=MemoryMappedFile.CreateNew(null,EchoTap.Bytes);
  using var bus=map.CreateViewAccessor();
  using var tap=new EchoTap(bus,"a");
  byte* ptr=null;bus.SafeMemoryMappedViewHandle.AcquirePointer(ref ptr);
  var packet=new byte[1936];short[] mic=new short[960];double[] stats=new double[4];
  var ran=new Random(54);short[] signals=new short[48000*25];
  for(int k=0;k<signals.Length;k++)signals[k]=(short)ran.Next(-10000,10000);
  Array.Clear(signals,200*480,60*480); // pause with continuous PCM
  double a=0,b=0,u=0,w=0;
  int seq=0,sent=0;var timer=new Stopwatch();
  const long origin=100_000_000_000;
  for(int i=0;i<2000;i++){
   int latency=i<1000?3840:7200;
   int target=i*480+latency;
   while(sent<target){
    BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4),seq);
    var dst=MemoryMarshal.Cast<byte,float>(packet.AsSpan(16));
    for(int f=0;f<240;f++)dst[2*f]=dst[2*f+1]=signals[sent+f]/32767f;
    EchoTap.Submit("a",packet,240,i>=1700&&i<1800?0:90,30);
    sent+=240;
    if(seq%20==0)EchoTap.Played("a",[seq,sent,sent-1440,origin+(long)((sent-1440)*1e9/48000),0,2,0,0,0,0]);
    seq++;
   }
   if(i%20==0)tap.Capture(i*480,origin+i*10_000_000L);
   for(int f=0;f<480;f++){
     int j=i*480+f;
     double near=i>=1350&&i<1650?ran.Next(-4800,4800):0;
     short value=(short)(near+(j>=1460?.32*signals[j-171]+.11*signals[j-1460]:0));
     mic[2*f]=mic[2*f+1]=value;
     if(i>=600&&i<1300)a+=value*value;
     if(near!=0)u+=near*near;
   }
   var before=mic[5];timer.Start();
   int state=process((nint)ptr,mic,Environment.TickCount64,stats);timer.Stop();
   if(i>=1700&&i<1800&& (state!=0||mic[5]!=before))throw new Exception("mute");
   if(i>10&&i<1700&&state!=2)throw new Exception("sync "+i+" "+state);
   if((i==990||i==1250)&&Math.Abs(stats[0]-latency/48d)>1)throw new Exception("delay");
   if(i==300&&stats[3]!=1)throw new Exception("pause reset");
   if(i==990||i==1250||i==1550||i==1999)Console.WriteLine($"block {i} stats {string.Join(',',stats)}");
   for(int f=0;f<480;f++){
    if(i>=600&&i<1300)b+=mic[2*f]*mic[2*f];
    if(i>=1350&&i<1650)w+=mic[2*f]*mic[2*f];
   }
  }
  Console.WriteLine($"far only reduction {10*Math.Log10(a/b):F2} dB, mixed residual to near power {10*Math.Log10(w/u):F2} dB, mean {timer.Elapsed.TotalMilliseconds/2000:F3} ms");
  if(!(b<a*.1)||w<u*.2)throw new Exception("quality");
  EchoTap.Played("a",[seq-1,sent,sent-1440,origin+35_000_000+(long)((sent-1440)*1e9/48000),0,2,0,0,0]);
  if(process((nint)ptr,mic,Environment.TickCount64,stats)!=2||stats[3]<3)throw new Exception("clock jump");
  if(process((nint)ptr,mic,Environment.TickCount64+1000,stats)!=0)throw new Exception("stale");
  EchoTap.Played("a",[seq-1,sent,sent-1440,origin,0,8,1,1,1]);
  if(process((nint)ptr,mic,Environment.TickCount64,stats)!=0)throw new Exception("flush");
  EchoTap.End("a");if(process((nint)ptr,mic,Environment.TickCount64,stats)!=0)throw new Exception("stop");
  bus.SafeMemoryMappedViewHandle.ReleasePointer();
 }
}
