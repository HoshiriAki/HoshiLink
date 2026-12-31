// SPDX-License-Identifier: Apache-2.0
// Single microphone thread. The map layout is shared with EchoTap.cs.
// Capture and render timestamps are in Android CLOCK_MONOTONIC nanoseconds.
#pragma once
#include <stdint.h>
#include <math.h>
#include <string.h>
#include <stdlib.h>
#define EC_RING 96000
struct ec_header {
 int32_t voice,seq;
 int64_t tail,play0,mic0,write_ms,play_ms,mic_ms;
 int32_t generation,volume,buffer_ms,queued;
 int64_t floor;
};
_Static_assert(sizeof(struct ec_header)==80,"echo contract");
static struct {
 void *handle;
 void *(*create)(void);
 void (*destroy)(void*);
 int (*process)(void*,const int16_t*,int16_t*,int,int,double*);
 const volatile struct ec_header *header;
 int64_t frame,cursor;
 int generation,volume,frames,state,changes,hold,quiet;
 int64_t cost;
 double stats[3],delay,jitter;
} ec;
#ifdef _WIN32
static HMODULE echo_lib;
static void echo_open(const void *ptr){
 if(!ptr||!getenv("HOSHI_ECHO")||strcmp(getenv("HOSHI_ECHO"),"1"))return;
 ec.header=ptr;
 echo_lib=LoadLibraryExW(L"HoshiAEC.dll",NULL,LOAD_LIBRARY_SEARCH_APPLICATION_DIR|LOAD_LIBRARY_SEARCH_SYSTEM32);
 if(!echo_lib)return;
 ec.create=(void*)GetProcAddress(echo_lib,"hl_create");
 ec.destroy=(void*)GetProcAddress(echo_lib,"hl_free");
 ec.process=(void*)GetProcAddress(echo_lib,"hl_process");
}
static void echo_close(void){
 if(ec.handle)ec.destroy(ec.handle);
 if(echo_lib)FreeLibrary(echo_lib);
 echo_lib=NULL;
 memset(&ec,0,sizeof(ec));
}
static int64_t ec_us(void){
 LARGE_INTEGER v,f;QueryPerformanceFrequency(&f);QueryPerformanceCounter(&v);
 return (v.QuadPart/f.QuadPart)*1000000+(v.QuadPart%f.QuadPart)*1000000/f.QuadPart;
}
#endif
static int ec_step(int16_t *mic,int64_t now){
 const volatile struct ec_header *p=ec.header;
 int64_t start=ec.frame;ec.frame+=480;
 if(!ec.create||!ec.process||!ec.destroy)return 4;
 struct ec_header h;
 // The producer advances at most 240 samples per write. Never block capture.
 int ok=0;
 for(int retry=0;retry<8;retry++){
   int stamp=__atomic_load_n(&p->seq,__ATOMIC_ACQUIRE);
   if(stamp&1)continue;
   h=*p;__atomic_thread_fence(__ATOMIC_ACQUIRE);
   if(stamp==p->seq){ok=1;break;}
 }
 if(!ok)return 0;
 if(!h.volume||!h.tail||now-h.write_ms>180||h.tail-h.floor<480){
   if(ec.handle&&(!h.volume||now-h.write_ms>500)){ec.destroy(ec.handle);ec.handle=NULL;}
   return 0;
 }
 int synced=h.play_ms&&h.mic_ms&&now-h.play_ms<850&&now-h.mic_ms<2300;
 int64_t want=h.tail-480-48*(h.buffer_ms+10);
 if(synced){
   // Feed the filter 20 ms ahead of the estimated acoustic echo. Internal
   // AEC3 delay estimation tracks the residual and actual room path.
   int64_t aligned=start+llround((h.mic0-h.play0)*.000048)+960;
   if(aligned>=h.tail-48000&&aligned<=h.tail-480)want=aligned;
   else synced=0;
 }
 if(want<h.floor||want<h.tail-EC_RING+960||want+480>h.tail)return 0;
 int reset=!ec.handle||ec.generation!=h.generation||llabs(want-ec.cursor)>(synced?960:3840);
 if(reset){
   if(ec.handle){ec.destroy(ec.handle);ec.handle=NULL;}
   ec.generation=h.generation;ec.cursor=want;ec.hold=0;ec.quiet=0;
   ec.delay=(h.tail-want)/48.+20;ec.jitter=0;
 }
 int64_t delta=want-ec.cursor;
 // Slew small clock corrections instead of jumping behind the network queue.
 if(synced&&llabs(delta)>3)ec.cursor+=delta>0?1:-1;
 if(ec.cursor+480>h.tail||ec.cursor<h.floor||ec.cursor<h.tail-EC_RING+480)return 0;
 int16_t ref[960];const int16_t *ring=(const int16_t*)((const char*)p+128);
 unsigned pos=(unsigned)(ec.cursor%EC_RING),n=EC_RING-pos;
 if(n>480)n=480;
 memcpy(ref,ring+pos*2,n*4);
 if(n<480)memcpy(ref+2*n,ring,(480-n)*4);
 if(p->generation!=h.generation||p->tail-ec.cursor>=EC_RING)return 0;
 double observed=(h.tail-ec.cursor)/48.+20;
 ec.jitter+=.06*(fabs(observed-ec.delay)-ec.jitter);ec.delay+=.06*(observed-ec.delay);
 ec.cursor+=480;
 double energy=0;for(int i=0;i<960;i++)energy+=(double)ref[i]*ref[i];
 if(energy>960*32*32)ec.hold=25;else if(ec.hold>0)ec.hold--;
 // Retain the filter through up to 1.5 s of natural pauses. An explicit
 // mute, disconnect or stale reference still bypasses immediately above.
 if(ec.hold)ec.quiet=0;
 if(!ec.hold&&(!ec.handle||++ec.quiet>125)){
    if(ec.handle){ec.destroy(ec.handle);ec.handle=NULL;}
    return 0;
 }
 if(!ec.handle){ec.handle=ec.create();if(!ec.handle)return 4;ec.changes++;}
 int rc=ec.process(ec.handle,ref,mic,20,h.volume!=ec.volume,ec.stats);
 ec.volume=h.volume;
 if(rc){ec.destroy(ec.handle);ec.handle=NULL;return 4;}
 return synced?2:1;
}
static void echo_block(int16_t *mic){
 if(!ec.header)return;
 int64_t begin=ec_us();
 int state=ec_step(mic,GetTickCount64());
 ec.cost+=ec_us()-begin;
 if(++ec.frames>=25||state!=ec.state){
  int valid=state==1||state==2;
  int flags=valid?(int)ec.stats[2]:0;
  int erle=valid&&isfinite(ec.stats[0])?(int)lround(ec.stats[0]*10):0;
  hl_line("HLPC %d %d %d %d %d %d %d %d %d\n",state,valid?(int)lround(ec.delay):0,
     valid?(int)lround(ec.jitter):0,erle,flags,valid?(int)ec.stats[1]:0,
     (int)(ec.cost/ec.frames),ec.changes,valid&&ec.hold>0);
  ec.cost=0;ec.frames=0;ec.state=state;
 }
}
