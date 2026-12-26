// SPDX-License-Identifier: Apache-2.0
// Resolve a unique render/capture pair. Never use the default for a virtual route.
#pragma once
#include <string.h>
#include <stdio.h>
#include <SDL3/SDL_audio.h>
#include <SDL3/SDL_timer.h>
struct hl_backend { const char *id, *render, *capture; int suffix; };
static const struct hl_backend hl_backends[] = {
#include "backends.inc"
};
struct hl_pair {
    const struct hl_backend *backend;
    SDL_AudioDeviceID playback, recording;
};
static int hl_matches(const char *name, const char *expected, int suffix) {
    if (!name) return 0;
    if (!strcmp(name,expected)) return 1;
    size_t n=strlen(name), m=strlen(expected);
    if (!suffix || n<=m+3 || name[n-1]!=')' || memcmp(name+n-m-1,expected,m)) return 0;
    // Localized role label, optionally followed by a Windows device ordinal.
    const char *end=name+n-m-1, *p=strrchr(name,'(');
    if (!p || p==name || p[-1]!=' ' || p>=end) return 0;
    ++p;
    if (p==end) return 1;
    const char *start=p;
    while (p<end && *p>='0' && *p<='9') ++p;
    return p>start && end-p==2 && p[0]=='-' && p[1]==' ';
}
static SDL_AudioDeviceID hl_endpoint(int input, const char *expected, int suffix) {
    int count=0;
    SDL_AudioDeviceID *ids=input?SDL_GetAudioRecordingDevices(&count):SDL_GetAudioPlaybackDevices(&count);
    SDL_AudioDeviceID found=0;
    for(int i=0;ids && i<count;i++) {
        if(hl_matches(SDL_GetAudioDeviceName(ids[i]),expected,suffix)) {
            if(found){found=0;break;}
            found=ids[i];
        }
    }
    SDL_free(ids);
    return found;
}
static struct hl_pair hl_find(const struct hl_backend *b) {
    return (struct hl_pair){b,hl_endpoint(0,b->render,b->suffix),hl_endpoint(1,b->capture,b->suffix)};
}
static int hl_live(struct hl_pair p) {
    struct hl_pair now=hl_find(p.backend);
    return p.playback && p.recording && p.playback==now.playback && p.recording==now.recording;
}
typedef int (*hl_try_fn)(struct hl_pair,void *);
static struct hl_pair hl_select(const char *mode,hl_try_fn open,void *ctx) {
    for(size_t i=0;i<sizeof(hl_backends)/sizeof(*hl_backends);i++){
        const struct hl_backend *b=&hl_backends[i];
        if(strcmp(mode,"auto") && strcmp(mode,b->id)) continue;
        struct hl_pair p=hl_find(b);
        if(p.playback && p.recording && open(p,ctx))return p;
    }
    return (struct hl_pair){0};
}
static void hl_probe(void) {
    for(size_t i=0;i<sizeof(hl_backends)/sizeof(*hl_backends);i++){
        struct hl_pair p=hl_find(&hl_backends[i]);
        SDL_AudioSpec a={0},b={0};
        if(p.playback)SDL_GetAudioDeviceFormat(p.playback,&a,NULL);
        if(p.recording)SDL_GetAudioDeviceFormat(p.recording,&b,NULL);
        printf("HLPAIR %s %d %d %d %d %d %d\n",p.backend->id,!!p.playback,!!p.recording,
               a.freq,a.channels,b.freq,b.channels);
    }
}
