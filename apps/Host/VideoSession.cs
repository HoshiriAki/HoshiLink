sealed partial class Session {
    VideoMode[] choices=[];
    VideoMode input=new("1920x1080",30,0);
    VideoMode? previousInput;
    readonly HashSet<VideoMode> refused=[];
    string offer="",capacity="";
    void Plan(Capture camera,Lens? lens){
        choices=VideoMode.Plan(camera,lens);
        input=new(camera.Size,camera.Fps,0);
        previousInput=null;refused.Clear();
        offer=string.Join(';',choices.Select(x=>x.Code));
        capacity=(Math.Max(VideoMode.Area(camera.Size),choices.Max(x=>VideoMode.Area(x.Size)))*3/2).ToString();
    }
    sealed class Measurement {
        long from=Environment.TickCount64;
        long prior,delivered;
        string rates=Loc.T("采样中");
        VideoMode? candidate;
        long since;
        public (string,bool) Observe(Session s,string[] row,int seq,long now){
            if(row.Length!=10)return ("",false);
            var v=row.Skip(2).Select(x=>uint.TryParse(x,out uint v)?(long)v:0L).ToArray();
            string size=$"{v[0]}x{v[1]}";
            var selected=s.choices.FirstOrDefault(x=>x.Size==$"{v[2]}x{v[3]}"&&x.Fps==v[4]&&x.Pixel==v[5]);
            long elapsed=now-from;
            if(elapsed>=1000){
                rates=prior==0?Loc.T("采样中"):Loc.F($"输入 {(seq-prior)*500.0/elapsed:F1} fps")+
                    (selected!=null&&delivered>0&&v[6]>=delivered?Loc.F($" · 交付 {(v[6]-delivered)*1000.0/elapsed:F1} fps"):"");
                prior=seq;delivered=v[6];from=now;
            }
            if(candidate!=selected){
                since=now;candidate=selected;
                Log.Event($"MF selected={selected?.Code??"none"} input={size}");
            }
            string line=Loc.F($"采集 {size} · {rates}\n")+(selected==null?Loc.T("等待 MF 取帧或反馈不可用"):Loc.F($"MF {selected} · 已交付 {v[6]} · 占位 {v[7]}"));
            if(selected==null||s.format.Policy!="auto")return (line,false);
            var desired=selected with{Pixel=0};
            if(desired==s.input)return (line,false);
            if(s.refused.Contains(desired))return (line+Loc.T(" · 已回退转换"),false);
            if(now-since<750)return (line+Loc.T(" · 协商中"),false);
            s.previousInput=s.input;s.input=desired;
            return (line,true);
        }
    }
}
