// SPDX-License-Identifier: Apache-2.0
// Virtual clock. Each trial has 10 ms input blocks, independent render periods.
#include "check.h"
#include "skew.h"
static void trial(int ms,int period,int ppm,int seconds){
    struct skew k={0};
    struct fifo q;
    init_fifo(&q,ms);
    HL_CHECK(skew_open(&k));
    int16_t x[960]={0};float y[960];
    int64_t seq=0;
    unsigned low=CAP,hi=0;
    int ticks=seconds*HL_PCMHZ/period;
    for(int i=0;i<ticks;i++){
        while(seq*1000000*480<=(int64_t)i*(1000000+ppm)*period){
            const int16_t *p=x;
            int n=regulate(&k,&p,480,skew_error(&q,480),q.primed);
            HL_CHECK(n>0);
            push(&q,p,(unsigned)n);seq++;
        }
        pull(&q,y,period);
        if(i>2000){
            if(low>q.size)low=q.size;
            if(hi<q.size)hi=q.size;
        }
    }
    printf("A043 queue=%d period=%d ppm=%d sec=%d post_pull=[%u,%u] net=%lld padding=%llu skips=%llu\n",
        ms,period,ppm,seconds,low,hi,(long long)k.net,(unsigned long long)q.silence,(unsigned long long)q.skips);
    HL_CHECK(!q.silence&&!q.skips);
    HL_CHECK(ppm?k.net*ppm<0:!k.net);
    swr_free(&k.s);
}
int main(void){
    int levels[]={20,23,26,50},ppm[]={-500,-100,0,100,500};
    for(int m=0;m<4;m++)for(int p=240;p<=480;p+=240)for(int i=0;i<5;i++)
        trial(levels[m],p,ppm[i],levels[m]==23&&p==480?1800:240);
    puts("PASS A043 40 drift schedules including five simulated 30 minute trials");
}
