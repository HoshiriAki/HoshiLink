using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Security.Cryptography;
using QRCoder;

sealed partial class PanelApp {
    CancellationTokenSource? qrSession;
    Button qrButton=null!;
    Image qrImage=null!;
    Expander wirelessPanel=null!;
    void CancelQr(){
        qrSession?.Cancel();
        qrImage.Source=null;qrImage.Visibility=Visibility.Collapsed;
    }
    Expander WirelessPanel(){
        qrImage=new Image{MaxWidth=224,MaxHeight=224,Visibility=Visibility.Collapsed,
            HorizontalAlignment=HorizontalAlignment.Center};
        qrButton=ActionButton(Loc.T("显示配对二维码"),()=>{if(qrSession!=null)CancelQr();else _=ScanCode();},true);
        var method=Choice(Loc.T("连接方式"),[Loc.T("扫码配对"),Loc.T("六位配对码"),Loc.T("已配对 · 手动连接")]);
        var scan=Stack(Text(Loc.T("在平板的「无线调试」里选择「使用二维码配对设备」。只让自己的设备扫描。"),13,.85),qrImage,qrButton);
        var numeric=Stack(Text(Loc.T("输入「使用配对码配对设备」弹窗里的地址与配对码。"),13,.85),pairing,pin,pairButton);
        var manual=Stack(Text(Loc.T("使用无线调试主页面的 IP 和端口。配对弹窗里的端口仅用于配对。"),13,.85),address,connectButton);
        numeric.Visibility=manual.Visibility=Visibility.Collapsed;
        method.SelectionChanged+=(_,_)=>{
            CancelQr();pin.Password="";wirelessNote.Text="";
            scan.Visibility=method.SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;
            numeric.Visibility=method.SelectedIndex==1?Visibility.Visible:Visibility.Collapsed;
            manual.Visibility=method.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;
        };
        wirelessPanel=new Expander{CornerRadius=new(CardRadius),Header=Loc.T("添加无线设备"),HorizontalAlignment=HorizontalAlignment.Stretch,
            HorizontalContentAlignment=HorizontalAlignment.Stretch,
            Content=Stack(Text(Loc.T("Android 11 及以上 · 电脑和平板需在同一可信局域网。"),13,.8),method,scan,numeric,manual)};
        wirelessPanel.Expanding+=(_,_)=>{if(loadedPreferences)Update();};
        wirelessPanel.Collapsed+=(_,_)=>{CancelQr();pin.Password="";if(loadedPreferences)Update();};
        return wirelessPanel;
    }
    async Task ScanCode(){
        if(linking||command||runningMic||runningCam||runningSpeaker)return;
        int seconds=timing.Qr;
        using var session=new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        qrSession=session;linking=true;((TextBlock)qrButton.Content).Text=Loc.T("取消扫码");wirelessNote.Text=Loc.T("正在准备二维码…");Update();
        try{
            var name="studio-"+Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
            var secret=Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
            var bytes=PngByteQRCodeHelper.GetQRCode($"WIFI:T:ADB;S:{name};P:{secret};;",QRCodeGenerator.ECCLevel.M,8);
            using var data=new MemoryStream(bytes);
            using var stream=data.AsRandomAccessStream();
            var bitmap=new BitmapImage();
            await bitmap.SetSourceAsync(stream);
            session.Token.ThrowIfCancellationRequested();
            qrImage.Source=bitmap;qrImage.Visibility=Visibility.Visible;
            wirelessNote.Text=Loc.F($"等待扫码 · {seconds} 秒内有效");Update();
            bool paired=await Wireless.PairQr(name,secret,session.Token,Paired);
            session.Token.ThrowIfCancellationRequested();
            wirelessNote.Text=paired?Loc.T("已配对。正在等待无线设备上线。"):Loc.T("配对未完成，请生成新码或使用六位配对码。");
            if(paired)await Run("devices",true);
        }catch(OperationCanceledException){
            if(!closed)wirelessNote.Text=Loc.T("本次扫码已结束，可重新生成二维码。");
        }catch{
            if(!closed)wirelessNote.Text=Loc.T("未能完成扫码，请检查局域网的 mDNS 功能，或改用六位配对码。");
        }finally{
            qrSession=null;linking=false;
            if(!closed){qrImage.Source=null;qrImage.Visibility=Visibility.Collapsed;((TextBlock)qrButton.Content).Text=Loc.T("显示配对二维码");Update();}
        }
    }
}
