// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <math.h>
#include "clock.inc"
#include "cable.h"
static int downlink_allowed(const char *name){
    if(!name||!*name)return 0;
    for(unsigned i=0;i<sizeof(hl_backends)/sizeof(*hl_backends);i++){
        const struct hl_backend *b=&hl_backends[i];
        if(hl_matches(name,b->render,b->suffix)||strstr(name,b->render))return 0;
    }
    return !strstr(name,"Steam Streaming Microphone")&&!strstr(name,"CABLE Input")&&!strstr(name,"CABLE In 16ch");
}
static float clean_sample(float x){
    return !isfinite(x)?0:x>1?1:x< -1?-1:x;
}
