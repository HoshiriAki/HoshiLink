"""Run the C# navigation handler and tick scheduler against stand-ins without Windows."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess,re
root=Path(__file__).resolve().parents[1]
ui=root/'apps/UI'
nav=(ui/'Navigation.cs').read_text(encoding='utf-8')
handler=nav.split('nav.SelectionChanged+=(_,e)=>{')[1].split('\n        };')[0]
tick='void Tick(){'+(ui/'SpeakerPanel.cs').read_text(encoding='utf-8').split('void Tick(){')[1].rsplit('}',1)[0]
discover=next(line for line in (root/'apps/Wire.cs').read_text(encoding='utf-8').splitlines() if 'bool Discover(' in line)
assert nav.index('FooterMenuItems.Add(guide)')<nav.index('FooterMenuItems.Add(about)')
names=re.findall(r'Add\(Loc\.T\("([^"]+)"\),',nav)
assert len(names)==5
code='''
enum Visibility {Visible,Collapsed}
class Element{
 public bool IsOn=true,IsDropDownOpen,AnimationsEnabled=true;
 public TimeSpan Interval;
 public object Content="";
 public string Text="",Password="";
 public Visibility Visibility;
 public TransitionCollection ContentTransitions=new();
}
class TransitionCollection:List<ContentThemeTransition>{}
class ContentThemeTransition{}
record NavigationViewItem(string Content);
record Device(int Transport);
class Wireless { DISCOVER }
class Fixture {
 bool closed,pending,command,linking,closePending,lost,runningMic,runningCam,runningSpeaker;
 bool verifyRecovery,catalogStale,dirtyVoice,hidden,streamLive,recovering,Ready=true,rescan,online=true;
 bool micVisible,cameraVisible;
 int? dirtyVolume;
 long nextScan,voiceAt,volumeAt,nextMeter;
 int observed=17,VoiceCode=12;
 string CameraId="1",selected="A",scanned="A";
 Element devices=new(),timer=new(),autoLens=new(),discovery=new(),pageMotion=new(),motion=new(),pin=new();
 (int Scan,int Status) timing=(4000,100);
 Device[] list=[new(17)];
 void Bind(Device[] next){list=next;lost=false;Ready=next.Length>0;observed=Ready?next[0].Transport:0;}
 string sent="";
 Task Run(string cmd){sent=cmd;return Task.CompletedTask;}
 TICK
 bool preview,level;
 void ResetLevel()=>level=false;
 void Preview(object? value)=>preview=value!=null;
 void CancelQr(){}
 static void Check(bool ok){if(!ok)throw new Exception("flow assertion");}
 void Test(){
   var items=new[]{ITEMS};
   var home=items[0];var micTab=items[1];var cameraTab=items[2];
   var guide=new NavigationViewItem("使用向导");var about=new NavigationViewItem("关于");
   var tabs=items.Append(guide).Append(about).ToDictionary(x=>x,x=>new Element());
   var settings=new Element();var pages=new Element();var pageTitle=new Element();var header=new Element();
   var notices=tabs.Values.Append(settings).ToDictionary(x=>x,x=>new Element());
   var message=new Element();
   Action[] sponsorRefresh=[];
   void Select((bool IsSettingsSelected,object? SelectedItem) e){
    HANDLER
   }
   int count=0;
   for(int mask=0;mask<8;mask++){
     runningMic=(mask&1)!=0;runningCam=(mask&2)!=0;runningSpeaker=(mask&4)!=0;
     foreach(bool tray in new[]{false,true}){
       hidden=tray;
       for(int i=0;i<25;i++)foreach(var entry in tabs.Keys.Cast<NavigationViewItem?>().Append(null)){
         bool special=entry==null||entry==about||entry==guide;
         level=runningMic;preview=runningCam;pin.Password="test";nextMeter=55;
         Select((entry==null,entry));
         var target=entry==null?settings:tabs[entry];
         Check(pages.Content==target&&message==notices[target]&&pin.Password==""&&nextMeter==0);
         Check((header.Visibility==Visibility.Collapsed)==special&&(special||pageTitle.Text==entry!.Content));
         Check(cameraVisible==(entry==cameraTab)&&micVisible==(entry==micTab));
         Check((!level||micVisible)&&(!preview||cameraVisible));
         sent="";Tick();Check(sent==(tray&&mask==0?"":"status"));count++;
       }
     }
   }
   dirtyVoice=true;dirtyVolume=0;Tick();Check(sent=="voice 12");Tick();Check(sent=="volume 0");
   lost=true;Tick();Check(verifyRecovery&&!Ready&&catalogStale&&sent=="status");
   recovering=true;streamLive=true;Tick();Check(sent=="status");
   recovering=false;Tick();Check(sent=="devices");
   Bind([new(27)]);Tick();Check(sent=="status");
   runningMic=runningCam=runningSpeaker=false;lost=true;Tick();Check(sent=="devices"&&!verifyRecovery);
   discovery.IsOn=false;sent="";Tick();Check(sent=="");
   Console.WriteLine($"PASS {count} page/channel/tray events, queued controls, loss, recovery and discovery");
 }
 static void Main()=>new Fixture().Test();
}
'''.replace('DISCOVER',discover).replace('HANDLER',handler).replace('TICK',tick).replace('ITEMS',','.join('new NavigationViewItem("'+n+'")' for n in names))
with TemporaryDirectory() as tmp:
 p=Path(tmp)
 (p/'Program.cs').write_text(code,encoding='utf-8')
 (p/'Flows.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><NuGetAudit>false</NuGetAudit><NoWarn>CS0649</NoWarn></PropertyGroup></Project>')
 subprocess.run(['dotnet','run'],cwd=tmp,check=True)
