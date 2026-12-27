// SPDX-License-Identifier: Apache-2.0
// Measurement peer for Android arm64 API 31+. Same HLAB01 transport as MicLab.java.
#define _GNU_SOURCE
#include <aaudio/AAudio.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdatomic.h>
#include <time.h>
#include <unistd.h>
#include <arpa/inet.h>
#include <sys/socket.h>
#include <sys/un.h>
#include <stddef.h>
#include <poll.h>
#include <sys/time.h>
#include <signal.h>
#include <inttypes.h>

// Same forward socket, peer credentials, handshake and RAW headers as Directional.
static FILE *wire;
static int serve(const char *id){
    if(!id||strlen(id)!=8||strspn(id,"0123456789abcdef")!=8)return 0;
    struct sockaddr_un a={.sun_family=AF_UNIX};
    int n=snprintf(a.sun_path+1,sizeof(a.sun_path)-1,"scrcpy_%s",id);
    int fd=socket(AF_UNIX,SOCK_STREAM|SOCK_CLOEXEC,0);
    if(fd<0||bind(fd,(struct sockaddr*)&a,offsetof(struct sockaddr_un,sun_path)+1+n)||listen(fd,1))return 0;
    struct pollfd p={fd,POLLIN,0};
    if(poll(&p,1,12000)<=0)return 0;
    int client=accept(fd,NULL,NULL);close(fd);
    struct ucred u;socklen_t size=sizeof(u);
    if(client<0||getsockopt(client,SOL_SOCKET,SO_PEERCRED,&u,&size)||(u.uid!=2000&&u.uid!=0))return 0;
    struct timeval tv={3,0};
    setsockopt(client,SOL_SOCKET,SO_SNDTIMEO,&tv,sizeof(tv));
    wire=fdopen(client,"wb");
    unsigned char hello[69]={0,'H','L','A','A'};
    memcpy(hello+66,"raw",3);
    return wire&&fwrite(hello,1,sizeof(hello),wire)==sizeof(hello)&&!fflush(wire);
}

