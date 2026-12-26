// SPDX-License-Identifier: Apache-2.0
// Pin the standard VB-CABLE stereo pair, never the 16-channel or default device.
#include <string.h>
#include <stdio.h>
#include <SDL3/SDL_audio.h>
#include <SDL3/SDL_timer.h>

static SDL_AudioDeviceID hl_endpoint(int input, const char *expected) {
    int count = 0;
    SDL_AudioDeviceID *ids = input ? SDL_GetAudioRecordingDevices(&count)
                                   : SDL_GetAudioPlaybackDevices(&count);
    SDL_AudioDeviceID found = 0;
    for (int i = 0; ids && i < count; ++i) {
        const char *name = SDL_GetAudioDeviceName(ids[i]);
        if (name && !strcmp(name, expected)) {
            if (found) { found = 0; break; }
            found = ids[i];
        }
    }
    SDL_free(ids);
    return found;
}

static SDL_AudioDeviceID hl_cable(void) {
    if (!hl_endpoint(1, "CABLE Output (VB-Audio Virtual Cable)")) return 0;
    return hl_endpoint(0, "CABLE Input (VB-Audio Virtual Cable)");
}

static void hl_cable_error(void) {
    puts("HLERR cable");
    fflush(stdout);
}
