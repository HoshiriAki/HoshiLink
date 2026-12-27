#include "check.h"
#include <stdio.h>
#include "queue.h"
static struct fifo q;
static int16_t tone[960];
static float block[960];
static void inject(unsigned ms,unsigned frames){
    observe_delivery(&q,ms);
    while(frames){
        unsigned n=frames>480?480:frames;
        push(&q,tone,n);frames-=n;
    }
}
int main(void){
    for(int k=0;k<960;k++)tone[k]=k%2?4000:-4000;
    int buffers[]={24,33,36,60};
    unsigned runs=0;
    for(unsigned b=0;b<4;b++)for(int packet=180;packet<=230;packet+=10)for(int period=5;period<=10;period+=5){
        init_fifo(&q,buffers[b]);
        uint64_t silence=0,skips=0;
        int next=0,last=0;
        for(int i=0;i<24000;i+=period){
            if(i>=next){
                inject(1000+i,(i?i-last:packet)*48);
                last=i;
                const int observed[]={203,204,197,203,193,219,181,199,201,200};
                next+=packet==230?observed[(i/200)%10]:packet;
            }
            pull(&q,block,period*48);
            if(i==1000){silence=q.silence;skips=q.skips;HL_CHECK(q.burst==1);}
            if(i>1000){
                HL_CHECK(q.silence==silence&&q.skips==skips);
                for(int j=0;j<period*96;j++)HL_CHECK(block[j]==tone[j]/32768.f);
            }
        }
        for(int i=24000;i<85000;i+=period){
            inject(1000+i,period*48);pull(&q,block,period*48);
        }
        HL_CHECK(!q.burst&&q.target==buffers[b]*48);
        HL_CHECK(q.silence==silence&&q.skips==skips);
        runs++;
    }
    printf("PASS %u burst schedules 180-220 ms, no further silence or skips after warmup, return to normal\n",runs);
}
