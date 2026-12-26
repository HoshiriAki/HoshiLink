// Exercise the production chooser, stream open and watchdog without a driver.
#include <assert.h>
#include <stdlib.h>
#include "cable.h"
struct sc_audio_player {SDL_AudioStream *stream;SDL_AudioDeviceID device;};
static void SDLCALL sc_audio_player_stream_callback(void *p,SDL_AudioStream *s,int a,int b) {}
#include "output.h"
static const char *names[]={NULL,"Speakers","CABLE In 16 Ch (VB-Audio Virtual Cable)",
    "CABLE Input (VB-Audio Virtual Cable)","Speakers (Steam Streaming Microphone)",
    "Steam Streaming Speakers","Microphone (Steam Streaming Microphone)",
    "CABLE Output (VB-Audio Virtual Cable)","Steam Streaming Microphone"};
static unsigned mask,deny,calls,fail_resume;
static Uint64 tick;
Uint64 SDL_GetTicks(void){return tick;}
static SDL_AudioDeviceID *table(int *count,int start,int end){
    *count=0;
    SDL_AudioDeviceID *t=calloc(10,sizeof(*t));
    for(int i=start;i<=end;i++)if(mask&(1u<<i))t[(*count)++]=i;
    return t;
}
SDL_AudioDeviceID *SDL_GetAudioPlaybackDevices(int *n){return table(n,1,5);}
SDL_AudioDeviceID *SDL_GetAudioRecordingDevices(int *n){return table(n,6,8);}
const char *SDL_GetAudioDeviceName(SDL_AudioDeviceID id){return names[id];}
void SDL_free(void *p){free(p);}
SDL_AudioStream *SDL_OpenAudioDeviceStream(SDL_AudioDeviceID id,const SDL_AudioSpec *s,SDL_AudioStreamCallback cb,void *user){
    assert(id==3 || id==4);
    calls++;
    return id==deny?NULL:(SDL_AudioStream *)(uintptr_t)id;
}
SDL_AudioDeviceID SDL_GetAudioStreamDevice(SDL_AudioStream *s){return (SDL_AudioDeviceID)(uintptr_t)s;}
bool SDL_ResumeAudioDevice(SDL_AudioDeviceID id){return id!=fail_resume;}
void SDL_DestroyAudioStream(SDL_AudioStream *s){}
bool SDL_GetAudioDeviceFormat(SDL_AudioDeviceID id,SDL_AudioSpec *spec,int *n){return false;}
static struct sc_audio_player player;
static struct hl_open_ctx ctx={&player,NULL};
static unsigned choose(const char *mode){
    hl_bound=hl_select(mode,hl_try_output,&ctx);
    return hl_bound.playback;
}
int main(void){
    for(mask=0;mask<512;mask+=2){
        int steam=(mask&16)&&!!(mask&64)!=!!(mask&256);
        int cable=(mask&8)&&(mask&128);
        assert(choose("auto")== (steam?4:cable?3:0));
        assert(choose("steam")== (steam?4:0));
        assert(choose("cable")== (cable?3:0));
    }
    mask=254;calls=0;deny=4;
    assert(choose("auto")==3 && calls==2);
    assert(!choose("steam"));deny=0;fail_resume=4;
    assert(choose("auto")==3);fail_resume=0;
    names[4]="Localized (2- Steam Streaming Microphone)";
    assert(choose("auto")==4 && hl_healthy());
    tick=501;mask^=64;assert(!hl_healthy());
    assert(choose("auto")==3 && !choose("steam"));
    mask^=64;assert(choose("steam")==4);
    tick+=2100;assert(!hl_healthy());
    assert(choose("auto")==4);
    atomic_fetch_add(&hl_pulls,1);tick+=1600;assert(hl_healthy());
    atomic_store(&hl_write_failed,true);assert(!hl_healthy());
    puts("PASS 768 route cases, localized names, open/resume fallback, loss, stall and write failure");
}
