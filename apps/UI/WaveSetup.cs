using System.Diagnostics;
using Microsoft.Win32;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

sealed partial class PanelApp {
    bool waveChanging;
    Button waveAction=null!;
    TextBlock waveStatus=null!;
    static string WavePath(string path)=>Path.Combine(AppContext.BaseDirectory,path);
    static bool WaveOwned()=>Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\HoshiriAki\HoshiLinkMic","Package",null) is string;
    void WaveState(string? result=null){
        bool remove=WaveOwned();
        bool available=File.Exists(WavePath("MicSetup.exe"))&&(remove||
            new[]{"sys","inf","cat"}.All(ext=>File.Exists(WavePath(@"WaveRT\HoshiLinkMic."+ext))));
        waveAction.Visibility=available?Visibility.Visible:Visibility.Collapsed;
        ((TextBlock)waveAction.Content).Text=remove?Loc.T("移除驱动"):Loc.T("安装驱动");
        waveStatus.Text=result??(remove?Loc.T("已注册"):available?Loc.T("未注册"):Loc.T("未附带驱动包"));
    }
    FrameworkElement WaveSetup(){
        waveStatus=Text("",13,.82);
        waveAction=ActionButton("",()=>_=ManageWave());
        var row=Row(Stack(Text("HoshiLink Microphone · WaveRT",15),waveStatus),waveAction);
        row.Loaded+=(_,_)=>WaveState();
        WaveState();
        return row;
    }
    async Task ManageWave(){
        if(waveChanging||runningMic||command)return;
        waveChanging=true;waveAction.IsEnabled=false;
        string? message=null;
        try{
            using var p=Process.Start(new ProcessStartInfo(WavePath("MicSetup.exe"),WaveOwned()?"remove":"install"){
                WorkingDirectory=Environment.SystemDirectory,UseShellExecute=true,Verb="runas"
            })??throw new IOException();
            await p.WaitForExitAsync();
            if(p.ExitCode==3010)message=Loc.T("需要重新启动 Windows");
            else if(p.ExitCode!=0)message=Loc.T("操作未完成")+" · 0x"+p.ExitCode.ToString("X8");
        }catch(System.ComponentModel.Win32Exception ex) when(ex.NativeErrorCode==1223){message=Loc.T("取消");}
        catch(Exception ex){message=Loc.T("操作未完成")+" · "+ex.HResult.ToString("X8");}
        finally{waveChanging=false;}
        if(!closed){WaveState(message);await Scan();Update();}
    }
}
