from pathlib import Path
import json
cam,mic=json.loads(Path("../contracts/session.json").read_text())["devicePaths"]
p=Path('scrcpy-5.2/app/src')
def edit(f,a,b):
 x=p/f;t=x.read_text();assert t.count(a)==1,(a,t.count(a));x.write_text(t.replace(a,b))
edit("options.h","    bool video_playback;","    bool virtual_camera;\n    bool video_playback;")
edit("cli.c","    OPT_V4L2_SINK,","    OPT_VIRTUAL_CAMERA,\n    OPT_V4L2_SINK,")
edit("cli.c","        .longopt_id = OPT_V4L2_SINK,",'''        .longopt_id = OPT_VIRTUAL_CAMERA,
        .longopt = "virtual-camera",
        .text = "Output to the Windows 11 MF camera (1920x1080, 30 fps).",
    },
    {
        .longopt_id = OPT_V4L2_SINK,''')
edit("cli.c","            case OPT_V4L2_SINK:",'''            case OPT_VIRTUAL_CAMERA:
                opts->virtual_camera = true;
                break;
            case OPT_V4L2_SINK:''')
edit("cli.c","            && !v4l2) {","            && !v4l2 && !opts->virtual_camera) {")
edit("cli.c","    if (opts->hwdec_mode != SC_HWDEC_MODE_DISABLED) {\n        if (!opts->video_playback)",'''    if (opts->virtual_camera) {
        if (!opts->video || opts->video_source != SC_VIDEO_SOURCE_CAMERA) {
            LOGE("--virtual-camera requires --video-source=camera");
            return false;
        }
        opts->hwdec_mode = SC_HWDEC_MODE_DISABLED;
    }
    if (opts->hwdec_mode != SC_HWDEC_MODE_DISABLED) {
        if (!opts->video_playback)''')
edit("scrcpy.c","    bool needs_video_decoder = options->video_playback;", "    bool needs_video_decoder = options->video_playback || options->virtual_camera;")
edit("scrcpy.c","    if (needs_video_decoder) {",'''    extern struct sc_frame_sink win_mf_sink;
    if (needs_video_decoder) {''')
edit("scrcpy.c","        video_decoder_started = true;",'''        video_decoder_started = true;
        if (options->virtual_camera) {
            sc_frame_source_add_sink(&s->video_decoder.frame_source, &win_mf_sink);
        }''')

# HoshiLink Host owns the ADB forward until it verifies and releases it.
edit("scrcpy.c","    uint32_t scid = scrcpy_generate_scid();",'''    uint32_t scid = scrcpy_generate_scid();
    const char *key = SDL_getenv("HOSHI_SCID");
    if (options->virtual_camera && key) scid = (uint32_t) SDL_strtoul(key, NULL, 16);''')
edit("adb/adb_tunnel.c",'#include "adb_tunnel.h"','#include "adb_tunnel.h"\\n#include <stdlib.h>'.replace('\\n','\n'))
edit("adb/adb_tunnel.c",'    if (!force_adb_forward) {','''    const char *port = getenv("HOSHI_FORWARD");
    if (port && force_adb_forward) {
        tunnel->forward = tunnel->enabled = true;
        tunnel->local_port = (uint16_t) strtoul(port, NULL, 10);
        return tunnel->local_port != 0;
    }
    if (!force_adb_forward) {''')
edit("adb/adb_tunnel.c",'    assert(tunnel->enabled);','''    assert(tunnel->enabled);
    if (tunnel->forward && getenv("HOSHI_FORWARD")) {
        tunnel->enabled = false;
        return true;
    }''')
for name in ['options.h','cli.c','scrcpy.c','adb/adb_tunnel.c']:
 f=p/name
 f.write_text('// Modified by HoshiLink for supervised MF output and tunnel ownership.\n'+f.read_text())
