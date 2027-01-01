// Same user-mode FIFO, skew regulator, mixdown, packet scheduler and ring as W12.
// Times are virtual. These tests do not measure Windows scheduling or acoustic latency.
#include "check.h"
#include "skew.h"
#include "wave_mix.h"
static void trial(unsigned ms,unsigned period,int ppm){
    struct skew k={0};
    struct fifo q;
    struct hl_ring r={0};
    init_fifo(&q,ms);
    HL_CHECK(skew_open(&k));
    unsigned long long seq=0;
    unsigned nonzero=0;
    int16_t x[960],out[480];
    for(unsigned i=0;i<480;i++){x[i*2]=6000;x[i*2+1]=2000;}
    for(unsigned t=0;t<180000;t+=5){
        while(seq*10000000ULL<=(unsigned long long)t*(1000000+ppm)){
            const int16_t *p=x;
            int n=regulate(&k,&p,480,skew_error(&q,480),q.primed);
            HL_CHECK(n>0);push(&q,p,(unsigned)n);seq++;
        }
        if(t&&t%period==0){
            feed_read(&r,out,period*48,t);
            if(t>1000)for(unsigned i=0;i<period*48;i++){
                HL_CHECK(out[i]>=3980&&out[i]<=4020);nonzero++;
            }
        }
        unsigned n=feed_batches(r.count,1);
        while(n--){
            float pair[480];
            struct hl_packet p={.abi=HL_ABI,.frames=HL_QUANTUM};
            pull(&q,pair,HL_QUANTUM);
            feed_mix(&p,pair);
            HL_CHECK(feed_write(&r,&p,t));
        }
    }
    HL_CHECK(nonzero&&!q.silence&&!q.skips&&!r.missing&&!r.dropped);
    HL_CHECK(ppm?k.net*ppm<0:!k.net);
    swr_free(&k.s);
}
int main(void){
    for(int ppm=-500;ppm<=500;ppm+=500)
        for(unsigned period=5;period<=10;period+=5)
            for(unsigned ms=24;ms<=33;ms+=9)trial(ms,period,ppm);
    puts("PASS 12 W12 end-to-end virtual clock schedules, stereo mixdown, drift and WaveRT readback");
}
