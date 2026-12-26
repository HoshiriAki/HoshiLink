// SPDX-License-Identifier: Apache-2.0
// Standalone worker. Share the exact endpoint enumeration and format checks.
#include "wasapi.c"
#include "downlink.h"
#include "mute.h"
#include <fcntl.h>
#include <io.h>
#include <stdlib.h>
static uint64_t key(IMMDevice *d){
    WCHAR *id=NULL;
    if(!d||FAILED(IMMDevice_GetId(d,&id)))return 0;
    uint64_t h=14695981039346656037ULL;
    for(WCHAR *p=id;*p;p++){h^=*p;h*=1099511628211ULL;}
    CoTaskMemFree(id);return h;
}
static uint64_t current(IMMDeviceEnumerator *en){
    IMMDevice *d=NULL;
    IMMDeviceEnumerator_GetDefaultAudioEndpoint(en,eRender,eConsole,&d);
    uint64_t k=key(d);DROP(IMMDevice,d);return k;
}
struct frame {unsigned magic,seq,volume,count;float samples[HL_SPEAKERFRAMES*2];};
_Static_assert(sizeof(struct frame)==HL_SPEAKERHEADER+HL_SPEAKERFRAMES*8,"wire");
static int send_block(struct frame *f,unsigned n){
    f->count=n;
    int ok=fwrite(f,1,HL_SPEAKERHEADER+8*n,stdout)==HL_SPEAKERHEADER+8*n && !fflush(stdout);
    f->seq++;return ok;
}
static int capture(IMMDeviceEnumerator *en,IMMDevice *dev,uint64_t id,int follow){
    IAudioClient *client=NULL;IAudioCaptureClient *reader=NULL;
    HANDLE event=NULL,priority=NULL;
    struct frame f={.magic=HL_SPEAKERMAGIC,.volume=100};
    unsigned used=0;DWORD task=0;
    int rc=2;
    WAVEFORMATEXTENSIBLE w={0};
    w.Format=(WAVEFORMATEX){WAVE_FORMAT_EXTENSIBLE,2,HL_PCMHZ,HL_PCMHZ*8,8,32,22};
    w.Samples.wValidBitsPerSample=32;w.dwChannelMask=3;w.SubFormat=float_guid;
    struct format original=mix(dev);
    DWORD flags=AUDCLNT_STREAMFLAGS_LOOPBACK|AUDCLNT_STREAMFLAGS_EVENTCALLBACK|AUDCLNT_STREAMFLAGS_NOPERSIST;
    if(!compatible(original))flags|=AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM|AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;
#define CHECK(call) do{HRESULT h=(call);if(FAILED(h)){fprintf(stderr,"loopback %08lx\n",(unsigned long)h);goto done;}}while(0)
    CHECK(activate(dev,&client));
    CHECK(IAudioClient_Initialize(client,AUDCLNT_SHAREMODE_SHARED,flags,0,0,&w.Format,NULL));
    event=CreateEventW(NULL,FALSE,FALSE,NULL);if(!event)goto done;
    CHECK(IAudioClient_SetEventHandle(client,event));
    CHECK(IAudioClient_GetService(client,&IID_IAudioCaptureClient,(void**)&reader));
    priority=AvSetMmThreadCharacteristicsW(L"Audio",&task);
    CHECK(IAudioClient_Start(client));
    ULONGLONG last=GetTickCount64(),probe=last;
    if(!send_block(&f,0))goto done;
    for(;;){
        DWORD wait=WaitForSingleObject(event,40);
        ULONGLONG now=GetTickCount64();
        if(wait!=WAIT_OBJECT_0&&wait!=WAIT_TIMEOUT)break;
        if(now-probe>=500){
            if(!active(dev)||(follow&&current(en)!=id)){rc=4;break;}
            probe=now;
        }
        if(wait==WAIT_OBJECT_0)for(;;){
            UINT32 n=0;DWORD status=0;BYTE *data=NULL;
            CHECK(IAudioCaptureClient_GetBuffer(reader,&data,&n,&status,NULL,NULL));
            if(!n)break;
            const float *v=(const float*)data;
            for(unsigned i=0;i<n;i++){
                for(unsigned c=0;c<2;c++)f.samples[2*used+c]=status&AUDCLNT_BUFFERFLAGS_SILENT?0:clean_sample(v[i*2+c]);
                if(++used==HL_SPEAKERFRAMES){
                    if(!send_block(&f,used)){IAudioCaptureClient_ReleaseBuffer(reader,n);goto done;}
                    used=0;last=now;
                }
            }
            CHECK(IAudioCaptureClient_ReleaseBuffer(reader,n));
        }
        if(now-last>=80){
            if(used&&!send_block(&f,used))break;
            used=0;if(!send_block(&f,0))break;
            last=now;
        }
    }
done:
    if(client)IAudioClient_Stop(client);
    if(priority)AvRevertMmThreadCharacteristics(priority);
    DROP(IAudioCaptureClient,reader);DROP(IAudioClient,client);
    if(event)CloseHandle(event);return rc;
}
int main(int argc,char **argv){
    if((argc!=2&&(argc!=3||strcmp(argv[2],"mute")))||FAILED(CoInitializeEx(NULL,COINIT_MULTITHREADED)))return 1;
    IMMDeviceEnumerator *en=NULL;
    struct endpoints *l=calloc(1,sizeof(*l));int rc=1;
    _setmode(_fileno(stdout),_O_BINARY);
    if(!l||FAILED(CoCreateInstance(&CLSID_MMDeviceEnumerator,NULL,CLSCTX_ALL,&IID_IMMDeviceEnumerator,(void**)&en))||!enumerate(en,l))goto done;
    int list=!strcmp(argv[1],"list"),follow=!strcmp(argv[1],"default");
    uint64_t wanted=follow?current(en):strtoull(argv[1],NULL,16);
    IMMDevice *chosen=NULL;
    for(unsigned i=0;i<l->n;i++){
        if(l->items[i].input||!downlink_allowed(l->names[i]))continue;
        IMMDevice *dev=l->devices[l->items[i].id];uint64_t k=key(dev);
        if(!k)continue;
        if(list){
            for(char *p=l->names[i];*p;p++)if((unsigned char)*p<32)*p=' ';
            struct format fmt=mix(dev);
            printf("%016llx %u %u %s\n",(unsigned long long)k,fmt.hz,fmt.ch,l->names[i]);
        }else if(k==wanted){if(chosen)goto done;chosen=dev;}
    }
    if(list)rc=0;
    else if(chosen)rc=argc==3?mute_guard(chosen):capture(en,chosen,wanted,follow);
done:
    if(l){release_list(l);free(l);}DROP(IMMDeviceEnumerator,en);CoUninitialize();return rc;
}
