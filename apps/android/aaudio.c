// SPDX-License-Identifier: Apache-2.0
// Measurement peer for Android arm64 API 31+. Same HLAB01 transport as MicLab.java.
#include <aaudio/AAudio.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdatomic.h>
#include <time.h>
#include <unistd.h>
#include <arpa/inet.h>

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
static void be(unsigned v){uint32_t n=htonl(v);fwrite(&n,4,1,stdout);}
static void header(const char *json){
    fwrite("HLAB01",1,6,stdout);be(strlen(json));fputs(json,stdout);fflush(stdout);
}
int main(int argc,char **argv){
    int seconds=argc==2?atoi(argv[1]):0;
    if(seconds<10||seconds>120)return 2;
    AAudioStreamBuilder *b=NULL;AAudioStream *s=NULL;
    aaudio_result_t err=AAudio_createStreamBuilder(&b);
    if(err){header("{\"error\":\"builder\"}");return 1;}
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
        snprintf(buf,sizeof(buf),"{\"error\":\"AAudio open/start\",\"code\":%d}",err);header(buf);
        if(s)AAudioStream_close(s);return 1;
    }
    snprintf(buf,sizeof(buf),"{\"reader\":\"aaudio\",\"hz\":48000,\"channels\":2,\"encoding\":2,\"mode\":%d,\"burstFrames\":%d,\"bufferFrames\":%d,\"capacity\":%d,\"device\":%d}",
        AAudioStream_getPerformanceMode(s),AAudioStream_getFramesPerBurst(s),AAudioStream_getBufferSizeInFrames(s),
        AAudioStream_getBufferCapacityInFrames(s),AAudioStream_getDeviceId(s));
    header(buf);
    uint64_t last=now();
    while(atomic_load(&tail)<(unsigned)seconds*100){
        unsigned at=atomic_load(&tail);
        if(atomic_load(&failed)||now()-last>3000000000ULL){AAudioStream_close(s);return 3;}
        if(at==atomic_load(&head)){usleep(1000);continue;}
        Block *p=&q[at%RING];be(FRAMES*4);be(p->end>>32);be((unsigned)p->end);
        if(fwrite(p->data,4,FRAMES,stdout)!=FRAMES||fflush(stdout)){AAudioStream_close(s);return 4;}
        atomic_store(&tail,at+1);last=now();
    }
    AAudioStream_requestStop(s);
    int xruns=AAudioStream_getXRunCount(s);
    AAudioStream_close(s);
    snprintf(buf,sizeof(buf),"{\"xruns\":%d,\"overflow\":%u}",xruns,atomic_load(&failed));be(0);header(buf);
    return 0;
}
