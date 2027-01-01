from pathlib import Path
import json
session=json.loads(Path("../contracts/session.json").read_text())
paths=dict(zip(session["channels"],session["devicePaths"],strict=True))
cam,mic=paths["camera"],paths["mic"]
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
# HoshiLink PCM paths never start SDL audio or the upstream drift regulator.
edit('scrcpy.c','if (!SDL_Init(SDL_INIT_AUDIO))','if (!SDL_getenv("HOSHI_MIC") && !SDL_Init(SDL_INIT_AUDIO))')
edit('main.c','#include "common.h"','#include "common.h"\n#include "output.h"')
edit('main.c','    printf("scrcpy " SCRCPY_VERSION','''    if (argc==2 && !strcmp(argv[1],"--hl-audio-probe")) return hl_probe();
    if (argc==3 && !strcmp(argv[1],"--hl-audio-check")) return hl_check(argv[2]);
    printf("scrcpy " SCRCPY_VERSION''')
edit('audio_player.c','#include "audio_player.h"','''// HoshiLink: preserve decoded RAW before optional native output.
#include "audio_player.h"
#include "mic.h"
#include "output.h"
#include "voice_stream.h"
static int hl_active,hl_render,hl_take,hl_finished;''')
edit('audio_player.c','    (void) session;','''    (void) session;
    const char *mode=SDL_getenv("HOSHI_MIC");
    hl_active=mode!=NULL;
    if(hl_active){
        hl_take=!strcmp(mode,"sample");
        hl_render=!hl_take && strcmp(mode,"meter");
        if(!hl_take&&!voice_open())return false;
        if(!hl_render)return true;
        hl_hz=48000;hl_channels=(!strcmp(mode,"hoshi")||!strcmp(mode,"usbmic"))?1:2;
        unsigned ms=(unsigned)(DOWNCAST(sink)->target_buffering_delay*1000/SC_TICK_FREQ);
        if(hl_start(mode,voice_queue_ms(ms)))return true;
        voice_close();
        return false;
    }''')
edit('audio_player.c','    bool ok = sc_audio_regulator_push(&ap->audioreg, frame);','''    if (hl_active) {
        if(frame->format!=AV_SAMPLE_FMT_S16 || frame->sample_rate!=48000 ||
           frame->ch_layout.nb_channels!=2 || frame->nb_samples<=0){
            puts("HLERR format");return SC_SINK_KO;
        }
        const int16_t *pcm=(const int16_t*)frame->data[0];
        hl_feed(&hl,pcm,frame->nb_samples,frame->pts,hl_take);
        int adjustment=0;
        if(!hl_take && !voice_send(pcm,frame->nb_samples,hl_render,&adjustment))
            return SC_SINK_KO;
        hl_report(adjustment);
        if(hl_take && hl_saved==HL_LIMIT && !hl_finished){
            hl_finished=1;
            puts(hl_save()?"HLSAVED":"HLERR write");
            fflush(stdout);
        }
        return SC_SINK_OK;
    }
    bool ok = sc_audio_regulator_push(&ap->audioreg, frame);''')
edit('audio_player.c','    assert(ap->stream);','    if(hl_active){if(!hl_take)voice_finish(hl_render);if(hl_render)hl_stop();voice_close();return;}\n    assert(ap->stream);')
edit("server.c",'cmd[count++] = "com.genymobile.scrcpy.Server";','''const char *direction = getenv("HOSHI_DIRECTION");
    if (direction && strcmp(direction,"front") && strcmp(direction,"back") && strcmp(direction,"system")) direction=NULL;
    cmd[count++] = direction ? "link.hoshi.Directional" : "com.genymobile.scrcpy.Server";''')
edit("server.c",'    ADD_PARAM("scid=%08x", params->scid);','''    ADD_PARAM("scid=%08x", params->scid);
    if(direction)ADD_PARAM("direction=%s", direction);''')

# A04.3: only the explicit native peer changes the server command. Reuse the
# scrcpy client, transfer, ADB supervision, handshake and codec unchanged.
edit('server.c','#define SC_DEVICE_SERVER_PATH (getenv("HOSHI_MIC") ? HL_MIC_PATH : HL_CAM_PATH)','''#define HL_AA_PATH "/data/local/tmp/hoshilink-aa43"
#define HL_AA (getenv("HOSHI_MIC") && getenv("HOSHI_AA") && !strcmp(getenv("HOSHI_AA"),"1"))
#define SC_DEVICE_SERVER_PATH (HL_AA ? HL_AA_PATH : getenv("HOSHI_MIC") ? HL_MIC_PATH : HL_CAM_PATH)''')
edit('server.c','    unsigned dyn_idx = count;', '''    if(HL_AA){
        count=4;
        cmd[count++]="chmod";
        cmd[count++]="500";
        cmd[count++]=HL_AA_PATH;
        cmd[count++]="&&";
        cmd[count++]="exec";
        cmd[count++]=HL_AA_PATH;
        cmd[count++]="live";
    }
    unsigned dyn_idx = count;''')
