using System.IO.Pipes;
using System.Text.Json;

if(args is ["analyze",var path])return Measure.Analyze(path);
bool harness=!OperatingSystem.IsWindows() && args.SequenceEqual(new[]{"simulate"});
if(!harness&&(args.Length!=1||args[0]!="serve")){
    try{
        var reply=await Wire.Send(args.Length>0?string.Join(" ",args):"status");
        Console.WriteLine(JsonSerializer.Serialize(reply));
        return reply.State is "Failed" or "Error"?1:0;
    }catch(Exception ex){Console.Error.WriteLine(ex.GetType().Name);return 2;}
}
using var mutex=new Mutex(false,Wire.Name+".owner",out bool first);
if(!first)return 0;
var session=new Session();
bool exit=false;
async Task<Snapshot> Handle(string command){
    var a=command.Split(' ',StringSplitOptions.RemoveEmptyEntries);
    Snapshot Reply(Device[]? list=null)=>new(session.Busy && (session.State is "Failed" or "Idle")?"Closing":session.State,session.Generation,session.Detail,list??[]);
    Snapshot Reject(string why)=>new("Error",session.Generation,why,[]);
    if(a.Length==0||!Contract.Commands.Contains(a[0]))return Reject("Unknown request");
    switch(a[0]){
        case "devices":return Reply(await Devices.List());
        case "start":case "mic":
            if(session.Busy)return Reject("Already running");
            Mic? mic=null;
            if(a[0]=="mic"){
                if(a.Length is not (4 or 5) || !Contract.Sources.Contains(a[1]) ||
                   !int.TryParse(a[2],out int ms) || !Contract.Buffers.Contains(ms) ||
                   !Contract.Routes.Contains(a[3]))return Reject("mic SOURCE BUFFER ROUTE [alias]");
                mic=new(a[1],ms,a[3]);
                a=a.Length==5?["mic","audio",a[4]]:["mic","audio"];
            }else if(a.Length>3||a.Length<2||!Contract.Modes.Contains(a[1]))return Reject("start 3|1 [alias] or start pattern");
            string? serial=null;
            if(a[1]!="pattern"){
                var devices=await Devices.List();
                var chosen=a.Length==3?devices.SingleOrDefault(d=>d.Id==a[2]):devices.Length==1?devices[0]:null;
                if(chosen==null||chosen.State!="device")return Reject(chosen?.State??"Select one USB device");
                serial=Devices.Serial(chosen.Id);
            }
            session.Begin(a[1],serial,mic);break;
        case "quit":case "stop":
            await session.Stop();await session.Reconcile();exit=a[0]=="quit";break;
    }
    return Reply();
}
try{
 while(!exit){
    if(harness){
        string? line=Console.ReadLine();
        if(line==null)break;
        Console.WriteLine(JsonSerializer.Serialize(await Handle(line)));
        continue;
    }
    using var p=new NamedPipeServerStream(Wire.Name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
    await p.WaitForConnectionAsync();
    try{
        using var r=new StreamReader(p);using var w=new StreamWriter(p){AutoFlush=true};
        var input=await r.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(3));
        if(input==null)continue;
        Snapshot result;
        try{result=await Handle(input);}
        catch(Exception ex){result=new("Error",session.Generation,"Host: "+ex.GetType().Name,[]);}
        await w.WriteLineAsync(JsonSerializer.Serialize(result));
    }catch(IOException){}catch(TimeoutException){}
 }
}finally{await session.Stop();}
return 0;
