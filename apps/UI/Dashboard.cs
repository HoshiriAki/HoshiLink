using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;

sealed partial class PanelApp {
    Window window=null!;
    DispatcherTimer timer=null!;
    ComboBox devices=null!,mode=null!,orient=null!,source=null!,route=null!,buffer=null!;
    TextBlock status=null!,video=null!,audio=null!,availability=null!,message=null!,sync=null!,hint=null!;
    TextBlock detail=null!,frames=null!,usb=null!;

    Button mic=null!,cam=null!,refresh=null!,quit=null!;
    CheckBox automatic=null!;
    Device[] list=[];
    string? selected;
    bool closed,pending,command,changing,runningMic,runningCam,online,scanning;
    long nextScan;
    static TextBlock Text(string value="",int size=14,double opacity=1)=>new(){
        Text=value,FontSize=size,Opacity=opacity,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    static StackPanel Stack(params UIElement[] items){
        var stack=new StackPanel{Spacing=10};
        foreach(var item in items)stack.Children.Add(item);
        return stack;
    }
    static Grid Row(FrameworkElement a,FrameworkElement b){
        var grid=new Grid{ColumnSpacing=12};
        grid.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        grid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        Grid.SetColumn(b,1);grid.Children.Add(a);grid.Children.Add(b);
        return grid;
    }
    static Border Card(UIElement content,bool accent=false){
        var fill=accent?Windows.UI.Color.FromArgb(28,45,143,210):Windows.UI.Color.FromArgb(20,128,140,160);
        return new Border{Background=new SolidColorBrush(fill),CornerRadius=new(12),Child=content,
            BorderBrush=new SolidColorBrush(Windows.UI.Color.FromArgb(44,120,130,145)),BorderThickness=new(1),Padding=new(18)};
    }
    static ComboBox Choice(string header,IEnumerable<string> options){
        var c=new ComboBox{Header=header,HorizontalAlignment=HorizontalAlignment.Stretch};
        foreach(var option in options)c.Items.Add(option);
        if(c.Items.Count>0)c.SelectedIndex=0;
        return c;
    }
    static Button ActionButton(string label,Action run,bool primary=false){
        var button=new Button{Content=label,MinWidth=82};
        if(primary&&Current.Resources.TryGetValue("AccentButtonStyle",out var style)&&style is Style accent)button.Style=accent;
        button.Click+=(_,_)=>run();
        return button;
    }
    void Open(string relative){
        try{
            var path=Path.GetFullPath(relative,AppContext.BaseDirectory);
            Process.Start(new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(path)!});
        }catch{message.Text="无法打开，请检查便携目录是否完整。";}
    }
    protected override void OnLaunched(LaunchActivatedEventArgs args){
        try{BuildWindow();}catch(Exception ex){Trace(ex.ToString());throw;}
    }
    void BuildWindow(){
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        window=new Window{Title="HoshiLink  ·  设备控制台"};
        if(Microsoft.UI.Composition.SystemBackdrops.MicaController.IsSupported())window.SystemBackdrop=new MicaBackdrop();
        window.ExtendsContentIntoTitleBar=true;
        var title=new TitleBar{Title="HoshiLink",Subtitle="0.4.4-a04.4",IconSource=new BitmapIconSource{UriSource=new Uri(AppIcon),ShowAsMonochrome=false}};
        window.AppWindow.SetIcon(AppIcon);
        Trace(Desktop.Fit(window));
        status=Text("正在连接后台",25);sync=Text("正在同步…",12,.75);message=Text();
        refresh=ActionButton("刷新设备",()=>_=Run("devices",true));
        devices=Choice("USB 设备",[]);devices.PlaceholderText="连接平板并允许 USB 调试";
        devices.SelectionChanged+=(_,_)=>{
            if(!changing&&devices.SelectedIndex>=0){
                selected=list[devices.SelectedIndex].Id;
                automatic.IsChecked=false;Update();
            }
        };
        automatic=new CheckBox{Content="自动选择设备",IsChecked=true};
        automatic.Click+=(_,_)=>Bind(list);
        usb=Text("",13,.82);
        var device=Card(Stack(Row(devices,automatic),usb),true);
        source=Choice("平板输入",Contract.Sources.Select(x=>x switch{
            "mic-unprocessed"=>"优先原音（请求未处理）","mic"=>"普通麦克风",
            "mic-voice-recognition"=>"语音识别",_=>"语音通话"}));
        source.SelectedIndex=Array.IndexOf(Contract.Sources,"mic");
        route=Choice("输出到",Contract.Routes.Select(x=>x switch{
            "auto"=>"自动 · Steam 优先，VB-CABLE 备选","steam"=>"仅 Steam Streaming Microphone",
            "cable"=>"仅 VB-CABLE","meter"=>"仅看电平","listen"=>"监听 · 耳机 / MIXLINE",_=>"保存 10 秒原音 WAV"}));
        buffer=Choice("目标缓冲",Contract.Buffers.Select(x=>x+" ms"+(x==33?"   推荐":x==24?"   实验":"")));
        availability=Text("正在检测虚拟麦克风…",13,.82);audio=Text("待机",15);hint=Text("",13,.82);
        detail=Text("",12,.78);detail.IsTextSelectionEnabled=true;

        mic=ActionButton("开启麦克风",()=>_=Run(runningMic?"stop mic":"mic"),true);
        var sound=Card(Stack(Row(Text("麦克风",21),mic),audio,VoicePanel(),route,source,buffer,hint,availability,
            new Expander{Header="音频详情",Content=detail,HorizontalAlignment=HorizontalAlignment.Stretch}));
        mode=Choice("镜头",Contract.Modes.Select(x=>x=="pattern"?"动态彩条 · 无需平板":"摄像头 ID "+x));
        orient=Choice("画面方向",Contract.Orientations.Select(x=>x switch{
            "0"=>"保持原方向","flip0"=>"左右镜像","180"=>"旋转 180°",_=>"上下翻转"}));
        video=Text("待机",15);frames=Text("",13,.82);
        cam=ActionButton("开启相机",()=>_=Run(runningCam?"stop camera":"start"),true);
        var camera=Card(Stack(Row(Text("摄像头",21),cam),video,CameraPanel(),frames,
            Text("在 VTube Studio 中选择 scrcpy MF 5.2。",13,.8)));
        var check=ActionButton("打开音频自检",()=>Open(@"..\Tools\05-AudioCheck.cmd"));
        var drivers=ActionButton("驱动目录",()=>Open(@"..\Drivers"));
        var tools=Card(Stack(Text("诊断与工具",18),Text("自检会向虚拟麦克风发送测试音。请先关麦并离开语音通话。",13,.82),
            Row(check,drivers),ActionButton("打开诊断日志",()=>Open(Wire.LogDir)),
            Text("日志仅保存在本机，记录设备状态与时序，不含音视频。",12,.78),ActionButton("打开样本目录工具",()=>Open(@"..\Tools\03-Samples.cmd"))));
        var right=Stack(camera,SpeakerPanel());
        var left=Stack(sound,tools);
        var channels=new Grid{ColumnSpacing=14,RowSpacing=14};
        foreach(var i in new[]{0,1}){
            channels.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
            channels.RowDefinitions.Add(new(){Height=GridLength.Auto});
        }
        channels.Children.Add(left);channels.Children.Add(right);
        bool? compact=null;
        void Layout(double width){
            bool small=width<790;
            if(compact==small)return;
            compact=small;
            channels.ColumnDefinitions[1].Width=small?new GridLength(0):new GridLength(1,GridUnitType.Star);
            channels.ColumnSpacing=small?0:14;
            Grid.SetRow(right,small?1:0);Grid.SetColumn(right,small?0:1);
            Trace(small?"Layout compact":"Layout wide");
        }
        quit=ActionButton("退出后台",()=>_=Run("quit"));
        var page=Stack(Row(Stack(status,sync),refresh),device,message,channels,
            Row(Text("关闭窗口会保留采集。退出后台会停止全部会话。",13,.75),quit));
        page.Margin=new Thickness(24,12,24,24);page.MaxWidth=1120;
        page.SizeChanged+=(_,e)=>Layout(e.NewSize.Width);
        Layout(900);
        var content=new ScrollViewer{Content=page,HorizontalScrollMode=ScrollMode.Disabled,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        var shell=new Grid();
        shell.RowDefinitions.Add(new(){Height=GridLength.Auto});
        shell.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        Grid.SetRow(content,1);shell.Children.Add(title);shell.Children.Add(content);
        title.Loaded+=(_,_)=>Trace($"WinUI TitleBar={window.ExtendsContentIntoTitleBar}");
        window.Content=shell;window.SetTitleBar(title);
        timer=new(){Interval=TimeSpan.FromMilliseconds(Contract.StatusMs)};
        timer.Tick+=(_,_)=>Tick();
        window.Closed+=(_,_)=>{closed=true;timer.Stop();animation.Stop();};
        mode.SelectionChanged+=(_,_)=>{Options();Update();};route.SelectionChanged+=(_,_)=>Update();
        Update();window.Activate();Tray();timer.Start();_=Run("devices");
    }
    void Bind(Device[] next){
        changing=true;
        if(!next.SequenceEqual(list)){
            devices.Items.Clear();list=next;
            foreach(var d in list)devices.Items.Add($"{d.Model}  ·  {d.Id}  ·  "+(d.State switch{"device"=>"已连接","unauthorized"=>"待授权",_=>"离线"}));
        }
        bool pinned=automatic.IsChecked!=true||runningSpeaker||runningMic||runningCam&&CameraId!="pattern";
        var index=Selection.Pick(list,selected,pinned);
        if(devices.SelectedIndex!=index)devices.SelectedIndex=index;
        if(devices.SelectedIndex>=0)selected=list[devices.SelectedIndex].Id;
        changing=false;Update();
    }
    bool Ready=>devices.SelectedIndex>=0&&list[devices.SelectedIndex].State=="device";
    void Update(){
        if(closed)return;
        bool pattern=CameraId=="pattern";
        string output=route.SelectedIndex<0?"":Contract.Routes[route.SelectedIndex];
        bool pair=output=="auto"||Contract.Backends.Contains(output);
        availability.Visibility=pair?Visibility.Visible:Visibility.Collapsed;
        hint.Text=output switch{
            "listen"=>"请戴耳机，避免外放回授。","meter"=>"只显示电平，不播放或保存。",
            "sample"=>"保存至本机 Samples 目录，10 秒后自动停止。",
            _=>"48 kHz · PCM16 双声道输入。虚拟线两端请统一采样率和位深。"};
        usb.Text=Ready?"已授权   ·   "+list[devices.SelectedIndex].Model:
            list.Any(x=>x.State=="unauthorized")?"请在平板上允许 USB 调试":
            list.Length==0?"等待 USB 连接":devices.SelectedIndex<0?"请选择已授权的设备，或等待原设备重新连接":"设备离线";
        bool busy=runningSpeaker||runningMic||runningCam&&!pattern;
        automatic.IsEnabled=devices.IsEnabled=!busy;
        route.IsEnabled=reader.IsEnabled=!runningMic;
        buffer.IsEnabled=!runningMic&&(pair||output=="listen");
        source.IsEnabled=direction.IsEnabled=!runningMic&&reader.SelectedIndex!=1;
        trim.IsEnabled=noise.IsEnabled=adaptive.IsEnabled=output!="sample";
        detect.IsEnabled=Ready&&!runningCam&&!command;
        resolution.IsEnabled=rate.IsEnabled=!runningCam&&!pattern&&lenses.Length>0;
        SetPolicy();
        virtualSize.IsEnabled=virtualFps.IsEnabled=virtualPixel.IsEnabled=!runningCam&&!command;
        mode.IsEnabled=!runningCam&&!command;orient.IsEnabled=!runningCam&&!pattern;
        mic.Content=runningMic?"停止麦克风":"开启麦克风";
        cam.Content=runningCam?"停止相机":pattern?"测试彩条":"开启相机";
        mic.IsEnabled=!command&&online&&(runningMic||Ready);cam.IsEnabled=!command&&online&&(runningCam||pattern||Ready&&CameraId!=""&&resolution.SelectedIndex>=0&&rate.SelectedIndex>=0);
        this.output.IsEnabled=solo.IsEnabled=latency.IsEnabled=!runningSpeaker;
        play.Content=runningSpeaker?"停止扬声器":"开启扬声器";
        play.IsEnabled=!command&&online&&(runningSpeaker||Ready&&this.output.SelectedIndex>=0);
        refresh.IsEnabled=!command&&!scanning;quit.IsEnabled=!command;
        message.Visibility=message.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
    }
    async Task Scan(){
        if(scanning)return;
        scanning=true;Update();
        try{
            var pairs=await Endpoint.Scan();
            if(closed)return;
            availability.Text=string.Join("\n",pairs.Select(x=>{
                string label=x.Id=="steam"?"Steam":"VB-CABLE";
                if(!x.Playback||!x.Recording)return label+"   ·   "+(!x.Playback&&!x.Recording?"未找到唯一设备对":x.Playback?"缺少录音端":"缺少播放端");
                bool ok=x.RenderHz==Contract.PcmHz&&x.CaptureHz==Contract.PcmHz&&x.RenderChannels==2&&x.CaptureChannels==2&&x.RenderBits>0&&x.RenderBits==x.CaptureBits;
                return label+"   ·   "+(ok?$"48 kHz / {x.RenderBits} bit / 双声道":$"请检查格式   {x.RenderHz}/{x.RenderChannels}/{x.RenderBits} → {x.CaptureHz}/{x.CaptureChannels}/{x.CaptureBits}");
            }));
        }catch{if(!closed)availability.Text="端点检测失败，请检查 Windows 音频服务。";}
        finally{scanning=false;if(!closed)Update();}
    }
    static bool Active(ChannelState s)=>s.State is not ("Idle" or "Failed");
    static string State(ChannelState s)=>s.State switch{
        "Audio" or "Live"=>"采集中","Closing"=>"正在关闭","Idle"=>"待机","Retry"=>"正在恢复 · 第 "+s.Attempt+" 次尝试",
        "Starting"=>"正在启动","Pattern"=>"彩条测试","Failed"=>"采集中断","Dark"=>"低亮度",_=>s.State};
    void Show(ChannelState m,ChannelState c){
        bool first=!runningMic&&Active(m);
        runningMic=Active(m);runningCam=Active(c);
        if(runningMic&&m.Config is {} a){
            selected=a.DeviceId;
            source.SelectedIndex=Array.IndexOf(Contract.Sources,a.Source);
            route.SelectedIndex=Array.IndexOf(Contract.Routes,a.Route);
            buffer.SelectedIndex=Array.IndexOf(Contract.Buffers,a.Buffer);
        }
        if(runningCam&&c.Config is {} v){
            selected??=v.DeviceId;
            if(!runningMic&&v.DeviceId!=null)selected=v.DeviceId;
            if(CameraId!=v.Mode||resolution.SelectedItem?.ToString()!=v.Camera.Size||rate.SelectedItem?.ToString()!=v.Camera.Fps.ToString()){
                if(v.Mode!="pattern"&&!lenses.Any(x=>x.Id==v.Mode))
                    Catalog([new Lens(v.Mode,"镜头",[v.Camera.Size],[v.Camera.Fps])]);
                mode.SelectedIndex=lenses.Length==0?Array.IndexOf(Contract.Modes,v.Mode):v.Mode=="pattern"?lenses.Length:Array.FindIndex(lenses,l=>l.Id==v.Mode);
                resolution.SelectedItem=v.Camera.Size;rate.SelectedItem=v.Camera.Fps.ToString();
            }
            if(v.Mode!="pattern")policy.SelectedIndex=Array.IndexOf(Contract.CameraPolicies,v.Camera.Policy);
            if(v.Camera.Policy=="compat"&&Preferred!=v.Camera.Profile)Profile(v.Camera.Profile);
            orient.SelectedIndex=Array.IndexOf(Contract.Orientations,v.Orientation);
        }
        status.Text=(runningMic,runningCam) switch{
            (true,true)=>"麦克风与相机",(true,false)=>"麦克风会话",(false,true)=>"相机会话",_=>"设备控制台"};
        if(!hidden){VoiceState(m,first);Preview(c.Map);}
        detail.Text=m.Detail;
        audio.Text=State(m);
        if(m.Meter is {} level){
            var name=level.Route switch{"steam"=>"Steam","cable"=>"VB-CABLE","listen"=>"监听","meter"=>"电平","sample"=>"录制",_=>level.Route};
            audio.Text+=$"   ·   {name}   ·   {level.Peak:F1} dBFS";
            if(m.Detail.Contains("突发保护"))audio.Text+=$" · 突发保护 {Contract.BurstMs} ms";
            else if(m.Detail.Contains("恢复低延迟"))audio.Text+=" · 恢复低延迟";
            if(level.Silent+level.Skipped>0)audio.Text+=$"\n累计补零 {level.Silent} 帧 / 跳过 {level.Skipped} 帧";
            detail.Text+=$"\n源 PTS 偏差超过 5 ms · {level.Gaps} 次，独立于输出补零与跳帧。";
        }else if(m.State is "Failed" or "Retry"||m.Detail.StartsWith("Saved "))audio.Text+="   ·   "+m.Detail;
        video.Text=State(c)+"   ·   "+(Policy=="compat"?"首选 "+Capture.Describe(Preferred):
            $"起始 {resolution.SelectedItem} · {rate.SelectedItem} fps · NV12");
        frames.Text=c.State=="Idle"?"NV12   ·   相机不采集声音":c.Detail;
    }
    async Task Run(string cmd,bool manual=false){
        if(closed||command)return;
        bool action=cmd is not ("devices" or "status");
        if(action||manual){
            command=true;message.Text="";Update();
            while(pending){await Task.Delay(25);if(closed)return;}
        }else if(pending)return;
        pending=true;
        try{
            if(cmd=="devices"){
                nextScan=Environment.TickCount64+Contract.RefreshMs;
                sync.Text="刷新中…";_=Scan();_=Outputs();
            }
            if(cmd=="cameras"){
                if(!Ready||runningCam)return;
                scanned=selected;rescan=false;cmd="cameras "+selected;
                frames.Text="正在查询相机能力…";
            }
            if(cmd=="speaker"){
                if(!Ready||output.SelectedIndex<0)return;
                cmd=$"speaker {playbackId} {Contract.SpeakerBuffers[latency.SelectedIndex]} {Level} {list[devices.SelectedIndex].Id}"+(solo.IsOn?" --solo":"");
            }
            if(cmd=="mic"){
                if(!Ready)return;
                cmd=$"mic {Contract.Sources[source.SelectedIndex]} {Contract.Buffers[buffer.SelectedIndex]} {Contract.Routes[route.SelectedIndex]} {list[devices.SelectedIndex].Id} {Contract.Directions[direction.SelectedIndex]} {VoiceCode}"+(reader.SelectedIndex==1?" --reader=aaudio":"");
            }
            if(cmd=="start"){
                var preset=CameraId;
                if(preset!="pattern"&&!Ready)return;
                cmd="start "+preset+(preset=="pattern"?"":" "+list[devices.SelectedIndex].Id+(lenses.Length>0?$" {resolution.SelectedItem} {rate.SelectedItem}":"")+" --orientation="+Contract.Orientations[orient.SelectedIndex])+" --profile="+Preferred+" --policy="+Policy;
            }
            var reply=await Wire.Send(cmd);
            if(closed)return;
            if(cmd=="quit"&&reply.State!="Error"){exiting=true;window.Close();return;}
            if(reply.State=="Error"){
                Trace("Host error "+reply.Detail);message.Text=reply.Detail;
                if(cmd=="devices"){Bind([]);sync.Text="设备刷新失败 · 将自动重试";}
                return;
            }
            if(reply.Lenses is {} choices&&scanned==selected)Catalog(choices);
            online=true;
            if(reply.Mic is {} m&&reply.Camera is {} c)Show(m,c);
            if(reply.Speaker is {} speaker){
                ShowSpeaker(speaker);
                if(runningSpeaker)status.Text=runningMic||runningCam?"多路设备会话":"扬声器会话";
            }
            if(cmd=="devices"||!devices.IsDropDownOpen)Bind(cmd=="devices"?reply.Devices:list);
            sync.Text=$"后台在线   ·   状态更新于 {DateTime.Now:HH:mm:ss}";
            if(cmd=="devices"){
                Trace("Dashboard synced");
                if(message.Text.StartsWith("Host:"))message.Text="";
            }
        }catch(Exception ex){
            Trace(ex.ToString());online=false;status.Text="等待后台连接";sync.Text="状态已过期 · 正在重试   "+ex.GetType().Name;
            feed.Text=audio.Text=video.Text="状态未知";ResetLevel();Preview(null);frames.Text=detail.Text="";
        }finally{pending=false;if(action||manual)command=false;if(!closed)Update();}
    }
}
