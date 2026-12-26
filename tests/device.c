// Test-only process double for ADB, camera broker and the two media workers.
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#ifdef _WIN32
#include <windows.h>
#include <fcntl.h>
#include <io.h>
#include <sys/stat.h>
#define delay() Sleep(50)
#else
#include <unistd.h>
#define delay() usleep(50000)
#endif
static int exists(const char *path){
    FILE *f=fopen(path,"rb"); if(!f)return 0;fclose(f);return 1;
}
static int speaker(int readback){
#ifdef _WIN32
    _setmode(_fileno(readback?stdin:stdout),_O_BINARY);
#endif
    struct {unsigned magic,seq,volume,count;float samples[480];} b={827085896u,0,100,240,{0}};
    for(unsigned i=0;;i++){
        if(readback){
            if(fread(&b,1,sizeof(b),stdin)!=sizeof(b))return 0;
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
static int adb(int n,char **v){
    if(n==6&&!strcmp(v[3],"push")&&strstr(v[5],"hoshilink-p04-speaker-"))return 0;
    if(n==7&&!strcmp(v[3],"shell")&&!strcmp(v[4],"rm")&&strstr(v[6],"hoshilink-p04-speaker-"))return 0;
    if(n==6&&!strcmp(v[3],"shell")&&!strcmp(v[4],"-T")&&strstr(v[5],"link.hoshi.Speaker"))return speaker(1);
    if(n==2&&!strcmp(v[1],"start-server"))return 0;
    if(n>=5&&!strcmp(v[3],"push"))return strstr(v[n-1],"hoshilink-p03b-")?0:1;
    if(n>=5&&!strcmp(v[3],"shell")){
        if(!strstr(v[4],"hoshilink-p03b-"))return 1;
        for(int i=0;i<600;i++)delay();
        return 0;
    }
    if(n==3 && !strcmp(v[1],"devices")){
        puts("List of devices attached");
        if(exists("revoked"))puts("FAKE unauthorized");
        else if(!exists("unplug"))puts("FAKE device model:Tablet");
        else puts("OTHER device model:Other");
        return 0;
    }
    if(n<5||strcmp(v[1],"-s")||strcmp(v[2],"FAKE")||strcmp(v[3],"forward"))return 9;
    if(!strcmp(v[4],"--list")){
        puts("OTHER tcp:31019 tcp:8888");
        for(int i=0;i<2;i++){
            char line[160];FILE *f=fopen(i?"b.link":"a.link","r");
            if(f){if(fgets(line,sizeof(line),f))puts(line);fclose(f);}
        }
        return 0;
    }
    if(n==7&&!strcmp(v[4],"--no-rebind")&&!strcmp(v[5],"tcp:0")){
        for(int i=0;i<2;i++){
#ifdef _WIN32
            int fd=_open(i?"b.link":"a.link",_O_WRONLY|_O_CREAT|_O_EXCL,_S_IREAD|_S_IWRITE);
            FILE *f=fd<0?NULL:_fdopen(fd,"w");
#else
            FILE *f=fopen(i?"b.link":"a.link","wx");
#endif
            if(!f)continue;
            fprintf(f,"FAKE tcp:%d %s",31020+i,v[6]);fclose(f);printf("%d\n",31020+i);return 0;
        }
    }
    if(n==6&&!strcmp(v[4],"--remove")){
        if(!strcmp(v[5],"tcp:31020"))return remove("a.link");
        if(!strcmp(v[5],"tcp:31021"))return remove("b.link");
    }
    return 9;
}
int main(int argc,char **argv){
    setbuf(stdout,NULL);
    if(strstr(argv[0],"Speaker.exe"))return speaker(0);
    if(strstr(argv[0],"adb.exe"))return adb(argc,argv);
    if(strstr(argv[0],"Broker.exe")){
        puts("ready");int seq=0;char s[32];
        while(fgets(s,sizeof(s),stdin)){
            if(*s=='q')break;
            if(*s=='c')seq=0;else if(!exists("frozen"))seq+=2;
            printf("%d 0\n",seq);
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
    const char *route=getenv("HOSHI_MIC");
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
        if(mic&&!exists("silent"))printf("HLPCM %d -60 -90 0 0 0 0 0 48000 2 240\n",12000*i);
        delay();
    }
}
