using System.Text.RegularExpressions;

static class Cameras {
    public static Lens[] Parse(string output){
        var result=new List<Lens>();
        foreach(var part in output.Split("--camera-id=").Skip(1)){
            var head=Regex.Match(part,@"^([A-Za-z0-9_.-]+)\s+\(([^,]+),[^\n]*?fps=[{\[]([\d, ]+)[}\]]");
            if(!head.Success)continue;
            var rates=Regex.Matches(head.Groups[3].Value,@"\d+").Select(x=>int.Parse(x.Value)).Where(x=>x>0&&x<=480).Distinct().ToArray();
            var sizes=Regex.Matches(part.Split("High speed capture")[0],@"(?m)^\s*- (\d{2,5}x\d{2,5})\s*$").Select(x=>x.Groups[1].Value).Distinct().ToArray();
            if(sizes.Length>0&&rates.Length>0)result.Add(new(head.Groups[1].Value,head.Groups[2].Value,sizes,rates));
        }
        return result.ToArray();
    }
    public static async Task<Lens[]> Scan(string serial){
        var path="/data/local/tmp/hoshilink-list-"+Guid.NewGuid().ToString("N")+".jar";
        try{
            await Devices.Adb("-s",serial,"push",Path.Combine(Wire.Root,"scrcpy-server"),path);
            var data=await Devices.Adb("-s",serial,"shell",$"CLASSPATH={path} app_process / com.genymobile.scrcpy.Server 5.2 list_camera_sizes=true");
            return Parse(data);
        }finally{
            try{await Devices.Adb("-s",serial,"shell","rm","-f",path);}catch(IOException){}catch(TimeoutException){}
        }
    }
}
