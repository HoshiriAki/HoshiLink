using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

sealed partial class PanelApp {
    Button panelOff=null!,panelOn=null!;
    Slider trim=null!;
    CheckBox blend=null!,adaptive=null!,noise=null!;
    TextBlock gainLabel=null!,readout=null!;
    TextBlock echoHint=null!;
    ComboBox echoRequest=null!;
    int echoMask=8;
    int[] modes=[0,0,0,0,0];
    int EchoSlot=>reader.SelectedIndex==1?4:Math.Clamp(source.SelectedIndex,0,3);
    bool choosingEcho;
    static readonly string[] echoCodes=["auto","pc","on","off","music"];
    string EchoCode=>route.SelectedIndex>=0&&Contract.Routes[route.SelectedIndex]=="sample"?"off":echoCodes[modes[EchoSlot]];
    void EchoOptions(){
        bool sample=route.SelectedIndex>=0&&Contract.Routes[route.SelectedIndex]=="sample";
        choosingEcho=true;
        echoRequest.IsEnabled=!sample&&!runningMic&&!command;
        ((ComboBoxItem)echoRequest.Items[2]).IsEnabled=EchoSlot!=4;
        echoRequest.SelectedIndex=sample?3:modes[EchoSlot];
        choosingEcho=false;
        echoHint.Text=sample?Loc.T("原音采样不启用回声消除。"):EchoCode switch{
            "auto"=>Loc.T("同一设备开启扬声器时使用电脑 AEC3，无参考时旁路。组件缺失时 AudioRecord 可回退系统处理。"),
            "music"=>Loc.T("音乐与说话同时出现时优先保留人声，可能漏出更多伴奏。建议先选原声预设，避免叠加降噪。"),
            "pc"=>Loc.T("使用电脑回传的声音作为参考。没有有效参考时保持原信号。"),
            "on"=>Loc.T("请求 Android 系统处理，以设备回执为准。可能改变音色。"),
            _=>Loc.T("不主动处理回声，保留设备默认行为。")};
    }
    ComboBox direction=null!,reader=null!,preset=null!;
    // Existing controls on the wire. Presets never change capture or routing.
    static readonly (string Label,int Code)[] profiles=[
        (Loc.T("原声 · 关闭降噪与增益"),12),(Loc.T("游戏语音 · 固定降噪 + 自适应"),12+256+512),
        (Loc.T("安静直播 · 固定降噪 +9 dB"),21+256),(Loc.T("固定降噪 · 0 dB"),12+256)];
    void SyncPreset(){
        int i=Array.FindIndex(profiles,p=>p.Code==VoiceCode);
        preset.SelectedIndex=i<0?profiles.Length:i;
        gainLabel.Text=Loc.F($"输出增益   {trim.Value:+0;-0;0} dB");
        blend.IsEnabled=noise.IsChecked==true;
    }
    void ApplyVoice(int code){
        setting=true;
        trim.Value=(code&255)-12;
        noise.IsChecked=(code&256)!=0;
        adaptive.IsChecked=(code&512)!=0;
        blend.IsChecked=(code&1024)!=0;
        SyncPreset();
        setting=false;
    }
    DispatcherTimer animation=null!;
    readonly List<Border[]> bars=[];
    double[] current=[0,0],target=[0,0];
    double hold;
    long until,voiceAt;
    bool dirtyVoice,setting;
    int VoiceCode=>(int)trim.Value+12+(noise.IsChecked==true?(blend.IsChecked==true?1280:256):0)+(adaptive.IsChecked==true?512:0);
    Grid Strip(string name){
        var segments=new Grid{ColumnSpacing=2,Height=10,VerticalAlignment=VerticalAlignment.Center};
        Border[] line=new Border[36];
        for(int i=0;i<line.Length;i++){
            segments.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
            var color=i>=33?Windows.UI.Color.FromArgb(255,241,95,87):i>=27?Windows.UI.Color.FromArgb(255,238,180,58):Windows.UI.Color.FromArgb(255,24,177,142);
            var part=new Border{CornerRadius=new(1),Background=new SolidColorBrush(color),Opacity=.15};
            Grid.SetColumn(part,i);segments.Children.Add(part);line[i]=part;
        }
        bars.Add(line);var label=Text(name,12);label.MinWidth=36;label.MaxWidth=92;return Row(segments,label);
    }
    void Animate(){
        for(int i=0;i<2;i++){
            current[i]+= (target[i]-current[i])*(target[i]>current[i]?.85:.19);
            if(i==0&&current[i]>=hold){hold=current[i];until=Environment.TickCount64+600;}
            if(i==0&&Environment.TickCount64>until)hold=Math.Max(0,hold-.45);
            for(int j=0;j<36;j++){
                double opacity=j<current[i]-.35||i==0&&hold>0.5&&j==(int)Math.Ceiling(hold)-1?1:.15;
                if(bars[i][j].Opacity!=opacity)bars[i][j].Opacity=opacity;
            }
        }
    }
    StackPanel VoicePanel(){
        trim=new Slider{Minimum=-12,Maximum=Contract.GainLimit,StepFrequency=1,Value=0};
        gainLabel=Text(Loc.T("输出增益   0 dB"));
        adaptive=new CheckBox{Content=Loc.T("自适应音量")};
        ToolTipService.SetToolTip(adaptive,Loc.T("仅在持续检测到语音时自动提升音量。可以独立开启，手动增益仍影响底噪。"));
        noise=new CheckBox{Content=Loc.T("RNNoise 降噪")};
        blend=new CheckBox{Content=Loc.T("动态强度"),IsEnabled=false};
        ToolTipService.SetToolTip(blend,Loc.T("实验功能。较清晰的语音保留更多原声，背景段维持降噪。"));
        direction=Choice(Loc.T("拾音方向 · 设备支持时生效"),[Loc.T("系统默认"),Loc.T("朝向用户"),Loc.T("背向用户")]);
        echoHint=Text("",13,.8);
        ecStatus=Text(Loc.T("未采集"),13,.86);
        echoRequest=new ComboBox{Header=Loc.T("回声消除"),HorizontalAlignment=HorizontalAlignment.Stretch};
        foreach(string label in new[]{Loc.T("自动 · 推荐"),Loc.T("电脑端 · WebRTC AEC3"),Loc.T("Android 系统"),Loc.T("关闭"),Loc.T("电脑端 · 音乐外放（人声优先）")})
            echoRequest.Items.Add(new ComboBoxItem{Content=label});
        echoRequest.SelectionChanged+=(_,_)=>{
            if(choosingEcho||runningMic||echoRequest.SelectedIndex<0)return;
            modes[EchoSlot]=echoRequest.SelectedIndex;EchoOptions();SaveSoon();
        };
        reader=Choice(Loc.T("采集后端"),[Loc.T("AudioRecord · 默认"),Loc.T("AAudio · 实验 / Android 12+ ARM64")]);
        reader.SelectionChanged+=(_,_)=>{
            if(reader.SelectedIndex==1){
                source.SelectedIndex=Array.IndexOf(Contract.Sources,"mic");direction.SelectedIndex=0;
            }
            source.IsEnabled=direction.IsEnabled=!runningMic&&reader.SelectedIndex!=1;
            EchoOptions();
        };
        readout=Text(Loc.T("等待音频输入"),12,.8);readout.MinHeight=52;
        preset=Choice(Loc.T("人声预设"),profiles.Select(p=>p.Label).Append(Loc.T("自定义 · 在下方调整")));
        void Change(){
            if(setting)return;
            setting=true;
            SyncPreset();
            setting=false;
            if(runningMic){dirtyVoice=true;voiceAt=Environment.TickCount64+timing.Voice;}
        }
        preset.SelectionChanged+=(_,_)=>{
            int i=preset.SelectedIndex;
            if(setting||i<0||i>=profiles.Length)return;
            ApplyVoice(profiles[i].Code);
            Change();
        };
        trim.ValueChanged+=(_,_)=>Change();adaptive.Click+=(_,_)=>Change();blend.Click+=(_,_)=>Change();noise.Click+=(_,_)=>Change();
        if(Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1"){
            foreach(int i in new[]{1,2,3,0}){
                preset.SelectedIndex=i;
                if(VoiceCode!=profiles[i].Code)throw new InvalidOperationException("Voice preset");
            }
            trim.Value=3;
            if(preset.SelectedIndex!=profiles.Length)throw new InvalidOperationException("Manual gain");
            preset.SelectedIndex=0;
            Trace("Voice presets OK");
        }
        animation=new(){Interval=TimeSpan.FromMilliseconds(33)};
        animation.Tick+=(_,_)=>Animate();
        panelOff=ActionButton(Loc.T("仅关闭显示"),()=>_=Run("panel off"));
        panelOn=ActionButton(Loc.T("恢复显示"),()=>_=Run("panel on"));
        return Stack(Strip(Loc.T("峰值")),Strip("RMS"),readout,ecStatus,reader,source,echoRequest,echoHint,preset,gainLabel,trim,Tiles(3,185,noise,blend,adaptive),direction,
            Text(Loc.T("黑屏不锁屏，触摸仍有效。请留在设备旁。"),12,.75),
            Tiles(2,140,panelOff,panelOn));
    }
    void VoiceState(ChannelState m,bool first){
        if(first&&m.Config is {} cfg){
            setting=true;
            reader.SelectedIndex=Array.IndexOf(Contract.Readers,cfg.Reader);
            direction.SelectedIndex=Array.IndexOf(Contract.Directions,cfg.Direction);
            dirtyVoice=false;ApplyVoice(m.Voice);
        }
        if(!runningMic)dirtyVoice=false;
        if(runningMic&&!dirtyVoice&&VoiceCode!=m.Voice)ApplyVoice(m.Voice);
        if(hidden||!micVisible)return;
        if(m.Meter is {} l){
            if(!animation.IsEnabled)animation.Start();
            target[0]=Math.Clamp((l.Peak+72)/2,0,36);
            target[1]=Math.Clamp((l.Rms+72)/2,0,36);
            readout.Text=Loc.F($"输入 {l.Raw:F1}   ·   处理后 {l.Peak:F1}   ·   RMS {l.Rms:F1} dBFS\n自动增益 {l.AutoDb:+0.0;-0.0;0.0} dB   ·   限幅 {l.Limited} 帧")+
                (l.Direction.Length>0?"\n"+l.Direction:"");
        }else ResetLevel();
    }
    void ResetLevel(){
        animation.Stop();Array.Clear(current);Array.Clear(target);hold=0;Animate();
        readout.Text=Loc.T("等待音频输入");
    }
}
