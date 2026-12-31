using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;

sealed partial class PanelApp {
    static readonly string preferencePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HoshiLink","preferences.json");
    Preferences? saved;
    string? preferredKey;
    CameraChoice? rememberedCamera;
    bool restoring,loadedPreferences;
    DispatcherTimer saveLater=null!;
    static void Choose(ComboBox box,int index){
        if(index>=0&&index<box.Items.Count)box.SelectedIndex=index;
    }
    void RestorePreferences(){
        saveLater=new(){Interval=TimeSpan.FromMilliseconds(500)};
        saved=Preferences.Read(preferencePath);
        if(saved is {} v){
            Choose(appTheme,v.Theme);ChooseMark(v.TrayTheme);Choose(surfaceChoice,v.Surface);
            Choose(startPage,v.StartPage);Choose(closeChoice,v.CloseChoice);pageMotion.IsOn=v.Motion;
            custom=v.Tuning??new();
            preferredKey=v.DeviceKey;rememberedCamera=v.Camera;
            automatic.IsChecked=v.Automatic;discovery.IsOn=v.Discovery;autoLens.IsOn=v.AutoLens;
            echoMask=v.EchoMask;
            if(v.EchoModes is {Length:5} e&&e.All(ch=>ch is >= '0' and <= '4')){
                modes=e.Select(ch=>ch-'0').ToArray();if(modes[4]==2)modes[4]=0;
            }else for(int k=0;k<4;k++)modes[k]=(echoMask&(1<<k))!=0?2:3;
            Choose(cadence,v.Cadence);Choose(source,v.Input);Choose(direction,v.Direction);
            Choose(reader,v.Reader);Choose(route,v.Route);Choose(buffer,v.Buffer);ApplyVoice(v.Voice);
            Choose(policy,v.Policy);Choose(orient,v.Orientation);showPreview.IsOn=v.Preview;
            RestoreCamera();
            playbackId=v.PlaybackId;BindOutput();Choose(latency,v.Latency);
            gain.Value=v.Gain;mute.IsOn=v.Mute;solo.IsOn=v.Solo;
        }
        ApplyAppearance();
        foreach(var choice in new[]{appTheme,surfaceChoice,startPage,closeChoice})
            choice.SelectionChanged+=(_,_)=>{ApplyAppearance();SaveSoon();};
        pageMotion.Toggled+=(_,_)=>SaveSoon();
        saveLater.Tick+=(_,_)=>SavePreferences();
        foreach(var box in new[]{source,reader,direction,route,buffer,orient,policy,output,latency,cadence,preset})
            box.SelectionChanged+=(_,_)=>SaveSoon();
        foreach(var box in new[]{mode,resolution,rate,virtualSize,virtualFps,virtualPixel})
            box.SelectionChanged+=(_,_)=>{if(!restoring&&!runningCam&&CameraId!=""&&resolution.SelectedIndex>=0&&rate.SelectedIndex>=0){
                rememberedCamera=CameraSelection();SaveSoon();
            }};
        foreach(var toggle in new[]{discovery,autoLens,showPreview,mute,solo})
            toggle.Toggled+=(_,_)=>SaveSoon();
        foreach(var check in new[]{automatic,noise,adaptive,blend})check.Click+=(_,_)=>SaveSoon();
        trim.ValueChanged+=(_,_)=>SaveSoon();gain.ValueChanged+=(_,_)=>SaveSoon();
        loadedPreferences=true;
    }
    CameraChoice CameraSelection()=>new(CameraId,resolution.SelectedItem?.ToString()??"",rate.SelectedItem?.ToString()??"",Preferred);
    void RestoreCamera(){
        if(rememberedCamera is not {} v||runningCam)return;
        restoring=true;
        try{
            int index=lenses.Length==0?Array.IndexOf(Contract.Modes,v.Lens):v.Lens=="pattern"?lenses.Length:Array.FindIndex(lenses,x=>x.Id==v.Lens);
            Choose(mode,index);
            if(index>=0){
                Choose(resolution,resolution.Items.IndexOf(v.Size));
                Choose(rate,rate.Items.IndexOf(v.Rate));
            }
            if(v.Profile>=0&&v.Profile<Capture.Count)Profile(v.Profile);
        }finally{restoring=false;}
    }
    void SaveSoon(){
        if(!loadedPreferences||closed||restoring)return;
        saveLater.Stop();saveLater.Start();
    }
    void SavePreferences(){
        saveLater.Stop();
        if(!loadedPreferences)return;
        var next=new Preferences{
            Theme=appTheme.SelectedIndex,TrayTheme=trayChoice,Surface=surfaceChoice.SelectedIndex,
            StartPage=startPage.SelectedIndex,CloseChoice=closeChoice.SelectedIndex,Motion=pageMotion.IsOn,Tuning=custom,
            DeviceKey=preferredKey,Automatic=automatic.IsChecked==true,Discovery=discovery.IsOn,
            AutoLens=autoLens.IsOn,Cadence=cadence.SelectedIndex,Input=source.SelectedIndex,
            Reader=reader.SelectedIndex,Direction=direction.SelectedIndex,Route=route.SelectedIndex,
            Buffer=buffer.SelectedIndex,EchoMask=echoMask,EchoModes=string.Concat(modes),Voice=VoiceCode,Policy=policy.SelectedIndex,Orientation=orient.SelectedIndex,
            Preview=showPreview.IsOn,Camera=rememberedCamera,PlaybackId=playbackId,Latency=latency.SelectedIndex,
            Gain=(int)gain.Value,Mute=mute.IsOn,Solo=solo.IsOn
        };
        if(next==saved)return;
        try{next.Write(preferencePath);saved=next;}
        catch(Exception e)when(e is IOException or UnauthorizedAccessException){
            message.Text=Loc.T("无法保存偏好，请检查本地应用数据目录。");message.Visibility=Visibility.Visible;
        }
    }
    void RememberDevice(string? key){
        if(key==preferredKey)return;
        preferredKey=key;SaveSoon();
    }
    void ForgetDevice(){
        if(runningCam||runningMic||runningSpeaker||linking||command){
            message.Text=Loc.T("请先停止会话或等待连接操作结束。");Update();return;
        }
        preferredKey=null;selected=null;automatic.IsChecked=false;
        Bind(list);SavePreferences();message.Text=Loc.T("已清除设备偏好，未撤销 Android 调试授权。");Update();
    }
    void Paired(string key){
        selected=null;RememberDevice(key);SavePreferences();
    }
    CancellationTokenSource? disconnect;
    ulong observed;
    bool lost;
    void ObserveDevice(){
        ulong transport=devices.SelectedIndex>=0&&devices.SelectedIndex<list.Length&&list[devices.SelectedIndex].State=="device"?list[devices.SelectedIndex].Transport:0;
        if(transport==observed)return;
        disconnect?.Cancel();disconnect=null;observed=transport;lost=false;
        if(transport==0||closed)return;
        disconnect=new();_=WaitForLoss(transport,disconnect);
    }
    async Task WaitForLoss(ulong transport,CancellationTokenSource owner){
        using(owner){
            try{
                var info=new ProcessStartInfo(Path.Combine(Wire.Root,"adb.exe")){
                    WorkingDirectory=Wire.Root,UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardOutput=true,RedirectStandardError=true};
                info.ArgumentList.Add("-t");info.ArgumentList.Add(transport.ToString());
                info.ArgumentList.Add("wait-for-disconnect");
                using var process=Process.Start(info)!;
                try{
                    var stdout=process.StandardOutput.ReadToEndAsync(owner.Token);
                    var stderr=process.StandardError.ReadToEndAsync(owner.Token);
                    await process.WaitForExitAsync(owner.Token);
                    await Task.WhenAll(stdout,stderr);
                    if(!closed&&!owner.IsCancellationRequested&&owner==disconnect&&process.ExitCode==0){
                        lost=true;nextScan=0;Update();if(hidden)Tick();
                    }
                }finally{if(!process.HasExited)process.Kill();}
            }catch(OperationCanceledException){}
            catch(Exception e){Trace("Disconnect notification "+e.GetType().Name);}
            finally{if(owner==disconnect)disconnect=null;}
        }
    }
}
