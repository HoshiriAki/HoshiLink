using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Controls;

sealed partial class PanelApp {
    ToggleSwitch discovery=null!,autoLens=null!;
    TextBlock connection=null!,recovery=null!,wirelessNote=null!,linkSummary=null!;
    TextBlock micInfo=null!,cameraInfo=null!,speakerInfo=null!;
    ProgressBar peakBar=null!;
    ComboBox cadence=null!;
    TextBox pairing=null!,address=null!;
    PasswordBox pin=null!;
    Button pairButton=null!,connectButton=null!,retry=null!;
    bool linking,cameraVisible,micVisible;
    TextBlock homeNotice=null!,cameraNotice=null!,micNotice=null!,speakerNotice=null!;
    static TextBlock Notice(){
        var note=Text("",13);note.Visibility=Visibility.Collapsed;
        note.RegisterPropertyChangedCallback(TextBlock.TextProperty,(_,_)=>note.Visibility=
            string.IsNullOrEmpty(note.Text)?Visibility.Collapsed:Visibility.Visible);
        return note;
    }
    long nextMeter;

    NavigationView Navigation(Border device,Border sound,Border camera,Border speaker,UIElement tools){
        discovery=new(){Header=Loc.T("未选择可用设备时自动查找"),IsOn=true};
        autoLens=new(){Header=Loc.T("选择新设备时读取镜头能力"),IsOn=true};
        connection=Text("",13);recovery=Text();wirelessNote=Text();linkSummary=Text("",13);
        micInfo=Text();cameraInfo=Text();speakerInfo=Text();
        micInfo.MinHeight=cameraInfo.MinHeight=speakerInfo.MinHeight=44;
        peakBar=new(){Maximum=72,Minimum=0};
        cadence=Choice(Loc.T("概览更新间隔"),["250 ms","500 ms",Loc.T("1 秒")]);
        pairing=new(){Header=Loc.T("配对地址"),PlaceholderText="192.168.1.8:37123",MaxLength=21};
        address=new(){Header=Loc.T("连接地址"),PlaceholderText="192.168.1.8:41235",MaxLength=21};
        pin=new(){Header=Loc.T("六位配对码"),MaxLength=6};
        ClearMonitor();
        var nav=new NavigationView{PaneDisplayMode=NavigationViewPaneDisplayMode.Auto,
            OpenPaneLength=282,ExpandedModeThresholdWidth=920,CompactModeThresholdWidth=620,
            IsBackButtonVisible=NavigationViewBackButtonVisible.Collapsed,IsSettingsVisible=true,
            IsTitleBarAutoPaddingEnabled=false};
        var pages=new ContentControl{HorizontalContentAlignment=HorizontalAlignment.Stretch,
            VerticalContentAlignment=VerticalAlignment.Stretch};
        var motion=new Windows.UI.ViewManagement.UISettings();
        var tabs=new Dictionary<NavigationViewItem,ScrollViewer>();
        var notices=new Dictionary<ScrollViewer,TextBlock>();
        void Group(string name)=>nav.MenuItems.Add(new NavigationViewItemHeader{Content=name});
        ScrollViewer Page(UIElement panel){
            var note=Notice();var body=Stack(note,panel);body.Margin=new Thickness(0,0,Gutter,24);
            var view=new ScrollViewer{Content=body,
                HorizontalScrollMode=ScrollMode.Disabled,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            notices[view]=note;return view;
        }
        NavigationViewItem Add(string name,string glyph,UIElement panel){
            var item=new NavigationViewItem{Content=name,Icon=new FontIcon{Glyph=glyph}};
            tabs[item]=Page(panel);nav.MenuItems.Add(item);return item;
        }
        // Only navigation owns the title. Session updates belong in the monitor cards.
        var pageTitle=Text("",26);
        var heading=Stack(pageTitle,linkSummary);heading.Spacing=4;
        var header=Row(heading,refresh);header.Margin=new Thickness(0,0,Gutter,0);
        var shell=new Grid{MaxWidth=1024,RowSpacing=Gutter,Margin=new Thickness(24,Gutter,8,0)};
        shell.RowDefinitions.Add(new(){Height=GridLength.Auto});
        shell.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        Grid.SetRow(pages,1);shell.Children.Add(header);shell.Children.Add(pages);guides=LayoutGuides();shell.Children.Add(guides);nav.Content=shell;
        retry=ActionButton(Loc.T("重试 USB 授权"),()=>_=Run("devices retry",true));
        pairButton=ActionButton(Loc.T("配对"),()=>_=Link(true));
        connectButton=ActionButton(Loc.T("连接"),()=>_=Link(false),true);
        Group(Loc.T("连接"));
        var wireless=WirelessPanel();
        var home=Add(Loc.T("设备与概览"),"\uE80F",Stack(device,connection,
            recovery,retry,wireless,wirelessNote,
            Card(Stack(Text(Loc.T("麦克风"),18),micInfo,peakBar)),
            Card(Stack(Text(Loc.T("摄像头"),18),cameraInfo)),Card(Stack(Text(Loc.T("扬声器"),18),speakerInfo)),sync));
        Group(Loc.T("音视频"));
        var micTab=Add(Loc.T("麦克风"),"\uE720",sound);
        var cameraTab=Add(Loc.T("摄像头"),"\uE714",camera);
        var speakerTab=Add(Loc.T("扬声器"),"\uE767",speaker);
        Group(Loc.T("维护"));
        Add(Loc.T("诊断与工具"),"\uE90F",tools);
        var startupTabs=new[]{home,micTab,cameraTab,speakerTab};
        homeNotice=notices[tabs[home]];cameraNotice=notices[tabs[cameraTab]];
        micNotice=notices[tabs[micTab]];speakerNotice=notices[tabs[speakerTab]];
        var guide=new NavigationViewItem{Content=Loc.T("使用向导"),Icon=new FontIcon{Glyph="\uE897"}};
        tabs[guide]=Page(Guide(i=>nav.SelectedItem=i==4?nav.SettingsItem:startupTabs[i]));
        nav.FooterMenuItems.Add(guide);
        var about=new NavigationViewItem{Content=Loc.T("关于"),Icon=new FontIcon{Glyph="\uE946"}};
        tabs[about]=Page(About());nav.FooterMenuItems.Add(about);
        var settings=Page(OptionsPanel());
        nav.Loaded+=(_,_)=>{if(nav.SettingsItem is NavigationViewItem si)si.Content=Loc.T("设置");};
        selectStartPage=()=>{
            var tab=startupTabs[Math.Max(0,startPage.SelectedIndex)];
            pageTitle.Text=(string)tab.Content;
            nav.SelectedItem=tab;
            pages.Content??=tabs[tab];message=notices[tabs[tab]];micVisible=ReferenceEquals(tab,micTab);cameraVisible=ReferenceEquals(tab,cameraTab);
        };
        nav.SelectionChanged+=(_,e)=>{
            var target=e.IsSettingsSelected?settings:e.SelectedItem is NavigationViewItem item?tabs.GetValueOrDefault(item):null;
            if(target==null)return;
            message=notices[target];micVisible=ReferenceEquals(e.SelectedItem,micTab);
            if(!micVisible)ResetLevel();
            if(e.SelectedItem is NavigationViewItem current && current.Content is string caption)pageTitle.Text=caption;
            if(!ReferenceEquals(pages.Content,target)){
                pages.ContentTransitions=pages.Content!=null&&pageMotion.IsOn&&motion.AnimationsEnabled?
                    new TransitionCollection{new ContentThemeTransition()}:new TransitionCollection();
                pages.Content=target;
            }
            header.Visibility=ReferenceEquals(target,tabs[guide])||ReferenceEquals(target,tabs[about])||e.IsSettingsSelected?Visibility.Collapsed:Visibility.Visible;
            if(ReferenceEquals(target,tabs[about]))foreach(var refreshCode in sponsorRefresh)refreshCode();
            cameraVisible=ReferenceEquals(e.SelectedItem,cameraTab);
            if(!cameraVisible)Preview(null);
            if(!ReferenceEquals(target,tabs[home])){devices.IsDropDownOpen=false;CancelQr();}
            pin.Password="";
            nextMeter=0;
        };

        if(Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1" &&
           Environment.GetEnvironmentVariable("HOSHILINK_LAYOUT_TEST")=="1"){
            nav.Loaded+=async (_,_)=>{
                await Task.Delay(300);
                foreach(int width in new[]{640,1080}){
                    window.AppWindow.Resize(new Windows.Graphics.SizeInt32(width,760));
                    await Task.Delay(150);
                    foreach(var tab in tabs.Keys.Cast<object>().Append(nav.SettingsItem)){
                        nav.SelectedItem=tab;
                        await Task.Delay(120);
                        pages.UpdateLayout();
                        var expected=tab==nav.SettingsItem?settings:tabs[(NavigationViewItem)tab];
                        if(!ReferenceEquals(pages.Content,expected) || expected.ActualWidth<100 || expected.ActualHeight<20 ||
                           expected.ScrollableWidth>1)throw new InvalidOperationException("Layout "+Loc.Current+" "+pageTitle.Text);
                        Trace($"Page {Loc.Current} {width} {pageTitle.Text} {expected.ActualWidth}x{expected.ActualHeight}");
                    }
                }
                Trace("Layout OK "+Loc.Current);
            };
        }
        return nav;
    }
    void LinkState(){
        bool busy=runningMic||runningCam||runningSpeaker;
        FactState();
        bool available=!command&&!busy&&!linking;
        qrButton.IsEnabled=available||qrSession!=null;
        pairButton.IsEnabled=connectButton.IsEnabled=pairing.IsEnabled=address.IsEnabled=pin.IsEnabled=available;
        linkSummary.Text=!online?Loc.T("等待后台连接"):lost||verifyRecovery?Loc.T("连接中断 · 正在核对设备"):recovering?Loc.T("部分会话正在恢复"):Ready?list[devices.SelectedIndex].Model+"   ·   "+(selected?.StartsWith("WiFi-")==true?"Wi-Fi":"USB"):
            list.Any(d=>d.State=="unauthorized")?Loc.T("设备待授权 · 请查看设备与概览"):Loc.T("未选择设备");
        connection.Text=!online?Loc.T("正在等待后台"):lost||verifyRecovery?Loc.T("设备已断开 · 等待原设备恢复"):recovering?Loc.T("会话正在恢复 · 请检查设备连接和授权"):busy?Loc.T("会话运行中 · 已暂停自动查找"):Ready?Loc.T("已暂停自动查找 · 断开后按设置恢复"):
            discovery.IsOn?(preferredKey!=null?Loc.T("正在查找上次设备 · 也可手动选择其他设备"):Loc.T("正在自动查找设备")):Loc.T("自动查找已关闭");
        if(busy&&wirelessPanel.IsExpanded)wirelessNote.Text=Loc.T("请先停止音视频会话再配对或连接。");
        else if(wirelessNote.Text.Equals(Loc.T("请先停止音视频会话再配对或连接。")))wirelessNote.Text="";
        wirelessNote.Visibility=wirelessNote.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
        var pendingUsb=list.Where(Selection.PendingUsb).ToArray();
        recovery.Visibility=retry.Visibility=pendingUsb.Length>0?Visibility.Visible:Visibility.Collapsed;
        retry.IsEnabled=online&&available&&Selection.CanRetry(list);
        recovery.Text=pendingUsb.Length==0?Loc.T("USB 调试使用随包 ADB，无需设置 PATH。"):
            (pendingUsb.Any(d=>d.State=="unauthorized")?Loc.T("已识别 USB 设备，等待平板授权。"):Loc.T("USB 设备离线。"))+
            Loc.T("系统刚更新时，请等启动完成并解锁，保持亮屏。核对电脑指纹后允许调试。未见弹窗可重试，仍无响应请重新插线或重新开关 USB 调试。")+
            (!Selection.CanRetry(list)?Loc.T("请仅保留一台待授权或离线设备。"):busy?Loc.T("请先停止采集。"):Loc.T("重试会重连离线或未授权的 ADB 设备。"));
    }
    async Task Link(bool first){
        var endpoint=(first?pairing:address).Text.Trim();
        string? code=first?pin.Password:null;
        if(!Wireless.Endpoint(endpoint)||code!=null&&!Wireless.Code(code)){
            if(first)pin.Password="";
            wirelessNote.Text=Loc.T("请填写 IPv4 地址和端口，首次配对还需要六位数字。");Update();return;
        }
        linking=true;pin.Password="";wirelessNote.Text=first?Loc.T("正在配对…"):Loc.T("正在连接…");Update();
        try{
            var ok=await Wireless.Run(endpoint,code,Paired);
            if(closed)return;
            wirelessNote.Text=ok?(first?Loc.T("配对成功。正在等待无线设备上线。"):Loc.T("ADB 已连接，请在设备与概览中确认并选择 Wi-Fi 设备。")):
                first?Loc.T("配对失败，请重新打开配对弹窗，检查地址和配对码。"):Loc.T("连接失败，请确认同一网络、配对状态及主页面端口。");
            if(ok)await Run("devices",true);
        }catch{if(!closed)wirelessNote.Text=Loc.T("连接超时或 ADB 不可用，请检查网络和便携目录。");}
        finally{linking=false;if(!closed)Update();}
    }
    void ClearMonitor(){
        SignalReset();micInfo.Text=cameraInfo.Text=speakerInfo.Text=Loc.T("等待后台");peakBar.Value=0;nextMeter=0;
    }
    void Monitor(Snapshot snapshot){
        if(Environment.TickCount64<nextMeter||snapshot.Mic is not {} m||snapshot.Camera is not {} c||snapshot.Speaker is not {} s)return;
        Signals(m,c,s);
        nextMeter=Environment.TickCount64+(cadence.SelectedIndex switch{0=>250,1=>500,_=>1000});
        micInfo.Text=State(m);peakBar.Value=0;
        if(m.State=="Failed")micInfo.Text+="   ·   "+m.Detail;
        if(m.Meter is {} l){
            peakBar.Value=Math.Clamp(l.Peak+72,0,72);
            micInfo.Text+=Loc.F($"   ·   峰值 {l.Peak:F1} dBFS   ·   RMS {l.Rms:F1} dBFS\n补零 {l.Silent} 帧   ·   跳过 {l.Skipped} 帧   ·   时间戳偏差 {l.Gaps} 次   ·   限幅 {l.Limited} 帧");
        }
        if(m.Aec is {} current)micInfo.Text+=current.State switch{2=>Loc.T("\nAEC3 · 已按时间戳对齐"),1=>Loc.T("\nAEC3 · 正在估算延迟"),4=>Loc.T("\nAEC3 · 组件不可用"),_=>Loc.T("\nAEC3 · 旁路")};
        cameraInfo.Text=State(c)+(Active(c)?Loc.F($"   ·   {c.VideoFrames} 帧\n{c.Detail}"):c.State=="Failed"?"   ·   "+c.Detail:"");
        speakerInfo.Text=feed.Text+(Active(s)?Loc.F($"   ·   音量 {s.Volume}%\n{s.Detail}"):s.State=="Failed"?"   ·   "+s.Detail:"");
    }
}
