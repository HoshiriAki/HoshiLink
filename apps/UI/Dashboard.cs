using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;

sealed partial class PanelApp {
    Window window=null!;
    DispatcherTimer timer=null!;
    ComboBox devices=null!,mode=null!,orient=null!,source=null!,route=null!,buffer=null!;
    TextBlock video=null!,audio=null!,availability=null!,message=null!,sync=null!,hint=null!;
    TextBlock detail=null!,frames=null!,usb=null!;

    Button mic=null!,cam=null!,refresh=null!;
    CheckBox automatic=null!;
    Device[] list=[];
    string? selected;
    bool endpointsLoaded,closed,pending,command,changing,runningMic,runningCam,online,scanning;
    long nextScan;
    static TextBlock Text(string value="",int size=14,double opacity=1)=>new(){
        Text=value,FontSize=size,Opacity=opacity,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    static StackPanel Stack(params UIElement[] items){
        var stack=new StackPanel{Spacing=Gap};
        foreach(var item in items)stack.Children.Add(item);
        return stack;
    }
    static Grid Row(FrameworkElement a,FrameworkElement b){
        var grid=new Grid{ColumnSpacing=Gap};
        grid.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        grid.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        if(b is Button or HyperlinkButton){
            grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
            grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
            grid.SizeChanged+=(_,e)=>{
                bool stack=e.NewSize.Width<460;
                int row=stack?1:0;
                if(Grid.GetRow(b)==row)return;
                Grid.SetColumnSpan(a,stack?2:1);
                Grid.SetRow(b,row);Grid.SetColumn(b,stack?0:1);
                Grid.SetColumnSpan(b,stack?2:1);
                grid.RowSpacing=stack?Gap:0;
            };
        }
        Grid.SetColumn(b,1);grid.Children.Add(a);grid.Children.Add(b);
        return grid;
    }
    static Border Card(UIElement content,bool accent=false){
        var fill=accent?Windows.UI.Color.FromArgb(28,45,143,210):Windows.UI.Color.FromArgb(20,128,140,160);
        return new Border{Background=new SolidColorBrush(fill),CornerRadius=new(CardRadius),Child=content,
            BorderBrush=new SolidColorBrush(Windows.UI.Color.FromArgb(44,120,130,145)),BorderThickness=new(1),Padding=new(Gutter-1)};
    }
    static ComboBox Choice(string header,IEnumerable<string> options){
        var c=new ComboBox{CornerRadius=new(ControlRadius),Header=Text(header),HorizontalAlignment=HorizontalAlignment.Stretch};
        foreach(var option in options)c.Items.Add(option);
        if(c.Items.Count>0)c.SelectedIndex=0;
        return c;
    }
    static Button ActionButton(string label,Action run,bool primary=false){
        var button=new Button{Content=Center(label),MinWidth=88,MaxWidth=320,CornerRadius=new(ControlRadius),VerticalAlignment=VerticalAlignment.Center};
        if(primary&&Current.Resources.TryGetValue("AccentButtonStyle",out var style)&&style is Style accent)button.Style=accent;
        button.Click+=(_,_)=>run();
        return button;
    }
    void Open(string relative){
        try{
            var path=Path.GetFullPath(relative,AppContext.BaseDirectory);
            Process.Start(new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(path)!});
        }catch{message.Text=Loc.T("无法打开，请检查便携目录是否完整。");}
    }
    protected override void OnLaunched(LaunchActivatedEventArgs args){
        try{BuildWindow();}catch(Exception ex){Trace(ex.ToString());throw;}
    }
    void BuildWindow(){
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        window=new Window{Title=Loc.T("HoshiLink  ·  设备控制台")};
        if(Microsoft.UI.Composition.SystemBackdrops.MicaController.IsSupported())window.SystemBackdrop=new MicaBackdrop();
        window.ExtendsContentIntoTitleBar=true;
        var title=new TitleBar{Title="HoshiLink",Subtitle=Wire.BuildLabel,IconSource=new BitmapIconSource{UriSource=new Uri(AppIcon),ShowAsMonochrome=false}};
        _=LoadMark("HoshiLink-App-16.svg",svg=>title.IconSource=new ImageIconSource{ImageSource=svg});
        window.AppWindow.SetIcon(AppIcon);
        Trace(Desktop.Fit(window));
        sync=Text(Loc.T("正在同步…"),12,.75);message=Notice();
        refresh=ActionButton(Loc.T("刷新设备"),()=>_=Run("devices",true));
        devices=Choice(Loc.T("Android 设备"),[]);devices.PlaceholderText=Loc.T("选择 USB 或无线设备");
        devices.SelectionChanged+=(_,_)=>{
            if(!changing&&devices.SelectedIndex>=0&&devices.SelectedIndex<list.Length){
                selected=list[devices.SelectedIndex].Id;
                automatic.IsChecked=false;
                if(Ready)RememberDevice(list[devices.SelectedIndex].Key);
                ObserveDevice();ResetCatalog();Update();
            }
        };
        automatic=new CheckBox{Content=Loc.T("自动选择设备"),IsChecked=true};
        automatic.Click+=(_,_)=>{if(automatic.IsChecked==true&&!Ready)RememberDevice(null);Bind(list);};
        usb=Text("",13,.82);
        var device=Card(Stack(devices,automatic,usb),true);
        source=Choice(Loc.T("平板输入"),Contract.Sources.Select(x=>x switch{
            "mic-unprocessed"=>Loc.T("优先原音（请求未处理）"),"mic"=>Loc.T("普通麦克风"),
            "mic-voice-recognition"=>Loc.T("语音识别"),_=>Loc.T("通话")}));
        source.SelectedIndex=Array.IndexOf(Contract.Sources,"mic");
        route=Choice(Loc.T("输出到"),Contract.Routes.Select(x=>x switch{
            "usbmic"=>"HoshiLink USB Microphone · USB/IP (W13)",
            "hoshi"=>"HoshiLink Microphone · WaveRT","auto"=>Loc.T("自动 · Steam 优先，VB-CABLE 备选"),"steam"=>Loc.T("仅 Steam Streaming Microphone"),
            "cable"=>Loc.T("仅 VB-CABLE"),"meter"=>Loc.T("仅看电平"),"listen"=>Loc.T("监听 · 耳机 / MIXLINE"),_=>Loc.T("保存 10 秒原音 WAV")}));
        buffer=Choice(Loc.T("目标缓冲"),Contract.Buffers.Select(x=>x+" ms"+(x==33?Loc.T("   推荐"):x==24?Loc.T("   实验"):"")));
        availability=Text(Loc.T("正在检测虚拟麦克风…"),13,.82);audio=Text(Loc.T("待机"),15);hint=Text("",13,.82);
        detail=Text("",12,.78);detail.IsTextSelectionEnabled=true;

        mic=ActionButton(Loc.T("开启麦克风"),()=>_=Run(runningMic?"stop mic":"mic"),true);
        var sound=Card(Stack(Row(Text(Loc.T("输入与处理"),20),mic),audio,VoicePanel(),route,buffer,hint,availability,WaveSetup(),UsbSetup(),
            new Expander{CornerRadius=new(InnerRadius),Header=Loc.T("音频详情"),Content=detail,HorizontalAlignment=HorizontalAlignment.Stretch}));
        mode=Choice(Loc.T("镜头"),Contract.Modes.Select(x=>x=="pattern"?Loc.T("动态彩条 · 无需平板"):Loc.T("摄像头 ID ")+x));
        orient=Choice(Loc.T("画面方向"),Contract.Orientations.Select(x=>x switch{
            "0"=>Loc.T("保持原方向"),"flip0"=>Loc.T("左右镜像"),"180"=>Loc.T("旋转 180°"),_=>Loc.T("上下翻转")}));
        video=Text(Loc.T("待机"),15);frames=Text("",13,.82);
        cam=ActionButton(Loc.T("开启相机"),()=>_=Run(runningCam?"stop camera":"start"),true);
        var camera=Card(Stack(Row(Text(Loc.T("采集与输出"),20),cam),video,CameraPanel(),frames,
            Text(Loc.T("在 VTube Studio 中选择 scrcpy MF 5.2。"),13,.8)));
        var check=ActionButton(Loc.T("打开音频自检"),()=>Open(@"..\Tools\05-AudioCheck.cmd"));
        var drivers=ActionButton(Loc.T("驱动目录"),()=>Open(@"..\Drivers"));
        var tools=Card(Stack(Text(Loc.T("自检与日志"),20),Text(Loc.T("自检会向虚拟麦克风发送测试音。请先关麦并离开语音通话。"),13,.82),
            Tiles(2,152,check,drivers),ActionButton(Loc.T("打开诊断日志"),()=>Open(Wire.LogDir)),
            Text(Loc.T("日志仅保存在本机，记录设备状态与时序，不含音视频。"),12,.78),ActionButton(Loc.T("打开样本目录工具"),()=>Open(@"..\Tools\03-Samples.cmd"))));
        var content=Navigation(device,sound,camera,SpeakerPanel(),DiagnosticsPanel(tools));
        var shell=new Grid{Language=Loc.Current};
        shell.RowDefinitions.Add(new(){Height=GridLength.Auto});
        shell.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        Grid.SetRow(content,1);shell.Children.Add(title);shell.Children.Add(content);
        title.Loaded+=(_,_)=>Trace($"WinUI TitleBar={window.ExtendsContentIntoTitleBar}");
        shell.ActualThemeChanged+=(_,_)=>PaintSurface();
        window.Content=shell;window.SetTitleBar(title);
        timer=new(){Interval=TimeSpan.FromMilliseconds(Contract.StatusMs)};
        timer.Tick+=(_,_)=>Tick();
        window.Closed+=(_,_)=>{SavePreferences();closed=true;disconnect?.Cancel();timer.Stop();animation.Stop();};
        mode.SelectionChanged+=(_,_)=>{Options();Update();};route.SelectionChanged+=(_,_)=>Update();source.SelectionChanged+=(_,_)=>Update();
        RestorePreferences();selectStartPage();Update();window.Activate();Tray();timer.Start();_=Run("devices");
    }
    void Bind(Device[] next){
        changing=true;
        if(!next.SequenceEqual(list)){
            devices.Items.Clear();list=next;
            foreach(var d in list)devices.Items.Add($"{d.Model}  ·  {d.Id}  ·  "+(d.State switch{"device"=>Loc.T("已连接"),"unauthorized"=>Loc.T("待授权"),_=>Loc.T("离线")}));
        }
        bool pinned=automatic.IsChecked!=true||runningSpeaker||runningMic||runningCam&&CameraId!="pattern";
        bool live=runningSpeaker||runningMic||runningCam&&CameraId!="pattern";
        var index=live?Selection.Pick(list,selected,true):Selection.Remembered(list,preferredKey,selected,pinned);
        if(devices.SelectedIndex!=index)devices.SelectedIndex=index;
        if(devices.SelectedIndex>=0)selected=list[devices.SelectedIndex].Id;
        if(Ready&&list[devices.SelectedIndex].Key is {} current)RememberDevice(current);
        changing=false;ObserveDevice();ResetCatalog();Update();
    }
    void ResetCatalog(){
        if(!runningCam&&scanned!=null&&(!Ready||scanned!=selected)){
            scanned=null;Catalog([]);
        }
    }
    bool Ready=>!lost&&devices.SelectedIndex>=0&&devices.SelectedIndex<list.Length&&list[devices.SelectedIndex].State=="device";
    void Update(){
        if(closed)return;
        LinkState();
        if(!runningCam&&scanned!=null&&(!Ready||scanned!=selected))ResetCatalog();
        bool pattern=CameraId=="pattern";
        string output=route.SelectedIndex<0?"":Contract.Routes[route.SelectedIndex];
        bool pair=output is "auto" or "hoshi"||Contract.Backends.Contains(output);
        usbRow.Visibility=output=="usbmic"?Visibility.Visible:Visibility.Collapsed;
        usbAction.IsEnabled=!usbChanging&&!runningMic&&!runningSpeaker&&!runningCam&&!command;
        availability.Visibility=pair?Visibility.Visible:Visibility.Collapsed;
        hint.Text=output switch{
            "usbmic"=>"USB/IP · 48 kHz / PCM16 / 1ch",
            "hoshi"=>"WaveRT · 48 kHz / PCM16 / 1ch",
            "listen"=>Loc.T("请戴耳机，避免外放回授。"),"meter"=>Loc.T("只显示电平，不播放或保存。"),
            "sample"=>Loc.T("保存至本机 Samples 目录，10 秒后自动停止。"),
            _=>Loc.T("48 kHz · PCM16 双声道输入。虚拟线两端请统一采样率和位深。")};
        usb.Text=!online?Loc.T("等待后台连接"):lost||verifyRecovery||recovering?Loc.T("连接中断 · 正在核对设备状态"):Ready?Loc.T("已选择   ·   ")+list[devices.SelectedIndex].Model:
            list.Any(x=>x.State=="unauthorized")?Loc.T("请在平板上允许 USB 调试"):
            list.Length==0?Loc.T("等待 USB 或无线连接"):devices.SelectedIndex<0?Loc.T("请选择已授权的设备，或等待原设备重新连接"):Loc.T("设备离线");
        bool busy=runningSpeaker||runningMic||runningCam&&!pattern;
        automatic.IsEnabled=devices.IsEnabled=!busy&&!command&&!linking&&!lost;
        EchoOptions();
        waveAction.IsEnabled=!waveChanging&&!runningMic&&!command;
        route.IsEnabled=reader.IsEnabled=!runningMic&&!command;
        buffer.IsEnabled=!runningMic&&!command&&(pair||output is "listen" or "usbmic");
        source.IsEnabled=direction.IsEnabled=!runningMic&&!command&&reader.SelectedIndex!=1;
        bool process=output!="sample"&&(!command||runningMic);
        trim.IsEnabled=noise.IsEnabled=adaptive.IsEnabled=preset.IsEnabled=process;
        blend.IsEnabled=process&&noise.IsChecked==true;
        panelOff.IsEnabled=panelOn.IsEnabled=online&&hasAudio&&!command&&!linking;
        mute.IsEnabled=!command||runningSpeaker;gain.IsEnabled=!mute.IsOn&&mute.IsEnabled;
        detect.IsEnabled=online&&Ready&&!runningCam&&!command&&!linking;
        resolution.IsEnabled=rate.IsEnabled=!command&&!runningCam&&!pattern&&lenses.Length>0;
        SetPolicy();
        virtualSize.IsEnabled=virtualFps.IsEnabled=virtualPixel.IsEnabled=!runningCam&&!command;
        mode.IsEnabled=!runningCam&&!command;orient.IsEnabled=!command&&!runningCam&&!pattern;
        ((TextBlock)mic.Content).Text=runningMic?Loc.T("停止麦克风"):Loc.T("开启麦克风");
        ((TextBlock)cam.Content).Text=runningCam?Loc.T("停止相机"):pattern?Loc.T("测试彩条"):Loc.T("开启相机");
        mic.IsEnabled=!linking&&!command&&online&&(runningMic||Ready&&!usbChanging&&(output!="usbmic"||usbInstalled));CameraButtons();cam.IsEnabled=!cameraChanging&&!linking&&!command&&online&&(runningCam||pattern||Ready&&CameraId!=""&&resolution.SelectedIndex>=0&&rate.SelectedIndex>=0);
        this.output.IsEnabled=solo.IsEnabled=latency.IsEnabled=!runningSpeaker&&!command;
        ((TextBlock)play.Content).Text=runningSpeaker?Loc.T("停止扬声器"):Loc.T("开启扬声器");
        play.IsEnabled=!linking&&!command&&online&&(runningSpeaker||Ready&&this.output.SelectedIndex>=0);
        refresh.IsEnabled=!command&&!scanning&&!linking;

    }
    async Task Scan(){
        if(scanning)return;
        scanning=true;Update();
        try{
            var pairs=await Endpoint.Scan();
            if(closed)return;
            availability.Text=string.Join("\n",pairs.Select(x=>{
                if(x.Id=="hoshi")return "HoshiLink Microphone   ·   "+(x.Recording?"WaveRT · 48 kHz / PCM16":Loc.T("未注册"));
                string label=x.Id=="steam"?"Steam":"VB-CABLE";
                if(!x.Playback||!x.Recording)return label+"   ·   "+(!x.Playback&&!x.Recording?Loc.T("未找到唯一设备对"):x.Playback?Loc.T("缺少录音端"):Loc.T("缺少播放端"));
                bool ok=x.RenderHz==Contract.PcmHz&&x.CaptureHz==Contract.PcmHz&&x.RenderChannels==2&&x.CaptureChannels==2&&x.RenderBits>0&&x.RenderBits==x.CaptureBits;
                return label+"   ·   "+(ok?Loc.F($"48 kHz / {x.RenderBits} bit / 双声道"):Loc.F($"请检查格式   {x.RenderHz}/{x.RenderChannels}/{x.RenderBits} → {x.CaptureHz}/{x.CaptureChannels}/{x.CaptureBits}"));
            }));
        }catch{if(!closed)availability.Text=Loc.T("端点检测失败，请检查 Windows 音频服务。");}
        finally{scanning=false;if(!closed)Update();}
    }
    static bool Active(ChannelState s)=>s.State is not ("Idle" or "Failed");
    static string State(ChannelState s)=>s.State switch{
        "Audio" or "Live"=>Loc.T("采集中"),"Closing"=>Loc.T("正在关闭"),"Idle"=>Loc.T("待机"),"Retry"=>Loc.T("正在恢复 · 第 ")+s.Attempt+Loc.T(" 次尝试"),
        "Starting"=>Loc.T("正在启动"),"Pattern"=>Loc.T("彩条测试"),"Failed"=>Loc.T("采集中断"),"Dark"=>Loc.T("低亮度"),_=>s.State};
    (string?,string?,string?) lastStates;
    long micGeneration;
    bool hasAudio,recovering,streamLive,verifyRecovery,catalogStale;
    void Show(ChannelState m,ChannelState c){
        bool first=Active(m)&&(!runningMic||m.Generation!=micGeneration);
        micGeneration=m.Generation;hasAudio=m.State=="Audio";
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
                    Catalog([new Lens(v.Mode,Loc.T("镜头"),[v.Camera.Size],[v.Camera.Fps])]);
                mode.SelectedIndex=lenses.Length==0?Array.IndexOf(Contract.Modes,v.Mode):v.Mode=="pattern"?lenses.Length:Array.FindIndex(lenses,l=>l.Id==v.Mode);
                resolution.SelectedItem=v.Camera.Size;rate.SelectedItem=v.Camera.Fps.ToString();
            }
            if(v.Mode!="pattern")policy.SelectedIndex=Array.IndexOf(Contract.CameraPolicies,v.Camera.Policy);
            if(v.Camera.Policy=="compat"&&Preferred!=v.Camera.Profile)Profile(v.Camera.Profile);
            orient.SelectedIndex=Array.IndexOf(Contract.Orientations,v.Orientation);
        }
        VoiceState(m,first);
        if(!hidden&&cameraVisible)Preview(c.Map);
        detail.Text=m.Detail;
        audio.Text=State(m);
        if(m.Meter is {} level){
            var name=level.Route switch{"usbmic"=>"HoshiLink USB Microphone","hoshi"=>"HoshiLink Microphone","steam"=>"Steam","cable"=>"VB-CABLE","listen"=>Loc.T("监听"),"meter"=>Loc.T("电平"),"sample"=>Loc.T("录制"),_=>level.Route};
            audio.Text+=$"   ·   {name}   ·   {level.Peak:F1} dBFS";
            if(m.Detail.Contains(Loc.T(" · 突发保护 ")))audio.Text+=Loc.F($" · 突发保护 {Contract.BurstMs} ms");
            else if(m.Detail.Contains(Loc.T(" · 恢复低延迟")))audio.Text+=Loc.T(" · 恢复低延迟");
            if(level.Silent+level.Skipped>0)audio.Text+=Loc.F($"\n累计补零 {level.Silent} 帧 / 跳过 {level.Skipped} 帧");
            detail.Text+=Loc.F($"\n源 PTS 偏差超过 5 ms · {level.Gaps} 次，独立于输出补零与跳帧。");
        }else if(m.State is "Failed" or "Retry"||m.Detail.StartsWith("Saved "))audio.Text+="   ·   "+m.Detail;
        video.Text=State(c)+"   ·   "+(Policy=="compat"?Loc.T("首选 ")+Capture.Describe(Preferred):
            Loc.F($"起始 {resolution.SelectedItem} · {rate.SelectedItem} fps · NV12"));
        frames.Text=c.State=="Idle"?Loc.T("NV12   ·   相机不采集声音"):c.Detail;
    }
    async Task Run(string cmd,bool manual=false){
        if(closed||command||linking&&cmd is not ("devices" or "status" or "quit"))return;
        var notice=cmd switch{
            "devices" when !manual=>homeNotice,
            "devices retry"=>homeNotice,"cameras"=>cameraNotice,
            _ when cmd.StartsWith("voice ")=>micNotice,
            _ when cmd.StartsWith("volume ")=>speakerNotice,
            _=>message
        };
        bool action=cmd is not ("devices" or "status");
        if(action||manual){
            command=true;notice.Text="";Update();
            while(pending){await Task.Delay(25);if(closed)return;}
        }else if(pending)return;
        pending=true;
        try{
            if(cmd is "devices" or "devices retry"){
                nextScan=Environment.TickCount64+timing.Scan;
                sync.Text=Loc.T("刷新中…");if(cmd=="devices"&&(manual||!endpointsLoaded)){endpointsLoaded=true;_=Scan();_=Outputs();}
            }
            if(cmd=="cameras"){
                if(!Ready||runningCam)return;
                scanned=selected;rescan=false;cmd="cameras "+selected;
                frames.Text=Loc.T("正在查询相机能力…");
            }
            if(cmd=="speaker"){
                if(!Ready||output.SelectedIndex<0)return;
                cmd=$"speaker {playbackId} {Contract.SpeakerBuffers[latency.SelectedIndex]} {Level} {list[devices.SelectedIndex].Id}"+(solo.IsOn?" --solo":"");
            }
            if(cmd=="mic"){
                if(!Ready)return;
                cmd=$"mic {Contract.Sources[source.SelectedIndex]} {Contract.Buffers[buffer.SelectedIndex]} {Contract.Routes[route.SelectedIndex]} {list[devices.SelectedIndex].Id} {Contract.Directions[direction.SelectedIndex]} {VoiceCode}"+(reader.SelectedIndex==1?" --reader=aaudio":"")+" --aec="+EchoCode;
            }
            if(cmd=="start"){
                var preset=CameraId;
                if(preset!="pattern"&&!Ready)return;
                cmd="start "+preset+(preset=="pattern"?"":" "+list[devices.SelectedIndex].Id+(lenses.Length>0?$" {resolution.SelectedItem} {rate.SelectedItem}":"")+" --orientation="+Contract.Orientations[orient.SelectedIndex])+" --profile="+Preferred+" --policy="+Policy;
            }
            string request=cmd;
            if(cmd=="devices"&&!runningMic&&!runningCam&&!runningSpeaker){
                var seek=discovery.IsOn&&!Ready&&preferredKey!=null?preferredKey:"-";
                request="devices discover "+seek;
            }
            var reply=await Wire.Send(request);
            if(closed)return;
            if(cmd=="quit"&&reply.State!="Error"){SavePreferences();exiting=true;window.Close();return;}
            if(reply.Mic is {} m&&reply.Camera is {} c&&reply.Speaker is {} speaker){
                online=true;
                var states=(m.State,c.State,speaker.State);
                if(states!=lastStates||action)nextMeter=0;
                lastStates=states;
                recovering=m.State=="Retry"||c.State=="Retry"||speaker.State=="Retry";
                streamLive=m.State=="Audio"||c.State is "Live" or "Dark"||speaker.State is "Playing" or "Muted";
                Show(m,c);ShowSpeaker(speaker);Monitor(reply);
                if(!runningCam&&catalogStale){scanned=null;catalogStale=false;Catalog([]);}
                if(!runningMic&&!runningSpeaker&&(!runningCam||CameraId=="pattern"))verifyRecovery=false;
            }
            if(reply.State=="Error"){
                Trace("Host error "+reply.Detail);notice.Text=reply.Detail;
                if(cmd is "devices" or "devices retry"){
                    sync.Text=Loc.T("设备刷新失败，请重试");
                    notice.Text=Loc.T("随包 ADB 未能读取设备。请检查便携目录和其他调试工具是否占用服务。");
                }
                return;
            }
            if(reply.Lenses is {} choices&&scanned==selected&&Ready){cameraNotice.Text="";Catalog(choices);}

            if(cmd is "devices" or "devices retry"){
                if(manual||!devices.IsDropDownOpen){
                    Bind(reply.Devices);
                    if(Ready)verifyRecovery=false;
                }
                if(cmd=="devices retry"&&!Ready)notice.Text=Loc.T("请解锁后确认授权。如已允许但仍在等待，请刷新设备。");
                if(Ready){
                    if(homeNotice.Text.Equals(Loc.T("请解锁后确认授权。如已允许但仍在等待，请刷新设备。"))||homeNotice.Text.Equals(Loc.T("随包 ADB 未能读取设备。请检查便携目录和其他调试工具是否占用服务。")))homeNotice.Text="";
                    if(wirelessNote.Text.Equals(Loc.T("配对成功。正在等待无线设备上线。"))||wirelessNote.Text.Equals(Loc.T("已配对。正在等待无线设备上线。"))||wirelessNote.Text.Equals(Loc.T("ADB 已连接，请在设备与概览中确认并选择 Wi-Fi 设备。")))wirelessNote.Text="";
                }
            }
            else if(!devices.IsDropDownOpen&&selected!=null&&devices.SelectedIndex!=Array.FindIndex(list,d=>d.Id==selected))Bind(list);

            sync.Text=Loc.F($"后台在线   ·   状态更新于 {DateTime.Now:HH:mm:ss}");
            if(cmd=="devices"){
                Trace("Dashboard synced");
                if(notice.Text.StartsWith("Host:")||notice.Text.Equals(Loc.T("随包 ADB 未能读取设备。请检查便携目录和其他调试工具是否占用服务。")))notice.Text="";
            }
        }catch(Exception ex){
            Trace(ex.ToString());online=false;hasAudio=streamLive=false;ClearMonitor();meters.Text=Loc.T("等待后台连接");sync.Text=Loc.T("状态已过期 · 正在重试   ")+ex.GetType().Name;
            feed.Text=audio.Text=video.Text=Loc.T("状态未知");ResetLevel();Preview(null);frames.Text=detail.Text="";
        }finally{pending=false;if(action||manual)command=false;if(!closed)Update();}
    }
}
