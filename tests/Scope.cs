var count=0;
foreach (var direction in new[]{"forward","reverse"})
foreach (var module in new[]{"camera","speaker","display"})
foreach (var generation in new[]{41,42,43})
foreach (var key in new[]{"a","b"})
foreach (var target in new[]{"x","y"})
foreach (var device in new[]{"one","two"}){
    var lease=new Lease("one",42,module,direction,"a","x");
    var match=Devices.Owns(lease,generation,$"external c d\n{device} {key} {target}\n");
    // Reverse listings are scoped by -s, first column is the transport label.
    if(match!=(generation==42 && key=="a" && target=="x" && (device=="one"||direction=="reverse")))
        throw new Exception("scope mismatch");
    count++;
}
Console.WriteLine($"PASS {count} exact-match ownership checks");
var a1=new Device("a","A","device");
var b1=new Device("b","B","device");
var locked=a1 with{State="unauthorized"};
if(Selection.Pick([locked,b1],null,false)!=1||Selection.Pick([a1,b1],null,false)!=-1||
   Selection.Pick([b1],"a",true)!=-1||Selection.Pick([b1,a1],"a",true)!=1||
   Selection.Pick([b1],"a",false)!=0||Selection.Pick([locked],null,false)!=-1)
    throw new Exception("device policy");
Console.WriteLine("PASS USB selection, authorization, pinning and reorder");
var scan=Cameras.Parse("""
  --camera-id=0    (back, 4128x3096, fps={15, 20, 24, 30}, zoom-range=[1.0, 5.0])
      - 1920x1080
      - 1280x720
      High speed capture (--camera-high-speed):
      - 640x480 (fps=[120, 240])
  --camera-id=3    (front, 4000x3000, fps=[15, 20, 24, 30])
      - 3840x2160
      - 1920x1080
""");
if(scan.Length!=2||scan[1].Id!="3"||scan[0].Sizes.Length!=2||scan[1].Fps.Length!=4)throw new Exception("camera parser");
Console.WriteLine("PASS camera ids, normal sizes, rates, high speed isolation");
var dynamicLens=Cameras.Refine([new Lens("3","front",["4000x3000","2992x2992","1920x1440","1728x1080","1440x1440","1280x720"],[15,20,24,30])],
    "HLCAP 3 4000x3000 15\nHLCAP 3 2992x2992 15 20 24\nHLCAP 3 1728x1080 30")[0];
var selected=new Capture("1440x1440",24,0,"auto");
var plan=VideoMode.Plan(selected,dynamicLens);
if(plan[0]!=new VideoMode("1440x1440",24,0)||plan.Any(v=>!dynamicLens.Supports(v.Size,v.Fps))
   ||plan.Length!=51||plan.Any(v=>v.Size=="4000x3000"&&v.Fps==30)||VideoMode.Area("4001x3000")!=0
   ||VideoMode.Plan(selected with{Policy="native"},dynamicLens).Length!=1
   ||VideoMode.Plan(selected with{Policy="compat"},dynamicLens).Length!=84)throw new Exception("video policy");
Console.WriteLine("PASS device sizes, per-size FPS intersection, native and compatibility catalogs");
var transports=Devices.Parse("""
List of devices attached
UNIT123 unauthorized transport_id:1
192.0.2.8:37501 device model:Tablet
adb-test-a1._adb-tls-connect._tcp device model:Tablet
adb-test-a1._adb-tls-pairing._tcp device
emulator-5554 device
192.0.2.8:65536 device
""");
if(transports.Length!=3||!Selection.CanRetry(transports)||transports.Skip(1).Any(x=>!x.Id.StartsWith("WiFi-"))
    ||Devices.Serial(transports[1].Id)!="192.0.2.8:37501"||transports[1].Id==transports[2].Id
    ||Selection.Pick(transports,null,false)!=-1)throw new Exception("wireless transports");
if(!Devices.SafeRetry("UNIT123 unauthorized transport_id:1")||!Devices.SafeRetry("UNIT123 offline")
    ||Devices.SafeRetry("UNIT123 unauthorized\nemulator-5554 offline")||Devices.SafeRetry("192.0.2.8:37501 offline")
    ||Devices.SafeRetry("UNIT123 device"))throw new Exception("reconnect scope");
if(!Wireless.Code("001234")||Wireless.Code("12345x")||Wireless.Code("1234567")||
   new[]{"192.0.2.8:0","256.0.0.0:5555","1:2","127.0.0.1:80 --help","1.2.3.4:65536"}.Any(Wireless.Endpoint))
    throw new Exception("wireless input");
for(int bits=0;bits<16;bits++)
    if(Wireless.Discover((bits&1)!=0,(bits&2)!=0,(bits&4)!=0,(bits&8)!=0)!=(bits==1))
        throw new Exception("discovery gate");
