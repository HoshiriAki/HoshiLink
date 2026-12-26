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
