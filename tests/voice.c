// SPDX-License-Identifier: Apache-2.0
#include "voice.h"
#include "check.h"
#include <stdio.h>
#include <time.h>

static unsigned random16(unsigned *seed){
    *seed=*seed*1664525u+1013904223u;
    return *seed>>16;
}
static void stationary_noise(void){
    struct voice dsp[4]={0};
    for(int k=0;k<4;k++)HL_CHECK(voice_init(&dsp[k]));
    unsigned seed=1;
    double level[4]={0};
    int16_t in[960],out[4][960],last[960];
    for(int i=0;i<1200;i++){
        for(int j=0;j<960;j++)in[j]=(int16_t)random16(&seed)/100;
        for(int k=0;k<4;k++){
            HL_CHECK(voice_block(&dsp[k],in,480,out[k],12+k*256)==(i?480:0));
            if(i>1100)for(int j=0;j<960;j++)level[k]+=(double)out[k][j]*out[k][j];
        }
        if(i){
            HL_CHECK(!memcmp(out[0],last,sizeof(last)));
            HL_CHECK(!memcmp(out[2],out[0],sizeof(last))&&!memcmp(out[1],out[3],sizeof(last)));
            HL_CHECK(!dsp[2].automatic&&!dsp[3].automatic);
        }
        memcpy(last,in,sizeof(last));
    }
    for(int k=0;k<4;k++){
        HL_CHECK(voice_drain(&dsp[k],out[k])==480);
        for(int j=0;j<960;j++)level[k]+=(double)out[k][j]*out[k][j];
        HL_CHECK(!voice_drain(&dsp[k],out[k]));
        voice_free(&dsp[k]);
    }
    printf("PASS stationary 12s last second RMS dBFS dry=%.3f NR=%.3f AGC=%.3f both=%.3f\n",
      10*log10(level[0]/96000/1073741824),10*log10(level[1]/96000/1073741824),
      10*log10(level[2]/96000/1073741824),10*log10(level[3]/96000/1073741824));
}
// Split each block at every possible frame and change the setting mid-block.
// Output must match the unsplit stream with the same latched controls.
static unsigned sequence(unsigned split,int reverse,int16_t *out){
    struct voice v={0};HL_CHECK(voice_init(&v));
    unsigned seed=81,total=0,received=0;
    for(int i=0;i<6;i++){
        int16_t x[960];
        for(int k=0;k<960;k++)x[k]=(int16_t)random16(&seed)/4;
        unsigned n=i==5?137:VOICE_N;
        int ctrl=12+((reverse^(i&1))?256:0);
        unsigned a=n<split?n:split;
        int count=voice_block(&v,x,a,out+total*2,ctrl);
        HL_CHECK(count>=0);total+=count;received+=a;
        if(a<n){
            count=voice_block(&v,x+2*a,n-a,out+2*total,ctrl^256);
            HL_CHECK(count>=0);total+=count;received+=n-a;
        }
        HL_CHECK(total+v.pending+v.filled==received);
    }
    while(v.pending||v.filled)total+=voice_drain(&v,out+2*total);
    HL_CHECK(total==received&&!voice_drain(&v,out));
    voice_free(&v);return total;
}
static void switches(void){
    int16_t expected[6*960],actual[6*960];
    for(int d=0;d<2;d++){
        unsigned n=sequence(480,d,expected);
        for(unsigned k=1;k<=480;k++){
            HL_CHECK(sequence(k,d,actual)==n);
            HL_CHECK(!memcmp(actual,expected,n*4));
        }
    }
    struct voice v={0};HL_CHECK(voice_init(&v));
    HL_CHECK(!voice_block(&v,expected,128,actual,268));
    HL_CHECK(!voice_block(&v,expected+256,352,actual,12));
    HL_CHECK(voice_drain(&v,actual)==480&&!voice_drain(&v,actual));
    HL_CHECK(!voice_block(&v,expected,127,actual,12));
    HL_CHECK(voice_drain(&v,actual)==127);
    voice_free(&v);
    puts("PASS NR switch 128+352=480, 960 split/direction cases byte exact, partial EOF");
}
static void dynamics(void){
    struct voice_detector d={0};
    float gain=0;
    for(int i=0;i<100;i++)HL_CHECK(!voice_activity(&d,8000,1));
    for(int i=0;i<200;i++){
        int active=voice_activity(&d,i%5?100000:8000,.92f);
        gain=voice_auto(gain,.008,0,active,HL_V_BOOSTDB);
    }
    HL_CHECK(gain>1&&gain<=HL_V_BOOSTDB);
    for(int i=0;i<100;i++)gain=voice_auto(gain,.001,0,voice_activity(&d,8000,.01f),HL_V_BOOSTDB);
    HL_CHECK(gain<.01);
    for(int i=0;i<200;i++)gain=voice_auto(gain,.004,0,1,HL_V_BOOSTDB);
    HL_CHECK(gain>15&&gain<=HL_V_BOOSTDB);
    for(int i=0;i<100;i++)gain=voice_auto(gain,.9,0,1,HL_V_BOOSTDB);
    HL_CHECK(gain>=-HL_V_CUTDB&&gain<-16);
    puts("PASS activity gate, speech boost, tail release and loud speech attenuation");
}
static void levels(void){
    struct voice v={0};HL_CHECK(voice_init(&v));
    int16_t x[960],y[960];
    for(int i=0;i<960;i++)x[i]=i%2?32767:-32768;
    HL_CHECK(!voice_block(&v,x,480,y,12));
    HL_CHECK(voice_block(&v,x,480,y,54)==480&&!memcmp(x,y,sizeof(x)));
    HL_CHECK(voice_drain(&v,y)==480&&v.limited==480&&y[959]<=32200&&y[958]>=-32200);
    voice_free(&v);HL_CHECK(voice_init(&v));
    for(int i=0;i<960;i++)x[i]=i%2?100:-100;
    HL_CHECK(!voice_block(&v,x,480,y,32));
    HL_CHECK(voice_block(&v,x,480,y,12)==480&&y[959]==1000);
    HL_CHECK(voice_block(&v,x,480,y,12)==480&&y[959]==100);
    HL_CHECK(voice_drain(&v,y)==480&&!memcmp(x,y,sizeof(x)));
    HL_CHECK(voice_queue_ms(33)==23&&voice_queue_ms(24)==20);
    voice_free(&v);
    puts("PASS bypass, +20 dB, linked limiter, ramp to unity, queue credit");
}
static void modulated(void){
 struct voice v={0};HL_CHECK(voice_init(&v));float max=0;int16_t x[960],out[960];
 for(int k=0;k<450;k++){
   for(int i=0;i<480;i++){
     double t=(480*k+i)/48000.,phase=6.283185307*(135*t+2*sin(5*t));
     double s=0;
     for(int j=1;j<28;j++)s+=sin(phase*j)/j;
     double envelope=.55+.44*sin(24*t);
     x[i*2]=x[i*2+1]=(k<50||k>=350)?0:(int)(800*s*envelope);
   }
   HL_CHECK(voice_block(&v,x,480,out,524)==(k?480:0));
   if(v.automatic>max)max=v.automatic;
 }
 HL_CHECK(max>1&&max<=HL_V_BOOSTDB&&v.automatic<.01);
 printf("PASS modulated harmonic fixture peak auto=%.2f dB, silence tail=%.3f dB\n",max,v.automatic);
 voice_free(&v);
}

