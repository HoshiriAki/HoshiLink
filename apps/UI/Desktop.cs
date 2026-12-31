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

}
