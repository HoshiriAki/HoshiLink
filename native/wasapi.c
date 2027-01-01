// SPDX-License-Identifier: Apache-2.0
// One worker owns COM, endpoint references, audio clients and event handles.
#define COBJMACROS
#define WIN32_LEAN_AND_MEAN
#define INITGUID
#include <windows.h>
#include <mmdeviceapi.h>
#include <audioclient.h>
#include <endpointvolume.h>
#include <functiondiscoverykeys_devpkey.h>
#include <avrt.h>
#include "output.h"
#include "cable.h"
#include "queue.h"
#include "skew.h"
#include "line.h"
#include "quality.h"

#define DROP(T,x) do{if(x){T##_Release(x);(x)=NULL;}}while(0)
#define MAX_ENDPOINTS 128
static const GUID float_guid={3,0,0x10,{0x80,0,0,0xaa,0,0x38,0x9b,0x71}};
struct endpoints {
    unsigned n;
    struct hl_item items[MAX_ENDPOINTS];
    IMMDevice *devices[MAX_ENDPOINTS+1];
    char names[MAX_ENDPOINTS][512];
};
struct engine {
    const char *mode;
    unsigned ms;
    HANDLE ready,stop,thread;
    LONG dead;
    CRITICAL_SECTION lock;
    struct fifo queue;
    unsigned period;
    int check,warning;
    unsigned seconds;
};
static struct engine worker;
static struct skew clock_control;
static uint64_t audio_ticks;
static struct { LARGE_INTEGER last,hz; unsigned bins[202],n,late; } arrivals;
struct stream {
    struct engine *e;
    struct endpoints *list;
    IMMDevice *sink,*source;
    IAudioClient *out,*in;
    IAudioRenderClient *render;
    IAudioCaptureClient *capture;
    HANDLE event,input_event;
    IAudioEndpointVolume *volume[2];
    float db[2],trim,gain;
    volatile LONG scaleBits,lost;
    unsigned emptyPadding,renderCalls;
    ULONGLONG longestRender;
    int known,muted,raw,invalid,steam;
    UINT32 capacity;
    HRESULT error;
};
static void release_list(struct endpoints *l){
    for(unsigned i=1;i<=l->n;i++)DROP(IMMDevice,l->devices[i]);
    l->n=0;
}
static int enumerate(IMMDeviceEnumerator *enumerator,struct endpoints *l){
    for(int in=0;in<=1;in++){
        IMMDeviceCollection *all=NULL;
        UINT count=0;
        if(FAILED(IMMDeviceEnumerator_EnumAudioEndpoints(enumerator,in?eCapture:eRender,DEVICE_STATE_ACTIVE,&all)))return 0;
        if(FAILED(IMMDeviceCollection_GetCount(all,&count))||count>MAX_ENDPOINTS-l->n){
            DROP(IMMDeviceCollection,all);return 0;
        }
        for(UINT i=0;i<count;i++){
            IMMDevice *dev=NULL;IPropertyStore *props=NULL;PROPVARIANT v={0};
            unsigned j=l->n;
            if(SUCCEEDED(IMMDeviceCollection_Item(all,i,&dev)) &&
               SUCCEEDED(IMMDevice_OpenPropertyStore(dev,STGM_READ,&props)) &&
               SUCCEEDED(IPropertyStore_GetValue(props,&PKEY_Device_FriendlyName,&v)) &&
               v.vt==VT_LPWSTR && WideCharToMultiByte(CP_UTF8,0,v.pwszVal,-1,l->names[j],512,NULL,NULL)){
                l->items[j]=(struct hl_item){j+1,in,l->names[j]};
                l->devices[++l->n]=dev;dev=NULL;
            }
            PropVariantClear(&v);DROP(IPropertyStore,props);DROP(IMMDevice,dev);
        }
        DROP(IMMDeviceCollection,all);
    }
    return 1;
}
struct format {unsigned hz,ch,bits;int fp;};
static struct format decode(const WAVEFORMATEX *w){
    if(!w)return (struct format){0};
    int fp=w->wFormatTag==WAVE_FORMAT_IEEE_FLOAT;
    if(w->wFormatTag==WAVE_FORMAT_EXTENSIBLE && w->cbSize>=22)
        fp=IsEqualGUID(&((const WAVEFORMATEXTENSIBLE *)w)->SubFormat,&float_guid);
    return (struct format){w->nSamplesPerSec,w->nChannels,w->wBitsPerSample,fp};
}
static struct format device_format(IMMDevice *d){
    struct format f={0};IPropertyStore *s=NULL;PROPVARIANT v={0};
    if(d && SUCCEEDED(IMMDevice_OpenPropertyStore(d,STGM_READ,&s)) &&
        SUCCEEDED(IPropertyStore_GetValue(s,&PKEY_AudioEngine_DeviceFormat,&v)) &&
        v.vt==VT_BLOB && v.blob.cbSize>=sizeof(WAVEFORMATEX)){
        WAVEFORMATEX *w=(void*)v.blob.pBlobData;
        if(sizeof(*w)+w->cbSize<=v.blob.cbSize)f=decode(w);
    }
    PropVariantClear(&v);DROP(IPropertyStore,s);return f;
}
static HRESULT activate(IMMDevice *d,IAudioClient **a){
    return IMMDevice_Activate(d,&IID_IAudioClient,CLSCTX_ALL,NULL,(void**)a);
}
static struct format mix(IMMDevice *d){
    IAudioClient *a=NULL;WAVEFORMATEX *w=NULL;
    if(d && SUCCEEDED(activate(d,&a)))IAudioClient_GetMixFormat(a,&w);
    struct format f=decode(w);
    CoTaskMemFree(w);DROP(IAudioClient,a);return f;
}
static int compatible(struct format f){
    return f.hz==HL_PCMHZ && f.ch==2 && f.bits==32 && f.fp;
}
static int configured(struct format a,struct format b){
    return (!a.hz||(a.hz==HL_PCMHZ&&a.ch==2)) &&
           (!b.hz||(b.hz==HL_PCMHZ&&b.ch==2)) &&
           (!a.bits||!b.bits||a.bits==b.bits);
}
#include "endpoint.h"
static void close_stream(struct stream *s){
    drop_levels(s);
    if(s->out)IAudioClient_Stop(s->out);
    if(s->in)IAudioClient_Stop(s->in);
    DROP(IAudioCaptureClient,s->capture);DROP(IAudioClient,s->in);
    DROP(IAudioRenderClient,s->render);DROP(IAudioClient,s->out);
    if(s->input_event)CloseHandle(s->input_event);
    s->input_event=NULL;
    if(s->event)CloseHandle(s->event);
    s->event=NULL;
}
static HRESULT init_render(struct stream *s){
    WAVEFORMATEXTENSIBLE wave={0};
    wave.Format=(WAVEFORMATEX){WAVE_FORMAT_EXTENSIBLE,2,HL_PCMHZ,HL_PCMHZ*8,8,32,22};
    wave.Samples.wValidBitsPerSample=32;
    wave.dwChannelMask=3;wave.SubFormat=float_guid;
    WAVEFORMATEX *fmt=&wave.Format;
    DWORD flags=AUDCLNT_STREAMFLAGS_EVENTCALLBACK|AUDCLNT_STREAMFLAGS_NOPERSIST;
    HRESULT hr=activate(s->sink,&s->out);
    if(FAILED(hr))return hr;
    IAudioClient3 *client=NULL;
    if(SUCCEEDED(IAudioClient_QueryInterface(s->out,&IID_IAudioClient3,(void**)&client))){
        UINT32 def,unit,minp,maxp;
        hr=IAudioClient3_GetSharedModeEnginePeriod(client,fmt,&def,&unit,&minp,&maxp);
        if(SUCCEEDED(hr)&&unit){
            UINT32 p=(HL_OUTPUTMS*HL_MS+unit-1)/unit*unit;
            if(p<minp)p=minp;
            if(p>maxp)p=maxp;
            hr=IAudioClient3_InitializeSharedAudioStream(client,flags,p,fmt,NULL);
            if(SUCCEEDED(hr)){s->e->period=p;DROP(IAudioClient3,client);return S_OK;}
        }
        DROP(IAudioClient3,client);DROP(IAudioClient,s->out);
        hr=activate(s->sink,&s->out);if(FAILED(hr))return hr;
    }
    REFERENCE_TIME period=0;
    IAudioClient_GetDevicePeriod(s->out,&period,NULL);
    s->e->period=(unsigned)((period*HL_PCMHZ+5000000)/10000000);
    // Only explicit headphone/listen mode may request Windows conversion.
    if(!s->source)flags|=AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM|AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;
    return IAudioClient_Initialize(s->out,AUDCLNT_SHAREMODE_SHARED,flags,0,0,fmt,NULL);
}
#define TRY(expr) do { s->error=(expr); if(FAILED(s->error))goto failed; } while(0)
static int open_stream(struct hl_pair p,void *ctx){
    struct stream *s=ctx;
    const char *id=p.backend?p.backend->id:"listen";
    s->sink=s->list->devices[p.playback];s->source=s->list->devices[p.recording];
    if(s->source){
        struct format a=mix(s->sink),b=mix(s->source),c=device_format(s->sink),d=device_format(s->source);
        if(!compatible(a)||!compatible(b)||!configured(c,d)){
            printf("HLREJECT %s format %u/%u/%u %u/%u/%u mix=%u/%u,%u/%u\n",id,c.hz,c.ch,c.bits,d.hz,d.ch,d.bits,a.hz,a.ch,b.hz,b.ch);
            return 0;
        }
    }
    s->steam=!strcmp(id,"steam");
    if(s->steam)bind_levels(s);
    TRY(init_render(s));
    s->event=CreateEventW(NULL,FALSE,FALSE,NULL);
    if(!s->event){s->error=HRESULT_FROM_WIN32(GetLastError());goto failed;}
    TRY(IAudioClient_SetEventHandle(s->out,s->event));
    TRY(IAudioClient_GetBufferSize(s->out,&s->capacity));
    if(!s->capacity||s->capacity>CAP/2){s->error=E_INVALIDARG;goto failed;}
    TRY(IAudioClient_GetService(s->out,&IID_IAudioRenderClient,(void**)&s->render));
    BYTE *data=NULL;
    if(s->steam && s->e->period && s->capacity>=2*s->e->period){
        UINT32 aligned=s->capacity/s->e->period*s->e->period;
        printf("HLWINDOW physical=%u target=%u period=%u\n",s->capacity,aligned,s->e->period);
        s->capacity=aligned;
    }
    TRY(IAudioRenderClient_GetBuffer(s->render,s->capacity,&data));
    TRY(IAudioRenderClient_ReleaseBuffer(s->render,s->capacity,AUDCLNT_BUFFERFLAGS_SILENT));
    if(s->e->check){
        WAVEFORMATEX *w=NULL;
        TRY(activate(s->source,&s->in));
        TRY(IAudioClient_GetMixFormat(s->in,&w));
        HRESULT hr=compatible(decode(w))?IAudioClient_Initialize(s->in,AUDCLNT_SHAREMODE_SHARED,AUDCLNT_STREAMFLAGS_NOPERSIST|(s->e->check==2?AUDCLNT_STREAMFLAGS_EVENTCALLBACK:0),1000000,0,w,NULL):E_INVALIDARG;
        CoTaskMemFree(w);TRY(hr);
        if(s->e->check==2){
            s->input_event=CreateEventW(NULL,FALSE,FALSE,NULL);
            if(!s->input_event){s->error=E_FAIL;goto failed;}
            TRY(IAudioClient_SetEventHandle(s->in,s->input_event));
        }else TRY(IAudioClient_GetService(s->in,&IID_IAudioCaptureClient,(void**)&s->capture));
        TRY(IAudioClient_Start(s->in));
    }
    TRY(IAudioClient_Start(s->out));
    if(s->source)printf("HLBOUND %s 48000 2\n",id);
    printf("HLCLOCK %s period=%u buffer=%u\n",id,s->e->period,s->capacity);
    fflush(stdout);return 1;
failed:
    printf("HLREJECT %s 0x%08lx\n",id,(unsigned long)s->error);
    close_stream(s);return 0;
}
static int active(IMMDevice *d){
    DWORD v=0;return SUCCEEDED(IMMDevice_GetState(d,&v))&&v==DEVICE_STATE_ACTIVE;
}
// MTA worker, joined before releasing the stream. No endpoint RPCs on the event loop.
static DWORD WINAPI monitor_levels(void *arg){
    struct stream *s=arg;
    HRESULT hr=CoInitializeEx(NULL,COINIT_MULTITHREADED);
    if(FAILED(hr)){InterlockedExchange(&s->lost,1);return 1;}
    while(WaitForSingleObject(s->e->stop,500)==WAIT_TIMEOUT){
        if(!active(s->sink)||(s->source&&!active(s->source))){InterlockedExchange(&s->lost,1);break;}
        if(s->steam)refresh_level(s,0);
    }
    CoUninitialize();return 0;
}
#include "return.h"
static int pump(struct stream *s,struct reader *r,HANDLE reader_thread){
    struct engine *e=s->e;
    HANDLE events[]={e->stop,s->event};
    ULONGLONG last=0,start=GetTickCount64();
    HANDLE monitor=CreateThread(NULL,0,monitor_levels,s,0,NULL);
    if(!monitor){s->error=HRESULT_FROM_WIN32(GetLastError());return 0;}
    unsigned generated=0;
    int ok=0;
    for(;;){
        DWORD event=WaitForMultipleObjects(2,events,FALSE,1500);
        if(event==WAIT_OBJECT_0){ok=1;break;}
        if(event!=WAIT_OBJECT_0+1){s->error=HRESULT_FROM_WIN32(ERROR_TIMEOUT);break;}
        ULONGLONG now=GetTickCount64();
        if(InterlockedCompareExchange(&s->lost,0,0)){s->error=AUDCLNT_E_DEVICE_INVALIDATED;break;}
        if(last&&now-last>s->longestRender)s->longestRender=now-last;
        last=now;
        UINT32 padding=0;
        TRY(IAudioClient_GetCurrentPadding(s->out,&padding));
        if(s->renderCalls&&!padding)s->emptyPadding++;
        s->renderCalls++;
        if(padding<s->capacity){
            UINT32 n=s->capacity-padding;BYTE *data=NULL;
            TRY(IAudioRenderClient_GetBuffer(s->render,n,&data));
            EnterCriticalSection(&e->lock);
            if(e->check){
                int16_t tone[960];
                while(e->queue.size<(e->queue.target>n?e->queue.target:n)){
                    if(e->check==2 && generated>=3*HL_PCMHZ){
                        for(unsigned k=0;k<480;k++)tone[2*k]=tone[2*k+1]=code_sample(generated-3*HL_PCMHZ+k);
                    }else reference(tone,generated,480);
                    generated+=480;push(&e->queue,tone,480);
                }
            }
            pull(&e->queue,(float*)data,n);
            LeaveCriticalSection(&e->lock);
            if(s->steam){
                LONG bits=InterlockedCompareExchange(&s->scaleBits,0,0);
                float scale;memcpy(&scale,&bits,sizeof(scale));
                compensate((float*)data,n,&s->gain,scale);
            }
            if(r&&r->submitted){
                unsigned take=n<r->len-r->written?n:r->len-r->written;
                for(unsigned k=0;k<take;k++)for(unsigned c=0;c<2;c++)
                    r->submitted[c*r->len+r->written+k]=((float*)data)[2*k+c];
                r->written+=take;
            }
            TRY(IAudioRenderClient_ReleaseBuffer(s->render,n,0));
        }
        if(!e->check)continue;
        if(reader_thread){
            if(WaitForSingleObject(reader_thread,0)==WAIT_OBJECT_0){ok=1;break;}
        }else{
            TRY(drain(r,s->capture));
            if(r->total==r->len){ok=1;break;}
        }
        if(now-start>e->seconds*1000+2000){s->error=HRESULT_FROM_WIN32(ERROR_TIMEOUT);break;}
    }
failed:
    SetEvent(e->stop);
    WaitForSingleObject(monitor,INFINITE);CloseHandle(monitor);
    if(e->check)printf("RENDER wakes=%u empty_padding=%u longest_ms=%llu\n",s->renderCalls,s->emptyPadding,(unsigned long long)s->longestRender);
    return ok;
}
static int check_return(struct stream *s){
    struct reader r={.s=s,.len=s->e->seconds*HL_PCMHZ,.limit=s->e->seconds*2000};
    QueryPerformanceFrequency(&r.frequency);
    r.pcm=calloc(r.len*2,sizeof(float));r.packets=calloc(r.limit,sizeof(struct packet));
    struct reader mix={.len=r.len,.limit=r.limit,.frequency=r.frequency};
    int ok=0;HANDLE thread=NULL;
    if(!r.pcm||!r.packets){s->error=E_OUTOFMEMORY;goto done;}
    if(s->e->check==2){
        mix.pcm=calloc(r.len*2,sizeof(float));mix.packets=calloc(r.limit,sizeof(struct packet));
        r.submitted=calloc(r.len*2,sizeof(float));
        if(!mix.pcm||!mix.packets||!r.submitted){s->error=E_OUTOFMEMORY;goto done;}
        r.mix=&mix;r.probe=E_FAIL;
        thread=CreateThread(NULL,0,receive,&r,0,NULL);
        if(!thread){s->error=HRESULT_FROM_WIN32(GetLastError());goto done;}
    }
    ok=pump(s,&r,thread);
    if(thread){
        SetEvent(s->e->stop);WaitForSingleObject(thread,INFINITE);CloseHandle(thread);
        if(FAILED(r.result)){s->error=r.result;ok=0;}
    }
    IAudioClient_Stop(s->out);IAudioClient_Stop(s->in);
    if(s->steam)refresh_level(s,0);
    if(!report_return(&r))ok=0;
done:
    if(r.pcm){SecureZeroMemory(r.pcm,r.len*2*sizeof(float));free(r.pcm);}
    if(mix.pcm){SecureZeroMemory(mix.pcm,r.len*2*sizeof(float));free(mix.pcm);}
    if(r.submitted){SecureZeroMemory(r.submitted,r.len*2*sizeof(float));free(r.submitted);}
    free(mix.packets);free(r.packets);return ok;
}
static int execute(struct engine *e,int probe){
    HRESULT hr=CoInitializeEx(NULL,COINIT_MULTITHREADED);
    if(FAILED(hr))return 0;
    IMMDeviceEnumerator *en=NULL;
    struct endpoints *l=calloc(1,sizeof(*l));
    struct stream s={.e=e,.list=l};
    int ok=0;
    if(!l || FAILED(CoCreateInstance(&CLSID_MMDeviceEnumerator,NULL,CLSCTX_ALL,&IID_IMMDeviceEnumerator,(void**)&en)))goto done;
    if(!strcmp(e->mode,"listen")&&!e->check){
        if(FAILED(IMMDeviceEnumerator_GetDefaultAudioEndpoint(en,eRender,eConsole,&l->devices[1])))goto done;
        l->n=1;
        if(!open_stream((struct hl_pair){NULL,1,0},&s))goto done;
    }else{
        if(!enumerate(en,l))goto done;
        if(probe){
            for(unsigned i=0;i<sizeof(hl_backends)/sizeof(*hl_backends);i++){
                struct hl_pair p=hl_find(&hl_backends[i],l->items,l->n);
                struct format a=device_format(l->devices[p.playback]),b=device_format(l->devices[p.recording]);
                printf("HLPAIR %s %d %d %u %u %u %u %u %u\n",p.backend->id,!!p.playback,!!p.recording,
                       a.hz,a.ch,b.hz,b.ch,a.bits,b.bits);
            }
            ok=1;goto done;
        }
        if(!hl_select(e->mode,l->items,l->n,open_stream,&s).backend)goto done;
    }
    DWORD task=0;HANDLE priority=AvSetMmThreadCharacteristicsW(L"Audio",&task);
    SetEvent(e->ready);
    ok=e->check?check_return(&s):pump(&s,NULL,NULL);
    if(priority)AvRevertMmThreadCharacteristics(priority);
done:
    if(!ok && !probe){
        if(e->check && !FAILED(s.error))puts("FAIL verify the endpoint pair, 48 kHz stereo, levels and return metrics");
        else printf("HLERR endpoint unavailable 0x%08lx\n",(unsigned long)s.error);
    }
    fflush(stdout);
    close_stream(&s);
    if(l){release_list(l);free(l);}
    DROP(IMMDeviceEnumerator,en);CoUninitialize();return ok;
}
#include "wave_feed.h"
#include "usb_feed.h"
static DWORD WINAPI run_output(void *arg){
    struct engine *e=arg;
    int ok=!strcmp(e->mode,"hoshi")?wave_run(e):!strcmp(e->mode,"usbmic")?usb_run(e):execute(e,0);
    InterlockedExchange(&e->dead,1);SetEvent(e->ready);
    return !ok;
}
int hl_probe(void){HANDLE f=wave_open();printf("HLPAIR hoshi 0 %d 0 0 48000 1 0 16\n",!!f);if(f)CloseHandle(f);struct engine e={.mode="auto"};return execute(&e,1)?0:1;}
void hl_stop(void){
    struct engine *e=&worker;
    if(e->thread){SetEvent(e->stop);WaitForSingleObject(e->thread,INFINITE);CloseHandle(e->thread);}
    if(e->ready)CloseHandle(e->ready);
    if(e->stop)CloseHandle(e->stop);
    DeleteCriticalSection(&e->lock);
    swr_free(&clock_control.s);memset(&clock_control,0,sizeof(clock_control));audio_ticks=0;
    SecureZeroMemory(e,sizeof(*e));
}
int hl_start(const char *mode,unsigned ms){
    struct engine *e=&worker;
    e->mode=mode;e->ms=ms;
    memset(&arrivals,0,sizeof(arrivals));QueryPerformanceFrequency(&arrivals.hz);
    InitializeCriticalSection(&e->lock);
    init_fifo(&e->queue,ms);
    if(!skew_open(&clock_control)){hl_stop();return 0;}
    e->stop=CreateEventW(NULL,TRUE,FALSE,NULL);e->ready=CreateEventW(NULL,TRUE,FALSE,NULL);
    if(e->stop&&e->ready)e->thread=CreateThread(NULL,0,run_output,e,0,NULL);
    if(!e->thread || WaitForSingleObject(e->ready,10000)!=WAIT_OBJECT_0 || InterlockedCompareExchange(&e->dead,0,0)){
        hl_stop();return 0;
    }
    return 1;
}
int hl_submit(const int16_t *data,unsigned frames,uint64_t *silence,uint64_t *skipped,int *period,int *adjust){
    struct engine *e=&worker;
    if(InterlockedCompareExchange(&e->dead,0,0))return 0;
    EnterCriticalSection(&e->lock);
    LARGE_INTEGER tick;QueryPerformanceCounter(&tick);
    if(arrivals.last.QuadPart){
        int64_t diff=(tick.QuadPart-arrivals.last.QuadPart)*1000,rate=arrivals.hz.QuadPart;
        unsigned ms=(unsigned)((diff+rate-1)/rate);
        arrivals.bins[ms>200?201:ms]++;arrivals.n++;
        if(diff>=120*rate)arrivals.late++;
    }
    arrivals.last=tick;
    unsigned was=e->queue.burst;
    ULONGLONG now=GetTickCount64(),gap=now-e->queue.submitted;
    observe_delivery(&e->queue,now);
    unsigned state=e->queue.burst,target=e->queue.target/HL_MS;
    int error=skew_error(&e->queue,frames);
    int enabled=e->queue.primed&&!state;
    LeaveCriticalSection(&e->lock);
    int count=regulate(&clock_control,&data,frames,error,enabled);
    if(count<=0)return 0;
    EnterCriticalSection(&e->lock);
    if(e->period||strcmp(e->mode,"usbmic"))push(&e->queue,data,(unsigned)count);
    e->queue.adjust=clock_control.delta;
    struct fifo *q=&e->queue;
    unsigned water=q->size;
    uint64_t startup=q->prestart,recover=q->recovered,compress=q->compressed;
    *silence=e->queue.silence;*skipped=e->queue.skips;*adjust=e->queue.adjust;*period=e->period;
    LeaveCriticalSection(&e->lock);
    audio_ticks+=frames;
    if(audio_ticks>=HL_PCMHZ){
        audio_ticks-=HL_PCMHZ;
        unsigned p99=0,sum=0;
        while(p99<201&&(sum+=arrivals.bins[p99])*100ULL<(uint64_t)arrivals.n*99)p99++;
        hl_line("HLQUEUE %u %llu %llu %llu %d %lld %llu %llu %u %u %u\n",water,
            (unsigned long long)startup,(unsigned long long)*silence,(unsigned long long)*skipped,
            *adjust,(long long)clock_control.net,(unsigned long long)recover,(unsigned long long)compress,p99,arrivals.late,arrivals.n);
    }
    static unsigned last;
    if(state!=last||was!=state){
        hl_line("HLBURST %u %u %llu\n",state,target,(unsigned long long)gap);
        fflush(stdout);last=state;
    }
    return 1;
}
int hl_check(const char *mode){
    if(strcmp(mode,"steam")&&strcmp(mode,"cable"))return 2;
    const char *kind=getenv("HOSHILINK_CHECK");
    int legacy=kind&&!strcmp(kind,"baseline");
    unsigned sec=legacy?4:kind&&!strcmp(kind,"long")?HL_SOAKSECONDS:HL_CHECKSECONDS;
    printf("RETURN %s seconds=%u jitter_us=%u\n",legacy?"render-paced":"capture-event",sec,HL_JITTERUS);
    struct engine e={.mode=mode,.check=legacy?1:2,.seconds=sec};
    InitializeCriticalSection(&e.lock);init_fifo(&e.queue,33);
    e.stop=CreateEventW(NULL,TRUE,FALSE,NULL);e.ready=CreateEventW(NULL,TRUE,FALSE,NULL);
    int ok=e.stop&&e.ready&&execute(&e,0);
    if(e.stop)CloseHandle(e.stop);
    if(e.ready)CloseHandle(e.ready);
    DeleteCriticalSection(&e.lock);return !ok?1:e.warning?3:0;
}
