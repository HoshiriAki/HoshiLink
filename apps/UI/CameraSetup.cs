// SPDX-License-Identifier: Apache-2.0
using System.Diagnostics;
using Microsoft.Win32;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

sealed partial class PanelApp {
    const string InstallKey=@"HKEY_LOCAL_MACHINE\SOFTWARE\HoshiriAki\HoshiLink";
    const string ServerKey=@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\CLSID\{C83EB462-5CCA-4312-8991-7BB46E130C92}\InprocServer32";
    readonly record struct CameraInstall(string? Product,bool Owned,bool Foreign,bool Broken);
    static CameraInstall InspectCamera(){
        string? Read(string key,string name)=>Registry.GetValue(key,name,null) as string;
        bool Same(string? a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
        var root=Path.GetFullPath("..",AppContext.BaseDirectory);
        var dll=Path.Combine(AppContext.BaseDirectory,"ScrcpySource.dll");
        var server=Read(ServerKey,"");
        string? product=null;
        if(Same(Read(InstallKey,"Location")?.TrimEnd('\\'),root.TrimEnd('\\'))){
            if(!Guid.TryParseExact(Read(InstallKey,"ProductCode"),"B",out var code))throw new InvalidDataException();
            product=code.ToString("B").ToUpperInvariant();
        }
        var expected=product==null?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"ScrcpyMF52","ScrcpySource.dll"):dll;
        bool ours=product==null?Same(Read(ServerKey,"HoshiLinkPortable"),root.TrimEnd('\\')):Same(Read(InstallKey,"CameraPath"),dll);
        bool foreign=server!=null&&(!ours||!Same(server,expected));
        bool broken=ours&&(!File.Exists(expected)||server==null||!Same(Read(ServerKey,"ThreadingModel"),"Both")||
            !Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"ScrcpyMF52-Frames")));
        return new(product,ours,foreign,broken);
    }
    bool cameraChanging,cameraManaged;
    Button cameraAction=null!;
    TextBlock cameraStatus=null!;
    void CameraButtons(){
        cameraAction.IsEnabled=cameraManaged&&!cameraChanging&&!runningCam&&!command&&!linking;
    }
    void RefreshCameraInstall(string? error=null){
        if(closed)return;
        try{
            var state=InspectCamera();
            cameraManaged=!state.Foreign;
            cameraAction.Visibility=state.Foreign?Visibility.Collapsed:Visibility.Visible;
            ((TextBlock)cameraAction.Content).Text=state.Owned?Loc.T("移除虚拟摄像头"):Loc.T("注册虚拟摄像头");
            cameraStatus.Text=error??(state.Foreign?Loc.T("已由其他安装管理"):state.Broken?Loc.T("注册不完整"):state.Owned?Loc.T("已注册"):Loc.T("未注册"));
        }catch(Exception ex){cameraManaged=false;cameraStatus.Text=Loc.T("读取失败")+" · "+ex.HResult.ToString("X8");}
        CameraButtons();
    }
    FrameworkElement RegistrationPanel(){
        cameraStatus=Text("",13,.82);
        cameraAction=ActionButton("",()=>_=ChangeCamera());
        var row=Row(Stack(Text("scrcpy MF 5.2",16),cameraStatus),cameraAction);
        row.Loaded+=(_,_)=>RefreshCameraInstall();
        window.Activated+=(_,_)=>{if(!cameraChanging)RefreshCameraInstall();};
        RefreshCameraInstall();
        if(Environment.GetEnvironmentVariable("HOSHILINK_UI_TEST")=="1"){
            var state=InspectCamera();
            if(state.Product==null){
                using var add=VerifiedCameraScript(false);
                using var remove=VerifiedCameraScript(true);
            }
            Trace($"Camera setup MSI={state.Product!=null} owned={state.Owned} foreign={state.Foreign} broken={state.Broken}");
        }
        return row;
    }
    async Task ChangeCamera(){
        if(cameraChanging||runningCam||command||linking)return;
        cameraChanging=true;
        CameraButtons();
        string? error=null;
        try{
            var state=InspectCamera();
            if(state.Foreign)return;
            string action=state.Owned?"REMOVE":"ADDLOCAL";
            var start=new ProcessStartInfo{UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory};
            using var script=state.Product==null?VerifiedCameraScript(state.Owned):null;
            if(state.Product!=null){
                start.FileName=Path.Combine(Environment.SystemDirectory,"msiexec.exe");
                start.Arguments=$"/i {state.Product} {action}=VirtualCamera /qb! /norestart MSIRESTARTMANAGERCONTROL=Disable";
            }else{
                start.FileName=script!.Name;start.Arguments="--app";
            }
            using var process=Process.Start(start)??throw new InvalidOperationException();
            await process.WaitForExitAsync();
            var next=InspectCamera();
            if(process.ExitCode==3010)error=Loc.T("需要重新启动 Windows");
            else if(process.ExitCode!=0||next.Owned==state.Owned||next.Broken||next.Foreign)
                error=Loc.T("操作未完成")+" · "+process.ExitCode;
        }catch(System.ComponentModel.Win32Exception ex) when(ex.NativeErrorCode==1223){error=Loc.T("取消");}
        catch(Exception ex){error=Loc.T("操作未完成")+" · "+ex.HResult.ToString("X8");}
        finally{cameraChanging=false;RefreshCameraInstall(error);if(!closed)Update();}
    }
    static FileStream VerifiedCameraScript(bool remove){
        string name=remove?"99-Unregister.cmd":"01-Register.cmd";
        var file=File.Open(Path.GetFullPath(@"..\Drivers\"+name,AppContext.BaseDirectory),FileMode.Open,FileAccess.Read,FileShare.Read);
        try{
            using var builtIn=typeof(PanelApp).Assembly.GetManifestResourceStream(name)??throw new InvalidDataException();
            if(!System.Security.Cryptography.SHA256.HashData(file).SequenceEqual(System.Security.Cryptography.SHA256.HashData(builtIn)))
                throw new InvalidDataException();
            return file;
        }catch{file.Dispose();throw;}
    }
}
