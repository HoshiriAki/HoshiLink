// SPDX-License-Identifier: Apache-2.0
// One audio player per scrcpy process. SDL owns its output callback thread.
#include "cable.h"
#include <stdatomic.h>
static struct hl_pair hl_bound;
static atomic_uint hl_pulls;
static atomic_bool hl_write_failed;
static unsigned hl_previous;
static Uint64 hl_next_check,hl_progress;
static void hl_failed(const char *why) {
    printf("HLERR endpoint %s\n",why);
    fflush(stdout);
}
static int hl_healthy(void) {
    if(!hl_bound.backend)return 1;
    Uint64 now=SDL_GetTicks();
    if(atomic_load(&hl_write_failed))return 0;
    if(now<hl_next_check)return 1;
    hl_next_check=now+500;
    unsigned current=atomic_load(&hl_pulls);
    if(current!=hl_previous){hl_previous=current;hl_progress=now;}
    return now-hl_progress<2000 && hl_live(hl_bound);
}
struct hl_open_ctx {struct sc_audio_player *player; const SDL_AudioSpec *spec;};
static int hl_try_output(struct hl_pair p,void *opaque) {
    struct hl_open_ctx *ctx=opaque;
    struct sc_audio_player *ap=ctx->player;
    ap->stream=SDL_OpenAudioDeviceStream(p.playback,ctx->spec,sc_audio_player_stream_callback,ap);
    if(!ap->stream)return 0;
    ap->device=SDL_GetAudioStreamDevice(ap->stream);
    atomic_store(&hl_pulls,0);
    atomic_store(&hl_write_failed,false);
    hl_previous=0;
    hl_progress=hl_next_check=SDL_GetTicks();
    if(ap->device && SDL_ResumeAudioDevice(ap->device))return 1;
    SDL_DestroyAudioStream(ap->stream);
    ap->stream=NULL;
    return 0;
}
