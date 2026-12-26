#include "mic.h"
#ifdef _WIN32
#include <fcntl.h>
#include <io.h>
#endif
#include <assert.h>
int main(void){
#ifdef _WIN32
    _setmode(_fileno(stdout),_O_BINARY);
#endif
    int16_t chunk[2048];
    for(int i=0;i<2048;i++)chunk[i]=i%2?16384:0;
    chunk[0]=-32768;chunk[1]=32767;
    hl_feed(&hl,chunk,1024,0,0);
    assert(hl_saved==0&&hl.clips==2&&hl.peak==32768&&hl_db(hl.peak)==0);
    hl_feed(&hl,chunk,1024,40000,0);
    assert(hl.gaps==1&&hl_db(16384)==-60&&hl_db(0)==-1200);
    memset(&hl,0,sizeof(hl));
    for(unsigned i=0;i<481000;i+=1024){
        for(int j=0;j<1024;j++){
            chunk[2*j]=(i+j<96000)?0:16384;
            chunk[2*j+1]=((i+j)%65536)-32768;
        }
        hl_feed(&hl,chunk,1024,(int64_t)i*1000000/48000,1);
    }
    assert(hl_saved==480000&&hl.gaps==0);
    hl_header();
    return fwrite(hl_wav,1,sizeof(hl_wav),stdout)!=sizeof(hl_wav);
}
