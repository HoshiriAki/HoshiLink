#include <assert.h>
#include "downlink.h"
int main(void){
    assert(!downlink_allowed("Speakers (Steam Streaming Microphone)"));
    assert(!downlink_allowed("CABLE Input (VB-Audio Virtual Cable)"));
    assert(downlink_allowed("Speakers (Realtek)"));
    assert(clean_sample(NAN)==0&&clean_sample(2)==1&&clean_sample(-2)==-1);
    for(int i=-32768;i<32768;i++)assert(clean_sample(i/32768.f)*32768==i);
    puts("PASS route exclusions and 65536 PCM levels");
}
