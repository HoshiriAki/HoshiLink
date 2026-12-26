// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <math.h>
#include <stdint.h>
#include <string.h>
#include "rnnoise.h"
#define VOICE_N 480
struct voice {
    DenoiseState *model[2];
    float in[2][VOICE_N],automatic,gain;
    int filled,noise,speech_hold;
    float speech,energy[80];
    unsigned cursor,valid;
    unsigned limited;
};
static void voice_free(struct voice *v){
    for(int c=0;c<2;c++)if(v->model[c])rnnoise_destroy(v->model[c]);
    memset(v,0,sizeof(*v));
}
static void voice_gain(struct voice *v,int16_t *out,unsigned frames,int db,int auto_gain){
    double power=0;
    for(unsigned i=0;i<2*frames;i++)power+=(double)out[i]*out[i];
    double rms=sqrt(power/(2*frames))/32768.;
    if(!auto_gain)v->automatic=0;
    else if(v->noise && (v->speech<.55f || rms<=.00035)){
        // Allow unvoiced consonants, but never learn positive gain from the tail.
        if(v->speech_hold>0)v->speech_hold--;
        else if(v->automatic>0)v->automatic*=expf(-(float)frames/(48000.f*.12f));
    }else if(rms>.00035){
        if(v->noise)v->speech_hold=12;
        double target=fmin(v->noise?18:30,fmax(-18,-20-20*log10(rms)-db));
        double seconds=target<v->automatic?.045:(v->noise?.18:.55);
        v->automatic+=(target-v->automatic)*(1-exp(-(double)frames/(48000.*seconds)));
    }
    float target=(float)pow(10.,fmin(42,db+v->automatic)/20.);
    if(!v->gain)v->gain=target;
    for(unsigned i=0;i<frames;i++){
        float g=v->gain+(target-v->gain)*(i+1)/frames;
        float a=g*out[2*i],b=g*out[2*i+1],p=fmaxf(fabsf(a),fabsf(b));
        if(p>28000){
            float k=(28000+4200*tanhf((p-28000)/4200))/p;
            a*=k;b*=k;v->limited++;
        }
        out[2*i]=(int16_t)lroundf(a);out[2*i+1]=(int16_t)lroundf(b);
    }
    v->gain=target;
}
static int voice_block(struct voice *v,const int16_t *src,unsigned n,int16_t *out,int control){
    int db=(control&255)-12,noise=!!(control&256),agc=!!(control&512);
    if(db< -12||db>42)return -1;
    if(noise!=v->noise){
        voice_free(v);
        if(noise){
            for(int c=0;c<2;c++)if(!(v->model[c]=rnnoise_create())){voice_free(v);return -1;}
            v->noise=1;
        }
    }
    if(!noise){
        memcpy(out,src,n*4);
        if(db||agc)voice_gain(v,out,n,db,agc);
        else{v->gain=1;v->automatic=0;}
        return n;
    }
    for(unsigned i=0;i<n;i++){
        for(int c=0;c<2;c++)v->in[c][v->filled]=src[2*i+c];
        v->filled++;
    }
    if(v->filled<VOICE_N)return 0;
    // Independent evidence of speech modulation before the denoiser.
    // Stationary noise may trigger high VAD even when RNNoise is attenuating.
    double power=0;
    for(int c=0;c<2;c++)for(int i=0;i<VOICE_N;i++)
        power+=(double)v->in[c][i]*v->in[c][i];
    v->energy[v->cursor++]=power;
    if(v->cursor==80)v->cursor=0;
    if(v->valid<80)v->valid++;
    unsigned quieter=0;
    for(unsigned i=0;i<v->valid;i++)quieter+=4*v->energy[i]<power;
    v->speech=0;
    for(int c=0;c<2;c++){
        float filtered[VOICE_N];
        v->speech=fmaxf(v->speech,rnnoise_process_frame(v->model[c],filtered,v->in[c]));
        for(int j=0;j<VOICE_N;j++)out[2*j+c]=(int16_t)lroundf(fmaxf(-32768,fminf(32767,filtered[j])));
    }
    if(v->valid<5 || quieter*10<v->valid || power<2*VOICE_N*16*16)v->speech=0;
    v->filled=0;
    voice_gain(v,out,VOICE_N,db,agc);
    return VOICE_N;
}
