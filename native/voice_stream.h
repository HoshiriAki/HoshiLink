// SPDX-License-Identifier: Apache-2.0
#pragma once
#include "echo.h"
#define HL_ECHO_BLOCK echo_block
#include "voice.h"
static struct voice voice;
static HANDLE voice_map;
static volatile const LONG *voice_control;
static unsigned voice_peak,voice_count;
static double voice_power;
static int voice_open(void){
    const char *key=getenv("HOSHI_VOICE");
    if(!key||!*key)return voice_init(&voice);
    voice_map=OpenFileMappingA(FILE_MAP_READ,FALSE,key);
    if(!voice_map)return 0;
    voice_control=MapViewOfFile(voice_map,FILE_MAP_READ,0,0,getenv("HOSHI_ECHO")&&!strcmp(getenv("HOSHI_ECHO"),"1")?128+EC_RING*4:4);
    if(voice_control&&voice_init(&voice)){echo_open((const void*)voice_control);return 1;}
    if(voice_control)UnmapViewOfFile((void*)voice_control);
    CloseHandle(voice_map);
    voice_control=NULL;voice_map=NULL;
    return 0;
}
static void voice_close(void){
    echo_close();
    if(voice_control)UnmapViewOfFile((const void*)voice_control);
    if(voice_map)CloseHandle(voice_map);
    voice_control=NULL;voice_map=NULL;
    voice_free(&voice);
}
static void voice_finish(int render){
    int16_t out[VOICE_N*2];
    int adjustment;
    unsigned count;
    while((count=voice_drain(&voice,out))!=0)
        if(render&&!hl_submit(out,count,&hl.silence,&hl.skipped,&hl_period,&adjustment))break;
}
static int voice_send(const int16_t *pcm,unsigned frames,int render,int *adjust){
    int control=voice_control?*voice_control:12;
    while(frames){
        unsigned n=VOICE_N-voice.filled;
        if(n>frames)n=frames;
        int16_t out[VOICE_N*2];
        int count=voice_block(&voice,pcm,n,out,control);
        if(count<0)return 0;
        if(count){
            for(int i=0;i<count*2;i++){
                unsigned a=abs((int)out[i]);if(a>voice_peak)voice_peak=a;
                voice_power+=(double)a*a;
            }
            voice_count+=count;
            if(render&&!hl_submit(out,count,&hl.silence,&hl.skipped,&hl_period,adjust))return 0;
        }
        frames-=n;pcm+=2*n;
    }
    if(hl.window>=2400&&voice_count){
        hl_line("HLLEVEL %d %d %u %d\n",hl_db(voice_peak),hl_db(sqrt(voice_power/(voice_count*2))),voice.limited,(int)lround(voice.automatic*10));
        voice_peak=voice_count=0;voice_power=0;
    }
    return 1;
}
