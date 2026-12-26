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
    Image preview=null!;
    ToggleSwitch showPreview=null!;
    Button detect=null!;
    WriteableBitmap? bitmap;
    int sequence;
    const int Width=384,Height=216,Y=1920*1080;
    readonly byte[] pixels=new byte[Width*Height*4],nv12=new byte[Y*3/2];
    string CameraId=>mode.SelectedIndex<0?"":lenses.Length==0?Contract.Modes[mode.SelectedIndex]:
        mode.SelectedIndex>=lenses.Length?"pattern":lenses[mode.SelectedIndex].Id;
    void Options(){
        if(mode.SelectedIndex<0)return;
        Lens? lens=mode.SelectedIndex<lenses.Length?lenses[mode.SelectedIndex]:null;
        resolution.Items.Clear();rate.Items.Clear();
        foreach(var s in lens?.Sizes??["1920x1080"])resolution.Items.Add(s);
        foreach(var f in lens?.Fps??[30])rate.Items.Add(f.ToString());
        resolution.SelectedIndex=Math.Max(0,resolution.Items.IndexOf("1920x1080"));
        rate.SelectedIndex=Math.Max(0,rate.Items.IndexOf("30"));
    }
    void Catalog(Lens[] options){
        string old=CameraId;
        mode.Items.Clear();lenses=options;
        if(lenses.Length==0){
            foreach(var id in Contract.Modes)mode.Items.Add(id=="pattern"?"动态彩条":"摄像头 ID "+id);
            mode.SelectedIndex=Math.Max(0,Array.IndexOf(Contract.Modes,old));
        }else{
            foreach(var l in lenses)mode.Items.Add((l.Facing switch{"front"=>"前置","back"=>"后置",_=>l.Facing})+"   ·   ID "+l.Id);
            mode.Items.Add("动态彩条");
            int idx=Array.FindIndex(lenses,l=>l.Id==old);
            mode.SelectedIndex=old=="pattern"?lenses.Length:idx>=0?idx:Math.Max(0,Array.FindIndex(lenses,l=>l.Facing=="front"));
        }
        Options();
    }
    StackPanel CameraPanel(){
        resolution=Choice("采集分辨率",["1920x1080"]);rate=Choice("帧率",["30"]);
        virtualSize=Choice("首选输出分辨率",Contract.VideoSizes);
        virtualFps=Choice("输出帧率",Contract.VideoFps.Select(n=>n.ToString()));
        virtualPixel=Choice("输出格式",Contract.VideoPixels);
        resolution.SelectionChanged+=(_,_)=>{
            if(!runningCam&&resolution.SelectedItem is string size)
                virtualSize.SelectedIndex=Math.Max(0,Array.IndexOf(Contract.VideoSizes,size));
        };
        rate.SelectionChanged+=(_,_)=>{
            if(!runningCam&&int.TryParse(rate.SelectedItem?.ToString(),out int fps))
                virtualFps.SelectedIndex=Math.Max(0,Array.IndexOf(Contract.VideoFps,fps));
        };
        detect=ActionButton("扫描镜头",()=>rescan=true);
        preview=new Image{Stretch=Stretch.Uniform,MaxHeight=230};
        var area=new Border{Background=new SolidColorBrush(Windows.UI.Color.FromArgb(255,17,23,32)),CornerRadius=new(8),
            Child=new Grid{Children={Text("   等待相机画面",13),preview}},MinHeight=126};
        showPreview=new ToggleSwitch{IsOn=true,OnContent="显示预览",OffContent="预览已关"};
        showPreview.Toggled+=(_,_)=>{
            area.Visibility=showPreview.IsOn?Visibility.Visible:Visibility.Collapsed;
            if(!showPreview.IsOn)Preview(null);
        };
        return Stack(showPreview,area,Row(mode,detect),Row(resolution,rate),orient,Row(virtualSize,virtualFps),virtualPixel,
            Text("OBS 和 VTube Studio 可另选输出格式。建议先试 1280×720 / 30 fps / YUY2。",12,.8));
    }
    void Preview(string? name){
        if(name!=null&&!showPreview.IsOn)return;
        if(name==null){preview.Source=null;sequence=0;return;}
        try{
            using var map=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.Read);
            using var view=map.CreateViewAccessor(0,Y*3/2+8,MemoryMappedFileAccess.Read);
            int seq=view.ReadInt32(0);
            if(seq==0||(seq&1)!=0||seq==sequence)return;
            view.ReadArray(8,nv12,0,nv12.Length);
            if(seq!=view.ReadInt32(0))return;
            sequence=seq;
            static byte Clip(int v)=>(byte)Math.Clamp(v>>8,0,255);
            for(int y=0,i=0;y<Height;y++){
                for(int x=0;x<Width;x++){
                    int u=Y+(y*5/2)*1920+(x*5&~1);
                    int l=298*(nv12[y*5*1920+x*5]-16)+128,a=nv12[u]-128,b=nv12[u+1]-128;
                    pixels[i++]=Clip(l+516*a);pixels[i++]=Clip(l-100*a-208*b);pixels[i++]=Clip(l+409*b);pixels[i++]=255;
                }
            }
            bitmap??=new WriteableBitmap(Width,Height);
            using(var dest=bitmap.PixelBuffer.AsStream())dest.Write(pixels);
            bitmap.Invalidate();preview.Source=bitmap;
        }catch(IOException){preview.Source=null;}catch(UnauthorizedAccessException){preview.Source=null;}
    }
}
