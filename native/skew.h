// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <libswresample/swresample.h>
#include <libavutil/opt.h>
#include "queue.h"
// Producer only. Preconfigure before opening playback. Bypass until sustained
// bias; after activation retain the filter history even at unity rate.
struct skew {
    SwrContext *s;
    unsigned elapsed,hold;
    int64_t area,net;
    int delta,active;
    int16_t out[2048];
};
static int skew_open(struct skew *k){
    AVChannelLayout layout=AV_CHANNEL_LAYOUT_STEREO;
    return swr_alloc_set_opts2(&k->s,&layout,AV_SAMPLE_FMT_S16,HL_PCMHZ,
        &layout,AV_SAMPLE_FMT_S16,HL_PCMHZ,0,NULL)>=0 &&
        av_opt_set_int(k->s,"flags",SWR_FLAG_RESAMPLE,0)>=0 && swr_init(k->s)>=0;
}
// Compare after push against the first complete 10 ms packet above the
// queue target. Waiting until the final packet leaves no headroom for a slow clock.
static int skew_error(const struct fifo *q,unsigned frames){
    int aim=(int)((q->normal+479)/480)*480;
    if(aim==960)aim+=360;
    return (int)(q->size+frames)-aim;
}
static int regulate(struct skew *k,const int16_t **pcm,unsigned n,int error,int enabled){
    if(n>480||!n)return -1;
    if(!enabled){
        k->area=k->hold=k->elapsed=0;
        if(k->delta&&swr_set_compensation(k->s,0,0)<0)return -1;
        k->delta=0;
    }else{
        k->elapsed+=n;k->area+=(int64_t)n*error;
        if(k->elapsed>=HL_PCMHZ/5){
            int bias=(int)(k->area/k->elapsed);
            int excess=bias>240?bias-240:bias< -240?bias+240:0;
            if(!excess)k->hold=0;
            else if(k->hold<3)k->hold++;
            int aim=k->hold>=3?-excess/6:0;
            // At most 0.2% at severe watermarks. Slew by <=250 ppm/update.
            if(aim>96)aim=96;
            if(aim< -96)aim=-96;
            if(aim>k->delta+12)aim=k->delta+12;
            if(aim<k->delta-12)aim=k->delta-12;
            k->delta=aim;
            if(aim)k->active=1;
            if(k->active&&swr_set_compensation(k->s,aim,HL_PCMHZ)<0)return -1;
            k->area=k->elapsed=0;
        }
    }
    if(!k->active)return (int)n;
    const uint8_t *in=(const uint8_t*)*pcm;
    uint8_t *out=(uint8_t*)k->out;
    int m=swr_convert(k->s,&out,1024,&in,(int)n);
    if(m<=0)return -1;
    *pcm=k->out;k->net+=m-(int)n;
    return m;
}
