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
// Approximate speech/background contrast, not an absolute SNR estimate.
// Use the lower decile, ignoring digital silence and undersampled history.
static float voice_strength(const struct voice_detector *d,double power,int speech){
    if(!speech||d->valid<HL_V_MINIMUMHISTORY)return 1;
    double low[HL_V_HISTORYBLOCKS/10+1];
    unsigned kept=0,seen=0,cap=sizeof(low)/sizeof(low[0]);
    for(unsigned i=0;i<d->valid;i++){
        double a=d->energy[i];if(a<1)continue;
        seen++;
        unsigned k=kept;
        while(k&&a<low[k-1]){if(k<cap)low[k]=low[k-1];k--;}
        if(k<cap)low[k]=a;
        if(kept<cap)kept++;
    }
    if(seen<HL_V_MINIMUMHISTORY)return 1;
    double contrast=10*log10(fmax(1,power/low[(seen-1)/10]));
    return fmin(1,fmax(HL_V_MINIMUMWETPERCENT*.01,
        (HL_V_CLEANCONTRASTDB-contrast)/(HL_V_CLEANCONTRASTDB-HL_V_NOISYCONTRASTDB)));
}
static float voice_auto(float db,double rms,int trim,int speech,double ceiling){
    // No upward learning from quiet, stationary or unvoiced input.
    double target=speech&&rms>.00035?
        fmin(fmin(ceiling,HL_V_BOOSTDB),fmax(-HL_V_CUTDB,-HL_V_TARGETBELOWFULLDB-20*log10(rms)-trim)):0;
    double ms=!speech?HL_V_RELEASEMS:target<db?HL_V_ATTACKMS:HL_V_BOOSTMS;
    double next=db+(target-db)*(1-exp(-HL_V_BLOCKMS/ms));
    return fabs(next)<.001?0:(float)next;
}
// Track the residual *after* denoising. Never count a brief VAD dropout
// as room tone or let an unvoiced syllable teach the boost controller.
struct voice_level { double floorPower,envelope; };
static float voice_level_gain(struct voice_level *level,float db,double rms,int trim,int speech,float probability){
    if(!speech && probability<.2f){
        double a=1-exp(-1.*HL_V_BLOCKMS/HL_V_BACKGROUNDMS);
        level->floorPower+=(rms*rms-level->floorPower)*a;
    }
    // Follow loud vowels immediately, release between syllables more slowly.
    level->envelope=fmax(rms,level->envelope*exp(-1.*HL_V_BLOCKMS/HL_V_SYLLABLEMS));
    double ceiling=fmax(0,-HL_V_BACKGROUNDBELOWFULLDB-10*log10(fmax(1e-12,level->floorPower))-trim);
    return voice_auto(db,rms>.00035?level->envelope:0,trim,speech,ceiling);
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
