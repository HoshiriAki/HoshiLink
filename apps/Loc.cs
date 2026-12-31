// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text.Json;

static class Loc {
    public static readonly string[] Codes=["zh-CN","zh-TW","en","ja","ko","fr","de","es","pt-BR","it","ru","pl","tr","id","vi","th"];
    public static readonly string[] Names=["简体中文","繁體中文","English","日本語","한국어","Français","Deutsch","Español","Português (Brasil)","Italiano","Русский","Polski","Türkçe","Bahasa Indonesia","Tiếng Việt","ไทย"];
    static readonly string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HoshiLink","language.txt");
    public static int Selection { get; }=Read();
    public static string Current { get; }=Resolve(Selection);
    static readonly Dictionary<string,string> table=Load(Current);
    static int Read(){
        if(Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1" &&
           Environment.GetEnvironmentVariable("HOSHILINK_TEST_LANG") is string code && Codes.Contains(code))
            return Array.IndexOf(Codes,code)+1;
        try{return Array.IndexOf(Codes,File.ReadAllText(path).Trim())+1;}catch{return 0;}
    }
    public static string Resolve(int i){
        if(i>0&&i<=Codes.Length)return Codes[i-1];
        if(!OperatingSystem.IsWindows())return "zh-CN";
        return Match(CultureInfo.CurrentUICulture.Name);
    }
    internal static string Match(string culture){
        var name=culture.ToLowerInvariant().Replace('_','-');
        var lang=name.Split('-')[0];
        if(lang=="zh")return name.Contains("hant")||name.Contains("-tw")||name.Contains("-hk")||name.Contains("-mo")?"zh-TW":"zh-CN";
        if(lang=="pt")return "pt-BR";
        return Codes.Contains(lang)?lang:"en";
    }
    public static bool Save(int i){
        if(i<0||i>Codes.Length)return false;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp=path+"."+Environment.ProcessId+".tmp";
            File.WriteAllText(temp,i==0?"auto":Codes[i-1]);
            File.Move(temp,path,true);return true;
        }catch{return false;}
    }
    internal static Dictionary<string,string> Load(string code){
        using var s=typeof(Loc).Assembly.GetManifestResourceStream("HoshiLink.i18n."+code+".json");
        return s==null?new():JsonSerializer.Deserialize<Dictionary<string,string>>(s)??new();
    }
    public static string Restart(int i){
        const string key="完全退出后重新打开即可应用语言设置。";
        string next=Load(Resolve(i)).GetValueOrDefault(key,key);
        return next==T(key)?next:T(key)+"\n"+next;
    }
    public static string T(string key)=>table.GetValueOrDefault(key,key);
    public static string F(FormattableString s)=>string.Format(CultureInfo.CurrentCulture,T(s.Format),s.GetArguments());
}
