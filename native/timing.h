// SPDX-License-Identifier: Apache-2.0
#pragma once
#include "quality.h"
#include <stdlib.h>
#include <string.h>
struct packet {
    uint64_t pos,qpc,wake;
    unsigned at,n,flag,bad,silent;
};
struct timeline {
    unsigned packets,flags,startup,before,tone,after,marker,silent,invalid,late,jitter,back,forward,aligned;
    uint64_t missing,overlap;
    double max_us,wake_us;
};
static void observe(struct timeline *t,const struct packet *p,const struct packet *prev,unsigned start,unsigned marker){
    t->packets++;
    t->invalid+=p->bad;
    if(!prev){t->startup=p->flag;return;}
    uint64_t expected=prev->pos+prev->n;
    if(p->pos>expected){t->forward++;t->missing+=p->pos-expected;}
    if(p->pos<expected){t->back++;t->overlap+=expected-p->pos;}
    if(p->flag){
        t->flags++;t->aligned+=p->pos==expected;t->silent+=p->silent;
        if(p->at>=marker)t->marker++;
        else if(p->at>=start+TONE_LEN)t->after++;
        else if(p->at+p->n>start)t->tone++;
        else t->before++;
    }
    double us=prev->n*1e6/HL_PCMHZ;
    double wake=((double)p->wake-prev->wake)/10.;
    if(wake>us+HL_JITTERUS)t->late++;
    if(wake>t->wake_us)t->wake_us=wake;
    if(!p->bad&&!prev->bad){
        double err=fabs(((double)p->qpc-prev->qpc)/10.-us);
        if(err>HL_JITTERUS)t->jitter++;
        if(err>t->max_us)t->max_us=err;
    }
}
// A deterministic, low-level sequence of interpolated 6 kHz knots.
// Absolute offsets avoid block repeats. Match after gain normalization.
static int knot(unsigned x){
    uint32_t u=x+1;u^=u>>16;u*=0x7feb352du;u^=u>>15;u*=0x846ca68bu;u^=u>>16;
    return (int)(u>>20)-2048;
}
static int16_t code_sample(unsigned i){
    return (int16_t)((knot(i/8)*(8-(int)(i%8))+knot(i/8+1)*(int)(i%8))/8);
}
static unsigned onset(const float *x,unsigned len){
    for(unsigned i=0;i<len;i++)if(fabs(x[i])>.02)return i;
    return len;
}
static double correlation(const float *x,unsigned offset,unsigned n){
    double a=0,b=0,c=0;
    for(unsigned i=0;i<n;i++){
        double v=code_sample(offset+i);
        a+=v*x[i];b+=v*v;c+=x[i]*x[i];
    }
    return b*c>0?a/sqrt(b*c):0;
}
// Keep the original verdict at a fixed offset. A local fit explains a fault,
// but must never hide insertion, deletion, time stretching or lost samples.
static int fit_offset(const float *x,unsigned len,unsigned at,unsigned ref,unsigned n,double *best){
    int lag=0;*best=-2;
    for(int d=-64;d<=64;d++){
        int64_t pos=(int64_t)at+d;
        if(pos<0||pos+n>len)continue;
        double r=correlation(x+pos,ref,n);
        if(r>*best){*best=r;lag=d;}
    }
    return lag;
}
static int verify_code(const float *x,unsigned len,unsigned approx){
    const unsigned block=HL_PCMHZ/50;
    if(approx<64||approx+HL_PCMHZ/2>=len)return 0;
    double best=-1,worst=1;
    int lag=0;
    for(int d=-64;d<=64;d++){
        double r=correlation(x+approx+d,0,block);
        if(r>best){best=r;lag=d;}
    }
    unsigned at=approx+lag,bad=0,blocks=0,first=0;
    unsigned shifted=0,unresolved=0,runs=0;
    int prev=0;unsigned previousBad=0;
    for(unsigned i=0;at+i+block<=len;i+=block){
        double r=correlation(x+at+i,i,block);
        if(r<worst)worst=r;
        int weak=r<.985;
        double local=r;
        int delta=weak?fit_offset(x,len,at+i,i,block,&local):0;
        if(weak){
            if(!bad)first=i;
            bad++;
            if(local>=.985&&delta)shifted++;else unresolved++;
        }
        if(weak!=previousBad||delta!=prev){
            if(runs++<48)printf("SHIFT frame=%u weak=%d offset=%d fixed=%.5f best=%.5f\n",i,weak,delta,r,local);
        }
        previousBad=weak;prev=delta;
        blocks++;
    }
    printf("DRIFT changes=%u shifted=%u unresolved=%u last_offset=%d\n",runs,shifted,unresolved,prev);
    printf("CODE offset=%d blocks=%u weak=%u first_weak_frame=%u min_corr=%.5f\n",lag,blocks,bad,first,worst);
    return blocks&&!bad;
}
