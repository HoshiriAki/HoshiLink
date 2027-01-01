// Test-only process double for ADB, camera broker and the two media workers.
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#ifdef _WIN32
#include <winsock2.h>
#include <windows.h>
#include <fcntl.h>
#include <io.h>
#include <sys/stat.h>
#define delay() Sleep(50)
#else
#include <unistd.h>
#include <arpa/inet.h>
#include <sys/socket.h>
typedef int SOCKET;
#define delay() usleep(50000)
#endif
static int exists(const char *path){
    FILE *f=fopen(path,"rb"); if(!f)return 0;fclose(f);return 1;
}
static SOCKET channel;
static int speaker(int readback){
#ifdef _WIN32
    _setmode(_fileno(readback?stdin:stdout),_O_BINARY);
#endif
    struct {unsigned magic,seq,volume,count;float samples[480];} b={827085896u,0,100,240,{0}};
    for(unsigned i=0;;i++){
        if(readback){
            for(int j=0;j<sizeof(b);){
                int n=recv(channel,((char*)&b)+j,sizeof(b)-j,0);
                if(n<=0)return 0;
                j+=n;
            }
            if(b.magic!=827085896u||b.count!=240||b.volume>100)return 1;
            for(int j=0;j<480;j++)if(b.samples[j]!=(b.volume?(j-240)/256.f:0))return 1;
            if(exists("speaker.fail"))return 2;
            printf("HLSP %u 0 0 0 1440 %u\n",240*(i+1),b.volume);
        }else{
            b.seq=i;
            if(exists("switch.output"))return 4;
            for(int j=0;j<480;j++)b.samples[j]=(j-240)/256.f;
            if(fwrite(&b,1,sizeof(b),stdout)!=sizeof(b))return 1;
            delay();
        }
    }
}
static int receive(const char *cmd){
#ifdef _WIN32
    WSADATA ws;WSAStartup(MAKEWORD(2,2),&ws);
#endif
    SOCKET listener=socket(AF_INET,SOCK_STREAM,0);
    struct sockaddr_in addr={0};addr.sin_family=AF_INET;addr.sin_addr.s_addr=htonl(INADDR_LOOPBACK);
    if(bind(listener,(struct sockaddr*)&addr,sizeof(addr))||listen(listener,1))return 1;
    int len=sizeof(addr);getsockname(listener,(struct sockaddr*)&addr,(void*)&len);
    FILE *p=fopen("speaker.port","w");fprintf(p,"%u",ntohs(addr.sin_port));fclose(p);
    puts("HLREADY");channel=accept(listener,NULL,NULL);
    const char *id=strstr(cmd,"hoshilink-p04-speaker-")+strlen("hoshilink-p04-speaker-");
    if(send(channel,id,32,0)!=32)return 3;
    return speaker(1);
}
static int adb(int n,char **v){
    if(n==6&&!strcmp(v[3],"push")&&strstr(v[5],"hoshi-power-"))return 0;
    if(n==7&&!strcmp(v[3],"shell")&&!strcmp(v[4],"rm")&&strstr(v[6],"hoshi-power-"))return 0;
    if(n==6&&!strcmp(v[3],"shell")&&!strcmp(v[4],"-T")&&strstr(v[5],"link.hoshi.Power")){
        char buf[8];fclose(fopen("power.flag","w"));
        while(fgets(buf,sizeof(buf),stdin))puts("HLPOWER 0 0 1");
        remove("power.flag");return 0;
    }
    if(n==6&&!strcmp(v[3],"push")&&strstr(v[5],"hoshilink-list-"))return 0;
    if(n==7&&!strcmp(v[3],"shell")&&!strcmp(v[4],"rm")&&strstr(v[6],"hoshilink-list-"))return 0;
    if(n==5&&!strcmp(v[3],"shell")&&strstr(v[4],"CameraLimits")){
        puts("HLCAP 4 1440x1440 24");return 0;
    }
    if(n==5&&!strcmp(v[3],"shell")&&strstr(v[4],"list_camera_sizes")){
        puts("--camera-id=4 (front, 1920x1080, fps={24, 30})\n    - 1280x720\n    - 1440x1440");return 0;
    }
    if(n==6&&!strcmp(v[3],"push")&&strstr(v[5],"hoshilink-p04-speaker-"))return 0;
    if(n==7&&!strcmp(v[3],"shell")&&!strcmp(v[4],"rm")&&strstr(v[6],"hoshilink-p04-speaker-"))return 0;
    if(n==6&&!strcmp(v[3],"shell")&&!strcmp(v[4],"-T")&&strstr(v[5],"link.hoshi.Speaker"))return receive(v[5]);
    if(n==2&&!strcmp(v[1],"start-server"))return 0;
    if(n>=5&&getenv("HOSHI_AA")&&!strcmp(getenv("HOSHI_AA"),"1")){
        if(!strcmp(v[3],"push"))return strcmp(v[n-1],"/data/local/tmp/hoshilink-aa43")!=0;
        if(!strcmp(v[3],"shell")){
            if(n<12||strcmp(v[4],"chmod")||strcmp(v[5],"500")||strcmp(v[6],"/data/local/tmp/hoshilink-aa43")||
                strcmp(v[7],"&&")||strcmp(v[8],"exec")||strcmp(v[9],v[6])||strcmp(v[10],"live")||strncmp(v[11],"scid=",5))return 1;
            puts("HLTEST live peer");fflush(stdout);
            for(int i=0;i<600;i++)delay();
            return 0;
        }
    }
    if(n>=5&&!strcmp(v[3],"push"))return strstr(v[n-1],"hoshilink-p03b-")?0:1;
    if(n>=5&&!strcmp(v[3],"shell")){
        if(!strstr(v[4],"hoshilink-p03b-"))return 1;
        for(int i=0;i<600;i++)delay();
        return 0;
    }
    if(n==3 && !strcmp(v[1],"reconnect") && !strcmp(v[2],"offline")){
        return remove("revoked");
    }
    if(exists("roam")&&n==3){
        if(!strcmp(v[1],"mdns")&&!strcmp(v[2],"services")){
            puts("different _adb-tls-connect._tcp 192.0.2.8:37123");
            puts("adb-unittest-123 _adb-tls-connect._tcp 192.0.2.9:48761");
            return 0;
        }
        if(!strcmp(v[1],"connect")){
            if(strcmp(v[2],"192.0.2.9:48761")){fclose(fopen("wrong.addr","w"));return 1;}
            fclose(fopen("attached","w"));return 0;
        }
        if(!strcmp(v[1],"devices")){
            puts("List of devices attached");
            puts("OTHER device model:Tablet transport_id:12");
            if(exists("attached"))puts("192.0.2.9:48761 device model:Tablet transport_id:17");
            return 0;
        }
    }
    const char *serial=exists("wifi")?"192.0.2.8:37123":"FAKE";
    if(n==3 && !strcmp(v[1],"devices")){
        puts("List of devices attached");
        if(exists("probe.fail"))return 2;
        if(exists("probe.once")){remove("probe.once");return 0;}
        if(exists("extra"))puts("emulator-5554 offline");
        if(exists("revoked"))puts("FAKE unauthorized");
        else if(!exists("unplug"))printf("%s device model:Tablet\n",serial);
        else puts("OTHER device model:Other");
        return 0;
    }
    if(n<5||strcmp(v[1],"-s")||strcmp(v[2],serial)||strcmp(v[3],"forward"))return 9;
    if(!strcmp(v[4],"--list")){
        puts("OTHER tcp:31019 tcp:8888");
        if(exists("c.link")){
            FILE *c=fopen("c.link","r");char row[200];if(fgets(row,sizeof(row),c))puts(row);fclose(c);
        }
        for(int i=0;i<2;i++){
            char line[160];FILE *f=fopen(i?"b.link":"a.link","r");
            if(f){if(fgets(line,sizeof(line),f))puts(line);fclose(f);}
        }
        return 0;
    }
    if(n==7&&!strcmp(v[4],"--no-rebind")&&!strcmp(v[5],"tcp:0")){
        if(strlen(v[6])>40){
            FILE *p=fopen("speaker.port","r");int port=0;fscanf(p,"%d",&port);fclose(p);
            p=fopen("c.link","w");fprintf(p,"%s tcp:%d %s",serial,port,v[6]);fclose(p);printf("%d\n",port);return 0;
        }
        for(int i=0;i<2;i++){
#ifdef _WIN32
            int fd=_open(i?"b.link":"a.link",_O_WRONLY|_O_CREAT|_O_EXCL,_S_IREAD|_S_IWRITE);
            FILE *f=fd<0?NULL:_fdopen(fd,"w");
#else
            FILE *f=fopen(i?"b.link":"a.link","wx");
#endif
            if(!f)continue;
            fprintf(f,"%s tcp:%d %s",serial,31020+i,v[6]);fclose(f);printf("%d\n",31020+i);return 0;
        }
    }
    if(n==6&&!strcmp(v[4],"--remove")){
        if(!strcmp(v[5],"tcp:31020"))return remove("a.link");
        if(!strcmp(v[5],"tcp:31021"))return remove("b.link");
        return remove("c.link");
    }
    return 9;
}
int main(int argc,char **argv){
    setbuf(stdout,NULL);
    if(strstr(argv[0],"Speaker.exe")){
        if(argc==3&&!strcmp(argv[2],"mute")){
            fclose(fopen("muted.flag","w"));puts("MUTED");
            getchar();remove("muted.flag");return 0;
        }
        return speaker(0);
    }
    if(strstr(argv[0],"adb.exe"))return adb(argc,argv);
    if(strstr(argv[0],"Broker.exe")){
        if(exists("broker.fail")){puts("HLMF start 80070005");return 1;}
        if(exists("broker.chat"))puts("extra startup text");
        puts("ready");int seq=0;char s[32];
        while(fgets(s,sizeof(s),stdin)){
            if(*s=='q')break;
            if(*s=='c')seq=0;else if(!exists("frozen"))seq+=2;
            if(exists("switch.cam")){
                unsigned side=exists("square.active");
                printf("%d 0 %u %u 1440 1440 24 1 %d 0\n",seq,side?1440:1280,side?1440:720,seq);
            }else printf("%d 0\n",seq);
        }
        return 0;
    }
    char *port=getenv("HOSHI_FORWARD"),*id=getenv("HOSHI_SCID");
    if(!port||!id)return 1;
    FILE *f=fopen(!strcmp(port,"31020")?"a.link":"b.link","r");
    char line[160];if(!f||!fgets(line,sizeof(line),f)||!strstr(line,id))return 1;
    fclose(f);
    int mic=getenv("HOSHI_MIC")!=NULL,ok=0;
    for(int i=1;i<argc;i++)if(!strcmp(argv[i],mic?"--no-video":"--no-audio"))ok=1;
    if(!ok)return 1;
    if(!mic&&exists("switch.cam")){
        if(!getenv("HOSHI_MODES")||!strstr(getenv("HOSHI_MODES"),"1440x1440@24/1"))return 1;
        for(int i=1;i<argc;i++)if(!strcmp(argv[i],"--camera-size=1440x1440")){
            if(exists("deny.square"))return 1;
            fclose(fopen("square.active","w"));
        }
    }
    const char *route=getenv("HOSHI_MIC");
    if(mic&&(strtoul(id,NULL,16)&(1u<<30)))
        puts(exists("no.aec")?"HLAEC unavailable":"HLAEC enabled");
    if(mic&&!strcmp(route,"hoshi")){
        puts("HLBOUND hoshi 48000 1");
        puts("HLWAVE 961 0 0 1");
        puts("HLWAVE 240 2 3 1");
    }
    int automatic=mic&&!strcmp(route,"auto");
    int steam=mic&&(automatic||!strcmp(route,"steam"))&&!exists("no.steam");
    if(mic&&(automatic||!strcmp(route,"steam"))){
        if(!steam&&!automatic){puts("HLERR endpoint unavailable");return 1;}
        printf("HLBOUND %s 48000 2\n",steam?"steam":"cable");
    }
    for(int i=1;;i++){
        if(steam&&exists("no.steam")){puts("HLERR endpoint lost");return 1;}
#ifdef _WIN32
        DWORD bytes=0;
        if(!PeekNamedPipe(GetStdHandle(STD_INPUT_HANDLE),NULL,0,NULL,&bytes,NULL)||bytes)return 0;
#endif
        if(exists(mic?"mic.fail":"cam.fail"))return 2;
        if(mic&&getenv("HOSHI_AA")&&!strcmp(getenv("HOSHI_AA"),"1")){
            if(exists("aa.fail"))return 1;
            if(i==1)puts("HLAA 0 12 0 0 0 0 -1 -1 -1 128 4096 0");
        }
        if(mic&&i==1&&getenv("HOSHI_ECHO")&&!strcmp(getenv("HOSHI_ECHO"),"1")){
            if(strtoul(id,NULL,16)&(1u<<30))return 2;
            puts("HLPC 2 81 3 154 1 8 274 1 1");
            if(!strcmp(getenv("HOSHI_AA"),"0"))puts("HLREC 4800 1000000000 960 15 0 0 0 12200");
        }
        if(mic&&i==2&&exists("malformed")){
            puts("HLPCM 1 badvalue 3 0 0 0 0 0 48000 2 240");puts("HLLEVEL 1 foo 3 4");
        }
        if(mic&&!exists("silent"))printf("HLPCM %d -60 -90 0 0 0 0 0 48000 2 240\n",12000*i);
        delay();
    }
}
