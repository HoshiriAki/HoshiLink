// SPDX-License-Identifier: Apache-2.0
using System.Buffers.Binary;
using System.Diagnostics;
using System.Text.Json;
using System.Runtime.InteropServices;
static partial class Lab {
    static Process Spawn(string exe,params string[] args){
        var s=new ProcessStartInfo(Path.Combine(Root,exe)){UseShellExecute=false,RedirectStandardOutput=true,
            RedirectStandardInput=true,RedirectStandardError=true,WorkingDirectory=Root};
        foreach(string arg in args)s.ArgumentList.Add(arg);
        s.Environment.Remove("HOSHILINK_CHECK");s.Environment.Remove("HL_RAW_CHECK");
        return Process.Start(s)??throw new IOException("启动失败");
    }
    static void Kill(Process p){try{if(!p.HasExited)p.Kill();}catch(InvalidOperationException){}}
    static (int code,string output) Run(string exe,params string[] args){
        using var p=Spawn(exe,args);p.StandardInput.Close();
        var read=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();
        if(!p.WaitForExit(exe=="adb.exe"?20000:35000)){Kill(p);throw new TimeoutException(exe);}
        return(p.ExitCode,read.Result);
    }
    static string Adb(params string[] args){
        var r=Run("adb.exe",args);if(r.code!=0)throw new IOException("ADB 失败，请检查 USB 调试授权");return r.output;
    }
    static int Int(Stream s){Span<byte> b=stackalloc byte[4];s.ReadExactly(b);return BinaryPrimitives.ReadInt32BigEndian(b);}
    static JsonElement Header(Stream s){
        int pos=0;ReadOnlySpan<byte> magic="HLAB01"u8;
        for(int i=0;i<65536&&pos<magic.Length;i++){
            int v=s.ReadByte();if(v<0)throw new EndOfStreamException("没有设备应答，请检查授权、录音权限和设备占用");
            pos=v==magic[pos]?pos+1:v==magic[0]?1:0;
        }
        int n=Int(s);if(pos!=magic.Length||n<2||n>1048576)throw new InvalidDataException("设备头错误");
        byte[] data=new byte[n];s.ReadExactly(data);return JsonSerializer.Deserialize<JsonElement>(data);
    }
    static void Device(Action<string,string> action,bool native=false){
        string id=Adb("-d","get-serialno").Trim();
        if(string.IsNullOrEmpty(id)||id=="unknown")throw new IOException("请仅连接一台已授权的 USB 设备");
        string jar="/data/local/tmp/hl-lab-"+Guid.NewGuid().ToString("N")+(native?"":".jar");
        try{
            Adb("-s",id,"push",Path.Combine(Root,native?"hl-aaudio":"hoshilink-speaker.jar"),jar);
            Adb("-s",id,"shell","chmod",native?"500":"444",jar);
            action(id,jar);
        }finally{Adb("-s",id,"shell","rm","-f",jar);}
    }
    static void Take(string id,string jar,string label,string src="",string dir="system",double zoom=0,int seconds=0,bool space=false,string policy="lock"){
        string cmd=$"CLASSPATH={jar} app_process / link.hoshi.MicLab";
        if(label=="array")cmd+=" array";
        if(seconds>0)cmd+=$" {src} {dir} {zoom} {seconds} {policy}";
        if(policy=="aaudio")cmd=$"{jar} {seconds}";
        using var p=Spawn("adb.exe","-s",id,"exec-out",cmd);
        using var timer=new Timer(_=>Kill(p),null,(seconds+25)*1000,Timeout.Infinite);
        p.StandardInput.Close();var errors=p.StandardError.ReadToEndAsync();
        try{
            Stream s=p.StandardOutput.BaseStream;var start=Header(s);
            Json(label+".device",start);
            if(start.TryGetProperty("error",out _))throw new IOException("设备采集不可用，见 device.json");
            if(label=="array"){
                if(!start.GetProperty("trials").EnumerateArray().Any(t=>t.GetProperty("status").GetString()=="measured"))Environment.ExitCode=3;
                Console.WriteLine("阵列结果见 array.device.json，通道差异不证明独立物理输入");return;
            }
            if(seconds==0){Console.WriteLine("已获取设备与麦克风清单");return;}
            if(start.GetProperty("hz").GetInt32()!=H||start.GetProperty("channels").GetInt32()!=2||start.GetProperty("encoding").GetInt32()!=2)
                throw new InvalidDataException();
            bool script=!space&&seconds==Plan.voiceSeconds;
            Console.WriteLine(space?"正在测量，请保持安静":script?"保持安静，等提示再说话":"开始录音");
            Task<bool>? play=space?Task.Run(()=>{Thread.Sleep(900);return PlaySound(Wave(Stimulus()),IntPtr.Zero,6);}):null;
            byte[] pcm=new byte[seconds*H*4],stamp=new byte[8];
            int at=0,last=-1;long prev=0,prior=0;var clock=Stopwatch.StartNew();
            var timing=new List<string>{"endFrame,deviceReadNs,pcArrivalUs"};
            double devGap=0,pcGap=0;int late=0;
            while(true){
                int n=Int(s);if(n==0)break;
                if(n<0||n>1920||n%4!=0||at+n>pcm.Length)throw new InvalidDataException("音频块越界");
                s.ReadExactly(stamp);s.ReadExactly(pcm.AsSpan(at,n));at+=n;
                long tick=BinaryPrimitives.ReadInt64BigEndian(stamp),now=clock.Elapsed.Ticks/10;
                if(prev>0){devGap=Math.Max(devGap,(tick-prev)/1e6);pcGap=Math.Max(pcGap,(now-prior)/1000.0);if(now-prior>=120000)late++;}
                prev=tick;prior=now;timing.Add($"{at/4},{tick},{now}");
                int sec=at/(H*4);
                if(sec!=last){
                    last=sec;
                    if(script&&sec==2)Console.WriteLine("开始说话，保持距离和正常音量");
                    if(script&&sec==9)Console.WriteLine("停止说话，保持安静");
                    if(!space)Console.WriteLine($"{sec}/{seconds} s");
                }
            }
            if(at!=pcm.Length)throw new InvalidDataException("录音不完整");
            var end=Header(s);var x=MemoryMarshal.Cast<byte,short>(pcm.AsSpan()).ToArray();
            if(label!="clock")Save(label,x);
            File.WriteAllLines(PathOf(label+".csv"),timing);
            Timing(label,timing);
            Json(label+".take",new{policy,src,dir,zoom,seconds,end,maxDeviceReadGapMs=devGap,maxPcGapMs=pcGap,pcGaps120=late,metrics=Metrics(x,script)});
            if(label=="clock"&&(!x.Any(v=>v!=0)||end.TryGetProperty("overflow",out var over)&&over.GetInt32()!=0))
                throw new IOException("无有效输入或设备溢出");
            if(play!=null){
                if(!play.Result)throw new IOException("默认播放设备不支持测试音");
                Json(label+".space",Space(x));
            }
        }finally{if(!p.WaitForExit(1500))Kill(p);}
    }
}
