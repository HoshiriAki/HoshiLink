// SPDX-License-Identifier: Apache-2.0
// Own only the mute transition made by this guard. EOF also handles Host death.
#include <endpointvolume.h>
static int mute_guard(IMMDevice *dev){
    IAudioEndpointVolume *volume=NULL;
    BOOL prior=FALSE,muted=FALSE;
    int rc=1;
    if(FAILED(IMMDevice_Activate(dev,&IID_IAudioEndpointVolume,CLSCTX_ALL,NULL,(void**)&volume)))return 1;
    if(FAILED(IAudioEndpointVolume_GetMute(volume,&prior)))goto done;
    if(!prior&&FAILED(IAudioEndpointVolume_SetMute(volume,TRUE,NULL)))goto done;
    puts("MUTED");fflush(stdout);
    HANDLE input=GetStdHandle(STD_INPUT_HANDLE);
    DWORD n;
    rc=0;
    while(PeekNamedPipe(input,NULL,0,NULL,&n,NULL)&&!n){
        Sleep(150);
        if(FAILED(IAudioEndpointVolume_GetMute(volume,&muted))){rc=2;break;}
        if(!muted){rc=3;break;}
    }
    if(!prior&&rc!=3&&FAILED(IAudioEndpointVolume_SetMute(volume,FALSE,NULL)))rc=4;
done:
    IAudioEndpointVolume_Release(volume);
    return rc;
}
