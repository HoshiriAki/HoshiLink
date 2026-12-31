using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

// Scan-convert the nine embedded HoshiLink masters only. No external SVG input.
static class MarkRaster {
    readonly record struct Point(double X,double Y);
    readonly record struct Edge(Point A,Point B);
    static Edge[] Outline(string path){
        var parts=Regex.Matches(path,@"[A-Z]|-?\d+(?:\.\d+)?");
        int i=0;
        double Number()=>double.Parse(parts[i++].Value,CultureInfo.InvariantCulture);
        Point Next()=>new(Number(),Number());
        List<Edge> edges=[];
        Point start=default,at=default;
        void Line(Point b){if(at.Y!=b.Y)edges.Add(new(at,b));at=b;}
        while(i<parts.Count){
            string op=parts[i++].Value;
            switch(op){
                case "M":at=start=Next();break;
                case "H":Line(new(Number(),at.Y));break;
                case "V":Line(new(at.X,Number()));break;
                case "L":Line(Next());break;
                case "Z":Line(start);break;
                case "Q":case "C":{
                    var a=at;var b=Next();var c=Next();var d=op=="C"?Next():c;
                    for(int k=1;k<=40;k++){
                        double t=k/40d,u=1-t;
                        double Eval(double x,double y,double z,double w)=>op=="Q"?
                            u*u*x+2*u*t*y+t*t*z:u*u*u*x+3*u*u*t*y+3*u*t*t*z+t*t*t*w;
                        Line(new(Eval(a.X,b.X,c.X,d.X),Eval(a.Y,b.Y,c.Y,d.Y)));
                    }
                    break;
                }
                default:throw new InvalidDataException(op);
            }
        }
        return edges.ToArray();
    }
    static double[] Cuts(Edge[] edges,double y)=>edges.Where(e=>(e.A.Y>y)!=(e.B.Y>y))
        .Select(e=>e.A.X+(y-e.A.Y)*(e.B.X-e.A.X)/(e.B.Y-e.A.Y)).Order().ToArray();
    static bool Inside(double[] cuts,double x){
        int i=0;while(i<cuts.Length&&cuts[i]<=x)i++;return (i&1)!=0;
    }
    static int Color(XElement e,string key="stop-color")=>Convert.ToInt32(e.Attribute(key)!.Value[1..],16);
    static int Mix(int a,int b,double t){
        t=Math.Clamp(t,0,1);
        int C(int n)=>(int)Math.Round(((a>>n)&255)*(1-t)+((b>>n)&255)*t);
        return C(0)|(C(8)<<8)|(C(16)<<16);
    }
    public static byte[] Draw(string variant,int size){
        if(size<8||size>256)throw new ArgumentOutOfRangeException(nameof(size));
        string suffix=size<=20?"-16":size<=28?"-24":"";
        using var resource=typeof(MarkRaster).Assembly.GetManifestResourceStream($"HoshiLink-{variant}{suffix}.svg")!;
        var doc=XDocument.Load(resource);
        XNamespace ns="http://www.w3.org/2000/svg";
        var paths=doc.Descendants(ns+"path").ToArray();
        var body=Outline(paths[0].Attribute("d")!.Value);
        var fold=Outline(paths[1].Attribute("d")!.Value);
        var star=Outline(paths[^1].Attribute("d")!.Value);
        var stops=doc.Descendants(ns+"stop").ToArray();
        int a=Color(stops[0]),b=Color(stops[1]),c=Color(stops[2]),shade=Color(stops[4]),spark=Color(paths[^1],"fill");
        double opacity=.4*double.Parse(paths[1].Parent!.Attribute("opacity")!.Value,CultureInfo.InvariantCulture);
        const int ss=4;
        int w=size*ss;
        var pixels=new byte[size*size*4];
        var sums=new int[size*4];
        for(int j=0;j<w;j++){
            if(j%ss==0)Array.Clear(sums);
            double y=560*(j+.5)/w-280;
            var ring=Cuts(body,y);var stars=Cuts(star,y);var shadow=Cuts(fold,-Math.Abs(y));
            for(int i=0;i<w;i++){
                double x=560*(i+.5)/w-280;
                int rgb;
                if(Inside(stars,x))rgb=spark;
                else if(Inside(ring,x)){
                    double f=.5+(x-.68*y)/(560*1.4624);
                    rgb=f<.48?Mix(a,b,f/.48):Mix(b,c,(f-.48)/.52);
                    if(Inside(shadow,y>0?-x:x))rgb=Mix(rgb,shade,opacity*Math.Clamp((Math.Abs(y)-69)/81,0,1));
                }else continue;
                int off=i/ss*4;
                sums[off]+=rgb&255;sums[off+1]+=(rgb>>8)&255;sums[off+2]+=rgb>>16;sums[off+3]+=255;
            }
            if(j%ss==ss-1)for(int i=0;i<sums.Length;i++)
                pixels[j/ss*size*4+i]=(byte)((sums[i]+8)/16);
        }
        return pixels; // top-down premultiplied BGRA
    }
}
