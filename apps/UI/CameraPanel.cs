using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.IO.MemoryMappedFiles;

sealed partial class PanelApp {
    Lens[] lenses=[];
    string? scanned;
    bool rescan;
    ComboBox resolution=null!,rate=null!;
    ComboBox virtualSize=null!,virtualFps=null!,virtualPixel=null!;
    int Preferred=>Capture.Index(Math.Max(0,virtualSize.SelectedIndex),Math.Max(0,virtualFps.SelectedIndex),Math.Max(0,virtualPixel.SelectedIndex));
    void Profile(int id){
        virtualPixel.SelectedIndex=id%Contract.VideoPixels.Length;
        id/=Contract.VideoPixels.Length;
        virtualFps.SelectedIndex=id%Contract.VideoFps.Length;
        virtualSize.SelectedIndex=id/Contract.VideoFps.Length;
    }
    ComboBox policy=null!;
    StackPanel fixedOutput=null!;
    TextBlock policyHint=null!;
    bool Dynamic=>lenses.Length>0&&mode.SelectedIndex>=0&&mode.SelectedIndex<lenses.Length;
    string Policy=>Dynamic&&policy.SelectedIndex>=0?Contract.CameraPolicies[policy.SelectedIndex]:"compat";
    void SetRates(){
        if(resolution.SelectedItem is not string size)return;
        int[] fps=Dynamic?lenses[mode.SelectedIndex].Rates(size):[30];
        rate.Items.Clear();
        foreach(var n in fps)rate.Items.Add(n.ToString());
        rate.SelectedIndex=Math.Max(0,rate.Items.IndexOf("30"));
    }
    void SetPolicy(){
        policy.IsEnabled=!runningCam&&!command&&Dynamic;
        policy.Visibility=Dynamic?Visibility.Visible:Visibility.Collapsed;
        fixedOutput.Visibility=Policy=="compat"?Visibility.Visible:Visibility.Collapsed;
        policyHint.Text=Policy switch{
            "native"=>Loc.T("仅提供选定的采集尺寸、帧率和 NV12。解码后不缩放。"),
            "auto"=>Loc.T("按当前镜头能力协商。客户端改选尺寸或帧率后可能短暂停顿。"),
            _=>Loc.T("常规输出尺寸，按比例留边。可先试 1280×720 / 30 fps / YUY2。")};
    }
    Image preview=null!;
    ToggleSwitch showPreview=null!;
    Button detect=null!;
    WriteableBitmap? bitmap;
    int sequence;
    string? previewMap;
    TextBlock waiting=null!;
    const int Width=384,Height=216;
    readonly byte[] pixels=new byte[Width*Height*4],lum=new byte[Contract.MaxAxis],chroma=new byte[Contract.MaxAxis];
    string CameraId=>mode.SelectedIndex<0?"":lenses.Length==0?Contract.Modes[mode.SelectedIndex]:
        mode.SelectedIndex>=lenses.Length?"pattern":lenses[mode.SelectedIndex].Id;
    void Options(){
        if(mode.SelectedIndex<0)return;
        Lens? lens=mode.SelectedIndex<lenses.Length?lenses[mode.SelectedIndex]:null;
        resolution.Items.Clear();rate.Items.Clear();
        foreach(var s in lens?.Sizes??["1920x1080"])resolution.Items.Add(s);

        resolution.SelectedIndex=Math.Max(0,resolution.Items.IndexOf("1920x1080"));
        SetRates();SetPolicy();
    }
    void Catalog(Lens[] options){
        restoring=true;
        string old=CameraId;
        mode.Items.Clear();lenses=options;
        if(lenses.Length==0){
            foreach(var id in Contract.Modes)mode.Items.Add(id=="pattern"?Loc.T("动态彩条"):Loc.T("摄像头 ID ")+id);
            mode.SelectedIndex=Math.Max(0,Array.IndexOf(Contract.Modes,old));
        }else{
            foreach(var l in lenses)mode.Items.Add((l.Facing switch{"front"=>Loc.T("前置"),"back"=>Loc.T("后置"),_=>l.Facing})+"   ·   ID "+l.Id);
            mode.Items.Add(Loc.T("动态彩条"));
            int idx=Array.FindIndex(lenses,l=>l.Id==old);
            mode.SelectedIndex=old=="pattern"?lenses.Length:idx>=0?idx:Math.Max(0,Array.FindIndex(lenses,l=>l.Facing=="front"));
        }
        Options();restoring=false;RestoreCamera();
    }
    StackPanel CameraPanel(){
        resolution=Choice(Loc.T("采集分辨率"),["1920x1080"]);rate=Choice(Loc.T("帧率"),["30"]);
        virtualSize=Choice(Loc.T("首选输出分辨率"),Contract.VideoSizes);
        virtualFps=Choice(Loc.T("输出帧率"),Contract.VideoFps.Select(n=>n.ToString()));
        virtualPixel=Choice(Loc.T("输出格式"),Contract.VideoPixels);
        policy=Choice(Loc.T("虚拟相机输出"),[Loc.T("原生直通"),Loc.T("自动协商"),Loc.T("兼容模式")]);
        policy.SelectedIndex=1;
        policyHint=Text("",12,.8);
        fixedOutput=Stack(Tiles(2,168,virtualSize,virtualFps),virtualPixel);
        policy.SelectionChanged+=(_,_)=>SetPolicy();
        resolution.SelectionChanged+=(_,_)=>{
            SetRates();
            if(!runningCam&&resolution.SelectedItem is string size)
                virtualSize.SelectedIndex=Math.Max(0,Array.IndexOf(Contract.VideoSizes,size));
        };
        rate.SelectionChanged+=(_,_)=>{
            if(!runningCam&&int.TryParse(rate.SelectedItem?.ToString(),out int fps))
                virtualFps.SelectedIndex=Math.Max(0,Array.IndexOf(Contract.VideoFps,fps));
        };
        detect=ActionButton(Loc.T("扫描镜头"),()=>rescan=true);
        preview=new Image{Stretch=Stretch.Uniform,MaxHeight=230};
        waiting=Center(Loc.T("等待相机画面"),13);
        waiting.Foreground=new SolidColorBrush(Microsoft.UI.Colors.White);
        var area=new Border{Background=new SolidColorBrush(Windows.UI.Color.FromArgb(255,17,23,32)),CornerRadius=new(InnerRadius),
            Child=new Grid{Children={waiting,preview}},Height=PanelApp.Height};
        showPreview=new ToggleSwitch{IsOn=true,OnContent=Loc.T("显示预览"),OffContent=Loc.T("预览已关")};
        showPreview.Toggled+=(_,_)=>{
            area.Visibility=showPreview.IsOn?Visibility.Visible:Visibility.Collapsed;
            if(!showPreview.IsOn)Preview(null);
        };
        detect.VerticalAlignment=VerticalAlignment.Bottom;
        return Stack(RegistrationPanel(),showPreview,area,Row(mode,detect),Tiles(2,168,resolution,rate),orient,policy,fixedOutput,policyHint);
    }
    void Preview(string? name){
        if(name!=null&&!showPreview.IsOn)return;
        if(name==null||previewMap!=name){
            previewMap=name;preview.Source=null;waiting.Visibility=Visibility.Visible;sequence=0;
            if(name==null)return;
        }
        try{
            using var map=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.Read);
            using var view=map.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read);
            int seq=view.ReadInt32(0);
            if(seq==0){Preview(null);return;}
            if((seq&1)!=0||seq==sequence)return;
            int w=view.ReadInt32(8),h=view.ReadInt32(12);
            if(view.ReadInt32(16)!=Contract.FrameMagic||w<2||h<2||w>Contract.MaxAxis||h>Contract.MaxAxis||
                ((w|h)&1)!=0||w*h>Contract.MaxPixels||Contract.FrameHeader+w*h*3/2>view.Capacity){Preview(null);return;}
            static byte Clip(int v)=>(byte)Math.Clamp(v>>8,0,255);
            int dw=Math.Max(1,Math.Min(Width,Height*w/h)),dh=Math.Max(1,Math.Min(Height,Width*h/w));
            Array.Clear(pixels);
            for(int y=0;y<dh;y++){
                int sy=y*h/dh;
                view.ReadArray(Contract.FrameHeader+sy*w,lum,0,w);
                view.ReadArray(Contract.FrameHeader+w*h+sy/2*w,chroma,0,w);
                int i=4*((y+(Height-dh)/2)*Width+(Width-dw)/2);
                for(int x=0;x<dw;x++){
                    int sx=x*w/dw,u=sx&~1;
                    int l=298*(lum[sx]-16)+128,a=chroma[u]-128,b=chroma[u+1]-128;
                    pixels[i++]=Clip(l+516*a);pixels[i++]=Clip(l-100*a-208*b);pixels[i++]=Clip(l+409*b);pixels[i++]=255;
                }
            }
            if(seq!=view.ReadInt32(0))return;
            sequence=seq;
            bitmap??=new WriteableBitmap(Width,Height);
            using(var dest=bitmap.PixelBuffer.AsStream())dest.Write(pixels);
            bitmap.Invalidate();preview.Source=bitmap;waiting.Visibility=Visibility.Collapsed;
        }catch(IOException){Preview(null);}catch(UnauthorizedAccessException){Preview(null);}
    }
}
