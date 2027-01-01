using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

sealed partial class PanelApp {
    bool usbChanging,usbInstalled;
    Button usbAction=null!;
    TextBlock usbStatus=null!;
    FrameworkElement usbRow=null!;
    static string PackagePath=>Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"..","Drivers",UsbComponent.Package));
    void UsbState(string? result=null){
        usbInstalled=UsbComponent.Cli()!=null;
        usbStatus.Text=result??(usbInstalled?"usbip.exe · "+Loc.T("已注册"):File.Exists(PackagePath)?Loc.T("未注册"):Loc.T("未附带驱动包"));
        ((TextBlock)usbAction.Content).Text=usbInstalled?Loc.T("打开设置"):Loc.T("安装驱动");
    }
    FrameworkElement UsbSetup(){
        usbStatus=Text("",13,.82);
        usbAction=ActionButton("",()=>_=ManageUsb());
        usbRow=Row(Stack(Text("usbip-win2 · UAC 1.0",15),usbStatus),usbAction);
        usbRow.Loaded+=(_,_)=>UsbState();UsbState();
        return usbRow;
    }
    async Task ManageUsb(){
        if(usbChanging||runningMic||runningCam||runningSpeaker||command)return;
        usbChanging=true;usbAction.IsEnabled=false;
        string? result=null;
        try{
            if(UsbComponent.Cli()!=null){
                Process.Start(new ProcessStartInfo("ms-settings:appsfeatures"){UseShellExecute=true});return;
            }
            var warning=new ContentDialog{XamlRoot=usbAction.XamlRoot,RequestedTheme=usbAction.ActualTheme,
                Title="usbip-win2 · 0.9.8.1",PrimaryButtonText=Loc.T("安装驱动"),CloseButtonText=Loc.T("取消"),
                DefaultButton=ContentDialogButton.Close,Content=Text(Loc.T("安装会重启 USB 集线器。请先停止传输并创建还原点。卸载本应用会保留共享驱动。")+"\n"+Loc.T("需要重新启动 Windows"))};
            if(await warning.ShowAsync()!=ContentDialogResult.Primary||closed||runningMic||runningCam||runningSpeaker||command)return;
            using var file=File.OpenRead(PackagePath);
            if(!Convert.ToHexString(await SHA256.HashDataAsync(file)).Equals(UsbComponent.Digest,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            using var p=Process.Start(new ProcessStartInfo(PackagePath){WorkingDirectory=Environment.SystemDirectory,
                UseShellExecute=true,Verb="runas"})??throw new IOException();
            await p.WaitForExitAsync();
            if(p.ExitCode==0)result=Loc.T("需要重新启动 Windows");
            else result=Loc.T("操作未完成")+" · "+p.ExitCode;
        }catch(Exception ex){result=Loc.T("操作未完成")+" · "+ex.HResult.ToString("X8");}
        finally{usbChanging=false;if(!closed){UsbState(result);Update();}}
    }
}
