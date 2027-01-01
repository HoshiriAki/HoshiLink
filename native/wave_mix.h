#pragma once
#include "mic_ring.h"
static inline void feed_mix(struct hl_packet *p,const float *pair){
    for(unsigned i=0;i<HL_QUANTUM;i++){
        float a=(pair[2*i]+pair[2*i+1])*16384.f;
        p->pcm[i]=(short)(a>32767?32767:a< -32768?-32768:a);
    }
}
