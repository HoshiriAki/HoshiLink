using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

sealed partial class PanelApp {
    ComboBox output=null!,latency=null!;
    Slider gain=null!;
    ToggleSwitch mute=null!,solo=null!;
    Button play=null!;
    TextBlock feed=null!,percent=null!,meters=null!;
    Playback[] outputs=[];
    bool runningSpeaker,settingVolume,listing;
    string playbackId="default";
    int? dirtyVolume;
    long volumeAt;
    Border SpeakerPanel(){
        output=Choice(Loc.T("电脑播放设备"),[Loc.T("跟随系统默认输出")]);
        latency=Choice(Loc.T("目标缓冲"),Contract.SpeakerBuffers.Select(x=>x+" ms"+(x==30?Loc.T("   推荐"):"")));
        play=ActionButton(Loc.T("开启扬声器"),()=>_=Run(runningSpeaker?"stop speaker":"speaker"),true);
        speakerClock=Text("",13,.82);
        feed=Text(Loc.T("待机"),15);meters=Text("",12,.8);
        gain=new Slider{Minimum=0,Maximum=100,Value=60,StepFrequency=1,HorizontalAlignment=HorizontalAlignment.Stretch};
        percent=Text(Loc.T("回传音量   60%"),13);mute=new ToggleSwitch{OnContent=Loc.T("静音"),OffContent=Loc.T("有声")};
        void Changed(){
            percent.Text=Loc.F($"回传音量   {gain.Value:F0}%");
            gain.IsEnabled=!mute.IsOn;
            if(!settingVolume&&runningSpeaker){dirtyVolume=Level;volumeAt=Environment.TickCount64+timing.Volume;}
        }
        gain.ValueChanged+=(_,_)=>Changed();mute.Toggled+=(_,_)=>Changed();
        output.SelectionChanged+=(_,_)=>{
            if(output.SelectedIndex>=0)playbackId=output.SelectedIndex==0?"default":outputs[output.SelectedIndex-1].Id;
        };
        solo=new ToggleSwitch{OnContent=Loc.T("仅远端输出"),OffContent=Loc.T("本机与远端同时输出")};
        return Card(Stack(Row(Text(Loc.T("播放与回传"),20),play),feed,output,solo,latency,Stack(Row(percent,mute),gain),
            meters,speakerClock,Text(Loc.T("仅远端输出模式会临时静音所选 Windows 设备，停止时恢复。请先停止回传再切换模式。"),13,.8)));
    }
    int Level=>mute.IsOn?0:(int)gain.Value;
    void BindOutput(){
        int i=Array.FindIndex(outputs,x=>x.Id==playbackId);
        output.SelectedIndex=playbackId=="default"?0:i<0?-1:i+1;
        output.PlaceholderText=Loc.T("播放设备离线，请重新选择");
    }
    async Task Outputs(){
        if(listing||output.IsDropDownOpen)return;
        listing=true;
        try{
            var next=await Playback.List();
            if(closed||output.IsDropDownOpen||next.SequenceEqual(outputs))return;
            var prior=playbackId;
            output.Items.Clear();outputs=next;
            output.Items.Add(Loc.T("跟随系统默认输出"));
            foreach(var item in next)output.Items.Add(item.Name);
            playbackId=prior;BindOutput();Update();
        }catch{if(!closed&&!runningSpeaker)meters.Text=Loc.T("无法枚举播放设备，请检查音频服务。");}
        finally{listing=false;}
    }
    long speakerGeneration;
    void ShowSpeaker(ChannelState s){
        bool opening=Active(s)&&(!runningSpeaker||s.Generation!=speakerGeneration);
        speakerGeneration=s.Generation;
        runningSpeaker=Active(s);
        if(!runningSpeaker||opening)dirtyVolume=null;
        if(runningSpeaker&&s.Config is {} cfg){
            solo.IsOn=cfg.Solo;playbackId=cfg.Route??"default";BindOutput();
            latency.SelectedIndex=Array.IndexOf(Contract.SpeakerBuffers,cfg.Buffer);
            selected=cfg.DeviceId;
            if(dirtyVolume==null&&Level!=s.Volume){
                settingVolume=true;
                mute.IsOn=s.Volume==0;
                if(s.Volume>0)gain.Value=s.Volume;
                settingVolume=false;
            }
        }
        feed.Text=s.State switch{"Playing"=>Loc.T("回传中"),"Muted"=>Loc.T("已静音"),_=>State(s)};
        meters.Text=s.State=="Idle"?Loc.T("48 kHz / Float32 / 双声道"):s.Detail;
    }
    void Tick(){
        if(closed||pending||command||linking)return;
        long now=Environment.TickCount64;
        if(lost&&!devices.IsDropDownOpen){
            // Detach the old transport once, even when another channel is still running.
            verifyRecovery=runningMic||runningSpeaker||runningCam&&CameraId!="pattern";
            catalogStale=runningCam;
            var stale=observed;
            Bind(list.Where(x=>x.Transport!=stale).ToArray());
            nextScan=0;
            if(verifyRecovery){_=Run("status");return;}
        }
        if(dirtyVoice&&runningMic&&now>=voiceAt){
            dirtyVoice=false;_=Run("voice "+VoiceCode);return;
        }
        if(dirtyVolume is int v&&now>=volumeAt){
            dirtyVolume=null;_=Run("volume "+v);return;
        }
        if(closePending)return;
        if(hidden){
            int delay=dirtyVoice||dirtyVolume!=null?timing.Status:runningMic||runningSpeaker||runningCam||!online?1000:timing.Scan;
            timer.Interval=TimeSpan.FromMilliseconds(delay);
        }
        if(verifyRecovery&&!Ready&&streamLive&&!recovering&&!devices.IsDropDownOpen&&now>=nextScan){
            _=Run("devices");return;
        }
        if(!hidden&&Ready&&!runningCam&&(rescan||autoLens.IsOn&&selected!=scanned)){
            _=Run("cameras");return;
        }
        if(hidden&&(runningCam||runningSpeaker||runningMic||!online)){_=Run("status");return;}
        if(hidden&&(Ready||!discovery.IsOn||now<nextScan))return;
        // Active device health is already observed by the Host. Keep manual refresh available.
        bool refreshDue=Wireless.Discover(discovery.IsOn,Ready,runningMic||runningCam||runningSpeaker,devices.IsDropDownOpen||linking)&&Environment.TickCount64>=nextScan;
        _=Run(refreshDue?"devices":"status");
    }
}
