// Test the production selector against simulated SDL endpoint tables.
#include <assert.h>
#include <stdlib.h>
#include "cable.h"
static const char *names[] = {NULL,"Speakers","CABLE In 16 Ch (VB-Audio Virtual Cable)",
    "CABLE Input (VB-Audio Virtual Cable)","CABLE Input (VB-Audio Virtual Cable)",
    "CABLE Output (VB-Audio Virtual Cable)"};
static int play,record;
static SDL_AudioDeviceID *table(int *count, int n,int base) {
    *count=n;
    SDL_AudioDeviceID *t=calloc(n+1,sizeof(*t));
    for (int i=0;i<n;i++)t[i]=base+i;
    return t;
}
SDL_AudioDeviceID *SDL_GetAudioPlaybackDevices(int *n){return table(n,play,1);}
SDL_AudioDeviceID *SDL_GetAudioRecordingDevices(int *n){return table(n,record,5);}
const char *SDL_GetAudioDeviceName(SDL_AudioDeviceID id){return names[id];}
void SDL_free(void *p){free(p);}
int main(void){
    play=3;assert(!hl_cable());
    record=1;assert(hl_cable()==3);
    play=4;assert(!hl_cable());
    play=2;assert(!hl_cable());
    play=0;assert(!hl_cable());
    puts("PASS VB-CABLE pair, missing endpoint, ambiguity, speaker and 16ch rejection");
}
