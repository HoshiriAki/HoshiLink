from pathlib import Path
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
#define SC_DEVICE_SERVER_PATH "/data/local/tmp/hoshilink-v52.jar"''')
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
