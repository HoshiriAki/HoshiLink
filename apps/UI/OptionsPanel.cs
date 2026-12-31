using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

sealed partial class PanelApp {
    ComboBox appTheme=null!,surfaceChoice=null!,startPage=null!,closeChoice=null!;
    ToggleSwitch pageMotion=null!,advanced=null!;
    Action selectStartPage=null!;
    Timing timing=new(),custom=new();
    bool closePending,confirming;
    UIElement OptionsPanel(){
        var languages=Choice(Loc.T("界面语言"),new[]{Loc.T("跟随系统")}.Concat(Loc.Names));
        languages.SelectedIndex=Loc.Selection;
        var languageHelp=Text(Loc.T("完全退出后重新打开即可应用语言设置。"),13,.8);
        languages.SelectionChanged+=(_,_)=>{
            if(languages.SelectedIndex<0)return;
            if(!Loc.Save(languages.SelectedIndex))languageHelp.Text=Loc.T("无法保存语言设置。");
            else languageHelp.Text=Loc.Restart(languages.SelectedIndex);
        };
        appTheme=Choice(Loc.T("应用主题"),[Loc.T("跟随 Windows"),Loc.T("浅色"),Loc.T("深色")]);
        var marks=IconChoices();
        surfaceChoice=Choice(Loc.T("窗口背景"),[Loc.T("云母 · 不支持时使用纯色"),Loc.T("纯色")]);
        pageMotion=new ToggleSwitch{Header=Loc.T("页面切换动画"),IsOn=true,OnContent=Loc.T("跟随系统动画设置"),OffContent=Loc.T("关闭")};
        startPage=Choice(Loc.T("启动时打开"),[Loc.T("设备与概览"),Loc.T("麦克风"),Loc.T("摄像头"),Loc.T("扬声器")]);
        closeChoice=Choice(Loc.T("点击窗口关闭按钮时"),[Loc.T("每次询问"),Loc.T("最小化到系统托盘"),Loc.T("完全退出并停止所有会话")]);
        return Stack(Text(Loc.T("设置"),26),
            Card(Stack(Text(Loc.T("外观"),20),languages,languageHelp,Tiles(2,240,appTheme,surfaceChoice),marks,pageMotion)),
            Card(Stack(Text(Loc.T("启动与关闭"),20),startPage,closeChoice,
                Text(Loc.T("收起到托盘后，音视频会话继续运行。右键托盘图标可完全退出。"),13,.8))),
            Card(Stack(Text(Loc.T("设备与监控"),20),discovery,
                Text(Loc.T("选中设备后暂停查找。断开后优先连接上次使用的设备。"),13,.8),autoLens,cadence,
                ActionButton(Loc.T("忘记上次设备"),ForgetDevice),
                Text(Loc.T("偏好仅保存在本机。忘记设备不会撤销 Android 的调试授权。"),13,.8))),
            AdvancedPanel());
    }
    void ApplyAppearance(){
        if(window.Content is not Grid root)return;
        root.RequestedTheme=appTheme.SelectedIndex switch{1=>ElementTheme.Light,2=>ElementTheme.Dark,_=>ElementTheme.Default};
        PaintSurface();
        if(icon.handle!=0)RefreshIcon();
    }
    void PaintSurface(){
        if(closed||window.Content is not Grid root||surfaceChoice==null)return;
        bool dark=root.ActualTheme==ElementTheme.Dark;
        bool solid=surfaceChoice.SelectedIndex==1||window.SystemBackdrop==null;
        bool high=new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast;
        root.Background=high?new SolidColorBrush(new Windows.UI.ViewManagement.UISettings().GetColorValue(Windows.UI.ViewManagement.UIColorType.Background)):
            solid?new SolidColorBrush(dark?Windows.UI.Color.FromArgb(255,32,32,32):Windows.UI.Color.FromArgb(255,243,243,243)):null;
        var title=window.AppWindow.TitleBar;
        if(Microsoft.UI.Windowing.AppWindowTitleBar.IsCustomizationSupported())
            title.ButtonForegroundColor=high?null:dark?Microsoft.UI.Colors.White:Microsoft.UI.Colors.Black;
    }
    async Task<ContentDialogResult> ShowClosePrompt(ContentDialog prompt){
        var presenter=window.AppWindow.Presenter as Microsoft.UI.Windowing.OverlappedPresenter;
        bool raised=false;
        void ActivatePrompt(){
            if(closed)return;
            window.Activate();
            SetForegroundWindow(icon.handle);
        }
        try{
            if(presenter!=null){
                if(presenter.State==Microsoft.UI.Windowing.OverlappedPresenterState.Minimized)presenter.Restore();
                if(!presenter.IsAlwaysOnTop){
                    try{presenter.IsAlwaysOnTop=true;raised=true;}
                    catch(System.Runtime.InteropServices.COMException ex){Trace("Topmost "+ex.ErrorCode);}
                }
            }
            ActivatePrompt();
            // Let ContentDialog establish its default keyboard target. Re-activate
            // the owner once when the popup opens, never while the user Alt-Tabs.
            prompt.Opened+=(_,_)=>ActivatePrompt();
            return await prompt.ShowAsync();
        }finally{
            if(raised&&!closed)presenter!.IsAlwaysOnTop=false;
        }
    }
    async Task RequestClose(bool forceExit){
        if(closed||exiting||closePending||confirming)return;
        closePending=true;
        try{
            int choice=forceExit?2:WindowPolicy.Close(closeChoice.SelectedIndex,tray);
            if(choice==0){
                var remember=new CheckBox{Content=Loc.T("记住我的选择，不再询问"),IsEnabled=tray};
                var root=(FrameworkElement)window.Content;
                var prompt=new ContentDialog{
                    XamlRoot=root.XamlRoot,RequestedTheme=root.RequestedTheme,
                    Title=Loc.T("关闭 HoshiLink？"),
                    Content=Stack(Text(tray?Loc.T("最小化到托盘会保留当前连接和采集。完全退出会停止麦克风、摄像头和扬声器。"):
                        Loc.T("系统托盘当前不可用。完全退出会停止所有音视频会话。")),remember,
                        Text(Loc.T("之后可在「设置 → 启动与关闭」中修改。"),13,.75)),
                    PrimaryButtonText=Loc.T("最小化到托盘"),IsPrimaryButtonEnabled=tray,
                    SecondaryButtonText=Loc.T("完全退出"),CloseButtonText=Loc.T("取消"),
                    DefaultButton=tray?ContentDialogButton.Primary:ContentDialogButton.Close};
                var result=await ShowClosePrompt(prompt);
                if(result==ContentDialogResult.None||closed)return;
                choice=result==ContentDialogResult.Primary?1:2;
                if(choice==1&&!tray)return;
                if(remember.IsChecked==true)closeChoice.SelectedIndex=choice;
            }
            SavePreferences();CancelQr();pin.Password="";
            if(choice==1&&tray){
                devices.IsDropDownOpen=false;hidden=true;timer.Interval=TimeSpan.FromMilliseconds(timing.Status);
                ResetLevel();Preview(null);window.AppWindow.Hide();return;
            }
            if(choice!=2)return;
            while(command&&!closed)await Task.Delay(30);
            if(closed)return;
            await Run("quit");
            if(!closed&&!exiting){
                if(hidden)Restore();
                if(string.IsNullOrEmpty(message.Text))message.Text=Loc.T("未能停止后台，请稍后重试。");
                Update();
            }
        }catch(Exception ex){
            Trace("Close request "+ex.GetType().Name);
            if(!closed&&hidden)Restore();
        }finally{closePending=false;}
    }
    Border AdvancedPanel(){
        advanced=new ToggleSwitch{Header=Loc.T("高级设置"),OnContent=Loc.T("本次运行已启用"),OffContent=Loc.T("关闭")};
        var fields=Stack();
        fields.Visibility=Visibility.Collapsed;
        var rails=new ToggleSwitch{Header=Loc.T("显示布局辅助线"),OffContent=Loc.T("关闭"),OnContent=Loc.T("蓝色为页面边界与中线，橙色为卡片内边界")};
        rails.Toggled+=(_,_)=>guides.Visibility=rails.IsOn?Visibility.Visible:Visibility.Collapsed;
        fields.Children.Add(rails);
        var feedback=Text("",13,.8);
        NumberBox Field(string name,string unit,int min,int max,int step,int normal){
            var box=new NumberBox{Header=$"{name}（{unit}）",Minimum=min,Maximum=max,Value=normal,SmallChange=step,
                LargeChange=step*5,SpinButtonPlacementMode=NumberBoxSpinButtonPlacementMode.Inline};
            fields.Children.Add(Stack(box,Text(Loc.F($"{min} – {max}  ·  默认 {normal}"),12,.75)));
            return box;
        }
        var statusMs=Field(Loc.T("会话状态更新"),Loc.T("毫秒"),50,250,10,Contract.StatusMs);
        var scanMs=Field(Loc.T("未连接时查找设备"),Loc.T("毫秒"),1500,30000,500,Contract.RefreshMs);
        var qrSeconds=Field(Loc.T("新二维码有效期"),Loc.T("秒"),30,180,10,120);
        var meterMs=Field(Loc.T("电平动画更新"),Loc.T("毫秒"),16,100,1,33);
        var voiceMs=Field(Loc.T("人声参数提交延迟"),Loc.T("毫秒"),50,600,10,100);
        var volumeMs=Field(Loc.T("回传音量提交延迟"),Loc.T("毫秒"),50,600,10,120);
        void Fill(Timing t){
            statusMs.Value=t.Status;scanMs.Value=t.Scan;qrSeconds.Value=t.Qr;
            meterMs.Value=t.Meter;voiceMs.Value=t.Voice;volumeMs.Value=t.Volume;
        }
        void Apply(Timing value){
            timing=value;
            timer.Interval=TimeSpan.FromMilliseconds(hidden?timing.Scan:timing.Status);
            animation.Interval=TimeSpan.FromMilliseconds(timing.Meter);
            nextScan=Environment.TickCount64+timing.Scan;
        }
        void Commit(bool reset){
            if(!advanced.IsOn||confirming)return;
            var boxes=new[]{statusMs,scanMs,qrSeconds,meterMs,voiceMs,volumeMs};
            if(!reset&&boxes.Any(b=>!double.IsFinite(b.Value)||b.Value!=Math.Truncate(b.Value))){
                feedback.Text=Loc.T("请在每个范围内填写整数。");return;
            }
            var value=reset?new Timing():new Timing((int)statusMs.Value,(int)scanMs.Value,(int)qrSeconds.Value,
                (int)meterMs.Value,(int)voiceMs.Value,(int)volumeMs.Value);
            if(!value.Valid){feedback.Text=Loc.T("参数超出范围，未应用。");return;}
            custom=value;Apply(value);Fill(value);SavePreferences();
            feedback.Text=reset?Loc.T("已恢复默认参数。"):Loc.T("已应用。二维码有效期从下次生成开始生效。");
        }
        fields.Children.Add(Tiles(2,144,ActionButton(Loc.T("应用参数"),()=>Commit(false),true),ActionButton(Loc.T("恢复默认值"),()=>Commit(true))));
        fields.Children.Add(feedback);
        advanced.Toggled+=async (_,_)=>{
            if(confirming)return;
            if(!advanced.IsOn){rails.IsOn=false;fields.Visibility=Visibility.Collapsed;Apply(new());return;}
            confirming=true;
            try{
                var root=(FrameworkElement)window.Content;
                var warning=new ContentDialog{XamlRoot=root.XamlRoot,RequestedTheme=root.RequestedTheme,
                    Title=Loc.T("启用高级设置？"),PrimaryButtonText=Loc.T("启用"),CloseButtonText=Loc.T("取消"),DefaultButton=ContentDialogButton.Close,
                    Content=Text(Loc.T("过短的间隔可能增加 CPU 占用和耗电，过长会让状态显示和音量调整变慢。启用后将使用上次保存的调试参数。关闭此开关或重新启动应用即可恢复默认运行参数。"))};
                if(await warning.ShowAsync()!=ContentDialogResult.Primary||closed){advanced.IsOn=false;return;}
                Fill(custom);Apply(custom);feedback.Text=Loc.T("修改后点击「应用参数」。");
                fields.Visibility=Visibility.Visible;
                advanced.StartBringIntoView();
            }catch(Exception ex){Trace("Advanced settings "+ex.GetType().Name);advanced.IsOn=false;fields.Visibility=Visibility.Collapsed;Apply(new());}
            finally{confirming=false;}
        };
        return Card(Stack(advanced,Text(Loc.T("用于调试刷新频率和控制响应。参数保存在本机，每次启动默认关闭。"),13,.8),fields));
    }
}
