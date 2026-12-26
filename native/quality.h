// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <math.h>
#include <stdio.h>
#include <stdint.h>
#include "clock.inc"
#define TAU 6.283185307179586
#define TONE_LEN (HL_PCMHZ*2)
#define CHECK_LEN (HL_PCMHZ*4)
static void reference(int16_t *x,unsigned offset,unsigned n){
    for(unsigned i=0;i<n;i++){
        int k=(int)(offset+i)-HL_PCMHZ/2;
        int16_t y=(k>=0 && k<TONE_LEN)?(int16_t)lround(4096*sin(TAU*HL_CHECKHZ*k/HL_PCMHZ)):0;
        x[2*i]=x[2*i+1]=y;
    }
}
// Locate a gated reference burst. Fit quadrature components on the interior.
// The fixed threshold is intentional: a muted or highly attenuated path fails.
static int assess(const float *x,unsigned frames){
    unsigned begin=frames,end=0,clips=0;
    for(unsigned i=0;i<frames;i++){
        if(!isfinite(x[i]))return 0;
        if(fabs(x[i])>.02){if(begin==frames)begin=i;end=i;}
        if(fabs(x[i])>=.9999)clips++;
    }
    if(end<=begin+HL_PCMHZ){puts("FAIL no usable return signal");return 0;}
    unsigned first=begin+HL_PCMHZ/20,last=end-HL_PCMHZ/20;
    double a=0,b=0,power=0,peak=0;
    unsigned crossings=0,quiet=0,gap=0,jumps=0;
    for(unsigned i=first;i<last;i++){
        double v=x[i],angle=TAU*HL_CHECKHZ*(i-first)/HL_PCMHZ;
        a+=v*sin(angle);b+=v*cos(angle);power+=v*v;
        if(fabs(v)>peak)peak=fabs(v);
        crossings+=(x[i-1]<=0 && v>0);
        quiet=fabs(v)<.002?quiet+1:0;if(quiet>gap)gap=quiet;
    }
    if(power<=0)return 0;
    double n=last-first,hz=crossings*HL_PCMHZ/n;
    double residual=0;
    for(unsigned i=first;i<last;i++){
        double angle=TAU*HL_CHECKHZ*(i-first)/HL_PCMHZ;
        double d=x[i]-2*(a*sin(angle)+b*cos(angle))/n;
        residual+=d*d;
        jumps+=fabs(x[i]-x[i-1])>peak*.35;
    }
    double error=sqrt(residual/power);
    int ok=fabs(hz-HL_CHECKHZ)<2 && fabs((double)(end-begin)-TONE_LEN)<HL_PCMHZ*.025 &&
           gap<HL_PCMHZ/500 && !clips && !jumps && error<.05;
    printf("%s Hz=%.3f burst_ms=%.2f peak=%.4f residual_pct=%.3f gap_frames=%u jumps=%u clips=%u\n",
        ok?"PASS":"FAIL",hz,(end-begin)*1000./HL_PCMHZ,peak,error*100,gap,jumps,clips);
    return ok;
}