edit('server.c','#define SC_DEVICE_SERVER_PATH "/data/local/tmp/scrcpy-server.jar"','''// Modified by HoshiLink to avoid replacing a parallel scrcpy server.
#define HL_CAM_PATH "@CAM@"
#define HL_MIC_PATH "@MIC@"
#define SC_DEVICE_SERVER_PATH (getenv("HOSHI_MIC") ? HL_MIC_PATH : HL_CAM_PATH)'''.replace('@CAM@',cam).replace('@MIC@',mic))
edit('server.c','cmd[count++] = "CLASSPATH=" SC_DEVICE_SERVER_PATH;', 'cmd[count++] = getenv("HOSHI_MIC") ? "CLASSPATH=" HL_MIC_PATH : "CLASSPATH=" HL_CAM_PATH;')
edit('scrcpy.c','#include "scrcpy.h"','#include "scrcpy.h"\n#include <stdio.h>')
edit('scrcpy.c','static uint32_t\nscrcpy_generate_scid(void) {','''static int SDLCALL
hoshi_stop_thread(void *unused) {
    (void) unused;
    // A command or EOF from Host requests normal scrcpy cleanup.
    (void) getchar();
    sc_push_event(SDL_EVENT_QUIT);
    return 0;
}

static uint32_t
scrcpy_generate_scid(void) {''')
edit('scrcpy.c','    ret = event_loop(s, options->window);','''    if (options->virtual_camera && SDL_getenv("HOSHI_MAP")) {
        SDL_Thread *watcher = SDL_CreateThread(hoshi_stop_thread, "host-stop", NULL);
        if (watcher) SDL_DetachThread(watcher);
    }
    ret = event_loop(s, options->window);''')

# P03a audio-only worker uses the same ADB lease and EOF supervision.
edit('scrcpy.c','if (options->virtual_camera && key)', 'if (key && (options->virtual_camera || SDL_getenv("HOSHI_MIC")))')
edit('scrcpy.c','if (options->virtual_camera && SDL_getenv("HOSHI_MAP"))', 'if ((options->virtual_camera && SDL_getenv("HOSHI_MAP")) || SDL_getenv("HOSHI_MIC"))')
edit('scrcpy.c','if (!SDL_Init(SDL_INIT_AUDIO))', 'if ((!SDL_getenv("HOSHI_MIC") || (strcmp(SDL_getenv("HOSHI_MIC"), "meter") && strcmp(SDL_getenv("HOSHI_MIC"), "sample"))) && !SDL_Init(SDL_INIT_AUDIO))')
edit('audio_regulator.h','#define SC_AUDIO_REGULATOR_H','''#define SC_AUDIO_REGULATOR_H
// Modified by HoshiLink for receiver-side diagnostics.''')
edit('audio_regulator.h','    uint32_t underflow_report;', '''    uint32_t underflow_report;
    uint64_t hl_silence, hl_skipped;''')
edit('audio_regulator.c','#include "audio_regulator.h"','// Modified by HoshiLink to count inserted and skipped stereo frames.\n#include "audio_regulator.h"')
edit('audio_regulator.c','    atomic_store_explicit(&ar->received, true,','''    ar->hl_silence += underflow;
    ar->hl_skipped += skipped_samples;
    atomic_store_explicit(&ar->received, true,''')
edit('audio_regulator.c','    atomic_init(&ar->underflow, 0);', '''    ar->hl_silence = ar->hl_skipped = 0;
    atomic_init(&ar->underflow, 0);''')
