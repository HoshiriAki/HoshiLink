#include <assert.h>
#include <stdlib.h>
#include "cable.h"
#include "queue.h"
#include "quality.h"
static const char *names[]={NULL,"Speakers","CABLE In 16 Ch (VB-Audio Virtual Cable)",
    "CABLE Input (VB-Audio Virtual Cable)","Speakers (Steam Streaming Microphone)",
    "Steam Streaming Speakers","Microphone (Steam Streaming Microphone)",
    "CABLE Output (VB-Audio Virtual Cable)","Steam Streaming Microphone"};
static unsigned mask,deny,calls;
static int attempt(struct hl_pair p,void *ctx){
    calls++;
    assert(p.playback==3||p.playback==4);
    return p.playback!=deny;
}
static unsigned choose(const char *mode){
    struct hl_item endpoints[8];unsigned n=0;
    for(unsigned i=1;i<=8;i++)if(mask&(1u<<i))endpoints[n++]=(struct hl_item){i,i>=6,names[i]};
    return hl_select(mode,endpoints,n,attempt,NULL).playback;
}
static float track[CHECK_LEN];
static struct fifo q;
static void quality(unsigned ms,unsigned period){
    init_fifo(&q,ms);
    int16_t data[960];float out[960];
    unsigned sent=0;
    for(unsigned i=0;i<CHECK_LEN;i+=period){
        while(q.size<q.target){
            reference(data,sent,480);push(&q,data,480);sent+=480;
        }
        pull(&q,out,period);
        reference(data,i,period);
        for(unsigned j=0;j<period;j++){
            track[i+j]=out[j*2];
            assert(out[j*2]==data[j*2]/32768.f && out[j*2+1]==data[j*2+1]/32768.f);
        }
    }
    assert(!q.silence && !q.skips && assess(track,CHECK_LEN));
}
int main(void){
    for(mask=0;mask<512;mask+=2){
        int steam=(mask&16)&&!!(mask&64)!=!!(mask&256);
        int cable=(mask&8)&&(mask&128);
        assert(choose("auto")== (steam?4:cable?3:0));
        assert(choose("steam")== (steam?4:0));
        assert(choose("cable")== (cable?3:0));
    }
    mask=254;calls=0;deny=4;
    assert(choose("auto")==3 && calls==2 && !choose("steam"));deny=0;
    names[4]="Localized (2- Steam Streaming Microphone)";
    assert(choose("auto")==4);mask^=64;assert(choose("auto")==3 && !choose("steam"));
    puts("PASS 768 virtual route cases, localized names, failure fallback");
    unsigned ms[]={24,33,36,60};
    for(unsigned i=0;i<4;i++)for(unsigned p=240;p<=480;p+=240)quality(ms[i],p);
    puts("Expected rejections: gap, spike, noise, pitch shift, mute");
    for(int fault=0;fault<5;fault++){
        int16_t x[2];
        for(unsigned i=0;i<CHECK_LEN;i++){
            reference(x,i,1);track[i]=x[0]/32768.f;
            if(fault==0 && i>=48000 && i<48500)track[i]=0;
            if(fault==1 && i==48000)track[i]=1;
            if(fault==2)track[i]+=(i%2?.01f:-.01f);
            if(fault==3 && i>=24000 && i<120000)track[i]=.125*sin(TAU*HL_CHECKHZ*i/44100.);
            if(fault==4)track[i]=0;
        }
        assert(!assess(track,CHECK_LEN));
    }
    init_fifo(&q,24);
    int16_t dc[4800];float out[960];
    for(int i=0;i<4800;i++)dc[i]=30000;
    push(&q,dc,1440);
    for(int i=0;i<3;i++)pull(&q,out,480);
    pull(&q,out,480);
    assert(q.silence==480 && out[0]>.89 && out[192]==0);
    push(&q,dc,1440);pull(&q,out,480);assert(out[0]<.02 && out[192]>.9);
    for(int i=0;i<40;i++)push(&q,dc,2400);
    assert(q.skips && q.size<=CAP);
    puts("PASS eight bit-exact FIFO paths, five bad-signal rejections, underrun fade, re-prime, bounded overflow");
}
