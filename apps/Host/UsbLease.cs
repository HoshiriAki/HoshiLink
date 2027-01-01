using System.Text.RegularExpressions;

static class UsbLease {
    public const string Serial="HOSHIW13MIC01";
    static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HoshiLink","usbmic.owner");
    public static void Remember(string address){
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        File.WriteAllText(FileName+".new",address);
        File.Move(FileName+".new",FileName,true);
    }
    public static string? Previous()=>File.Exists(FileName)?File.ReadAllText(FileName):null;
    public static void Forget()=>File.Delete(FileName);
    public static int Find(string ports,string address){
        if(!Regex.IsMatch(address,@"\Ausbip://127\.0\.0\.1:[0-9]{4,5}/13-[A-F0-9]{24}\z"))return 0;
        int match=0;
        foreach(var section in Regex.Split(ports,@"(?m)^Port ")){
            if(!int.TryParse(section.Split(':')[0],out int n)||n is <1 or >255)continue;
            var lines=section.Split('\n',StringSplitOptions.TrimEntries);
            if(!lines.Contains("-> "+address)||!lines.Contains("-> remote bus/dev: 013/001")||
               !lines.Contains("-> serial: "+Serial))continue;
            if(match!=0)throw new IOException("Ambiguous USB/IP owner");
            match=n;
        }
        return match;
    }
}
