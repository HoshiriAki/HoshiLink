// SPDX-License-Identifier: Apache-2.0
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;

static class Log {
    static readonly BlockingCollection<string> queue=new(512);
    static readonly string run=Guid.NewGuid().ToString("N")[..12];
    static readonly ConcurrentQueue<string> recent=new();
    static readonly Thread writer=new(Write){IsBackground=true,Name="HoshiLink.log"};
    static int written,errors,drops,malformed;
    static volatile string location="pending",failure="";
    static Log(){writer.Start();}
    public static void Event(string text){
        string row=$"{DateTime.UtcNow:O} run={run} t={Environment.TickCount64} {text.ReplaceLineEndings(" ")}";
        if(text.StartsWith("mic native ")||text.StartsWith("telemetry ")||text.StartsWith("broker ")||text.StartsWith("mic guard=")||
           text.StartsWith("screen/idle/lock ")||text.StartsWith("panel ")||text.StartsWith("worker ")){
            recent.Enqueue(row);
            while(recent.Count>96)recent.TryDequeue(out _);
        }
        try{if(!queue.TryAdd(row))Interlocked.Increment(ref drops);}
        catch(InvalidOperationException){Interlocked.Increment(ref drops);}
    }
    public static void Invalid(string kind,int count,int field){
        int n=Interlocked.Increment(ref malformed);
        if(n<=8||n%100==0)Event($"telemetry type={kind} count={count} badField={field} total={n}");
    }
    public static string Health(bool export){
        var report=new{run,version=Wire.BuildLabel,location,written=Volatile.Read(ref written),
            errors=Volatile.Read(ref errors),drops=Volatile.Read(ref drops),malformed=Volatile.Read(ref malformed),
            failure,alive=writer.IsAlive};
        string json=JsonSerializer.Serialize(report);
        return export?JsonSerializer.Serialize(new{report,events=recent.ToArray()}):json;
    }
    public static Task Finish(){queue.CompleteAdding();writer.Join(2500);return Task.CompletedTask;}
    static void Write(){
        string[] paths=["local","temp","portable"];
        int preferred=0;
        foreach(var row in queue.GetConsumingEnumerable()){
            for(int n=0;n<paths.Length;n++){
                int pos=(preferred+n)%paths.Length;
                string target=paths[pos];
                try{
                    string dir=target=="local"?Wire.LogDir:target=="portable"?Path.GetFullPath(Path.Combine(Wire.Root,"..","Logs")):Path.Combine(Path.GetTempPath(),"HoshiLink-"+run);
                    Directory.CreateDirectory(dir);
                    string path=Path.Combine(dir,"session.log");
                    if(File.Exists(path)&&new FileInfo(path).Length>=2097152)
                        File.Move(path,Path.Combine(dir,"previous.log"),true);
                    using(var f=new FileStream(path,FileMode.Append,FileAccess.Write,FileShare.ReadWrite|FileShare.Delete)){
                        f.Write(Encoding.UTF8.GetBytes(row+Environment.NewLine));
                    }
                    preferred=pos;location=target;Interlocked.Increment(ref written);break;
                }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){
                    failure=target+"-"+ex.GetType().Name+"-"+ex.HResult.ToString("X8");
                    Interlocked.Increment(ref errors);location="failed";
                }
            }
        }
    }
}
static class Telemetry {
    public static bool Parse(string row,string kind,int count,out long[] values){
        var parts=row.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        values=new long[count];
        if(parts.Length!=count+1||parts[0]!=kind){Log.Invalid(kind,parts.Length,-1);return false;}
        for(int i=0;i<count;i++){
            if(!long.TryParse(parts[i+1],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out values[i])){
                Log.Invalid(kind,parts.Length,i+1);return false;
            }
        }
        bool good=kind=="HLWAVE"?values is [>=0 and <=960,>=0,>=0,0 or 1]:kind is "HLAA" or "HLQUEUE" or "HLPLAY" or "HLREC" or "HLDEVICE" or "HLPC"?values[0]>=0:kind=="HLLEVEL"?values[2]>=0:values[0]>=0&&values[3]>=0&&values[4]>=0&&values[5]>=0&&values[6]>=0;
        if(!good)Log.Invalid(kind,parts.Length,0);
        return good;
    }
}
