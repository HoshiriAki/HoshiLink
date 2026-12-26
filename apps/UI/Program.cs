using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

sealed class PanelApp : Application {
    static PanelApp? app;
    [STAThread]
    static void Main() {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_=>{
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            app=new PanelApp();
        });
    }
    Window? window;
    ComboBox devices=null!;
    ComboBox mode=null!;
    TextBlock status=null!;
    TextBlock details=null!;
    TextBlock message=null!;
    DispatcherTimer timer=null!;
    Device[] list=[];
    bool pending,closed;
    protected override void OnLaunched(LaunchActivatedEventArgs args){
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        devices=new(){HorizontalAlignment=HorizontalAlignment.Stretch,PlaceholderText="请连接已授权的 USB 设备"};
        mode=new(){HorizontalAlignment=HorizontalAlignment.Stretch};
        status=new(){FontSize=21};
        details=new(){TextWrapping=TextWrapping.Wrap};
        message=new(){TextWrapping=TextWrapping.Wrap};
        timer=new(){Interval=TimeSpan.FromSeconds(2)};
        window=new Window{Title="HoshiLink  ·  USB Camera",SystemBackdrop=new MicaBackdrop()};
        window.AppWindow.Resize(new SizeInt32(660,780));
        var page=new StackPanel{Spacing=16,Margin=new Thickness(32)};
        void Label(string text,double size=14)=>page.Children.Add(new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap});
        Button Action(string text,string cmd){
            var b=new Button{Content=text,MinWidth=86};
            b.Click+=async(_,_)=>await Run(cmd);
            return b;
        }
        Label("HoshiLink",34);
        Label("USB  /  虚拟摄像头     ·     1080p    30 fps    NV12");
        page.Children.Add(new Border{Padding=new Thickness(18),CornerRadius=new CornerRadius(10),
            Background=new SolidColorBrush(Windows.UI.Color.FromArgb(30,62,143,210)),
            Child=new StackPanel{Spacing=6,Children={status,details}}});
        Label("Android 设备");
        page.Children.Add(devices);
        foreach(var m in Contract.Modes)mode.Items.Add(m=="pattern"?"动态彩条  ·  无需连接平板":"摄像头 ID "+m);
        mode.SelectedIndex=0;page.Children.Add(mode);
        var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8};
        var start=Action("启动","start");
        row.Children.Add(start);row.Children.Add(Action("停止","stop"));row.Children.Add(Action("刷新设备","devices"));
        page.Children.Add(row);page.Children.Add(message);
        Label("在面捕软件中选择 scrcpy MF 5.2。当前版本不采集声音。");
        Label("关闭本窗口后采集会继续。重新打开可管理同一会话，或点击下方按钮停止采集并退出后台。");
        page.Children.Add(Action("退出后台","quit"));
        window.Content=new ScrollViewer{Content=page};
        window.Closed+=(_,_)=>{closed=true;timer.Stop();};
        window.Activate();
        timer.Tick+=async(_,_)=>await Run("status");timer.Start();
        _=Run("devices");
    }
    async Task Run(string cmd){
        if(pending||closed)return;
        pending=true;
        try{
            if(cmd=="start"){
                var m=Contract.Modes[mode.SelectedIndex];
                if(m!="pattern"&&devices.SelectedIndex<0){message.Text="请先刷新并选择设备";return;}
                cmd="start "+m+(m=="pattern"?"":" "+list[devices.SelectedIndex].Id);
            }
            var reply=await Wire.Send(cmd);
            if(closed)return;
            if(reply.State=="Error"){message.Text=reply.Detail;return;}
            if(cmd!="status")message.Text="";
            if(cmd=="devices"){
                var prior=devices.SelectedIndex<0?null:list[devices.SelectedIndex].Id;
                devices.Items.Clear();list=reply.Devices;
                foreach(var d in list)devices.Items.Add($"{d.Model}   ·   {d.Id}   ·   {d.State}");
                devices.SelectedIndex=list.Length==1?0:Array.FindIndex(list,d=>d.Id==prior);
            }
            status.Text=reply.State switch{"Idle"=>"待机","Live"=>"采集中","Retry"=>"正在恢复","Dark"=>"低亮度 · 仍在收帧","Starting"=>"正在启动","Pattern"=>"彩条测试","Failed"=>"采集中断",_=>reply.State};
            details.Text=$"会话 {reply.Generation}    {reply.Detail}";
            if(cmd=="quit"){timer.Stop();window?.Close();}
        }catch(Exception e){message.Text="连接异常 · "+e.GetType().Name;}
        finally{pending=false;}
    }
}