#ifdef _WIN32
#include <windows.h>
static double micros(void){
    LARGE_INTEGER f,t;QueryPerformanceFrequency(&f);QueryPerformanceCounter(&t);
    return t.QuadPart*1.e6/f.QuadPart;
}
#else
static double micros(void){return 1.e6*clock()/CLOCKS_PER_SEC;}
#endif
static int compare_time(const void *a,const void *b){
    double x=*(const double*)a,y=*(const double*)b;
    return (x>y)-(x<y);
}
static void alignment(void){
    static int16_t x[2*48000],y[2*48000];
    struct voice v={0};HL_CHECK(voice_init(&v));
    unsigned seed=55;
    for(int i=0;i<96000;i++)x[i]=(int16_t)random16(&seed)/5;
    int n=0;
    for(int i=0;i<100;i++)n+=voice_block(&v,x+960*i,480,y+2*n,268);
    n+=voice_drain(&v,y+2*n);HL_CHECK(n==48000);
    double best=-2;int lag=0;
    for(int k=-540;k<=540;k++){
        double p=0,q=0,r=0;
        for(int j=4800;j<46000;j+=4){
            double a=x[j*2],b=y[(j+k)*2];p+=a*b;q+=a*a;r+=b*b;
        }
        double corr=p/sqrt(q*r);
        if(corr>best){best=corr;lag=k;}
    }
    HL_CHECK(lag==0&&best>.5);
    printf("PASS aligned wet output lag=%d corr=%.4f, one pending hop\n",lag,best);
    voice_free(&v);
    HL_CHECK(voice_init(&v));
    double t[1000];int16_t out[960];
    for(int i=0;i<1001;i++){
        double start=micros();
        int frames=voice_block(&v,x+(i%100)*960,480,out,780);
        if(i)t[i-1]=micros()-start;
        HL_CHECK(frames==(i?480:0));
    }
    qsort(t,1000,sizeof(*t),compare_time);
    printf("A04 DSP 1000 stereo hops NR+AGC microseconds p50=%.1f p95=%.1f p99=%.1f max=%.1f\n",t[499],t[949],t[989],t[999]);
    voice_free(&v);
}
#include "compensation.h"
static void calibration(void){
    HL_CHECK(correction(0,30)==-30&&correction(-6,30)==-24&&correction(-20,10)==0);
    float signal[960],g=1,k=powf(10,-30.f/20);
    for(int j=0;j<960;j++)signal[j]=j%2?-.125f:.125f;
    compensate(signal,480,&g,k);
    for(int j=0;j<960;j++)HL_CHECK(fabsf(signal[j]*31.6227766f-(j%2?-.125f:.125f))<.00001f);
    compensate(signal,480,&g,1);
    HL_CHECK(g>.9999f&&g<=1);
    struct voice_detector d={0};
    for(int i=0;i<80;i++)voice_activity(&d,10000,0);
    HL_CHECK(fabs(voice_strength(&d,10000000,1)-.65)<1e-5&&voice_strength(&d,20000,1)==1&&voice_strength(&d,10000000,0)==1);
    struct voice v={0};HL_CHECK(voice_init(&v));
    int16_t x[960]={0},y[960];unsigned seed=14,total=0;
    HL_CHECK(voice_block(&v,x,1,y,1036)<0);
    int controls[]={12,268,1292,1804};
    for(int i=0;i<160;i++){
        for(int j=0;j<960;j++)x[j]=(int16_t)random16(&seed)/64;
        HL_CHECK(!voice_block(&v,x,127,y,controls[i%4]));
        int count=voice_block(&v,x+254,353,y,12);
        HL_CHECK(count==(i?480:0));total+=count;
    }
    total+=voice_drain(&v,y);HL_CHECK(total==160*480);voice_free(&v);
    puts("PASS Steam +30 dB synthetic cancellation, negative net untouched, dynamic NR thresholds and 160 mode changes");
}
static void listening(void){
    // Same soft voice against -60 and -44 dBFS residual backgrounds.
    float result[2];
    for(int k=0;k<2;k++){
        struct voice_level state={0};
        float gain=0;
        double bed=pow(10.,(k?-44.:-60.)/20);
        for(int i=0;i<200;i++)gain=voice_level_gain(&state,gain,bed,0,0,.05f);
        HL_CHECK(!gain);
        for(int i=0;i<150;i++)gain=voice_level_gain(&state,gain,.014,0,1,.95f);
        result[k]=gain;
        for(int i=0;i<30;i++)gain=voice_level_gain(&state,gain,bed,0,0,.02f);
        HL_CHECK(gain<.02);
    }
    HL_CHECK(result[0]>7.9 && result[0]<8.1 && !result[1]);
    struct voice_level state={0};
    float gain=0;
    for(int i=0;i<100;i++)gain=voice_level_gain(&state,gain,.1,0,1,.99f);
    for(int i=0;i<3;i++)gain=voice_level_gain(&state,gain,.005,0,1,.99f);
    HL_CHECK(gain<.25f);
    printf("PASS A044 residual -60/-44 dBFS boost %.2f/%.2f dB, 30ms syllable dip %.3f dB, pause recovery <0.02 dB at 300ms\n",result[0],result[1],gain);
}
int main(void){
    listening();
    calibration();
    alignment();modulated();
    stationary_noise();dynamics();levels();switches();
}
