#include "check.h"
#include <stdlib.h>
#include "cable.h"
#include "queue.h"
#include "timing.h"
static const char *names[]={NULL,"Speakers","CABLE In 16 Ch (VB-Audio Virtual Cable)",
    "CABLE Input (VB-Audio Virtual Cable)","Speakers (Steam Streaming Microphone)",
    "Steam Streaming Speakers","Microphone (Steam Streaming Microphone)",
    "CABLE Output (VB-Audio Virtual Cable)","Steam Streaming Microphone"};
static unsigned mask,deny,calls;
static int attempt(struct hl_pair p,void *ctx){
    calls++;
    HL_CHECK(p.playback==3||p.playback==4);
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
            HL_CHECK(out[j*2]==data[j*2]/32768.f && out[j*2+1]==data[j*2+1]/32768.f);
        }
    }
    HL_CHECK(!q.silence && !q.skips && assess(track,CHECK_LEN));
}
static void timing(void){
    struct timeline t={0};
    struct packet prev={0};
    for(unsigned i=0;i<400;i++){
        struct packet p={i*480,i*100000,i*100000,i*480,480,i<=109,0,0};
        observe(&t,&p,i?&prev:NULL,24000,CHECK_LEN);
        prev=p;
    }
    HL_CHECK(t.startup==1&&t.flags==109&&t.aligned==109&&t.before==49&&t.tone==60&&!t.forward&&!t.back&&!t.jitter);
    struct packet bad={192480,40100000,40100000,192000,480,1,0,0};
    observe(&t,&bad,&prev,24000,CHECK_LEN);
    HL_CHECK(t.missing==480&&t.jitter==1&&t.late==1);
    prev=bad;bad.bad=1;
    observe(&t,&bad,&prev,24000,CHECK_LEN);
    HL_CHECK(t.overlap==480&&t.invalid==1);
    for(unsigned i=0;i<CHECK_LEN-200;i++)track[200+i]=code_sample(i)/40000.f;
    HL_CHECK(verify_code(track,CHECK_LEN,203));
    memmove(track+48000,track+48001,(CHECK_LEN-48001)*sizeof(float));
    HL_CHECK(!verify_code(track,CHECK_LEN,203));
    memmove(track+48000,track+47999,(CHECK_LEN-48000)*sizeof(float));
    memmove(track+48000,track+47999,(CHECK_LEN-48000)*sizeof(float));
    HL_CHECK(!verify_code(track,CHECK_LEN,203));
    for(unsigned i=0;i<147*960+128;i++)track[i]=code_sample(i)/40000.f;
    double best;
    HL_CHECK(fit_offset(track,CHECK_LEN,133440+9,133440,960,&best)==-9&&best>.999);
    HL_CHECK(fit_offset(track,CHECK_LEN,133440-5,133440,960,&best)==5&&best>.999);
    memset(track+133440,0,960*sizeof(float));
    fit_offset(track,CHECK_LEN,133440,133440,960,&best);HL_CHECK(best<.985);
    for(unsigned i=0;i<147*960+128;i++)track[i]=code_sample(i+(i>=133440))/40000.f;
    HL_CHECK(!verify_code(track,147*960,64));
    for(unsigned i=0;i<148*960+48;i++)
        track[128+i]=(i<118880?code_sample(i):i<118928?0:code_sample(i-48))/40000.f;
    HL_CHECK(!verify_code(track,128+148*960+48,130));
    HL_CHECK(fabs(correlation(track+128+118080,118080,960)-.85588)<.00001);
    HL_CHECK(fabs(correlation(track+128+138240,138240,960)+.16430)<.00001);
    HL_CHECK(fit_offset(track,CHECK_LEN,128+119040,119040,960,&best)==48&&best>.99999);
    puts("PASS A043 48 frame insertion fingerprint");
    puts("PASS local offsets +/- and silence; global verdict remains strict");
    puts("PASS synthetic 109 aligned flags, position gap/overlap, timestamp, code insertion/deletion");
}
int main(void){
    timing();
    for(mask=0;mask<512;mask+=2){
        int steam=(mask&16)&&!!(mask&64)!=!!(mask&256);
        int cable=(mask&8)&&(mask&128);
        HL_CHECK(choose("auto")== (steam?4:cable?3:0));
        HL_CHECK(choose("steam")== (steam?4:0));
        HL_CHECK(choose("cable")== (cable?3:0));
    }
    mask=254;calls=0;deny=4;
    HL_CHECK(choose("auto")==3 && calls==2 && !choose("steam"));deny=0;
    names[4]="Localized (2- Steam Streaming Microphone)";
    HL_CHECK(choose("auto")==4);mask^=64;HL_CHECK(choose("auto")==3 && !choose("steam"));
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
        HL_CHECK(!assess(track,CHECK_LEN));
    }
    init_fifo(&q,24);
    int16_t dc[4800];float out[960];
    for(int i=0;i<4800;i++)dc[i]=30000;
    push(&q,dc,1440);
    for(int i=0;i<3;i++)pull(&q,out,480);
    pull(&q,out,480);
    HL_CHECK(q.silence==480 && out[0]>.89 && out[192]==0);
    push(&q,dc,1440);pull(&q,out,480);HL_CHECK(out[0]<.02 && out[192]>.9);
    for(int i=0;i<40;i++)push(&q,dc,2400);
    HL_CHECK(q.skips && q.size<=CAP);
    puts("PASS eight bit-exact FIFO paths, five bad-signal rejections, underrun fade, re-prime, bounded overflow");
}
