// SPDX-License-Identifier: Apache-2.0
using System.Text.Json;
using System.Security.Cryptography;
static partial class Lab {
    static void Review(string[] files){
        if(files.Length==0)throw new ArgumentException("review 需要原始 WAV 路径");
        var rows=new List<object>();
        var csv=new List<string>{"take,mode,floor,speech,tail,peak,limited,deltaFloor,deltaTail,oldFloor,oldTail,eligible"};
        int index=0;
        foreach(string file in files){
            short[] x=Read(file);
            if(x.Length!=2*H*Plan.voiceSeconds)throw new InvalidDataException("需要标准 12 秒原始朗读");
            string label=$"v{++index:00}";
            var hash=Convert.ToHexString(SHA256.HashData(Wave(x)));
            Compare(x,label,true,[0]);
            using var doc=JsonDocument.Parse(File.ReadAllText(PathOf(label+".comparison.json")));
            var report=doc.RootElement.GetProperty("report");
            var old=new Dictionary<int,JsonElement>();
            string peer=Path.ChangeExtension(file,"comparison.json");
            if(File.Exists(peer)){
                using var previous=JsonDocument.Parse(File.ReadAllText(peer));
                foreach(var row in previous.RootElement.GetProperty("report").EnumerateArray())
                    if(row.GetProperty("gain").GetInt32()==0)
                        old[row.GetProperty("mode").GetInt32()]=row.GetProperty("metrics").GetProperty("windows").Clone();
            }
            double Value(JsonElement w,string key)=>w.GetProperty(key).GetDouble();
            var input=doc.RootElement.GetProperty("input");
            var raw=input.GetProperty("windows");
            bool usable=input.GetProperty("usable").GetBoolean()&&Value(raw,"contrastDb")>=6;
            string choice="review";double best=double.NegativeInfinity;
            foreach(var row in report.EnumerateArray()){
                var m=row.GetProperty("metrics");var w=m.GetProperty("windows");
                int mode=row.GetProperty("mode").GetInt32();
                int limited=row.GetProperty("limitedFrames").GetInt32();
                double floor=Value(w,"floor"),tail=Value(w,"tail"),speech=Value(w,"speech"),peak=Value(m,"peakDbfs");
                double df=Math.Round(floor-Value(raw,"floor"),3),dt=Math.Round(tail-Value(raw,"tail"),3);
                bool ok=usable&&limited==0&&peak<=-3&&df<=3&&dt<=3&&speech>=Value(raw,"speech")-3&&m.GetProperty("usable").GetBoolean();
                // Preserve dry voice at good contrast. Reward useful noise reduction, not silent output.
                double score=Math.Min(speech-Math.Max(floor,tail),32)-Math.Abs(speech+22)*.35
                    -((mode&256)==0?0:(mode&1024)!=0?.5:1)-((mode&512)!=0?1:0);
                if(ok&&score>best){best=score;choice=row.GetProperty("name").GetString()!;}
                string prior=old.TryGetValue(mode,out var o)?$"{Value(o,"floor")},{Value(o,"tail")}":",";
                csv.Add($"{label},{mode},{floor},{speech},{tail},{peak},{limited},{df},{dt},{prior},{ok}");
            }
            rows.Add(new{label,pcmWaveSha256=hash,oldMetrics=old.Count,usable,candidate=choice});
        }
        File.WriteAllLines(PathOf("review.csv"),csv);
        Json("review",new{rows,scope="offline only; verify by listening and paired endpoint return"});
    }
    static void Timing(string label,List<string> rows){
        long lastD=0,lastP=0;int shared=0,deviceOnly=0,pcOnly=0,periodic=0,previous=-1;
        var device=new List<double>();var pc=new List<double>();
        foreach(var line in rows.Skip(1)){
            var a=line.Split(',');int frame=int.Parse(a[0]);long d=long.Parse(a[1]),p=long.Parse(a[2]);
            if(lastD>0){
                double x=(d-lastD)/1e6,y=(p-lastP)/1000d;
                device.Add(x);pc.Add(y);
                if(x>=120){
                    if(y>=120)shared++;else deviceOnly++;
                    if(previous>=0&&frame-previous==9600)periodic++;
                    previous=frame;
                }else if(y>=120)pcOnly++;
            }
            lastD=d;lastP=p;
        }
        double P99(List<double> a){a.Sort();return a[(int)Math.Ceiling(.99*a.Count)-1];}
        Json(label+".timing",new{intervals=device.Count,deviceP99Ms=P99(device),pcP99Ms=P99(pc),shared,deviceOnly,pcOnly,periodic200=periodic});
    }
}
