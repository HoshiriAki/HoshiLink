using System.Text.RegularExpressions;

static class Cameras {
    public static Lens[] Parse(string output){
        var result=new List<Lens>();
        foreach(var part in output.Split("--camera-id=").Skip(1)){
            var head=Regex.Match(part,@"^([A-Za-z0-9_.-]+)\s+\(([^,]+),[^\n]*?fps=[{\[]([\d, ]+)[}\]]");
            if(!head.Success)continue;
            var rates=Regex.Matches(head.Groups[3].Value,@"\d+").Select(x=>int.Parse(x.Value)).Where(x=>x>0&&x<=Contract.MaxFps).Distinct().ToArray();
            var sizes=Regex.Matches(part.Split("High speed capture")[0],@"(?m)^\s*- (\d{2,5}x\d{2,5})\s*$").Select(x=>x.Groups[1].Value).Where(x=>VideoMode.Area(x)>0).Distinct().ToArray();
            if(sizes.Length>0&&rates.Length>0)result.Add(new(head.Groups[1].Value,head.Groups[2].Value,sizes,rates));
        }
        return result.ToArray();
    }
    public static Lens[] Refine(Lens[] options,string data){
        var rows=data.Split('\n').Select(x=>x.Trim().Split(' ')).Where(x=>x.Length>=3&&x[0]=="HLCAP").ToArray();
        var result=new List<Lens>();
        foreach(var l in options){
            var limits=new Dictionary<string,int[]>();
            foreach(var size in l.Sizes){
                var row=rows.FirstOrDefault(r=>r[1]==l.Id&&r[2]==size);
                if(row!=null)limits[size]=l.Fps.Where(f=>row.Skip(3).Contains(f.ToString())).ToArray();
            }
            var sizes=l.Sizes.Where(x=>!limits.ContainsKey(x)||limits[x].Length!=0).ToArray();
            if(sizes.Length>0)result.Add(l with{Sizes=sizes,Limits=limits});
        }
        return result.ToArray();
    }
    public static async Task<Lens[]> Scan(string serial){
        var path="/data/local/tmp/hoshilink-list-"+Guid.NewGuid().ToString("N")+".jar";
        try{
            await Devices.Adb("-s",serial,"push",Path.Combine(Wire.Root,"scrcpy-server"),path);
            var data=await Devices.Adb("-s",serial,"shell",$"CLASSPATH={path} app_process / com.genymobile.scrcpy.Server 5.2 list_camera_sizes=true");
            var lenses=Parse(data);
            try{
                await Devices.Adb("-s",serial,"push",Path.Combine(Wire.Root,"hoshilink-speaker.jar"),path);
                var limits=await Devices.Adb("-s",serial,"shell",$"chmod 444 {path} && CLASSPATH={path} app_process / link.hoshi.CameraLimits");
                return Refine(lenses,limits);
            }catch(Exception ex) when(ex is IOException or TimeoutException){return lenses;}
        }finally{
            try{await Devices.Adb("-s",serial,"shell","rm","-f",path);}catch(IOException){}catch(TimeoutException){}
        }
    }
}
