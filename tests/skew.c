// SPDX-License-Identifier: Apache-2.0
#include "check.h"
#include "skew.h"
#include <math.h>
int main(void){
    for(int sign=-1;sign<=1;sign++){
        struct skew k={0};HL_CHECK(skew_open(&k));
        int16_t x[960];double power=0;
        for(int i=0;i<1500;i++){
            for(int j=0;j<480;j++)x[j*2]=x[j*2+1]=(int16_t)(4000*sin(.13*(i*480+j)));
            const int16_t *p=x;
            int n=regulate(&k,&p,480,sign*1100,1);
            HL_CHECK(n>420&&n<=490);
            if(!sign||i<59)HL_CHECK(n==480&&p==x);
            for(int j=0;j<n;j++){
                HL_CHECK(p[2*j]==p[2*j+1]);
                power+=(double)p[j*2]*p[j*2];
            }
        }
        HL_CHECK(sign?sign*k.net< -800:k.net==0);
        HL_CHECK(fabs(power/720000/8000000-1)<.01);
        printf("PASS A043 swr bias=%d net=%lld delta=%d\n",sign,(long long)k.net,k.delta);
        swr_free(&k.s);
    }
}
