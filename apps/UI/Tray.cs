using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

sealed partial class PanelApp {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct IconData {
        public int size;public nint handle;public uint id,flags,callback;public nint icon;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string tip;
        public uint state,mask;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string info;
        public uint version;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] public string title;
        public uint type;public Guid guid;public nint balloon;
    }
    delegate nint Callback(nint hwnd,uint msg,nuint wp,nint lp,nuint id,nuint data);
    [DllImport("shell32.dll")] static extern bool Shell_NotifyIconW(uint op,ref IconData icon);
    [DllImport("user32.dll")] static extern nint LoadIconW(nint instance,nint name);
    [DllImport("user32.dll")] static extern uint RegisterWindowMessageW([MarshalAs(UnmanagedType.LPWStr)]string text);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] static extern nint CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool AppendMenuW(nint m,uint f,nuint id,[MarshalAs(UnmanagedType.LPWStr)]string text);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out System.Drawing.Point p);
    [DllImport("user32.dll")] static extern int TrackPopupMenu(nint m,uint flags,int x,int y,int unused,nint h,nint rect);
    [DllImport("user32.dll")] static extern bool DestroyMenu(nint m);
    [DllImport("comctl32.dll")] static extern bool SetWindowSubclass(nint h,Callback cb,nuint id,nuint data);
    [DllImport("comctl32.dll")] static extern bool RemoveWindowSubclass(nint h,Callback cb,nuint id);
    [DllImport("comctl32.dll")] static extern nint DefSubclassProc(nint h,uint m,nuint w,nint l);
    static string IconPath(string name)=>Path.Combine(AppContext.BaseDirectory,"Icons","HoshiLink-"+name+".ico");
    static string AppIcon=>IconPath("App");
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern nint LoadImageW(nint h,string path,uint type,int width,int height,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint h);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int id);
    nint owned;
    void RefreshIcon(){
        bool light=false;
        try{light=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",0) is 1;}catch{}
        var next=LoadImageW(0,IconPath(light?"Tray-Light":"Tray-Dark"),1,GetSystemMetrics(49),GetSystemMetrics(50),16);
        if(next==0)return;
        var old=owned;
        icon.icon=owned=next;
        if(tray)Shell_NotifyIconW(1,ref icon);
        if(old!=0)DestroyIcon(old);
    }
    IconData icon;
    Callback? callback;
    uint taskbar;
    bool tray,exiting,hidden;
    void Restore(){
        if(closed)return;
        hidden=false;window.AppWindow.Show();window.Activate();SetForegroundWindow(icon.handle);
        timer.Start();nextScan=0;
    }
    nint TrayMessage(nint h,uint m,nuint w,nint l,nuint id,nuint data){
        if(m is 0x1A or 0x31A or 0x2E0)window.DispatcherQueue.TryEnqueue(()=>{if(!closed)RefreshIcon();});
        if(m==taskbar){
            tray=Shell_NotifyIconW(0,ref icon);
            if(!tray&&hidden)window.DispatcherQueue.TryEnqueue(Restore);
        }
        if(m!=0x8055)return DefSubclassProc(h,m,w,l);
        if(l==0x202)window.DispatcherQueue.TryEnqueue(Restore);
        if(l==0x205){
            var menu=CreatePopupMenu();
            AppendMenuW(menu,0,1,"打开 HoshiLink");AppendMenuW(menu,0,2,"停止全部");AppendMenuW(menu,0,3,"退出后台");
            GetCursorPos(out var pos);SetForegroundWindow(h);
            int pick=TrackPopupMenu(menu,0x102,pos.X,pos.Y,0,h,0);DestroyMenu(menu);
            if(pick==1)window.DispatcherQueue.TryEnqueue(Restore);
            if(pick==2||pick==3)window.DispatcherQueue.TryEnqueue(async()=>{
                await Run(pick==2?"stop":"quit");if(!closed&&message.Text.Length>0)Restore();
            });
        }
        return 0;
    }
    void Tray(){
        var handle=WinRT.Interop.WindowNative.GetWindowHandle(window);
        taskbar=RegisterWindowMessageW("TaskbarCreated");
        icon=new(){size=Marshal.SizeOf<IconData>(),handle=handle,id=1,flags=7,callback=0x8055,icon=LoadIconW(0,32512),
            tip="HoshiLink · 单击打开，右键管理",title="",info=""};
        RefreshIcon();callback=TrayMessage;
        tray=SetWindowSubclass(handle,callback,1,0)&&Shell_NotifyIconW(0,ref icon);
        Trace($"Tray={tray}");
        window.AppWindow.Closing+=(_,args)=>{
            if(exiting||!tray||Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1")return;
            args.Cancel=true;hidden=true;timer.Stop();ResetLevel();Preview(null);window.AppWindow.Hide();
        };
        window.Closed+=(_,_)=>{
            if(tray)Shell_NotifyIconW(2,ref icon);
            RemoveWindowSubclass(handle,callback,1);
            if(owned!=0)DestroyIcon(owned);
        };
    }
}
