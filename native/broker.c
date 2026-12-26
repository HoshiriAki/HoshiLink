// HoshiLink MF owner. EOF from the supervisor also closes the camera.
#include "sink.c"
#include <stdio.h>
int main(void) {
    owner=TRUE;
    if (!startvc(NULL,NULL,NULL)) return 1;
    puts("ready"); fflush(stdout);
    char line[32];
    while(fgets(line,sizeof(line),stdin)){
        if(line[0]=='q') break;
        if(line[0]=='c'){
            InterlockedExchange(&frame->seq,0);
            SecureZeroMemory(frame->data,LEN);
        }
        LONG seq=frame->seq;
        int dark=1;
        for(int i=0;i<YLEN;i+=1021)if(frame->data[i]>30){dark=0;break;}
        MemoryBarrier();
        printf("%ld %d\n",seq==frame->seq && !(seq&1)?seq:-1,dark);
        fflush(stdout);
    }
    finish(NULL);
    return 0;
}
