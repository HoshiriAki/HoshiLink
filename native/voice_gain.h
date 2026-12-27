// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <math.h>
#include "voice.inc"

// Evidence is measured on dry audio even when only automatic gain is enabled.
struct voice_detector {
    double energy[HL_V_HISTORYBLOCKS];
    unsigned valid,cursor,run;
};
static int voice_activity(struct voice_detector *d,double power,float probability){
    unsigned quieter=0;
    for(unsigned i=0;i<d->valid;i++)quieter+=HL_V_CONTRASTPOWER*d->energy[i]<power;
    int speech=d->valid>=HL_V_MINIMUMHISTORY && quieter*10>=d->valid &&
        power>16*16 && probability*100>=HL_V_PROBABILITYPERCENT;
    d->energy[d->cursor]=power;
    d->cursor=(d->cursor+1)%HL_V_HISTORYBLOCKS;
    if(d->valid<HL_V_HISTORYBLOCKS)d->valid++;
    if(!speech)d->run=0;
    else if(d->run<HL_V_SPEECHBLOCKS)d->run++;
    return d->run>=HL_V_SPEECHBLOCKS;
}
static float voice_auto(float db,double rms,int trim,int speech){
    // No upward learning from quiet, stationary or unvoiced input.
    double target=speech&&rms>.00035?
        fmin(HL_V_BOOSTDB,fmax(-HL_V_CUTDB,-HL_V_TARGETBELOWFULLDB-20*log10(rms)-trim)):0;
    double ms=!speech?HL_V_RELEASEMS:target<db?HL_V_ATTACKMS:HL_V_BOOSTMS;
    double next=db+(target-db)*(1-exp(-HL_V_BLOCKMS/ms));
    return fabs(next)<.001?0:(float)next;
}
static unsigned voice_output(const float *pcm,int16_t *out,unsigned n,float from,float to,int protect){
    unsigned limited=0;
    for(unsigned i=0;i<n;i++){
        float g=from+(to-from)*(i+1)/n;
        float l=pcm[2*i]*g,r=pcm[2*i+1]*g;
        float peak=fmaxf(fabsf(l),fabsf(r));
        if(protect&&peak>HL_V_KNEE){
            float k=(HL_V_KNEE+HL_V_HEADROOM*tanhf((peak-HL_V_KNEE)/HL_V_HEADROOM))/peak;
            l*=k;r*=k;limited++;
        }
        out[2*i]=(int16_t)lroundf(fminf(32767,fmaxf(-32768,l)));
        out[2*i+1]=(int16_t)lroundf(fminf(32767,fmaxf(-32768,r)));
    }
    return limited;
}
