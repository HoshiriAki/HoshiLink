// SPDX-License-Identifier: Apache-2.0
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
static partial class Lab {
    record Recipe(string version,int voiceSeconds,int spaceSeconds,JsonElement[][] profiles,int[] gains,int[] snr,int[] bands,string[] sources,string[] directions);
    static readonly string Root=AppContext.BaseDirectory;
    static readonly Recipe Plan=JsonSerializer.Deserialize<Recipe>(File.ReadAllText(Path.Combine(Root,"plan.json")))!;
    static readonly int[] Bands=Plan.bands;
    static readonly string Folder=Path.GetFullPath(Path.Combine(Root,"..","Results",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Environment.ProcessId));
    static string PathOf(string file)=>Path.Combine(Folder,file);
    static void Json(string label,object data)=>File.WriteAllText(PathOf(label+".json"),JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true}));
    static void Save(string label,short[] x)=>File.WriteAllBytes(PathOf(label+".wav"),Wave(x));
    static short[] Dsp(short[] x,int flags,out string info){
        using var p=Spawn("Engine.exe","voice",flags.ToString());
        using var timer=new Timer(_=>Kill(p),null,60000,Timeout.Infinite);
        var err=p.StandardError.ReadToEndAsync();
        var input=Task.Run(()=>{using var w=p.StandardInput.BaseStream;w.Write(MemoryMarshal.AsBytes(x.AsSpan()));});
        var output=new short[x.Length];
        var stream=p.StandardOutput.BaseStream;stream.ReadExactly(MemoryMarshal.AsBytes(output.AsSpan()));
        input.GetAwaiter().GetResult();
        if(stream.ReadByte()!=-1||!p.WaitForExit(5000)||p.ExitCode!=0)throw new IOException("DSP 处理失败");
        info=err.Result.Trim();return output;
    }
    static void Compare(short[] x,string prefix,bool scripted,int[] gains,short[]? reference=null){
        int n=x.Length/960*960;
        if(n!=x.Length)x=x[..n];
        if(reference!=null)reference=reference[..n];
        var report=new List<object>();
        if(!scripted)Save(prefix+"-input",x);
        (int code,string tag)[] modes=[(0,"bypass"),(256,"rnnoise"),(512,"agc"),(768,"both"),
            (1280,"dynamic"),(1792,"dynamic-agc")];
        foreach(int gain in gains)foreach(var (mode,tag) in modes){
            string name=$"{prefix}-{tag}-{gain}";
            var y=Dsp(x,mode+12+gain,out string stats);
            bool bypass=mode==0&&gain==0;
            if(bypass&&!x.SequenceEqual(y))throw new Exception("旁路数据不一致");
            if(!bypass)Save(name,y);
            int lag=0;
            if(mode%512==256){
                var original=reference??x;
                int c=Rms(original,0,n/2,1)>Rms(original,0,n/2,0)?1:0;
                lag=Align(original,y,0,960,c,c,Math.Max(1,n/32000)).lag;
            }
            report.Add(new{name,gain,mode,lag,limitedFrames=uint.Parse(stats.Split(' ')[0]),finalAutoDb=double.Parse(stats.Split(' ')[1]),
                siSdrDb=reference==null?null:Quality(reference,y,lag),metrics=Metrics(y,scripted)});
            Console.WriteLine(name);
        }
        Json(prefix+".comparison",new{input=Metrics(x,scripted),report});
    }
    static void Output(string route){
        if(route!="steam"&&route!="steam-raw"&&route!="cable")throw new ArgumentException("steam | cable");
        var r=Run("Engine.exe",route);
        Console.WriteLine(r.output);Json("return",new{route,r.code,r.output});
        if(r.code!=0)Environment.ExitCode=r.code;
    }
    static void Check(bool condition){if(!condition)throw new Exception("自检失败");}
    static void SelfTest(){
        var x=new short[H*4];var rnd=new Random(11);
        for(int i=0;i<x.Length/2;i++)x[i*2]=x[i*2+1]=(short)rnd.Next(-3500,3501);
        Save("test",x);Check(x.SequenceEqual(Read(PathOf("test.wav"))));
        var z=new short[x.Length];x.AsSpan(0,x.Length-22).CopyTo(z.AsSpan(22));Check(Align(x,z,-20,20).lag==11);
        Check(Quality(x,z,11)>80&&Quality(x,new short[x.Length],0)==null);
        var noise=new short[x.Length];for(int i=0;i<noise.Length;i++)noise[i]=(short)rnd.Next(-500,501);
        var mix=Mix(x,noise,10);Check(Math.Abs(Quality(x,mix,0)!.Value-10)<.25);
        Compare(mix,"test",false,[0,6],x);
        var signal=Stimulus();var space=new short[9*H*2];signal.CopyTo(space,H*2);
        Check(Locate(space,signal,0,0).begin==H&&Locate(space,signal,1,1).begin==H+Side);
        var test=JsonSerializer.SerializeToElement(Space(space));Check(test[0].GetProperty("valid").GetBoolean()&&!test[1].GetProperty("valid").GetBoolean());
        Check(Math.Abs(test[3].GetProperty("bands")[3].GetProperty("relativeDb").GetDouble())<.1);
        using var data=new MemoryStream("logHLAB01\0\0\0\x02{}"u8.ToArray());Check(Header(data).ValueKind==JsonValueKind.Object);
        try{Header(new MemoryStream("HLAB01\x7f\0\0\0"u8.ToArray()));throw new Exception();}catch(InvalidDataException){}
        Console.WriteLine("PASS lab WAV, lag, silence, SI-SDR, controlled mixture, 12 DSP paths, spatial delay/bands/crosstalk, metadata bounds");
    }
    static void Archive(){
        var files=Directory.GetFiles(Folder).Order().ToArray();
        using var zip=ZipFile.Open(PathOf("Summary.zip"),ZipArchiveMode.Create);
        foreach(string path in files.Where(f=>f.EndsWith(".json")||f.EndsWith(".csv")))zip.CreateEntryFromFile(path,Path.GetFileName(path));
        File.WriteAllLines(PathOf("SHA256SUMS.txt"),files.Select(f=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)))+"  "+Path.GetFileName(f)));
        Console.WriteLine("结果目录 "+Folder);
    }
    static void Menu(){
        Console.WriteLine("HoshiLink Mic Lab "+Plan.version+"  |  不上传数据");
        Console.WriteLine("1 硬件清单   2 六组对照录音   3 单次录音及降噪对照   4 空间声学");
        Console.WriteLine("5 Steam 回环   6 VB-CABLE 回环   7 离线自检   8 离线调参   9 参考混音   R 回放旧版 12 秒原始录音   A 阵列   C Steam 补偿校验   Q 退出");
    }
    static string Ask(string prompt){Console.WriteLine(prompt);return (Console.ReadLine()??"").Trim().Trim('"');}
    static void Main(string[] args){
        Console.OutputEncoding=Encoding.UTF8;
        if(args.Length==0){
            Menu();
            args=Ask("请选择") switch{
                "C" or "c"=>["return","steam"],"A" or "a"=>["array"],"1"=>["probe"],"2"=>["matrix"],"3"=>["voice"],"4"=>["space"],
                "5"=>["return","steam"],"6"=>["return","cable"],"7"=>["selftest"],
                "R" or "r"=>["replay",Ask("输入原始 12 秒 WAV 路径")],"8"=>["tune",Ask("输入 WAV 路径")],"9"=>["mix",Ask("干净语音 WAV"),Ask("环境噪声 WAV")],_=>[]};
        }
        if(args.Length==0)return;
        bool yes=args[^1]=="--yes";
        if(yes)args=args[..^1];
        if(args.Length==0)return;
        string op=args[0];
        if(op is "voice" or "take" or "space" && args.Length>1 && !Plan.sources.Contains(args[1])){Environment.ExitCode=2;return;}
        if(op is "compare-input" or "array" or "clock" or "voice" or "matrix" or "space" or "return" or "take"){
            Console.WriteLine("请退出通话、直播、监听及 HoshiLink 后台。录音保存在本机。");
            if(op=="space")Console.WriteLine("默认播放设备将发声。请摘下耳机，用外放并调低音量。");
            if(op=="return")Console.WriteLine("测试音将进入指定虚拟麦克风。测试同时分析该播放端点的混音和录音端返回，不保存音频。");
            if(!yes&&Ask("确认周围人员同意并开始？ 输入 YES")!="YES")return;
        }
        Directory.CreateDirectory(Folder);
        Json("session",new{Plan.version,op,utc=DateTime.UtcNow,windows=Environment.OSVersion.VersionString});
        try{
            switch(op){
                case "review":Review(args[1..]);break;
                case "array":Device((id,jar)=>Take(id,jar,"array"));break;
                case "compare-input":{
                    string input=args[1];
                    if(input is not ("aaudio" or "record"))throw new ArgumentException();
                    Device((id,jar)=>Take(id,jar,"input","mic",seconds:12,policy:input=="record"?"lock":input),input=="aaudio");
                    break;
                }
                case "clock":{
                    string policy=args[1],source=args[2];int duration=int.Parse(args[3]);
                    if(policy is not ("legacy" or "lock" or "paced" or "compact" or "aaudio")||(policy is "compact" or "aaudio")&&source!="mic"||!Plan.sources.Contains(source)||duration<10||duration>120)
                        throw new ArgumentException("clock legacy|lock|paced|compact|aaudio source seconds");
                    Device((id,jar)=>Take(id,jar,"clock",source,seconds:duration,policy:policy),policy=="aaudio");break;
                }
                case "selftest":SelfTest();break;
                case "return":Output(args[1]);break;
                case "replay":{
                    var original=Read(args[1]);
                    if(original.Length!=2*H*Plan.voiceSeconds)throw new InvalidDataException("replay 需要 12 秒标准朗读，其他录音请用 tune");
                    Save("replay",original);Compare(original,"replay",true,[0]);break;}
                case "analyze":Json("analysis",Metrics(Read(args[1])));break;
                case "tune":Compare(Read(args[1]),"tune",false,args.Length>2?[Math.Clamp(int.Parse(args[2]),-12,42)]:Plan.gains);break;
                case "mix":{
                    var clean=Read(args[1]);var noise=Read(args[2]);
                    foreach(int snr in Plan.snr)Compare(Mix(clean,noise,snr),"snr"+snr,false,[0],clean);break;}
                case "probe":case "matrix":case "voice":case "take":case "space":
                    if(op=="probe"){
                        var r=Run("Engine.exe","probe");Json("endpoints",new{r.code,r.output});Console.WriteLine(r.output);
                    }
                    Device((id,jar)=>{
                        Take(id,jar,"hardware");
                        if(op=="probe")return;
                        if(op=="matrix"){
                            int failed=0,index=0;
                            foreach(var a in Plan.profiles){
                                string src=a[0].GetString()!,dir=a[1].GetString()!;
                                string label=$"{++index:00}-{src}-{dir}";
                                Console.WriteLine(label);
                                if(!yes&&Ask("准备好后按回车，Q 停止")=="Q"){Environment.ExitCode=2;break;}
                                try{Record(id,jar,label,src,dir,a[2].GetDouble(),Plan.voiceSeconds,false,true);}
                                catch(Exception ex){failed++;Console.WriteLine(ex.Message);Json(label+".error",new{ex.Message});}
                            }
                            if(failed>0)Environment.ExitCode=1;return;
                        }
                        bool room=op=="space";
                        Record(id,jar,op,args.ElementAtOrDefault(1)??"mic-unprocessed",args.ElementAtOrDefault(2)??"system",
                            args.Length>3?double.Parse(args[3]):.65,room?Plan.spaceSeconds:op=="take"?int.Parse(args[4]):Plan.voiceSeconds,room,op=="voice");
                    });break;
                default:throw new ArgumentException("未知命令，见使用指南");
            }
        }catch(Exception ex){
            Environment.ExitCode=1;Console.Error.WriteLine(ex.Message);Json("error",new{kind=ex.GetType().Name});
        }finally{Archive();}
    }
    static void Record(string id,string jar,string label,string src,string dir,double zoom,int seconds,bool room,bool compare){
        if(!Plan.sources.Contains(src)||!Plan.directions.Contains(dir)||!double.IsFinite(zoom)||Math.Abs(zoom)>1||seconds<1||seconds>120)
            throw new ArgumentException("录音参数无效");
        Take(id,jar,label,src,dir,dir=="system"?0:zoom,seconds,room);
        if(compare)Compare(Read(PathOf(label+".wav")),label,true,[0]);
    }
}
