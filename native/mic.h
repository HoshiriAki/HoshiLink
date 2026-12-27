// SPDX-License-Identifier: Apache-2.0
// One decoder thread per worker. All counts are stereo sample frames unless noted.
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <math.h>
#include <stdlib.h>
#define HL_LIMIT 480000
struct hl_meter {
    uint64_t frames, clips, gaps, skipped, silence;
    int64_t next;
    unsigned peak, window;
    double power;
};
static struct hl_meter hl;
static uint8_t hl_wav[44 + 4 * HL_LIMIT];
static unsigned hl_saved;
static int hl_hz, hl_period, hl_channels;
static void hl_feed(struct hl_meter *m, const int16_t *pcm, unsigned n, int64_t pts, int save){
    if (pts>=0){
        if(m->next && llabs(pts-m->next)>5000) ++m->gaps;
        m->next=pts+(int64_t)n*1000000/48000;
    }
    for(unsigned i=0;i<2*n;i++){
        int x=pcm[i];
        unsigned a=abs(x);
        if(a>m->peak)m->peak=a;
        m->power+=(double)x*x;
        m->clips+=x==32767 || x==-32768;
    }
    m->frames+=n;
    m->window+=n;
    if(save && hl_saved<HL_LIMIT){
        unsigned take=n<HL_LIMIT-hl_saved?n:HL_LIMIT-hl_saved;
        memcpy(hl_wav+44+4*hl_saved,pcm,4*take);
        hl_saved+=take;
    }
}
static void hl_header(void){
    // 48 kHz x 2 x S16LE, 192000 bytes/sec, fixed 10-second take
    uint32_t bytes=4*hl_saved, riff=36+bytes;
    memcpy(hl_wav,"RIFF....WAVEfmt \020\0\0\0\1\0\2\0\200\273\0\0\0\356\2\0\4\0\020\0data....",44);
    memcpy(hl_wav+4,&riff,4);
    memcpy(hl_wav+40,&bytes,4);
}
static int hl_db(double a){
    return a>0?(int)lround(200*log10(a/32768.0)):-1200;
}
#ifdef _WIN32
#include <windows.h>
#include "line.h"
static int hl_save(void){
    wchar_t path[32768];
    DWORD n=GetEnvironmentVariableW(L"HOSHI_WAV",path,32768);
    if(!n||n>=32768)return 0;
    HANDLE f=CreateFileW(path,GENERIC_WRITE,0,NULL,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,NULL);
    if(f==INVALID_HANDLE_VALUE)return 0;
    hl_header();
    DWORD written=0;
    int ok=WriteFile(f,hl_wav,sizeof(hl_wav),&written,NULL)&&written==sizeof(hl_wav);
    CloseHandle(f);
    if(!ok)DeleteFileW(path);
    return ok;
}
static void hl_report(int compensation){
    if(hl.window<2400)return;
    hl_line("HLPCM %llu %d %d %llu %llu %llu %llu %d %d %d %d\n",
        (unsigned long long)hl.frames,hl_db(hl.peak),hl_db(sqrt(hl.power/(2.*hl.window))),
        (unsigned long long)hl.clips,(unsigned long long)hl.gaps,
        (unsigned long long)hl.silence,(unsigned long long)hl.skipped,
        compensation,hl_hz,hl_channels,hl_period);
    fflush(stdout);
    hl.window=hl.peak=0;hl.power=0;
}
#endif
