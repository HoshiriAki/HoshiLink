// SPDX-License-Identifier: Apache-2.0
using System.Runtime.InteropServices;
static partial class Lab {
    [DllImport("winmm.dll",EntryPoint="PlaySoundW",SetLastError=true)]
    static extern bool PlaySound(byte[] data,IntPtr module,uint flags);
    const int Marker=4800,Slot=14400,Side=3*H;
    static short[] Stimulus(){
        var x=new short[Side*4];Random r=new(371);
        for(int c=0;c<2;c++){
            int start=c*Side;
            for(int i=0;i<Marker;i++)x[2*(start+i)+c]=(short)r.Next(-1800,1801);
            for(int k=0;k<Bands.Length;k++)for(int i=0;i<Slot;i++){
                double edge=Math.Min(1,Math.Min(i,Slot-1-i)/480.0);
                x[2*(start+Slot*(k+1)+i)+c]=(short)(2000*edge*Math.Sin(2*Math.PI*Bands[k]*i/H));
            }
        }
        return x;
    }
    static (int begin,double correlation) Locate(short[] x,short[] reference,int side,int channel){
        int at=-1;double best=0;
        for(int step=16;step>=1;step/=16){
            int from=step==1?Math.Max(0,at-48):0;
            int stop=Math.Min(x.Length/2-Side,step==1?at+48:3*H+side*Side);
            for(int i=from;i<=stop;i++){
                double p=0,q=0,r=0;
                for(int j=0;j<Marker;j+=step){
                    double a=reference[2*(side*Side+j)+side],b=x[2*(i+j)+channel];
                    p+=a*b;q+=a*a;r+=b*b;
                }
                double v=Math.Abs(p)/Math.Sqrt(Math.Max(1,q*r));
                if(v>best){best=v;at=i;}
            }
            if(step>1)best=0;
        }
        return (at,best);
    }
    static object Space(short[] x){
        var src=Stimulus();var entries=new List<object>();
        for(int side=0;side<2;side++)for(int c=0;c<2;c++){
            var (at,score)=Locate(x,src,side,c);
            var bands=new List<object>();
            if(score>=.12&&at>=0)for(int k=0;k<Bands.Length;k++){
                int start=at+Slot*(k+1)+2400;
                double p=0,q=0;int n=9600;
                for(int i=0;i<n;i++){
                    double y=x[2*(start+i)+c]/32768.0,t=2*Math.PI*Bands[k]*i/H;
                    p+=y*Math.Sin(t);q+=y*Math.Cos(t);
                }
                double amp=2*Math.Sqrt(p*p+q*q)/n;
                bands.Add(new{hz=Bands[k],tonePeakDbfs=Db(amp),relativeDb=Db(amp*32768/2000),rmsDbfs=Db(Rms(x,start,n,c))});
            }
            entries.Add(new{speaker=side,micChannel=c,markerFrame=at,score,valid=bands.Count>0,bands});
        }
        return entries;
    }
}
