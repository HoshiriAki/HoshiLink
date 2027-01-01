using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;

sealed partial class PanelApp {
    TextBlock deviceFacts=null!,liveFacts=null!,ecStatus=null!,speakerClock=null!;
    Button getFacts=null!;
    bool readingFacts;
    string? factsAlias;
    ulong factsTransport;
    static string Yes(long n)=>n==1?Loc.T("是"):n==0?Loc.T("否"):"—";
    static string RouteName(long n)=>n switch{2=>Loc.T("内置扬声器"),15=>Loc.T("内置麦克风"),3=>Loc.T("有线耳麦"),4=>Loc.T("有线耳机"),8=>Loc.T("蓝牙 A2DP"),7=>Loc.T("蓝牙 SCO"),22=>Loc.T("USB 耳机"),<0=>Loc.T("未知"),_=>Loc.T("类型 ")+n};
    static long[]? Fresh(DeviceSignal? signal,int ms=3000)=>signal!=null&&Environment.TickCount64-signal.TimeMs<ms?signal.Data:null;
    static string EchoText(ChannelState mic){
        if(!Active(mic))return Loc.T("未采集");
        if(mic.Config?.Echo==true)return Loc.T("Android 系统 · 请查看电平下方回执");
        if(mic.Config?.EchoMode is not ("pc" or "auto" or "music"))return Loc.T("未主动处理回声");
        if(mic.Aec is not {} e)return Loc.T("AEC3 · 等待采集数据");
        if(e.State==4)return Loc.T("AEC3 不可用 · 已旁路，请检查 HoshiAEC.dll");
        if(e.State==0)return Loc.T("AEC3 旁路 · 等待同一设备的有效回传声音");
        string activity=!e.FarActive?Loc.T("参考静音"):(e.Flags&2)!=0?Loc.T("可能双讲"):Loc.T("参考有效");
        string profile=mic.Config?.EchoMode=="music"?Loc.T("人声优先"):Loc.T("标准");
        string path=e.State==2?Loc.T("设备时间戳"):Loc.T("估算");
        string loss=e.FarActive&&(e.Flags&1)!=0?$"{e.ErleDb:F1} dB":"—";
        return $"AEC3 · {profile} · {path} · {activity} · "+((e.Flags&1)!=0?Loc.T("线性估计可用"):Loc.T("适应中"))+
            Loc.F($"\n参考延迟约 {e.DelayMs} ms · 波动 {e.JitterMs} ms · 滤波延迟 {e.FilterDelayMs} ms")+
            Loc.F($"\nERLE {loss} · 每 10 ms 块 {e.ProcessingUs} μs · 初始化 {e.Resets} 次");
    }
    void Signals(ChannelState m,ChannelState c,ChannelState s){
        ecStatus.Text=EchoText(m);
        var data=new List<string>();
        if((m.Probe??s.Probe??c.Probe) is {} probe&&Environment.TickCount64-probe.TimeMs<6000)
            data.Add(Loc.F($"ADB · {probe.State} · 设备查询耗时 {probe.RoundTripMs} ms"));
        if(Fresh(m.Power??s.Power??c.Power,7500) is {Length:8} p){
            var thermal=p[5] switch{0=>Loc.T("正常"),1=>Loc.T("轻度"),2=>Loc.T("中度"),3=>Loc.T("严重"),4=>Loc.T("临界"),5=>Loc.T("紧急"),6=>Loc.T("关机"),_=>"—"};
            string battery=p[3] is >=0 and <=100?p[3]+"%":"—";
            data.Add(Loc.F($"SDK {p[7]} · 电量 {battery} · 充电 {Yes(p[4])} · 温控 {thermal}\n亮屏交互 {Yes(p[0])} · 空闲 {Yes(p[1])} · 唤醒锁 {Yes(p[2])} · 省电 {Yes(p[6])}"));
        }
        if(Fresh(m.Clock) is {Length:8} r)
            data.Add(Loc.F($"AudioRecord · {RouteName(r[3])} · 缓冲 {r[2]} 帧 · 时间戳间断 {r[4]} · 回退 {r[5]} · 最大读间隔 {r[7]/1000d:F1} ms"));
        if(Fresh(m.Clock) is {Length:12} a)
            data.Add(Loc.F($"AAudio · 模式 {a[1]} · xrun {a[2]} · 突发 {a[9]} 帧 · 缓冲 {a[10]} 帧 · P99 {a[11]} ms · 时间戳 ")+(a[6]==0?Loc.T("有效"):Loc.T("不可用")));
        speakerClock.Text="";
        if(Fresh(s.Clock) is {Length:12} v){
            string pos=v[2]<0?Loc.T("时间戳不可用"):Loc.F($"播放位置 {v[2]} 帧 · 待播约 {Math.Max(0,v[1]-v[2])/48d:F1} ms");
            speakerClock.Text=Loc.F($"AudioTrack · {RouteName(v[5])} · {pos}\n队列 {v[4]} 包 · 欠载 {v[7]} · 跳包 {v[8]} · 丢弃 {v[9]} 帧");
            data.Add(speakerClock.Text);
        }
        if(Active(c))data.Add(Loc.F($"相机 · {State(c)} · {c.VideoFrames} 帧 · 第 {c.Attempt} 次启动"));
        if(Active(m)){
            data.Add(ecStatus.Text);
            if(Fresh(m.Meter?.Wave) is {Length:4} w)
                data.Add($"{(m.Meter?.Route=="usbmic"?"USB/IP":"WaveRT")} · 48 kHz · {w[0]/48d:F1} ms · capture {Yes(w[3])} · silence {w[1]} · {(m.Meter?.Route=="usbmic"?"late":"drop")} {w[2]}");
            if(m.Meter is {} meter)data.Add(Loc.F($"{meter.Reader} · 峰值 {meter.Peak:F1} dBFS · RMS {meter.Rms:F1} dBFS · 补零 {meter.Silent} · 跳帧 {meter.Skipped}\n{meter.Direction}"));
        }
        liveFacts.Text=data.Count==0?Loc.T("会话启动后自动显示可用指标。"):string.Join("\n\n",data);
    }
    void SignalReset(){
        liveFacts.Text=ecStatus.Text=Loc.T("等待会话数据");speakerClock.Text="";
    }
    void FactState(){
        getFacts.IsEnabled=Ready&&online&&!readingFacts&&!command&&!linking;
        if(!Ready||selected!=factsAlias||list[devices.SelectedIndex].Transport!=factsTransport){
            if(factsAlias!=null)deviceFacts.Text=Loc.T("设备已变更，请重新读取。");
            factsAlias=null;
        }
    }
    async Task ReadFacts(){
        if(!Ready||readingFacts)return;
        var id=selected;var transport=list[devices.SelectedIndex].Transport;
        readingFacts=true;factsAlias=id;factsTransport=transport;FactState();deviceFacts.Text=Loc.T("正在读取…");
        try{
            var reply=await Wire.Send("android "+id);
            if(closed||id!=factsAlias||!Ready||transport!=list[devices.SelectedIndex].Transport)return;
            if(reply.State!="Android")throw new IOException();
            using var doc=JsonDocument.Parse(reply.Detail);
            var fields=doc.RootElement.GetProperty("fields");
            string F(string name)=>fields.TryGetProperty(name,out var x)?x.GetString()??"—":"—";
            deviceFacts.Text=Loc.F($"快照 · {DateTime.Now:HH:mm:ss}  （1 开启，0 关闭，— 未提供）\n")+
                Loc.F($"Android {F("android")} · SDK {F("sdk")} · {F("abi")} · 补丁 {F("patch")}\n")+
                Loc.F($"启动完成 {F("boot")} · USB {F("usb")} · 调试 {F("adb")} · 无线调试 {F("wifiAdb")} · 锁屏限制 {F("lockUsb")}\n")+
                Loc.F($"开发者选项 {F("dev")} · 安全 ADB {F("secureAdb")} · USB 速率 {F("usbSpeed")} · 省电 {F("powerSave")}\n")+
                Loc.F($"低延迟音频声明 {F("lowLatency")} · 专业音频声明 {F("proAudio")} · 刷新率设置 {F("minHz")} – {F("peakHz")} Hz\n")+
                Loc.F($"数据分区（总计 / 已用 / 可用，KB） {F("storageKB")}\n")+
                Loc.F($"{F("screen")} · {F("density")} · 自动旋转 {F("autoRotate")} · 方向 {F("rotation")}\n")+
                Loc.F($"电池（温度单位 0.1 °C，电压 mV） · {F("battery")}\n{F("memory")}\n运行 {F("uptime")} 秒 · 系统负载 {F("load")}");
        }catch{if(!closed&&id==factsAlias)deviceFacts.Text=Loc.T("读取失败，请检查连接与设备授权。");}
        finally{readingFacts=false;if(!closed)FactState();}
    }
    UIElement DiagnosticsPanel(UIElement tools){
        liveFacts=Text("",13);deviceFacts=Text(Loc.T("手动读取系统、显示、调试、内存与电池信息。"),13,.85);
        liveFacts.IsTextSelectionEnabled=deviceFacts.IsTextSelectionEnabled=true;
        getFacts=ActionButton(Loc.T("读取快照"),()=>_=ReadFacts());
        return Stack(Card(Stack(Text(Loc.T("实时监控"),20),liveFacts)),Card(Stack(Row(Text(Loc.T("Android 诊断"),20),getFacts),deviceFacts)),tools);
    }
}
