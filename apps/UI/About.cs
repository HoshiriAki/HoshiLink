using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Automation;

sealed partial class PanelApp {
    const string ProjectUrl="https://github.com/HoshiriAki/HoshiLink";
    readonly List<Action> sponsorRefresh=[];
    static HyperlinkButton ProjectLink(string label,string suffix="")=>new(){
        Content=Center(label), NavigateUri=new Uri(ProjectUrl+suffix),Padding=new Thickness(0,5,0,5)
    };
    static TextBlock Center(string value,int size=14,double opacity=1){
        var label=Text(value,size,opacity);
        label.TextAlignment=TextAlignment.Center;
        label.HorizontalAlignment=HorizontalAlignment.Center;
        return label;
    }
    Border Sponsor(string name,string file){
        var caption=Center(Loc.T("暂未开放"),12,.75);
        var placeholder=Stack(new FontIcon{Glyph="\uEB51",FontSize=32,Opacity=.56},caption);
        placeholder.VerticalAlignment=VerticalAlignment.Center;
        var picture=new Image{Stretch=Stretch.Uniform};
        var surface=new Border{Height=148,MaxWidth=156,Padding=new Thickness(8),CornerRadius=new(InnerRadius),
            Child=placeholder,Background=new SolidColorBrush(Windows.UI.Color.FromArgb(20,128,140,160))};
        var button=new Button{CornerRadius=new(InnerRadius),Content=surface,Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent),BorderThickness=new(0),Padding=new(0),
            HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch,
            IsHitTestVisible=false,IsTabStop=false};
        AutomationProperties.SetName(button,Loc.T("放大")+name+Loc.T("收款码"));
        var note=Center(file,12,.7);
        int revision=0;
        async Task Reload(){
            int current=++revision;
            button.IsHitTestVisible=button.IsTabStop=false;
            picture.Source=null;
            surface.Child=placeholder;
            surface.Background=new SolidColorBrush(Windows.UI.Color.FromArgb(20,128,140,160));
            caption.Text=Loc.T("暂未开放");note.Text=file;
            var path=Path.Combine(Wire.Root,"..","Sponsor",file);
            if(!File.Exists(path))return;
            try{
                using var input=File.OpenRead(path);
                using var stream=input.AsRandomAccessStream();
                var image=new BitmapImage{DecodePixelWidth=900};
                await image.SetSourceAsync(stream);
                if(current!=revision||closed)return;
                if(image.PixelWidth<1||image.PixelHeight<1){caption.Text=Loc.T("图片不可用");return;}
                surface.Background=new SolidColorBrush(Microsoft.UI.Colors.White);
                picture.Source=image;surface.Child=picture;
                note.Text=Loc.T("点击放大");button.IsHitTestVisible=button.IsTabStop=true;
            }catch{if(current==revision&&!closed)caption.Text=Loc.T("图片读取失败");}
        }
        sponsorRefresh.Add(()=>_=Reload());
        button.Click+=async (_,_)=>{
            if(picture.Source is not {} image||button.XamlRoot==null)return;
            var dialog=new ContentDialog{Title=name,RequestedTheme=button.ActualTheme,XamlRoot=button.XamlRoot,CloseButtonText=Loc.T("关闭"),
                Content=Stack(new Border{CornerRadius=new(InnerRadius),Padding=new Thickness(16),Background=new SolidColorBrush(Microsoft.UI.Colors.White),
                    Child=new Image{Source=image,Stretch=Stretch.Uniform,Height=Math.Clamp(button.XamlRoot.Size.Height-280,130,360)}},
                    Text(Loc.T("付款前请核对收款人。"),13,.8))};
            try{await dialog.ShowAsync();}catch(System.Runtime.InteropServices.COMException){}
        };
        var column=Stack(Center(name,16),button,note);
        if(file=="kofi.png"){
            var browser=new HyperlinkButton{Content=Center(Loc.T("在浏览器中打开 ↗")),Padding=new(2),NavigateUri=new Uri("https://ko-fi.com/D2V52DHE2V/?ref=qr&v=2"),
                HorizontalAlignment=HorizontalAlignment.Center};
            AutomationProperties.SetName(browser,Loc.T("在浏览器中打开 Ko-fi 赞助页"));
            column.Children.Add(browser);
        }
        return Card(column);
    }
    async Task LoadMark(string name,Action<SvgImageSource> apply){
        try{
            using var resource=typeof(PanelApp).Assembly.GetManifestResourceStream(name);
            if(resource==null){Trace("Missing "+name);return;}
            using var input=resource.AsRandomAccessStream();
            var svg=new SvgImageSource();
            var result=await svg.SetSourceAsync(input);
            if(result==SvgImageSourceLoadStatus.Success&&!closed)apply(svg);
            else Trace("SVG "+name+" "+result);
        }catch(Exception ex){Trace("SVG "+name+" "+ex.GetType().Name);}
    }
    UIElement About(){
        var icon=new Image{Source=new BitmapImage(new Uri(AppIcon)),Stretch=Stretch.Uniform,Height=72,Width=72,
            HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,8,0,2)};
        _=LoadMark("HoshiLink-App.svg",svg=>icon.Source=svg);
        var version=Center(Wire.BuildLabel+"   ·   Windows x64",13,.8);
        version.IsTextSelectionEnabled=true;
        var author=ProjectLink("HoshiriAki","");
        author.NavigateUri=new Uri("https://github.com/HoshiriAki");
        author.HorizontalAlignment=HorizontalAlignment.Center;
        var hero=Stack(icon,Center("HoshiLink",28),version,
            Center(Loc.T("通过 USB 或 Wi-Fi，在 Windows 上使用 Android 设备的麦克风、摄像头和扬声器。"),14,.9),
            author);
        var links=Card(Stack(Text(Loc.T("项目与支持"),18),
            Row(Text(Loc.T("查看源码和使用说明"),14,.8),ProjectLink("GitHub  ↗")),
            Row(Text(Loc.T("查看发布记录和下载"),14,.8),ProjectLink(Loc.T("版本记录  ↗"),"/releases")),
            Row(Text(Loc.T("报告问题或提出建议"),14,.8),ProjectLink(Loc.T("反馈问题  ↗"),"/issues"))));
        var credit=Card(Stack(Text(Loc.T("许可与致谢"),18),
            Row(Text("HoshiLink  ·  Apache License 2.0"),ProjectLink(Loc.T("查看许可  ↗"),"/blob/main/LICENSE")),
            Text(Loc.T("感谢 WebRTC AEC3、scrcpy、RNNoise、FFmpeg、TabletMonitor、AudioShare 以及所有开源贡献者。"),13,.85),
            Row(ActionButton(Loc.T("第三方声明"),()=>Open(@"..\Notices")),ActionButton(Loc.T("本地源码"),()=>Open(@"..\Source")))));
        var codes=Tiles(3,180,Sponsor(Loc.T("微信支付"),"wechat.png"),Sponsor(Loc.T("支付宝"),"alipay.png"),Sponsor("Ko-fi","kofi.png"));
        return Stack(hero,links,credit,Row(Text(Loc.T("赞助项目"),20),ActionButton(Loc.T("打开赞助目录"),()=>Open(@"..\Sponsor"))),
            Text(Loc.T("如果 HoshiLink 对你有帮助，欢迎支持后续开发。赞助完全自愿，不影响任何功能。"),13,.82),codes);
    }
}
