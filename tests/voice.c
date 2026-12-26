#include "voice.h"
#include <assert.h>
#include <stdio.h>
static void stationary_noise(void){
    struct voice adaptive={0},reference={0};
    unsigned seed=1;
    int16_t input[960],a[960],b[960];
    for(unsigned i=0;i<1200;i++){
        for(int j=0;j<960;j++){
            seed=seed*1664525u+1013904223u;
            input[j]=(int16_t)(seed>>16)/100;
        }
        assert(voice_block(&adaptive,input,480,a,12+256+512)==480);
        assert(voice_block(&reference,input,480,b,12+256)==480);
        assert(adaptive.automatic==0&&!memcmp(a,b,sizeof(a)));
    }
    voice_free(&adaptive);voice_free(&reference);
    puts("PASS 12 seconds of stationary noise, AGC + RNNoise equals RNNoise alone");
}
int main(void){
    stationary_noise();
    struct voice v={0};int16_t a[960],b[960];
    for(int i=0;i<960;i++)a[i]=i%2?32767:-32768;
    assert(voice_block(&v,a,480,b,12)==480&&!memcmp(a,b,sizeof(a)));
    assert(voice_block(&v,a,480,b,54)==480&&v.limited==480&&b[959]<=32200);
    voice_free(&v);
    for(int i=0;i<960;i++)a[i]=i%2?100:-100;
    assert(voice_block(&v,a,480,b,32)==480&&b[959]==1000);
    for(int i=0;i<200;i++)voice_block(&v,a,480,b,12+512);
    assert(v.automatic>20&&v.automatic<=30);
    for(int i=0;i<30;i++){
        assert(!voice_block(&v,a,128,b,268));
        assert(voice_block(&v,a+256,352,b,268)==480);
    }
    assert(voice_block(&v,a,480,b,12)==480&&!memcmp(a,b,sizeof(a)));
    voice_free(&v);
    v.noise=1;
    for(int i=0;i<200;i++){memcpy(b,a,sizeof(a));voice_gain(&v,b,480,0,1);}
    assert(v.automatic==0);
    v.speech=.9f;
    for(int i=0;i<200;i++){memcpy(b,a,sizeof(a));voice_gain(&v,b,480,0,1);}
    assert(v.automatic>15&&v.automatic<=18);
    v.speech=.1f;
    for(int i=0;i<100;i++){memcpy(b,a,sizeof(a));voice_gain(&v,b,480,0,1);}
    assert(v.automatic<.02f);
    puts("PASS VAD quiet floor, speech boost cap, post-speech decay");
    puts("PASS bypass, +20 dB, linked limiter, adaptive gain, stereo RNNoise, split frames");
}
