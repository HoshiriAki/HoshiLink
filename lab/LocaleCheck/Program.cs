using System.Text;
using System.Text.RegularExpressions;
var baseline=Loc.Load("zh-CN");
if(baseline.Count!=497 || Loc.Names.Length!=16 || Loc.Codes.Length!=16)throw new Exception();
foreach(var code in Loc.Codes){
 var items=Loc.Load(code);
 if(!items.Keys.ToHashSet().SetEquals(baseline.Keys))throw new Exception(code);
 foreach(var (k,value) in items){
  if(string.IsNullOrWhiteSpace(value)||!Regex.Matches(k,@"\{[^}]*\}").Select(x=>x.Value).SequenceEqual(Regex.Matches(value,@"\{[^}]*\}").Select(x=>x.Value)))throw new Exception(k);
  if(value.Contains('{'))CompositeFormat.Parse(value);
 }
 Console.WriteLine(code+" "+items["设置"]+" "+items["在浏览器中打开 ↗"]);
}
if(Loc.Match("zh-HK")!="zh-TW"||Loc.Match("zh-Hans-CN")!="zh-CN"||Loc.Match("pt-PT")!="pt-BR"||Loc.Match("es-MX")!="es"||Loc.Match("xx-YY")!="en")throw new Exception();
if(args.Length==2&&args[0]=="isolated"&&!OperatingSystem.IsWindows()&&Environment.GetEnvironmentVariable("HOSHI_LOCALE_TEST")=="1"){
 int i=int.Parse(args[1]);
 if(Loc.Selection!=i || Loc.Current!=Loc.Resolve(i)||Loc.T("设置")!=Loc.Load(Loc.Current)["设置"])throw new Exception();
 if(!Loc.Save((i+1)%17)||Loc.Save(17)||Loc.Save(-1))throw new Exception();
 _=Loc.F($"后台在线   ·   状态更新于 {DateTime.Now:HH:mm:ss}");
}
