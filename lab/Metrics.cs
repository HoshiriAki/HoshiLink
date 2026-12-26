// SPDX-License-Identifier: Apache-2.0
using System.Runtime.InteropServices;
using System.Text;
static partial class Lab {
    const int H=48000;
    static double Db(double x)=>Math.Round(20*Math.Log10(Math.Max(1e-6,x)),3);
    static byte[] Wave(short[] x){
        using var s=new MemoryStream();using var b=new BinaryWriter(s);
        b.Write("RIFF"u8);b.Write(36+x.Length*2);b.Write("WAVEfmt "u8);b.Write(16);
        b.Write((short)1);b.Write((short)2);b.Write(H);b.Write(H*4);b.Write((short)4);b.Write((short)16);
        b.Write("data"u8);b.Write(x.Length*2);b.Write(MemoryMarshal.AsBytes(x.AsSpan()));return s.ToArray();
    }
    static short[] Read(string path){
        using var b=new BinaryReader(File.OpenRead(path));
        if(b.BaseStream.Length>120*H*4+65536||b.ReadUInt32()!=0x46464952||b.ReadUInt32()!=b.BaseStream.Length-8||b.ReadUInt32()!=0x45564157)throw new InvalidDataException("RIFF/WAVE");
        bool fmt=false;
        while(b.BaseStream.Position+8<=b.BaseStream.Length){
            var name=b.ReadUInt32();int n=b.ReadInt32();long end=b.BaseStream.Position+n;
            if(n<0||end>b.BaseStream.Length)throw new InvalidDataException();
            if(name==0x20746d66)fmt=n>=16&&b.ReadUInt16()==1&&b.ReadUInt16()==2&&b.ReadInt32()==H&&b.ReadInt32()==4*H&&b.ReadUInt16()==4&&b.ReadUInt16()==16;
            if(name==0x61746164&&fmt&&n>=H*4&&n<=120*H*4&&n%4==0)
                return MemoryMarshal.Cast<byte,short>(b.ReadBytes(n).AsSpan()).ToArray();
            b.BaseStream.Position=end+(n&1);
        }
        throw new InvalidDataException("需要 1–120 秒 48 kHz 16-bit 双声道 PCM WAV");
    }
    static double Rms(short[] x,int first,int n,int c=-1){
        double p=0;int step=c<0?1:2;
        for(int i=first*2+Math.Max(c,0);i<(first+n)*2;i+=step)p+=(double)x[i]*x[i];
        return Math.Sqrt(p/(2*n/step))/32768;
    }
    static (int lag,double corr) Align(short[] a,short[] b,int lo,int hi,int c=0,int d=0,int stride=1){
        double best=-2;int lag=lo;
        for(int k=lo;k<=hi;k++){
            double ab=0,aa=0,bb=0;
            int n=Math.Min(a.Length/2,b.Length/2-k);
            for(int i=Math.Max(0,-k);i<n;i+=stride){
                double x=a[2*i+c],y=b[2*(i+k)+d];aa+=x*x;bb+=y*y;ab+=x*y;
            }
            double v=ab/Math.Sqrt(Math.Max(1,aa*bb));if(v>best){lag=k;best=v;}
        }
        return (lag,best);
    }
    static object Metrics(short[] x,bool scripted=false){
        int frames=x.Length/2,clips=0,zeros=0,gap=0,peak=0;bool same=true;
        double[] dc=new double[2],rms=new double[2];double[] blocks=new double[frames/480];
        for(int i=0;i<x.Length;i++){
            int v=Math.Abs((int)x[i]);peak=Math.Max(v,peak);if(v>=32767)clips++;
            dc[i%2]+=x[i];if(i%2==0){same&=x[i]==x[i+1];zeros=v==0&&x[i+1]==0?zeros+1:0;gap=Math.Max(gap,zeros);}
        }
        for(int c=0;c<2;c++){dc[c]/=frames*32768.0;rms[c]=Db(Rms(x,0,frames,c));}
        for(int i=0;i<blocks.Length;i++)blocks[i]=Db(Rms(x,i*480,480));
        Array.Sort(blocks);
        var pair=Align(x,x,-48,48,0,1,Math.Max(1,frames/48000));
        double level=Db(Rms(x,0,frames));
        object? windows=null;
        if(scripted&&frames>=12*H){
            double floor=Db(Rms(x,H,H)),speech=Db(Rms(x,3*H,6*H)),tail=Db(Rms(x,10*H,H));
            windows=new{floor,speech,tail,contrastDb=speech-floor,tailRiseDb=tail-floor};
        }
        return new{frames,seconds=frames/(double)H,peakDbfs=Db(peak/32768.0),rmsDbfs=level,channelDbfs=rms,dc,clips,
            longestDigitalZeroMs=gap/48.0,identical=same,corr=Align(x,x,0,0,0,1).corr,
            bestLagSamples=pair.lag,bestCorr=pair.corr,p10=blocks[blocks.Length/10],p90=blocks[9*blocks.Length/10],windows,
            usable=peak>32&&clips==0};
    }
    static double? Quality(short[] a,short[] b,int lag){
        double aa=0,bb=0,ab=0;
        for(int i=0;i<a.Length-2*lag;i++){double x=a[i],y=b[i+2*lag];aa+=x*x;bb+=y*y;ab+=x*y;}
        if(aa==0||bb==0)return null;
        double explained=ab*ab/aa;
        return Math.Round(10*Math.Log10(Math.Max(1e-12,explained/Math.Max(1,bb-explained))),3);
    }
    static short[] Mix(short[] clean,short[] noise,int snr){
        double signal=Rms(clean,0,clean.Length/2),floor=Rms(noise,0,noise.Length/2);
        if(signal<1e-5||floor<1e-5)throw new InvalidDataException("静音参考无效");
        double scale=signal/floor*Math.Pow(10,-snr/20.0),max=1;
        var a=new double[clean.Length];
        for(int i=0;i<a.Length;i++){a[i]=clean[i]+noise[i%noise.Length]*scale;max=Math.Max(max,Math.Abs(a[i]));}
        double g=Math.Min(1,29000/max);
        return Array.ConvertAll(a,v=>(short)Math.Round(v*g));
    }
}
