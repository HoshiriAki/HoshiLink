using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;

sealed partial class PanelApp : Application, IXamlMetadataProvider {
    // This code-only app has no App.xaml compiler-generated type provider.
    IXamlMetadataProvider? metadata;
    IXamlMetadataProvider Controls=>metadata??=new XamlControlsXamlMetaDataProvider();
    public IXamlType GetXamlType(Type type)=>Controls.GetXamlType(type);
    public IXamlType GetXamlType(string name)=>Controls.GetXamlType(name);
    public XmlnsDefinition[] GetXmlnsDefinitions()=>Controls.GetXmlnsDefinitions();
    static PanelApp? app;
    static void Trace(string text){
        if(Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1")
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory,"activation.log"),text+Environment.NewLine);
    }
    [STAThread]
    static void Main() {
        Trace("Main");
        AppDomain.CurrentDomain.UnhandledException+=(_,e)=>Trace(e.ExceptionObject.ToString()??"Unhandled");
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Desktop.PrepareLanguages();
        Application.Start(_=>{
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            Trace("Dispatcher");
            app=new PanelApp();
            app.UnhandledException+=(_,e)=>Trace(e.Exception.ToString());
            Trace("Application");
        });
    }
    Window? window;
    ComboBox devices=null!;
    ComboBox orient=null!,mode=null!,source=null!,route=null!,buffer=null!;
    TextBlock status=null!,video=null!;
    TextBlock details=null!;
    TextBlock message=null!;
    DispatcherTimer timer=null!;
    Device[] list=[];
    bool pending,closed;
    protected override void OnLaunched(LaunchActivatedEventArgs args){
        try {BuildWindow();}
        catch(Exception ex){Trace(ex.ToString());throw;}
    }
    void BuildWindow(){
        Trace("Resources");
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        Trace("Controls");
        devices=new(){HorizontalAlignment=HorizontalAlignment.Stretch,PlaceholderText="请连接已授权的 USB 设备"};
        mode=new(){HorizontalAlignment=HorizontalAlignment.Stretch};
        status=new(){FontSize=17,TextWrapping=TextWrapping.Wrap};video=new(){TextWrapping=TextWrapping.Wrap};
        details=new(){TextWrapping=TextWrapping.Wrap};
        message=new(){TextWrapping=TextWrapping.Wrap};
        timer=new(){Interval=TimeSpan.FromMilliseconds(500)};
        Trace("Window");
        window=new Window{Title="HoshiLink  ·  USB Audio & Camera"};
        if(Microsoft.UI.Composition.SystemBackdrops.MicaController.IsSupported())window.SystemBackdrop=new MicaBackdrop();
        Trace("Content");
        Trace(Desktop.Fit(window));
        var page=new StackPanel{Spacing=10,Margin=new Thickness(32)};
        void Label(string text,double size=14)=>page.Children.Add(new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap});
        Button Action(string text,string cmd){
            var b=new Button{Content=text,MinWidth=86};
            b.Click+=async(_,_)=>await Run(cmd);
            return b;
        }
        Label("HoshiLink",34);
        Label("USB  /  麦克风     ·     48 kHz    PCM 16-bit    双通道");
        page.Children.Add(new Border{Padding=new Thickness(18),CornerRadius=new CornerRadius(10),
            Background=new SolidColorBrush(Windows.UI.Color.FromArgb(30,62,143,210)),
            Child=new StackPanel{Spacing=6,Children={status,details,video}}});
        Label("Android 设备");
        page.Children.Add(devices);
        ComboBox Choose(IEnumerable<string> items){
            var c=new ComboBox{HorizontalAlignment=HorizontalAlignment.Stretch};
            foreach(var label in items)c.Items.Add(label);
            c.SelectedIndex=0;page.Children.Add(c);return c;
        }
        Label("麦克风输入请求   ·   Android 可能仍会处理音频");
        source=Choose(Contract.Sources.Select(x=>x switch{
            "mic-unprocessed"=>"优先原音   ·   请求未处理",
            "mic"=>"普通麦克风","mic-voice-recognition"=>"语音识别","mic-voice-communication"=>"语音通话",_=>x}));
        route=Choose(Contract.Routes.Select(x=>x switch{
            "meter"=>"仅看电平   ·   不播放，不录音",
            "cable"=>"虚拟麦克风   ·   VB-CABLE → CABLE Output",
            "listen"=>"输出到 Windows   ·   耳机 / MIXLINE，请勿外放",
            "sample"=>"保存 10 秒原音 WAV   ·   不播放，完成后自动停止",_=>x}));
        buffer=Choose(Contract.Buffers.Select(b=>$"播放缓冲目标   {b} ms   +   输出请求 {Contract.OutputMs} ms"+(b==24?"   ·   实验":"")));
        buffer.IsEnabled=false;
        var help=new StackPanel{Spacing=6,Visibility=Visibility.Collapsed};
        help.Children.Add(new TextBlock{Text="首次使用请单独解压驱动包，运行 VBCABLE_Setup_x64.exe。重启后在游戏中选择 CABLE Output。",TextWrapping=TextWrapping.Wrap});
        var driver=new Button{Content="打开驱动文件夹"};
        driver.Click+=(_,_)=>{
            var path=Path.GetFullPath(@"..\Drivers",AppContext.BaseDirectory);
            if(Directory.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true});
            else message.Text="未找到 Drivers，请查看使用说明";
        };
        help.Children.Add(driver);page.Children.Add(help);
        route.SelectionChanged+=(_,_ )=>{
            var selected=route.SelectedIndex<0?"":Contract.Routes[route.SelectedIndex];
            buffer.IsEnabled=selected is "listen" or "cable";
            help.Visibility=selected=="cable"?Visibility.Visible:Visibility.Collapsed;
        };
        var audioRow=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8};
        audioRow.Children.Add(Action("启动麦克风","mic"));
        audioRow.Children.Add(Action("停止麦克风","stop mic"));
        audioRow.Children.Add(Action("刷新设备","devices"));
        page.Children.Add(audioRow);
        page.Children.Add(message);
        Label(@"样本目录   %LOCALAPPDATA%\HoshiLink\Samples");
        Label("虚拟摄像头   ·   1080p30    NV12    /    可与麦克风同时运行");
        foreach(var m in Contract.Modes)mode.Items.Add(m=="pattern"?"动态彩条  ·  无需连接平板":"摄像头 ID "+m);
        mode.SelectedIndex=0;page.Children.Add(mode);
        orient=Choose(Contract.Orientations.Select(x=>x switch{
            "0"=>"保持原方向","flip0"=>"左右镜像","180"=>"旋转 180°","flip180"=>"上下翻转",_=>x}));
        mode.SelectionChanged+=(_,_)=>orient.IsEnabled=mode.SelectedIndex>=0 && Contract.Modes[mode.SelectedIndex]!="pattern";
        var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8};
        var start=Action("启动相机 / 彩条","start");
        row.Children.Add(start);row.Children.Add(Action("停止相机","stop camera"));row.Children.Add(Action("退出后台","quit"));
        page.Children.Add(row);
        Label("在面捕软件中选择 scrcpy MF 5.2。相机模式不采音。");
        Label("关闭本窗口后采集会继续。重新打开可管理同一会话，或点击退出后台按钮停止采集并退出后台。");

        page.SizeChanged+=(_,e)=>{
            var direction=e.NewSize.Width<410?Orientation.Vertical:Orientation.Horizontal;
            row.Orientation=audioRow.Orientation=direction;
        };
        window.Content=new ScrollViewer{Content=page,HorizontalScrollMode=ScrollMode.Disabled};
        window.Closed+=(_,_)=>{closed=true;timer.Stop();};
        window.Activate();
        Trace("Activated");
        timer.Tick+=async(_,_)=>await Run("status");timer.Start();
        _=Run("devices");
    }
    async Task Run(string cmd){
        if(closed || (pending && cmd=="status"))return;
        while(pending){await Task.Delay(40);if(closed)return;}
        pending=true;
        try{
            if(cmd=="mic"){
                if(devices.SelectedIndex<0){message.Text="请先刷新并选择设备";return;}
                cmd=$"mic {Contract.Sources[source.SelectedIndex]} {Contract.Buffers[buffer.SelectedIndex]} {Contract.Routes[route.SelectedIndex]} {list[devices.SelectedIndex].Id}";
            }
            if(cmd=="start"){
                var preset=Contract.Modes[mode.SelectedIndex];
                if(preset!="pattern"&&devices.SelectedIndex<0){message.Text="请先刷新并选择设备";return;}
                cmd="start "+preset+(preset=="pattern"?"":" "+list[devices.SelectedIndex].Id+" --orientation="+Contract.Orientations[orient.SelectedIndex]);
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
            static string State(ChannelState s)=>s.State switch {
                "Audio" or "Live"=>"采集中","Closing"=>"正在关闭","Idle"=>"待机","Retry"=>"正在恢复",
                "Starting"=>"正在启动","Pattern"=>"彩条测试","Failed"=>"采集中断","Dark"=>"低亮度",_=>s.State};
            if(reply.Mic is {} m && reply.Camera is {} c){
                status.Text=$"麦克风  ·  {State(m)}  #{m.Generation}   /   相机  ·  {State(c)}  #{c.Generation}";
                details.Text="音频   "+m.Detail;
                video.Text="视频   "+c.Detail;
            }
            if(cmd=="quit"){timer.Stop();window?.Close();}
        }catch(Exception e){message.Text="连接异常 · "+e.GetType().Name;}
        finally{pending=false;}
    }
}