edit('audio_player.c','#include "audio_player.h"','''// Modified by HoshiLink for pre-regulator PCM inspection and optional routing.
#include "audio_player.h"
#include "mic.h"
static int hl_active, hl_render, hl_take, hl_finished;''')
edit('audio_player.c','    bool ok = sc_audio_regulator_push(&ap->audioreg, frame);','''    if (hl_active) {
        if (frame->format != AV_SAMPLE_FMT_S16 || frame->sample_rate != 48000 ||
            frame->ch_layout.nb_channels != 2 || frame->nb_samples <= 0) {
            puts("HLERR format"); return SC_SINK_KO;
        }
        hl_feed(&hl,(const int16_t*)frame->data[0],frame->nb_samples,frame->pts,hl_take);
        if (!hl_render) {
            hl_report(0);
            if (hl_take && hl_saved==HL_LIMIT && !hl_finished) {
                hl_finished=1;
                puts(hl_save()?"HLSAVED":"HLERR write");
                fflush(stdout);
            }
            return SC_SINK_OK;
        }
    }
    bool ok = sc_audio_regulator_push(&ap->audioreg, frame);
    if (hl_active) {
        hl.silence=ap->audioreg.hl_silence;
        hl.skipped=ap->audioreg.hl_skipped;
        hl_report(ap->audioreg.compensation_active);
    }''')
edit('audio_player.c','    (void) session;','''    (void) session;
    const char *mode=SDL_getenv("HOSHI_MIC");
    hl_active=mode!=NULL;
    hl_render=!mode || (strcmp(mode,"meter") && strcmp(mode,"sample"));
    hl_take=mode && !strcmp(mode,"sample");
    if(!hl_render)return true;''')
edit('audio_player.c','    ap->device = SDL_GetAudioStreamDevice(ap->stream);','''    ap->device = SDL_GetAudioStreamDevice(ap->stream);
    SDL_AudioSpec actual;
    if (hl_active && SDL_GetAudioDeviceFormat(ap->device,&actual,&hl_period)) {
        hl_hz=actual.freq;
        hl_channels=actual.channels;
    }''')
edit('audio_player.c','    assert(ap->stream);','    if(!hl_render)return;\n    assert(ap->stream);')
# Reuse the normal SDL regulator and callback for every playback backend.
edit('main.c','#include "common.h"','#include "common.h"\n#include "cable.h"')
edit('main.c','    printf("scrcpy " SCRCPY_VERSION','''    if (argc == 2 && !strcmp(argv[1], "--hl-audio-probe")) {
        if (!SDL_Init(SDL_INIT_AUDIO)) return 1;
        hl_probe();
        SDL_Quit();
        return 0;
    }
    printf("scrcpy " SCRCPY_VERSION''')
edit('audio_player.c','#define SC_SDL_SAMPLE_FMT SDL_AUDIO_F32LE','''#define SC_SDL_SAMPLE_FMT SDL_AUDIO_F32LE
static void SDLCALL sc_audio_player_stream_callback(void *, SDL_AudioStream *, int, int);
#include "output.h"''')
edit('audio_player.c','            LOGW("Audio stream error:', '''            atomic_store(&hl_write_failed,true);
            LOGW("Audio stream error:''')
edit('audio_player.c','    size_t len = additional_amount;', '''    atomic_fetch_add(&hl_pulls,1);
    size_t len = additional_amount;''')
edit('audio_player.c','        hl_feed(&hl,','''        if (!hl_healthy()) {
            hl_failed("lost"); return SC_SINK_KO;
        }
        hl_feed(&hl,''')
edit('audio_player.c','    ap->stream = SDL_OpenAudioDeviceStream(SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK,','''    struct hl_open_ctx ctx_out={ap,&spec};
    if (mode && strcmp(mode,"listen")) {
        hl_bound=hl_select(mode,hl_try_output,&ctx_out);
        if (!hl_bound.backend) {
            hl_failed("unavailable");
            free(ap->aout_buffer);
            sc_audio_regulator_destroy(&ap->audioreg);
            return false;
        }
        SDL_AudioSpec actual={0},capture={0};
        SDL_GetAudioDeviceFormat(ap->device,&actual,&hl_period);
        SDL_GetAudioDeviceFormat(hl_bound.recording,&capture,NULL);
        hl_hz=actual.freq; hl_channels=actual.channels;
        printf("HLBOUND %s %d %d\\n",hl_bound.backend->id,capture.freq,capture.channels);
        fflush(stdout);
        return true;
    }
    ap->stream = SDL_OpenAudioDeviceStream(SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK,''')