enum { FRAMES=480, RING=128 };
typedef struct { int16_t data[FRAMES*2]; uint64_t end; } Block;
static Block q[RING];
static _Atomic unsigned head,tail,failed;
static unsigned partial;
static uint64_t now(void){
    struct timespec t;clock_gettime(CLOCK_BOOTTIME,&t);
    return (uint64_t)t.tv_sec*1000000000u+t.tv_nsec;
}
static aaudio_data_callback_result_t receive(AAudioStream *s,void *ctx,void *data,int32_t frames){
    (void)s;(void)ctx;
    const int16_t *pcm=data;
    uint64_t t=now();
    while(frames>0){
        unsigned slot=atomic_load(&head);
        if(slot-atomic_load(&tail)>=RING){atomic_store(&failed,1);return AAUDIO_CALLBACK_RESULT_STOP;}
        Block *b=&q[slot%RING];
        unsigned n=FRAMES-partial;if(n>(unsigned)frames)n=frames;
        memcpy(b->data+partial*2,pcm,n*4);partial+=n;pcm+=n*2;frames-=n;
        if(partial==FRAMES){b->end=t;partial=0;atomic_store(&head,slot+1);}
    }
    return AAUDIO_CALLBACK_RESULT_CONTINUE;
}
static void be(unsigned v){uint32_t n=htonl(v);fwrite(&n,4,1,wire);}
static void header(const char *json){
    fwrite("HLAB01",1,6,stdout);be(strlen(json));fputs(json,stdout);fflush(stdout);
}
int main(int argc,char **argv){
    wire=stdout;
    int live=argc>1&&!strcmp(argv[1],"live");
    int seconds=argc==2?atoi(argv[1]):0;
    if(live){
        const char *id=NULL;
        for(int i=2;i<argc;i++)if(!strncmp(argv[i],"scid=",5))id=argv[i]+5;
        if(!strcmp(argv[0],"/data/local/tmp/hoshilink-aa43"))unlink(argv[0]);
        signal(SIGPIPE,SIG_IGN);
        if(!serve(id))return 2;
    }else if(seconds<10||seconds>120)return 2;
    AAudioStreamBuilder *b=NULL;AAudioStream *s=NULL;
    aaudio_result_t err=AAudio_createStreamBuilder(&b);
    if(err){if(live)return 1;header("{\"error\":\"builder\"}");return 1;}
    AAudioStreamBuilder_setPackageName(b,"com.android.shell");
    AAudioStreamBuilder_setDirection(b,AAUDIO_DIRECTION_INPUT);
    AAudioStreamBuilder_setInputPreset(b,AAUDIO_INPUT_PRESET_GENERIC);
    AAudioStreamBuilder_setPerformanceMode(b,AAUDIO_PERFORMANCE_MODE_LOW_LATENCY);
    AAudioStreamBuilder_setSharingMode(b,AAUDIO_SHARING_MODE_SHARED);
    AAudioStreamBuilder_setFormat(b,AAUDIO_FORMAT_PCM_I16);
    AAudioStreamBuilder_setSampleRate(b,48000);AAudioStreamBuilder_setChannelCount(b,2);
    AAudioStreamBuilder_setDataCallback(b,receive,NULL);
    err=AAudioStreamBuilder_openStream(b,&s);AAudioStreamBuilder_delete(b);
    char buf[512];
    if(!err&&(AAudioStream_getSampleRate(s)!=48000||AAudioStream_getChannelCount(s)!=2||
       AAudioStream_getFormat(s)!=AAUDIO_FORMAT_PCM_I16))err=AAUDIO_ERROR_INVALID_FORMAT;
    if(!err)err=AAudioStream_requestStart(s);
    if(err){
        snprintf(buf,sizeof(buf),"{\"error\":\"AAudio open/start\",\"code\":%d}",err);if(!live)header(buf);
        if(s)AAudioStream_close(s);return 1;
    }
    snprintf(buf,sizeof(buf),"{\"reader\":\"aaudio\",\"hz\":48000,\"channels\":2,\"encoding\":2,\"mode\":%d,\"burstFrames\":%d,\"bufferFrames\":%d,\"capacity\":%d,\"device\":%d}",
        AAudioStream_getPerformanceMode(s),AAudioStream_getFramesPerBurst(s),AAudioStream_getBufferSizeInFrames(s),
        AAudioStream_getBufferCapacityInFrames(s),AAudioStream_getDeviceId(s));
    if(!live)header(buf);
    unsigned late=0,hist[202]={0};
    int origin=AAudioStream_getDeviceId(s);
    uint64_t last=now(),prev=0,max=0;
    while(live||atomic_load(&tail)<(unsigned)seconds*100){
        unsigned at=atomic_load(&tail);
        if(atomic_load(&failed)||now()-last>3000000000ULL){AAudioStream_close(s);return 3;}
        if(at==atomic_load(&head)){usleep(1000);continue;}
        Block *p=&q[at%RING];
        if(prev&&p->end-prev>=120000000ULL)late++;
        if(prev&&p->end-prev>max)max=p->end-prev;
        if(prev){
            uint64_t bucket=(p->end-prev+999999)/1000000;
            hist[bucket>200?201:bucket]++;
        }
        prev=p->end;
        if(live){
            if(at%100==0){
                int64_t pos=-1,ts=-1;
                int result=AAudioStream_getTimestamp(s,CLOCK_MONOTONIC,&pos,&ts);
                unsigned p99=0,sum=0;
                while(p99<201&&(sum+=hist[p99])*100ULL<(uint64_t)at*99)p99++;
                printf("HLAA %u %d %d %d %u %" PRIu64 " %d %" PRId64 " %" PRId64 " %d %d %u\n",
                    at,AAudioStream_getPerformanceMode(s),AAudioStream_getXRunCount(s),
                    origin!=AAudioStream_getDeviceId(s),late,max/1000,result,pos,ts,
                    AAudioStream_getFramesPerBurst(s),AAudioStream_getBufferSizeInFrames(s),p99);
                fflush(stdout);
            }
            uint64_t pts=(uint64_t)at*10000;
            be(pts>>32);be((unsigned)pts);be(FRAMES*4);
        }else{be(FRAMES*4);be(p->end>>32);be((unsigned)p->end);}
        if(fwrite(p->data,4,FRAMES,wire)!=FRAMES||fflush(wire)){AAudioStream_close(s);return 4;}
        atomic_store(&tail,at+1);last=now();
    }
    int finalDevice=AAudioStream_getDeviceId(s);
    AAudioStream_requestStop(s);
    int xruns=AAudioStream_getXRunCount(s);
    AAudioStream_close(s);
    snprintf(buf,sizeof(buf),"{\"xruns\":%d,\"device\":%d,\"overflow\":%u}",xruns,finalDevice,atomic_load(&failed));be(0);header(buf);
    return 0;
}
