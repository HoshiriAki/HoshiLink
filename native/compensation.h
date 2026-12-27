// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <math.h>
// Only remove positive net gain. Never undo attenuation chosen by the user.
static float correction(float render,float capture){
    return -fmaxf(0,render+capture);
}
static void compensate(float *pcm,unsigned frames,float *now,float target){
    if(*now==1 && target==1)return;
    for(unsigned i=0;i<frames;i++){
        // Tighten immediately, relax over at least 10 ms.
        *now=fminf(target,*now+1.f/480);
        pcm[2*i]*=*now;pcm[2*i+1]*=*now;
    }
}
