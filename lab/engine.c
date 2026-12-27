// SPDX-License-Identifier: Apache-2.0
#include "voice.h"
#include "output.h"
#include <stdio.h>
#include <stdlib.h>
#include <io.h>
#include <fcntl.h>
int main(int argc,char **argv){
    if(argc==2&&!strcmp(argv[1],"steam-raw")){
        if(_putenv("HL_RAW_CHECK=1"))return 2;
        return hl_check("steam");
    }
    if(argc==2&&!strcmp(argv[1],"probe"))return hl_probe();
    if(argc==2&&(!strcmp(argv[1],"steam")||!strcmp(argv[1],"cable")))return hl_check(argv[1]);
    if(argc!=3||strcmp(argv[1],"voice"))return 2;
    int c=atoi(argv[2]);
    _setmode(_fileno(stdin),_O_BINARY);_setmode(_fileno(stdout),_O_BINARY);
    struct voice v={0};
    int16_t in[VOICE_N*2],out[VOICE_N*2];
    if(!voice_init(&v))return 2;
    size_t n;
    while((n=fread(in,1,sizeof(in),stdin))){
        if(n!=sizeof(in))return 2;
        int frames=voice_block(&v,in,VOICE_N,out,c);
        if(frames<0||(frames&&fwrite(out,4,frames,stdout)!=(size_t)frames))return 2;
    }
    while((n=voice_drain(&v,out))){
        if(fwrite(out,4,n,stdout)!=n)return 2;
    }
    fprintf(stderr,"%u %.3f\n",v.limited,v.automatic);
    voice_free(&v);
    return ferror(stdin)||fflush(stdout)?2:0;
}
