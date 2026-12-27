// SPDX-License-Identifier: Apache-2.0
#include <string.h>
#include <stdio.h>
#include <io.h>
#include <fcntl.h>
#include <stdlib.h>
static void be(unsigned long long n,int bytes){while(bytes--)putchar((n>>(8*bytes))&255);}
static void head(void){
    const char *s="{\"hz\":48000,\"channels\":2,\"encoding\":2,\"active\":[]}";
    printf("HLAB01");be(strlen(s),4);fputs(s,stdout);
}
int main(int n,char **a){
    _setmode(_fileno(stdout),_O_BINARY);
    if(n==3&&!strcmp(a[1],"-d")&&!strcmp(a[2],"get-serialno")){puts("fixture");return 0;}
    if(n<5||strcmp(a[1],"-s")||strcmp(a[2],"fixture"))return 1;
    if(strcmp(a[3],"exec-out"))return 0;
    head();if(!strstr(a[4],"MicLab mic"))return 0;
    if(strstr(a[4]," back "))return 0;
    for(int k=0;k<1200;k++){
        be(1920,4);be(strstr(a[4]," legacy")?200000000ULL*(1+k/20):10000000ULL*(k+1),8);
        for(int j=0;j<480;j++){short f=(short)(j*32-7680);fwrite(&f,2,1,stdout);fwrite(&f,2,1,stdout);}
    }
    be(0,4);head();return 0;
}
