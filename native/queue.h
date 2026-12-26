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
    unsigned normal,burst;
    uint64_t submitted,last_gap;
    int adjust;
    float last[2],from[2];
    uint64_t silence,skips;
};
static void init_fifo(struct fifo *q,unsigned ms){
    memset(q,0,sizeof(*q));
    q->normal=q->target=ms*HL_MS;
}
static void transition(struct fifo *q){
    q->fade=HL_FADEFRAMES;
    memcpy(q->from,q->last,sizeof(q->last));
}
static void discard(struct fifo *q,unsigned n){
    q->head=(q->head+n)%CAP;q->size-=n;q->skips+=n;
    transition(q);
}
// Driven by producer arrival time, independent of Android timestamps and UI polling.
static void observe_delivery(struct fifo *q,uint64_t now){
    if(q->submitted && now-q->submitted>=HL_BURSTGAPMS){
        q->last_gap=now;
        if(q->burst!=1){
            q->target=HL_BURSTMS*HL_MS;
            q->burst=1;q->adjust=0;
            q->primed=0;
            transition(q);
        }
    }else if(q->burst==1&&now-q->last_gap>=HL_BURSTRELEASEMS){
        q->burst=2;
        q->target=q->normal;
    }
    q->submitted=now;
}
static void push(struct fifo *q,const int16_t *src,unsigned n){
    if(n>CAP){q->skips+=n-CAP;src+=2*(n-CAP);n=CAP;}
    if(q->size+n>CAP)discard(q,q->size+n-CAP);
    unsigned at=(q->head+q->size)%CAP,first=n<CAP-at?n:CAP-at;
    memcpy(q->samples+at,src,first*4);
    memcpy(q->samples,src+2*first,(n-first)*4);
    q->size+=n;
    unsigned ceiling=q->burst?2*HL_BURSTMS*HL_MS:q->target+HL_HIGHWATERMS*HL_MS;
    if(q->size>ceiling)discard(q,q->size-q->target);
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
    // After regular delivery resumes, shorten silence first. During speech,
    // consume at most 1% extra using interpolation instead of cutting a syllable.
    if(q->burst==2){
        if(q->size<=q->normal+16*HL_MS)q->burst=0;
        else{
            unsigned extra=q->size-(q->normal>n?q->normal:n);
            unsigned quiet=0;
            while(quiet<extra){
                int16_t *v=q->samples[(q->head+quiet)%CAP];
                if(v[0]>64||v[0]<-64||v[1]>64||v[1]<-64)break;
                quiet++;
            }
            if(quiet>=HL_MS*10){
                q->head=(q->head+quiet)%CAP;q->size-=quiet;
                if(q->size<=q->normal+16*HL_MS)q->burst=0;
            }
            if(q->burst==2&&n>=100&&q->size>=n+n/100+1){
                unsigned consume=n+n/100;
                for(unsigned i=0;i<n;i++){
                    float t=(float)i*consume/n;
                    unsigned at=(q->head+(unsigned)t)%CAP;
                    t-=(unsigned)t;
                    for(int c=0;c<2;c++){
                        float a=q->samples[at][c],b=q->samples[(at+1)%CAP][c];
                        *dst++=q->last[c]=(a+t*(b-a))/32768.f;
                    }
                }
                q->head=(q->head+consume)%CAP;q->size-=consume;
                return;
            }
        }
    }
    // Only correct persistent clock skew. 1 frame per 100 ms at most (208 ppm).
    q->elapsed+=n;
    q->high+=q->size>q->target+HL_MS*16?n:0;
    q->low+=q->size<q->target-HL_MS*6?n:0;
    int step=0;
    if(!q->burst && q->elapsed>=HL_PCMHZ/10){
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
