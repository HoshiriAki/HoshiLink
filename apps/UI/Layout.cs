using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;

sealed partial class PanelApp {
    const int Gutter=16, Gap=12, CardRadius=12, InnerRadius=8, ControlRadius=4;
    static Grid Tiles(int columns,int minimum,params FrameworkElement[] children){
        var grid=new Grid{ColumnSpacing=Gap,RowSpacing=Gap};
        foreach(var child in children)grid.Children.Add(child);
        int last=0;
        void Arrange(double width){
            int n=width>=columns*(minimum+Gap)-Gap?columns:columns==4&&width>=2*minimum+Gap?2:1;
            if(n==last)return;
            last=n;grid.ColumnDefinitions.Clear();grid.RowDefinitions.Clear();
            for(int i=0;i<n;i++)grid.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
            for(int i=0;i<children.Length;i++){
                if(i%n==0)grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
                Grid.SetColumn(children[i],i%n);Grid.SetRow(children[i],i/n);
            }
        }
        Arrange(800);grid.SizeChanged+=(_,e)=>Arrange(e.NewSize.Width);
        return grid;
    }
    Grid guides=null!;
    Grid LayoutGuides(){
        var overlay=new Grid{Margin=new Thickness(0,0,Gutter,0),IsHitTestVisible=false,Visibility=Visibility.Collapsed};
        Grid.SetRowSpan(overlay,2);
        void Rail(HorizontalAlignment side,int inset,Windows.UI.Color color){
            overlay.Children.Add(new Border{Width=1,HorizontalAlignment=side,Opacity=.65,
                Margin=new Thickness(inset,0,inset,0),Background=new SolidColorBrush(color)});
        }
        foreach(var side in new[]{HorizontalAlignment.Left,HorizontalAlignment.Right}){
            Rail(side,0,Microsoft.UI.Colors.DeepSkyBlue);
            Rail(side,Gutter,Microsoft.UI.Colors.DarkOrange);
        }
        Rail(HorizontalAlignment.Center,0,Microsoft.UI.Colors.DeepSkyBlue);
        return overlay;
    }
    int trayChoice;
    readonly List<ToggleButton> markButtons=[];
    readonly List<Action<bool>> paintMarks=[];
    void ChooseMark(int value){
        trayChoice=value is >=0 and <4?value:0;
        for(int i=0;i<markButtons.Count;i++)markButtons[i].IsChecked=i==trayChoice;
        if(icon.handle!=0)RefreshIcon();
        SaveSoon();
    }
    UIElement IconChoices(){
        string[] labels=[Loc.T("跟随任务栏"),Loc.T("浅色"),Loc.T("深色"),Loc.T("彩色")];
        for(int i=0;i<labels.Length;i++){
            int id=i;
            var image=new Image{Height=24,Width=24,Stretch=Stretch.Uniform};
            var sample=new Border{Height=40,CornerRadius=new(ControlRadius),Child=image};
            string? previous=null;
            void Paint(bool light){
                var variant=WindowPolicy.Mark(id,light);
                bool pale=variant=="Tray-Light"||variant=="App"&&light;
                sample.Background=new SolidColorBrush(pale?Windows.UI.Color.FromArgb(255,240,243,248):Windows.UI.Color.FromArgb(255,32,34,39));
                if(previous==variant)return;
                previous=variant;
                _=LoadMark($"HoshiLink-{variant}-24.svg",svg=>{if(previous==variant)image.Source=svg;});
            }
            paintMarks.Add(Paint);
            var body=Stack(sample,Center(labels[i],13));body.Spacing=4;
            var button=new ToggleButton{Content=body,CornerRadius=new(InnerRadius),Padding=new(6),
                HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            AutomationProperties.SetName(button,Loc.T("托盘图标，")+labels[i]);
            button.Click+=(_,_)=>ChooseMark(id);
            markButtons.Add(button);
        }
        ChooseMark(0);
        return Stack(Text(Loc.T("托盘图标")),Tiles(4,104,markButtons.ToArray()));
    }
    UIElement Guide(Action<int> go){
        Border Step(string heading,string description,string label,int page)=>Card(Stack(
            Text(heading,18),Text(description,14,.86),ActionButton(label,()=>go(page))));
        return Stack(Text(Loc.T("使用向导"),26),
            Step(Loc.T("01   连接 Android 设备"),Loc.T("USB 连接时先解锁设备，开启 USB 调试并核对授权。没有提示时可重试授权。无线连接时让两端加入同一可信局域网，展开「添加无线设备」，用无线调试里的扫码功能配对。以后开启无线调试即可尝试自动重连。"),Loc.T("打开设备与概览"),0),
            Step(Loc.T("02   检查麦克风"),Loc.T("先选「仅看电平」并开麦，确认说话时电平有变化。停止后选择 Steam 或 VB-CABLE，在游戏里选相应录音设备。使用外放时可将「回声消除」设为自动，配合同一设备上的扬声器使用。"),Loc.T("设置麦克风"),1),
            Step(Loc.T("03   设置摄像头"),Loc.T("扫描镜头，先试 1280 × 720、30 fps。开启相机后检查预览，在 OBS 或 VTube Studio 中选择 scrcpy MF 5.2。看不到虚拟相机时请检查便携包里的驱动安装说明。"),Loc.T("设置摄像头"),2),
            Step(Loc.T("04   回传电脑声音"),Loc.T("先降低音量再开启扬声器。「仅远端输出」会暂时静音电脑播放设备。麦克风监听和回传不能同时开启，多路使用时请选择虚拟麦克风。"),Loc.T("设置扬声器"),3),
            Step(Loc.T("05   检查运行状态"),Loc.T("设备与概览会分别显示三路状态。收起到托盘后会话继续，单击托盘图标可恢复窗口。断线时先查看恢复提示，授权失效时重新确认。会话已停止时需要手动重新开启。"),Loc.T("查看概览"),0),
            Step(Loc.T("常用偏好"),Loc.T("在设置中选择启动页、托盘图标和关闭行为。找不到关闭提示时，可把关闭行为改回「每次询问」。"),Loc.T("打开设置"),4));
    }
}
