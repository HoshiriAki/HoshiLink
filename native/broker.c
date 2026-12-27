// SPDX-License-Identifier: Apache-2.0
#include "sink.c"
#include "feedback.h"
#include <sddl.h>
#include <stdio.h>
// Test exactly the frame open rights without touching any frame file.
static int probe(void){
    WCHAR path[MAX_PATH];
    DWORD n=GetEnvironmentVariableW(L"ProgramData",path,MAX_PATH);
    GUID g;
    if(!n||n>MAX_PATH-80||FAILED(CoCreateGuid(&g)))return 2;
    lstrcatW(path,L"\\ScrcpyMF52-Frames\\probe-");
    if(!StringFromGUID2(&g,path+lstrlenW(path),40))return 2;
    HANDLE h=CreateFileW(path,GENERIC_READ|GENERIC_WRITE|DELETE,
        FILE_SHARE_READ|FILE_SHARE_DELETE,NULL,CREATE_NEW,
        FILE_ATTRIBUTE_TEMPORARY|FILE_FLAG_DELETE_ON_CLOSE,NULL);
    DWORD err=h==INVALID_HANDLE_VALUE?GetLastError():0;
    if(!err){
        HANDLE map=CreateFileMappingW(h,NULL,PAGE_READWRITE,0,4096,NULL);
        if(map)CloseHandle(map);else err=GetLastError();
        CloseHandle(h);
    }
    printf("HLACCESS frame %08lx\n",(unsigned long)HRESULT_FROM_WIN32(err));
    return err?1:0;
}
int main(int argc,char **argv) {
    if(argc==2&&!strcmp(argv[1],"--access"))return probe();
    owner=TRUE;
    SECURITY_ATTRIBUTES sa={sizeof(sa),NULL,FALSE};
    HANDLE status=NULL;
    Feedback *stats=NULL;
    if(ConvertStringSecurityDescriptorToSecurityDescriptorW(
        L"D:P(A;;GA;;;OW)(A;;GA;;;SY)(A;;GRGW;;;LS)(A;;GRGW;;;NS)",SDDL_REVISION_1,&sa.lpSecurityDescriptor,NULL)){
        stats=openFeedback(TRUE,&sa,&status);
        LocalFree(sa.lpSecurityDescriptor);
    }
    if(!startvc(NULL,NULL,NULL)){reportStartup();return 1;}
    puts("ready");fflush(stdout);
    char line[32];
    while(fgets(line,sizeof(line),stdin)){
        if(line[0]=='q')break;
        if(line[0]=='c'){
            InterlockedExchange(&frame->seq,0);
            SecureZeroMemory(pixels(frame),payload);
        }
        LONG seq=frame->seq;MemoryBarrier();
        DWORD w=frame->activeWidth,h=frame->activeHeight;
        int dark=1;
        if(validSize(w,h)&&w*h*3/2<=payload)
            for(DWORD i=0;i<w*h;i+=w*h/2048+1)if(pixels(frame)[i]>30){dark=0;break;}
        Profile p={0};DWORD samples=0,black=0;
        if(stats){
            LONG v=stats->seq;MemoryBarrier();
            Feedback copy=*stats;MemoryBarrier();
            if(v&&!(v&1)&&v==stats->seq&&GetTickCount()-copy.stamp<1500&&validProfile(copy.mode)){
                p=copy.mode;samples=copy.samples;black=copy.black;
            }
        }
        MemoryBarrier();
        printf("%ld %d %lu %lu %lu %lu %lu %lu %lu %lu\n",seq==frame->seq&&!(seq&1)?seq:-1,dark,
            w,h,p.w,p.h,p.fps,p.pixel,samples,black);
        fflush(stdout);
    }
    finish(NULL);
    if(stats)UnmapViewOfFile(stats);
    if(status)CloseHandle(status);
    return 0;
}