Console.WriteLine("PASS USB retry scope, wireless transports, input and all 16 discovery states");
var services="other _adb-tls-pairing._tcp 192.0.2.9:7890\nstudio-demo _adb-tls-connect._tcp 192.0.2.5:37000\nstudio-demo _adb-tls-pairing._tcp. 192.0.2.5:47890";
if(Wireless.MatchService(services,"studio-demo")!="192.0.2.5:47890"||
   Wireless.MatchService(services,"studio-de")!=null||
   Wireless.MatchService(services+"\nstudio-demo _adb-tls-pairing._tcp 192.0.2.3:5555","studio-demo")!=null)
    throw new Exception("pairing service isolation");
Console.WriteLine("PASS exact QR instance and service, ambiguous response ignored");
var remembered=Wireless.GuidKey("Successfully paired to 192.0.2.1:3333 [guid=adb-unittest-123]")!;
var changed="adb-unittest-123 _adb-tls-connect._tcp. 192.0.2.9:48761";
var online=Devices.Parse("adb-unittest-123._adb-tls-connect._tcp device model:Tablet transport_id:17").Single();
if(online.Transport!=17||online.Key!=remembered||Wireless.Resolve(changed,remembered)!="192.0.2.9:48761"||
    Wireless.Resolve(changed+"\nadb-unittest-123 _adb-tls-connect._tcp 192.0.2.2:40000",remembered)!=null||
    Wireless.Resolve(changed.Replace("connect","pairing"),remembered)!=null||
    Wireless.Resolve(changed.Replace("123","124"),remembered)!=null||
    Wireless.SerialKey("192.0.2.9:48761")!=null||
    Selection.Remembered([b1,online],remembered,"old",true)!=1||
    Selection.Remembered([b1],remembered,null,false)!=-1||
    Selection.Remembered([online,online with{Id="other"}],remembered,null,false)!=-1)throw new Exception("preferred device");
Console.WriteLine("PASS pairing GUID, new endpoint, transport, pinned alias recovery, ambiguous and absent device");
var temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString(),"settings.json");
try{
    var state=new Preferences{DeviceKey=remembered,Gain=17,Camera=new("3","1280x720","24",5),Voice=777,AutoLens=false,Preview=false,Solo=true};
    state.Write(temp);
    if(Preferences.Read(temp)!=state||File.ReadAllText(temp).Contains("adb-unittest"))throw new Exception("storage");
    (state with{Gain=700,PlaybackId="invalid",DeviceKey="192.0.2.9:48761"}).Write(temp);
    if(Preferences.Read(temp) is not {Gain:100,PlaybackId:"default",DeviceKey:null})throw new Exception("validation");
    File.WriteAllText(temp,"{");
    if(Preferences.Read(temp)!=null)throw new Exception("invalid file");
}finally{Directory.Delete(Path.GetDirectoryName(temp)!,true);}
Console.WriteLine("PASS preference roundtrip, bounds, corruption and no raw device name");
foreach(bool trayPresent in new[]{true,false}){
    if(WindowPolicy.Close(0,trayPresent)!=0||WindowPolicy.Close(1,trayPresent)!=(trayPresent?1:0)||
       WindowPolicy.Close(2,trayPresent)!=2||WindowPolicy.Close(-1,trayPresent)!=0||
       WindowPolicy.Close(3,trayPresent)!=0)throw new Exception("close policy");
}
foreach(bool light in new[]{true,false}){
    if(WindowPolicy.Mark(0,light)!=(light?"Tray-Light":"Tray-Dark")||WindowPolicy.Mark(1,light)!="Tray-Dark"||
       WindowPolicy.Mark(2,light)!="Tray-Light"||WindowPolicy.Mark(3,light)!="App")throw new Exception("tray theme");
}
if(!new Timing().Valid||!new Timing(50,1500,30,16,50,50).Valid||!new Timing(250,30000,180,100,600,600).Valid||
    new Timing(Status:49).Valid||new Timing(Scan:30001).Valid||new Timing(Qr:181).Valid||
    new Timing(Meter:15).Valid||new Timing(Voice:49).Valid||new Timing(Volume:601).Valid)
    throw new Exception("advanced limits");
var opt=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString(),"preferences.json");
try{
    var v=new Preferences{Theme=2,TrayTheme=3,Surface=1,Motion=false,StartPage=3,CloseChoice=1,Tuning=new Timing(150,5000,80,50,150,200)};
    v.Write(opt);
    if(Preferences.Read(opt)!=v)throw new Exception("theme persistence");
    (v with{Tuning=new Timing(Scan:0),CloseChoice=78}).Write(opt);
    if(Preferences.Read(opt) is not {Tuning:null,CloseChoice:0})throw new Exception("bad values");
    File.WriteAllText(opt,"{\"Gain\":37,\"Discovery\":false}");
    if(Preferences.Read(opt) is not {Gain:37,Discovery:false,CloseChoice:0,Motion:true,Theme:0,TrayTheme:0,Tuning:null})
        throw new Exception("old preferences");
}finally{Directory.Delete(Path.GetDirectoryName(opt)!,true);}
Console.WriteLine("PASS tray themes, close with and without tray, timing bounds, W05 migration and stored settings");
