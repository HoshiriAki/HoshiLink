using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

static class Desktop {
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetWindowDpiAwarenessContext(nint hwnd);
    [DllImport("user32.dll")] static extern bool AreDpiAwarenessContextsEqual(nint a,nint b);

    public static string Fit(Window window){
        var hwnd=WinRT.Interop.WindowNative.GetWindowHandle(window);
        var app=window.AppWindow;
        var area=DisplayArea.GetFromWindowId(app.Id,DisplayAreaFallback.Primary).WorkArea;
        var dpi=GetDpiForWindow(hwnd);
        int Px(int dip)=>(int)Math.Round(dip*dpi/96d);
        int w=Math.Min(Px(1000),Math.Max(1,area.Width-Px(24)));
        int h=Math.Min(Px(790),Math.Max(1,area.Height-Px(24)));
        app.MoveAndResize(new RectInt32(area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h));
        return $"PMv2={AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(hwnd),-4)} DPI={dpi} size={w}x{h}";
    }

    // Windows resolves MUI satellites beside the module. Stage only UI fallback locales.
    public static void PrepareLanguages(){
        var root=Path.GetFullPath("..",AppContext.BaseDirectory);
        var languages=Path.Combine(root,"Languages");
        if(!Directory.Exists(languages))return;
        var wanted=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"en-US"};
        foreach(var name in Windows.System.UserProfile.GlobalizationPreferences.Languages)
            wanted.Add(name);
        var current=System.Globalization.CultureInfo.CurrentUICulture;
        wanted.Add(current.Name);
        if(current.TwoLetterISOLanguageName=="zh")
            wanted.Add(current.Name.Contains("TW")||current.Name.Contains("HK")||current.Name.Contains("Hant")?"zh-TW":"zh-CN");
        foreach(var path in Directory.GetDirectories(languages)){
            string name=Path.GetFileName(path);
            if(!wanted.Contains(name))continue;
            var dst=Path.Combine(AppContext.BaseDirectory,name);
            foreach(var from in Directory.GetFiles(path,"*.dll.mui")){
                var to=Path.Combine(dst,Path.GetFileName(from));
                if(File.Exists(to))continue;
                try{Directory.CreateDirectory(dst);File.Copy(from,to);}
                catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
