// SPDX-License-Identifier: Apache-2.0
#pragma once
#include "compensation.h"
static int level(IAudioEndpointVolume *v,float *db,BOOL *mute){
    return v && SUCCEEDED(v->lpVtbl->GetMasterVolumeLevel(v,db)) && isfinite(*db)
        && SUCCEEDED(v->lpVtbl->GetMute(v,mute));
}
static void refresh_level(struct stream *s,int first){
    float a=0,b=0;BOOL x=0,y=0;
    int known=level(s->volume[0],&a,&x)&&level(s->volume[1],&b,&y);
    int muted=x||y;
    if(!first && known==s->known && muted==s->muted && a==s->db[0] && b==s->db[1])return;
    // Do not silently go back to unity if an endpoint disappears.
    if(known)s->trim=s->raw?0:correction(a,b);
    else if(first)s->trim=s->raw?0:-30;
    float scale=powf(10.f,s->trim/20);
    LONG bits;memcpy(&bits,&scale,sizeof(scale));
    InterlockedExchange(&s->scaleBits,bits);
    if(first)s->gain=scale;
    s->known=known;s->muted=muted;s->db[0]=a;s->db[1]=b;
    hl_line("HLGAIN %d %.2f %.2f %.2f %d\n",known,a,b,s->trim,muted);fflush(stdout);
    if(s->e->check && (!first||!known||muted))s->invalid=1;
}
static void bind_levels(struct stream *s){
    s->raw=s->e->check && getenv("HL_RAW_CHECK") && !strcmp(getenv("HL_RAW_CHECK"),"1");
    IMMDevice *dev[]={s->sink,s->source};
    for(int i=0;i<2;i++)
        IMMDevice_Activate(dev[i],&IID_IAudioEndpointVolume,CLSCTX_ALL,NULL,(void**)&s->volume[i]);
    refresh_level(s,1);
}
static void drop_levels(struct stream *s){
    for(int i=0;i<2;i++)if(s->volume[i]){
        s->volume[i]->lpVtbl->Release(s->volume[i]);s->volume[i]=NULL;
    }
}
