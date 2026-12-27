#include "check.h"
#include "downlink.h"
int main(void){
    HL_CHECK(!downlink_allowed("Speakers (Steam Streaming Microphone)"));
    HL_CHECK(!downlink_allowed("CABLE Input (VB-Audio Virtual Cable)"));
    HL_CHECK(downlink_allowed("Speakers (Realtek)"));
    HL_CHECK(clean_sample(NAN)==0&&clean_sample(2)==1&&clean_sample(-2)==-1);
    for(int i=-32768;i<32768;i++)HL_CHECK(clean_sample(i/32768.f)*32768==i);
    puts("PASS route exclusions and 65536 PCM levels");
}
