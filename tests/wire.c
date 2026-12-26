// Test binary only: replace the OS boundary after scrcpy decoding with a
// deterministic 5 ms sink. The normal Windows package never links this file.
#include "output.h"
#include "queue.h"
#include "quality.h"
#include <stdio.h>
static struct fifo q;
static unsigned received;
static float track[CHECK_LEN];
int hl_start(const char *mode,unsigned ms){init_fifo(&q,ms);return 1;}
int hl_probe(void){return 1;}
int hl_check(const char *mode){return 1;}
int hl_submit(const int16_t *pcm,unsigned n,uint64_t *silence,uint64_t *skip,int *period,int *adjust){
    push(&q,pcm,n);
    while(q.size>=q.target && received<CHECK_LEN){
        float out[480];pull(&q,out,240);
        for(int i=0;i<240;i++){
            if(out[i*2]!=out[i*2+1])return 0;
            track[received++]=out[2*i];
        }
        if(received==CHECK_LEN && assess(track,received) && !q.skips && !q.silence)
            puts("HLQUALITY PASS");
    }
    *period=240;*silence=q.silence;*skip=q.skips;*adjust=q.adjust;
    return 1;
}
void hl_stop(void){}
