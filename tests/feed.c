#include <assert.h>
#include <stdio.h>
#include "mic_ring.h"
int main(void){
    struct hl_ring r={0};
    struct hl_packet p={HL_ABI,HL_QUANTUM,{0}};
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
    puts("PASS W12 30 simulated minutes, malformed ABI, overflow, idle expiry and disconnect");
}
