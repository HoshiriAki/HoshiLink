// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <stdint.h>
#include <string.h>
#include "clock.inc"
#define HL_MS (HL_PCMHZ/1000)
#define CAP (HL_QUEUEMS*HL_MS)
// Access serialized by the backend. No allocation, I/O or device lookup on pull.
struct fifo {
    int16_t samples[CAP][2];
    unsigned head,size,target,fade,started,primed,elapsed,low,high;
    int adjust;
    float last[2],from[2];
    uint64_t silence,skips;
};
static void init_fifo(struct fifo *q,unsigned ms){
    memset(q,0,sizeof(*q));
    q->target=ms*HL_MS;
}
static void transition(struct fifo *q){
    q->fade=HL_FADEFRAMES;
    memcpy(q->from,q->last,sizeof(q->last));
}
static void discard(struct fifo *q,unsigned n){
    q->head=(q->head+n)%CAP;q->size-=n;q->skips+=n;
    transition(q);
}
static void push(struct fifo *q,const int16_t *src,unsigned n){
    if(n>CAP){q->skips+=n-CAP;src+=2*(n-CAP);n=CAP;}
    if(q->size+n>CAP)discard(q,q->size+n-CAP);
    unsigned at=(q->head+q->size)%CAP,first=n<CAP-at?n:CAP-at;
    memcpy(q->samples+at,src,first*4);
    memcpy(q->samples,src+2*first,(n-first)*4);
    q->size+=n;
    if(q->size>q->target+HL_HIGHWATERMS*HL_MS)discard(q,q->size-q->target);
}
static void pull(struct fifo *q,float *dst,unsigned n){
    if(!q->primed && q->size>=q->target && q->size>=n){
        q->primed=1;q->elapsed=q->low=q->high=0;
        if(q->started)transition(q);
        q->started=1;
    }
    if(!q->primed || q->size<n){
        if(q->primed){q->primed=0;transition(q);}
        if(q->started)q->silence+=n;
        for(unsigned i=0;i<n;i++){
            float f=q->fade?(float)--q->fade/HL_FADEFRAMES:0;
            for(int c=0;c<2;c++)*dst++=q->last[c]=f*q->from[c];
        }
        return;
    }
    // Only correct persistent clock skew. 1 frame per 100 ms at most (208 ppm).
    q->elapsed+=n;
    q->high+=q->size>q->target+HL_MS*16?n:0;
    q->low+=q->size<q->target-HL_MS*6?n:0;
    int step=0;
    if(q->elapsed>=HL_PCMHZ/10){
        if(q->high*4>q->elapsed*3 && q->size>n)step=1;
        if(q->low*4>q->elapsed*3 && n>1)step=-1;
        q->adjust=step;
        q->elapsed=q->high=q->low=0;
    }
    for(unsigned i=0;i<n;i++){
        unsigned pos=(q->head+i)%CAP;
        unsigned next=step?(pos+CAP+step)%CAP:pos;
        float t=step?(float)(i+1)/n:0;
        float f=q->fade?(float)--q->fade/HL_FADEFRAMES:0;
        for(int c=0;c<2;c++){
            float s=q->samples[pos][c];
            if(step && (i||step>0))s+=t*(q->samples[next][c]-s);
            s*=1.f/32768;
            *dst++=q->last[c]=s+f*(q->from[c]-s);
        }
    }
    unsigned used=(unsigned)((int)n+step);
    q->head=(q->head+used)%CAP;q->size-=used;
}
