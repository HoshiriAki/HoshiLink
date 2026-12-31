// SPDX-License-Identifier: Apache-2.0
using System.IO.MemoryMappedFiles;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

// One mic, one downlink. Do not retain a history unless the selected mic uses PC AEC.
sealed class EchoTap:IDisposable {
    const int Capacity=96000;
    public const int Bytes=128+4*Capacity;
    static readonly object gate=new();
    static EchoTap? current;
    readonly MemoryMappedViewAccessor bus;
    readonly string device;
    readonly short[] pcm=new short[Contract.SpeakerFrames*2];
    readonly (int Id,long End,int Generation)[] history=new (int,long,int)[512];
    long playbackEpoch=-1,route=-1,gaps=-1;
    long tail,floor,playAt,micAt,playZero,micZero,writeAt;
    int seq,epoch=1,level,buffer,queued,lastId=-1;
    [DllImport("kernel32.dll")] static extern long GetTickCount64();
    static long Now=>OperatingSystem.IsWindows()?GetTickCount64():Environment.TickCount64;
    public EchoTap(MemoryMappedViewAccessor view,string serial){
        bus=view;device=serial;
        lock(gate)current=this;
    }
    public void Dispose(){lock(gate)if(current==this)current=null;}
    void Publish(){
        bus.Write(4,++seq);Thread.MemoryBarrier();
        bus.Write(8,tail);bus.Write(16,playZero);bus.Write(24,micZero);
        bus.Write(32,writeAt);bus.Write(40,playAt);bus.Write(48,micAt);
        bus.Write(56,epoch);bus.Write(60,level);bus.Write(64,buffer);bus.Write(68,queued);bus.Write(72,floor);
        Thread.MemoryBarrier();bus.Write(4,++seq);
    }
    void Reset(){floor=tail;playAt=0;level=0;epoch++;}
    public static void End(string serial){
        lock(gate)if(current is {} t&&serial==t.device){t.Reset();t.Publish();}
    }
    public static void Submit(string serial,byte[] packet,int n,int volume,int target){
        lock(gate){
            if(current is not {} t||t.device!=serial)return;
            int id=BinaryPrimitives.ReadInt32LittleEndian(packet.AsSpan(4));
            if(id!=t.lastId+1||n==0||volume==0||Now-t.writeAt>180)t.Reset();
            t.lastId=id;t.buffer=target;
            if(n>0&&volume>0){
                var data=MemoryMarshal.Cast<byte,float>(packet.AsSpan(Contract.SpeakerHeader,n*8));
                for(int i=0;i<data.Length;i++){
                    float x=data[i]*volume*327.67f;
                    t.pcm[i]=(short)(float.IsFinite(x)?Math.Clamp(x,-32768,32767):0);
                }
                int pos=(int)(t.tail%Capacity),a=Math.Min(n,Capacity-pos);
                t.bus.WriteArray(128+pos*4,t.pcm,0,a*2);
                if(a<n)t.bus.WriteArray(128,t.pcm,2*a,(n-a)*2);
                t.tail+=n;t.level=volume;t.writeAt=Now;
                t.history[id&511]=(id,t.tail,t.epoch);
            }
            t.Publish();
        }
    }
    public static void Played(string serial,long[] a){
        lock(gate){
            if(current is not {} t||serial!=t.device||a.Length<9||a[0]<0||a[0]>int.MaxValue)return;
            var slot=t.history[(int)a[0]&511];
            if(slot.Id!=a[0]||slot.Generation!=t.epoch)return;
            bool discontinuity=t.playbackEpoch>=0&&(t.playbackEpoch!=a[6]||t.gaps!=a[8]||
                (a[5]>=0&&t.route>=0&&a[5]!=t.route));
            t.playbackEpoch=a[6];t.gaps=a[8];
            if(a[5]>=0)t.route=a[5];
            if(discontinuity){t.Reset();t.Publish();return;}
            if(a[2]<0||a[3]<=0||a[1]<0||a[1]>1L<<44||a[3]>long.MaxValue/2)return;
            long remaining=a[1]-a[2];
            if(remaining is < -4800 or > 96000)return;
            long zero=a[3]+(long)Math.Round((remaining-slot.End)*(1e9/48000));
            t.playZero=Smooth(t.playZero,zero,t.playAt);
            t.queued=(int)remaining;t.playAt=Now;t.Publish();
        }
    }
    static long Smooth(long old,long next,long at)=>at==0||Math.Abs(next-old)>8_000_000?next:old+(next-old)/4;
    public void Capture(long position,long nanos){
        if(position<0||position>1L<<44||nanos<=0||nanos>long.MaxValue/2)return;
        lock(gate){
            if(current!=this)return;
            long zero=nanos-(long)Math.Round(position*(1e9/48000));
            micZero=Smooth(micZero,zero,micAt);micAt=Now;Publish();
        }
    }
}
