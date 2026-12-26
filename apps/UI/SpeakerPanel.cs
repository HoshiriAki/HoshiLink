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
        output=Choice("电脑播放设备",["跟随系统默认输出"]);
        latency=Choice("平板目标缓冲",Contract.SpeakerBuffers.Select(x=>x+" ms"+(x==30?"   推荐":"")));
        play=ActionButton("开启扬声器",()=>_=Run(runningSpeaker?"stop speaker":"speaker"),true);
        feed=Text("待机",15);meters=Text("",12,.8);
        gain=new Slider{Minimum=0,Maximum=100,Value=60,StepFrequency=1,HorizontalAlignment=HorizontalAlignment.Stretch};
        percent=Text("回传音量   60%",13);mute=new ToggleSwitch{OnContent="静音",OffContent="有声"};
        void Changed(){
            percent.Text=$"回传音量   {gain.Value:F0}%";
            gain.IsEnabled=!mute.IsOn;
            if(!settingVolume&&runningSpeaker){dirtyVolume=Level;volumeAt=Environment.TickCount64+120;}
        }
        gain.ValueChanged+=(_,_)=>Changed();mute.Toggled+=(_,_)=>Changed();
        output.SelectionChanged+=(_,_)=>{
            if(output.SelectedIndex>=0)playbackId=output.SelectedIndex==0?"default":outputs[output.SelectedIndex-1].Id;
        };
        solo=new ToggleSwitch{OnContent="仅平板输出",OffContent="电脑与平板同时输出"};
        return Card(Stack(Row(Text("平板扬声器",21),play),feed,output,solo,latency,Row(Stack(percent,gain),mute),
            meters,Text("仅平板模式会临时静音所选 Windows 设备，停止时恢复。请先停止回传再切换模式。",13,.8)));
    }
    int Level=>mute.IsOn?0:(int)gain.Value;
    void BindOutput(){
        int i=Array.FindIndex(outputs,x=>x.Id==playbackId);
        output.SelectedIndex=playbackId=="default"?0:i<0?-1:i+1;
        output.PlaceholderText="播放设备离线，请重新选择";
    }
    async Task Outputs(){
        if(listing||output.IsDropDownOpen)return;
        listing=true;
        try{
            var next=await Playback.List();
            if(closed||output.IsDropDownOpen||next.SequenceEqual(outputs))return;
            var prior=playbackId;
            output.Items.Clear();outputs=next;
            output.Items.Add("跟随系统默认输出");
            foreach(var item in next)output.Items.Add(item.Name);
            playbackId=prior;BindOutput();Update();
        }catch{if(!closed&&!runningSpeaker)meters.Text="无法枚举播放设备，请检查音频服务。";}
        finally{listing=false;}
    }
    void ShowSpeaker(ChannelState s){
        bool opening=!runningSpeaker&&Active(s);
        runningSpeaker=Active(s);
        if(!runningSpeaker)dirtyVolume=null;
        if(runningSpeaker&&s.Config is {} cfg){
            solo.IsOn=cfg.Solo;playbackId=cfg.Route??"default";BindOutput();
            latency.SelectedIndex=Array.IndexOf(Contract.SpeakerBuffers,cfg.Buffer);
            selected=cfg.DeviceId;
            if(dirtyVolume==null&&(opening||Level!=s.Volume)){
                settingVolume=true;
                mute.IsOn=s.Volume==0;
                if(s.Volume>0)gain.Value=s.Volume;
                settingVolume=false;
            }
        }
        feed.Text=s.State switch{"Playing"=>"回传中","Muted"=>"已静音",_=>State(s)};
        meters.Text=s.State=="Idle"?"USB   ·   48 kHz / Float32 / 双声道":s.Detail;
    }
    void Tick(){
        if(hidden||pending||command)return;
        if(dirtyVoice&&runningMic&&Environment.TickCount64>=voiceAt){
            dirtyVoice=false;_=Run("voice "+VoiceCode);return;
        }
        if(Ready&&!runningCam&&(rescan||selected!=scanned)){
            if(selected!=scanned)Catalog([]);
            _=Run("cameras");return;
        }
        if(dirtyVolume is int v&&Environment.TickCount64>=volumeAt){
            dirtyVolume=null;_=Run("volume "+v);return;
        }
        // Active device health is already observed by the Host. Keep manual refresh available.
        bool refreshDue=!(runningMic||runningCam||runningSpeaker)&&!devices.IsDropDownOpen&&Environment.TickCount64>=nextScan;
        _=Run(refreshDue?"devices":"status");
    }
}
