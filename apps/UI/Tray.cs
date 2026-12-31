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
    [DllImport("user32.dll")] static extern int GetSystemMetricsForDpi(int metric,uint dpi);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern nint FindWindow(string className,string? caption);
    [DllImport("user32.dll")] static extern nint SendMessageW(nint hwnd,uint msg,nuint kind,nint value);
    [DllImport("gdi32.dll")] static extern nint CreateDIBSection(nint dc,int[] bmi,uint usage,out nint bits,nint section,uint offset);
    [DllImport("gdi32.dll")] static extern nint CreateBitmap(int width,int height,uint planes,uint depth,byte[] bits);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint value);
    [StructLayout(LayoutKind.Sequential)] struct MarkInfo {public int icon,x,y;public nint mask,color;}
    [DllImport("user32.dll")] static extern nint CreateIconIndirect(ref MarkInfo info);
    nint owned,smallMark,bigMark;
    (int,int,int,string?) lastMarks;
    static nint RenderMark(string variant,int size){
        var info=new MarkInfo{icon=1};
        try{
            var pixels=MarkRaster.Draw(variant,size);
            info.color=CreateDIBSection(0,[40,size,-size,0x200001,0,pixels.Length,0,0,0,0],0,out var bits,0,0);
            if(info.color!=0&&bits!=0){
                Marshal.Copy(pixels,0,bits,pixels.Length);
                info.mask=CreateBitmap(size,size,1,1,new byte[((size+15)/16)*2*size]);
                if(info.mask!=0){
                    var mark=CreateIconIndirect(ref info);
                    if(mark!=0)return mark;
                }
            }
        }catch(Exception e){Trace("Icon fallback "+e.GetType().Name);}
        finally{
            if(info.mask!=0)DeleteObject(info.mask);
            if(info.color!=0)DeleteObject(info.color);
        }
        return LoadImageW(0,IconPath(variant),1,size,size,16);
    }
    void SetMark(nuint kind,int size,ref nint active){
        var mark=RenderMark("App",size);
        if(mark==0)return;
        SendMessageW(icon.handle,0x80,kind,mark);
        if(active!=0)DestroyIcon(active);
        active=mark;
    }
    void RefreshIcon(){
        bool light=false;
        try{light=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",0) is 1;}catch{}
        uint dpi=GetDpiForWindow(icon.handle);
        uint bar=GetDpiForWindow(FindWindow("Shell_TrayWnd",null));
        int small=GetSystemMetricsForDpi(49,dpi),big=GetSystemMetricsForDpi(11,dpi);
        int size=GetSystemMetricsForDpi(49,bar==0?dpi:bar);
        foreach(var paint in paintMarks)paint(light);
        string variant=WindowPolicy.Mark(trayChoice,light);
        if(lastMarks==(small,big,size,variant))return;
        if(lastMarks.Item1!=small)SetMark(0,small,ref smallMark);
        if(lastMarks.Item2!=big)SetMark(1,big,ref bigMark);
        var next=RenderMark(variant,size);
        if(next==0)return;
        var old=owned;
        icon.icon=owned=next;
        if(tray)Shell_NotifyIconW(1,ref icon);
        if(old!=0)DestroyIcon(old);
        lastMarks=(small,big,size,variant);
    }
    IconData icon;
    Callback? callback;
    uint taskbar;
    bool tray,exiting,hidden;
    void Restore(){
        if(closed)return;
        bool resume=hidden;
        if(window.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter&&
           presenter.State==Microsoft.UI.Windowing.OverlappedPresenterState.Minimized)presenter.Restore();
        hidden=false;window.AppWindow.Show();window.Activate();SetForegroundWindow(icon.handle);
        timer.Interval=TimeSpan.FromMilliseconds(timing.Status);timer.Start();nextScan=nextMeter=0;
        if(resume){
            ClearMonitor();ResetLevel();Preview(null);
            feed.Text=audio.Text=video.Text=sync.Text=Loc.T("正在同步…");
            frames.Text=detail.Text=meters.Text="";
            _=Outputs();_=Scan();
            if(!pending&&!command&&!linking)_=Run("status");
        }
    }
    nint TrayMessage(nint h,uint m,nuint w,nint l,nuint id,nuint data){
        if(m is 0x1A or 0x31A or 0x2E0 or 0x7E)window.DispatcherQueue.TryEnqueue(()=>{if(!closed)RefreshIcon();});
        if(m==taskbar){
            tray=false;lastMarks=default;RefreshIcon();
            tray=Shell_NotifyIconW(0,ref icon);
            if(!tray&&hidden)window.DispatcherQueue.TryEnqueue(Restore);
        }
        if(m!=0x8055)return DefSubclassProc(h,m,w,l);
        if(l==0x202)window.DispatcherQueue.TryEnqueue(Restore);
        if(l==0x205){
            var menu=CreatePopupMenu();
            AppendMenuW(menu,0,1,Loc.T("打开 HoshiLink"));AppendMenuW(menu,0,2,Loc.T("停止全部"));AppendMenuW(menu,0,3,Loc.T("退出 HoshiLink"));
            GetCursorPos(out var pos);SetForegroundWindow(h);
            int pick=TrackPopupMenu(menu,0x102,pos.X,pos.Y,0,h,0);DestroyMenu(menu);
            if(pick==1)window.DispatcherQueue.TryEnqueue(Restore);
            if(pick==2||pick==3)window.DispatcherQueue.TryEnqueue(async()=>{
                if(pick==3){await RequestClose(true);return;}
                CancelQr();
                while(!closed&&(command||linking))await Task.Delay(30);
                if(closed)return;
                await Run("stop");if(!closed&&message.Text.Length>0)Restore();
            });
        }
        return 0;
    }
    void Tray(){
        var handle=WinRT.Interop.WindowNative.GetWindowHandle(window);
        taskbar=RegisterWindowMessageW("TaskbarCreated");
        icon=new(){size=Marshal.SizeOf<IconData>(),handle=handle,id=1,flags=7,callback=0x8055,icon=LoadIconW(0,32512),
            tip=Loc.T("HoshiLink · 单击打开，右键管理"),title="",info=""};
        RefreshIcon();callback=TrayMessage;
        tray=SetWindowSubclass(handle,callback,1,0)&&Shell_NotifyIconW(0,ref icon);
        Trace($"Tray={tray}");
        window.AppWindow.Closing+=(sender,args)=>{
            if(exiting||Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1")return;
            args.Cancel=true;
            if(!closePending)window.DispatcherQueue.TryEnqueue(async ()=>await RequestClose(false));
        };
        window.Closed+=(_,_)=>{
            CancelQr();
            if(tray)Shell_NotifyIconW(2,ref icon);
            RemoveWindowSubclass(handle,callback,1);
            if(owned!=0)DestroyIcon(owned);
            if(smallMark!=0)DestroyIcon(smallMark);
            if(bigMark!=0)DestroyIcon(bigMark);
        };
    }
}
