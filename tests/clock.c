// Single-threaded virtual clock. Exercise upstream ring and resampler without an audio endpoint.
#include "audio_regulator.h"
#include <stdio.h>
#include <stdlib.h>
#include "check.h"
#include <math.h>
bool sc_mutex_init(sc_mutex *m){return true;}
void sc_mutex_lock(sc_mutex *m){}
void sc_mutex_unlock(sc_mutex *m){}
void sc_mutex_destroy(sc_mutex *m){}
static int cmp(const void *a,const void *b){return *(const int*)a-*(const int*)b;}
int main(int argc,char **argv){
    HL_CHECK(argc==3);
    int ms=atoi(argv[1]),jitter=atoi(argv[2]);
    AVCodecContext ctx={.sample_fmt=AV_SAMPLE_FMT_S16,.sample_rate=48000,.ch_layout=AV_CHANNEL_LAYOUT_STEREO};
    struct sc_audio_regulator ar={0};
    HL_CHECK(sc_audio_regulator_init(&ar,8,&ctx,ms*48));
    int16_t in[2048];float out[480];
    for(int i=0;i<2048;i++)in[i]=i%2?-8192:16384;
    AVFrame f={.nb_samples=1024,.data={(uint8_t*)in}};
    int next=0,packet=0,depth[12000],nonzero=0;
    unsigned seed=12345;
    for(int i=0;i<12000;i++){
        while(next<=240*i){
            f.pts=(int64_t)packet*1024*1000000/48000;
            HL_CHECK(sc_audio_regulator_push(&ar,&f));
            seed=seed*1664525u+1013904223u;
            next=++packet*1024+(seed>>8)%(1+48*jitter);
        }
        depth[i]=sc_audiobuf_can_read(&ar.buf);
        sc_audio_regulator_pull(&ar,(uint8_t*)out,240);
        for(int j=0;j<480;j+=2){
            HL_CHECK(isfinite(out[j])&&fabs(out[j]+2*out[j+1])<.0001);
            if(out[j]>.1)nonzero++;
        }
    }
    HL_CHECK(nonzero>48000*58);
    qsort(depth,12000,sizeof(int),cmp);
    printf("%d,%d,%.2f,%.2f,%llu,%llu\n",ms,jitter,depth[5999]/48.,depth[11399]/48.,
        (unsigned long long)ar.hl_silence,(unsigned long long)ar.hl_skipped);
    sc_audio_regulator_destroy(&ar);
}
