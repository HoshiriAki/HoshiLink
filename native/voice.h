// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include "rnnoise.h"
#include "voice_gain.h"
#define VOICE_N HL_V_SAMPLES
#define VOICE_NR 256
#define VOICE_AUTO 512
#define VOICE_BLEND 1024

struct voice {
    DenoiseState *model[2];
    struct voice_detector detector;
    struct voice_level level;
    int16_t input[2*VOICE_N],dry[2*VOICE_N];
    unsigned filled,pending,limited;
    int requested,control,warm,wet;
    float probability,gain,automatic,mix;
};
static void voice_free(struct voice *v){
    for(int c=0;c<2;c++)free(v->model[c]);
    memset(v,0,sizeof(*v));
}
static int voice_init(struct voice *v){
    float zero[VOICE_N]={0},scratch[VOICE_N];
    for(int c=0;c<2;c++){
        v->model[c]=malloc(rnnoise_get_size());
        if(!v->model[c]){voice_free(v);return 0;}
        rnnoise_init(v->model[c]);
        rnnoise_process_frame(v->model[c],scratch,zero);
        rnnoise_init(v->model[c]);
    }
    return 1;
}
// Credit one retained hop towards startup buffering. Preserve two output
// blocks at the smallest target and never reduce burst recovery capacity.
static unsigned voice_queue_ms(unsigned ms){
    return ms>=HL_V_MINQUEUEMS+HL_V_BLOCKMS?ms-HL_V_BLOCKMS:HL_V_MINQUEUEMS;
}
static float voice_infer(struct voice *v,const int16_t *pcm,float *wet){
    float mono[VOICE_N],filtered[VOICE_N],prob=0;
    for(int c=0;c<2;c++){
        for(int i=0;i<VOICE_N;i++)mono[i]=pcm[i*2+c];
        prob=fmaxf(prob,rnnoise_process_frame(v->model[c],filtered,mono));
        if(wet)for(int i=0;i<VOICE_N;i++)wet[i*2+c]=filtered[i];
    }
    return prob;
}
// RNNoise 0.1 synthesizes the previous hop. Both paths must refer to the
// same samples when blending. Keep capture state separate from model state.
static void voice_render(struct voice *v,const int16_t *next,int16_t *out){
    unsigned n=v->pending;
    int trim=(v->control&255)-12,noise=!!(v->control&VOICE_NR),agc=!!(v->control&VOICE_AUTO);
    float work[2*VOICE_N],prob=0;
    if(agc||noise||v->wet){
        if(!v->warm){
            for(int c=0;c<2;c++)rnnoise_init(v->model[c]);
            v->probability=voice_infer(v,v->dry,NULL);
        }
        prob=v->probability;
        v->probability=voice_infer(v,next,work);
        v->warm=1;
    }else v->warm=0;
    double power=0,processed=0;
    for(unsigned i=0;i<2*n;i++)power+=(double)v->dry[i]*v->dry[i];
    int speech=voice_activity(&v->detector,power/(2*n),prob);
    float endMix=noise;
    if(noise&&(v->control&VOICE_BLEND)){
        float desired=voice_strength(&v->detector,power/(2*n),speech);
        // Restore suppression quickly in pauses. Open the dry path gradually.
        float ms=desired>v->mix?HL_V_NOISERETURNMS:HL_V_WETSMOOTHMS;
        float start=v->wet?v->mix:1.f;
        endMix=start+(desired-start)*(1-expf(-1.f*HL_V_BLOCKMS/ms));
    }
    for(unsigned i=0;i<n;i++){
        float mix=v->mix+(endMix-v->mix)*(i+1.f)/n;
        for(int c=0;c<2;c++){
            unsigned k=2*i+c;
            float raw=v->dry[k];

            work[k]=mix==0?raw:raw+mix*(work[k]-raw);
            processed+=(double)work[k]*work[k];
        }
    }
    v->wet=noise;v->mix=endMix;
    if(agc){
        v->automatic=voice_level_gain(&v->level,v->automatic,sqrt(processed/(2*n))/32768,trim,speech,prob);
    }else{
        v->level=(struct voice_level){0};
        v->automatic=0;
    }
    float target=(float)pow(10.,fmin(HL_V_GAINLIMIT,trim+v->automatic)/20.);
    if(!v->gain)v->gain=target;
    v->limited+=voice_output(work,out,n,v->gain,target,trim||agc||v->gain!=1);
    v->gain=target;
}
// One call consumes at most the unused part of the assembler. Settings
// belong to the first sample in a block, including across USB packet splits.
static int voice_block(struct voice *v,const int16_t *src,unsigned n,int16_t *out,int control){
    if(!v->model[0]||!n||n>VOICE_N-v->filled||(control&255)>12+HL_V_GAINLIMIT||(control&~2047)||((control&VOICE_BLEND)&&!(control&VOICE_NR)))return -1;
    if(!v->filled)v->requested=control;
    memcpy(v->input+2*v->filled,src,n*4);
    v->filled+=n;
    if(v->filled<VOICE_N)return 0;
#ifdef HL_ECHO_BLOCK
    HL_ECHO_BLOCK(v->input);
#endif
    unsigned count=v->pending;
    if(count)voice_render(v,v->input,out);
    memcpy(v->dry,v->input,sizeof(v->dry));
    v->control=v->requested;
    v->pending=VOICE_N;v->filled=0;
    return (int)count;
}
// At EOF drain until zero. Padding is lookahead only and never emitted.
static unsigned voice_drain(struct voice *v,int16_t *out){
    unsigned count=v->pending;
    memset(v->input+2*v->filled,0,(VOICE_N-v->filled)*4);
    if(count)voice_render(v,v->input,out);
    if(v->filled){
        memcpy(v->dry,v->input,sizeof(v->dry));
        v->control=v->requested;
    }
    v->pending=v->filled;v->filled=0;
    return !count&&v->pending?voice_drain(v,out):count;
}
