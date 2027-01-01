#include <assert.h>
#include <stdio.h>
#include "mic_ring.h"
int main(void){
    struct hl_ring r={0};
    struct hl_packet p={HL_ABI,HL_QUANTUM,0,{0}};
    short out[960];
    for(unsigned t=0;t<360000;t++){
        for(unsigned i=0;i<240;i++)p.pcm[i]=(short)(i+t);
        assert(feed_write(&r,&p,t*5));
        if(t%2){
            feed_read(&r,out,480,t*5);
            for(unsigned i=0;i<480;i++)assert(out[i]==(short)(i%240+t-(i<240)));
        }
    }
    assert(!r.count&&!r.missing&&!r.dropped);
    p.frames=241;assert(!feed_write(&r,&p,0));p.frames=240;p.abi=0;
    assert(!feed_write(&r,&p,0));p.abi=HL_ABI;
    for(int i=0;i<5;i++){p.pcm[0]=(short)i;assert(feed_write(&r,&p,i));}
    assert(r.dropped==240);feed_read(&r,out,480,5);assert(out[0]==1&&out[240]==2);
    feed_read(&r,out,960,35);assert(r.missing==960);
    for(int i=0;i<960;i++)assert(!out[i]);
    assert(feed_write(&r,&p,36));p.frames=0;assert(feed_write(&r,&p,37));assert(!r.count);
    p.release=1;p.frames=1;assert(!feed_write(&r,&p,38));
    p.release=0;p.frames=240;
    for(unsigned period=1;period<=10;period++){
        for(unsigned phase=0;phase<period;phase++){
            struct hl_ring trial={0};
            for(unsigned t=1;t<=10000;t++){
                if(t%5==0){
                    unsigned n=feed_batches(trial.count,1);
                    while(n--)assert(feed_write(&trial,&p,t));
                }
                if(t>=15&&t%period==phase)feed_read(&trial,out,period*48,t);
                assert(trial.count<=720);
            }
            assert(!trial.dropped&&!trial.missing);
        }
    }
    puts("PASS WaveRT 55 reader-clock schedules, 1-10 ms periods");
    puts("PASS W12 30 simulated minutes, malformed ABI, overflow, idle expiry and disconnect");
}
