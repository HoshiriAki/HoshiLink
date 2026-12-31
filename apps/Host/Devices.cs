using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
record Lease(string Serial,long Generation,string Purpose,string Direction,string Local,string Peer);
static class Devices {
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string,string> aliases=new();
    static readonly string salt=Guid.NewGuid().ToString();
    public static string Alias(string serial)=>(Wireless.Endpoint(serial)||Wireless.Mdns(serial)?"WiFi-":"USB-")+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt+serial)))[..10];
    public static string? Serial(string id)=>aliases.GetValueOrDefault(id);
    public static Device[] Parse(string data){
        List<Device> result=[];
        foreach(var line in data.Split('\n')){
            var a=line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
            if(a.Length<2||a[0].StartsWith("emulator-")||a[0].Contains("_adb-tls-pairing")||
                !(Wireless.Endpoint(a[0])||Wireless.Mdns(a[0])||Regex.IsMatch(a[0],@"^[a-zA-Z0-9_][a-zA-Z0-9_.-]*$"))||a[1] is not ("device" or "offline" or "unauthorized"))continue;
            var id=Alias(a[0]); aliases[id]=a[0];
            ulong.TryParse(a.FirstOrDefault(x=>x.StartsWith("transport_id:"))?[13..],out var transport);
            result.Add(new(id,a.FirstOrDefault(x=>x.StartsWith("model:"))?[6..]??"Android",a[1],Wireless.SerialKey(a[0]),transport));
        }
        return result.ToArray();
    }
    public static bool SafeRetry(string raw)=>Selection.CanRetry(Parse(raw))&&
        raw.Split('\n').Count(row=>row.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries)
            is [_,"offline" or "unauthorized",..])==1;
    public static Process Spawn(string exe,IEnumerable<string> args,Dictionary<string,string>? env=null){
        var info=new ProcessStartInfo(Path.Combine(Wire.Root,exe)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Wire.Root};
        foreach(var s in args)info.ArgumentList.Add(s);
        if(env!=null)foreach(var (k,v) in env)info.Environment[k]=v;
        var p=Process.Start(info)!;p.BeginErrorReadLine();return p;
    }
    public static async Task<string> Adb(params string[] args){
        using var p=Spawn("adb.exe",args);
        var data=p.StandardOutput.ReadToEndAsync();
        try{await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));}
        catch{if(!p.HasExited)p.Kill();throw;}
        if(p.ExitCode!=0)throw new IOException("adb");
        return await data;
    }
    public static async Task<Device[]> List()=>Parse(await Adb("devices","-l"));
    // The UI requests discovery only while idle. Health checks still use List().
    public static async Task<Device[]> Browse(string? preferred){
        var devices=await List();
        bool seek=Wireless.ValidKey(preferred)&&preferred!.StartsWith("W-")&&
            !devices.Any(d=>d.State=="device"&&d.Key==preferred);
        if(!seek&&!devices.Any(d=>d.State=="device"&&d.Key==null))return devices;
        try{
            var rows=await Adb("mdns","services");
            var services=Wireless.Services(rows).Distinct().ToArray();
            var address=Wireless.Resolve(rows,preferred);
            if(address!=null&&!devices.Any(d=>d.State=="device"&&Serial(d.Id)==address)){
                // The daemon normally connects paired TLS services automatically.
                // Only retry the one remembered service, never a cached IP.
                await Adb("connect",address);
                devices=await List();
            }
            foreach(var d in devices.Where(d=>d.Key==null&&d.State=="device").ToArray()){
                var matches=services.Where(x=>x.Address==Serial(d.Id)).ToArray();
                if(matches.Length==1&&Wireless.Resolve(rows,matches[0].Key)==matches[0].Address)
                    devices[Array.IndexOf(devices,d)]=d with{Key=matches[0].Key};
            }
        }catch(IOException){}catch(TimeoutException){}
        return devices;
    }
    public static async Task<Lease> Create(string serial,long generation,string purpose,string scid){
        var peer="localabstract:scrcpy_"+scid;
        var port=(await Adb("-s",serial,"forward","--no-rebind","tcp:0",peer)).Trim();
        if(!ushort.TryParse(port,out var n)||n==0)throw new IOException();
        return new(serial,generation,purpose,"forward","tcp:"+n,peer);
    }
    public static bool Owns(Lease l,long generation,string listing)=>generation==l.Generation &&
        listing.Split('\n').Any(row=>row.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries) is [var id,var key,var value]
          && (l.Direction=="reverse" || id==l.Serial) && key==l.Local && value==l.Peer);
    public static async Task Release(Lease lease,long generation){
        var list=await Adb("-s",lease.Serial,lease.Direction,"--list");
        if(Owns(lease,generation,list))await Adb("-s",lease.Serial,lease.Direction,"--remove",lease.Local);
    }
}
