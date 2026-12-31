using System.Text.Json;

record CameraChoice(string Lens,string Size,string Rate,int Profile);
record Preferences {
    public int Theme {get;init;}
    public int TrayTheme {get;init;}
    public int Surface {get;init;}
    public int StartPage {get;init;}
    public int CloseChoice {get;init;}
    public bool Motion {get;init;}=true;
    public Timing? Tuning {get;init;}
    public string? DeviceKey {get;init;}
    public bool Automatic {get;init;}=true;
    public bool Discovery {get;init;}=true;
    public bool AutoLens {get;init;}=true;
    public int Cadence {get;init;}
    public int Reader {get;init;}
    public int Direction {get;init;}
    public int Input {get;init;}=1;
    public int Route {get;init;}
    public int Buffer {get;init;}
    // The original communication preset opts in by default, including W07 upgrades.
    public string? EchoModes {get;init;}
    public int EchoMask {get;init;}=8;
    public int Voice {get;init;}=12;
    public bool Preview {get;init;}=true;
    public int Policy {get;init;}=1;
    public int Orientation {get;init;}
    public CameraChoice? Camera {get;init;}
    public string PlaybackId {get;init;}="default";
    public int Latency {get;init;}
    public int Gain {get;init;}=60;
    public bool Mute {get;init;}
    public bool Solo {get;init;}
    public static Preferences? Read(string path){
        try{
            if(!File.Exists(path)||new FileInfo(path).Length>16384)return null;
            var value=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path));
            if(value==null)return null;
            return value with{
                CloseChoice=WindowPolicy.Close(value.CloseChoice,true),
                Tuning=value.Tuning is {Valid:true}?value.Tuning:null,
                DeviceKey=Wireless.ValidKey(value.DeviceKey)?value.DeviceKey:null,
                PlaybackId=value.PlaybackId!=null&&Playback.Valid(value.PlaybackId)?value.PlaybackId:"default",
                EchoMask=value.EchoMask is >=0 and <16?value.EchoMask:8,
                Gain=Math.Clamp(value.Gain,0,100),
                Voice=value.Voice is >=0 and <2048&&(value.Voice&255)<=Contract.GainLimit+12?value.Voice:12
            };
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException){return null;}
    }
    public void Write(string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary=path+".tmp";
        File.WriteAllText(temporary,JsonSerializer.Serialize(this));
        File.Move(temporary,path,true);
    }
}

// Persist the chosen values, never consent to use them on the next launch.
record Timing(int Status=Contract.StatusMs,int Scan=Contract.RefreshMs,int Qr=120,
              int Meter=33,int Voice=100,int Volume=120){
    public bool Valid=>Status is >=50 and <=250 && Scan is >=1500 and <=30000 &&
        Qr is >=30 and <=180 && Meter is >=16 and <=100 &&
        Voice is >=50 and <=600 && Volume is >=50 and <=600;
}
static class WindowPolicy {
    public static int Close(int choice,bool tray)=>choice==1&&!tray?0:choice is 1 or 2?choice:0;
    public static string Mark(int choice,bool lightTaskbar)=>choice switch{
        1=>"Tray-Dark",2=>"Tray-Light",3=>"App",_=>lightTaskbar?"Tray-Light":"Tray-Dark"
    };
}
