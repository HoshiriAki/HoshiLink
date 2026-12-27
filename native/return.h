// SPDX-License-Identifier: Apache-2.0
// Only the diagnostic process owns a return reader. All samples stay in memory.
#include "timing.h"
struct reader {
    struct stream *s;
    float *pcm;
    struct packet *packets;
    unsigned count,total,len,limit;
    LARGE_INTEGER frequency;
    HRESULT result,probe;
    struct reader *mix;
    float *submitted;
    unsigned written;
};
static HRESULT drain(struct reader *r,IAudioCaptureClient *client){
    while(r->total<r->len){
        UINT32 n=0;DWORD f=0;BYTE *data=NULL;
        UINT64 pos=0,qpc=0;
        HRESULT hr=IAudioCaptureClient_GetBuffer(client,&data,&n,&f,&pos,&qpc);
        if(hr==AUDCLNT_S_BUFFER_EMPTY)return S_OK;
        if(FAILED(hr))return hr;
        if(!n)return E_FAIL;
        LARGE_INTEGER tick;QueryPerformanceCounter(&tick);
        unsigned take=n<r->len-r->total?n:r->len-r->total;
        if(r->count<r->limit){
            r->packets[r->count++]=(struct packet){pos,qpc,(uint64_t)(tick.QuadPart*(1e7/r->frequency.QuadPart)),
                r->total,n,!!(f&AUDCLNT_BUFFERFLAGS_DATA_DISCONTINUITY),
                !!(f&AUDCLNT_BUFFERFLAGS_TIMESTAMP_ERROR),!!(f&AUDCLNT_BUFFERFLAGS_SILENT)};
        }
        if(!(f&AUDCLNT_BUFFERFLAGS_SILENT)){
            float *src=(float*)data;
            for(unsigned i=0;i<take;i++){
                r->pcm[r->total+i]=src[2*i];r->pcm[r->len+r->total+i]=src[2*i+1];
            }
        }
        hr=IAudioCaptureClient_ReleaseBuffer(client,n);
        if(FAILED(hr))return hr;
        if(r->count>=r->limit)return HRESULT_FROM_WIN32(ERROR_BUFFER_OVERFLOW);
        r->total+=take;
    }
    return S_OK;
}
static DWORD WINAPI receive(void *arg){
    struct reader *r=arg;
    HRESULT hr=CoInitializeEx(NULL,COINIT_MULTITHREADED);
    if(FAILED(hr)){r->result=hr;return 1;}
    HANDLE events[]={r->s->e->stop,r->s->input_event};
    DWORD id=0;HANDLE priority=AvSetMmThreadCharacteristicsW(L"Audio",&id);
    IAudioCaptureClient *client=NULL;
    hr=IAudioClient_GetService(r->s->in,&IID_IAudioCaptureClient,(void**)&client);
    // Optional tap on the selected virtual render endpoint only.
    IAudioClient *loop=NULL;
    IAudioCaptureClient *tap=NULL;
    WAVEFORMATEX *w=NULL;
    if(r->mix){
        HRESULT t=activate(r->s->sink,&loop);
        if(SUCCEEDED(t))t=IAudioClient_GetMixFormat(loop,&w);
        if(SUCCEEDED(t))t=compatible(decode(w))?IAudioClient_Initialize(loop,AUDCLNT_SHAREMODE_SHARED,
            AUDCLNT_STREAMFLAGS_LOOPBACK|AUDCLNT_STREAMFLAGS_NOPERSIST,1000000,0,w,NULL):E_INVALIDARG;
        CoTaskMemFree(w);
        if(SUCCEEDED(t))t=IAudioClient_GetService(loop,&IID_IAudioCaptureClient,(void**)&tap);
        if(SUCCEEDED(t))t=IAudioClient_Start(loop);
        r->probe=t;
    }
    while(SUCCEEDED(hr)&&r->total<r->len){
        DWORD event=WaitForMultipleObjects(2,events,FALSE,1500);
        if(event==WAIT_OBJECT_0)break;
        hr=event==WAIT_OBJECT_0+1?drain(r,client):HRESULT_FROM_WIN32(ERROR_TIMEOUT);
        if(tap&&SUCCEEDED(r->probe))r->probe=drain(r->mix,tap);
    }
    if(loop)IAudioClient_Stop(loop);
    DROP(IAudioCaptureClient,tap);DROP(IAudioClient,loop);
    DROP(IAudioCaptureClient,client);
    if(priority)AvRevertMmThreadCharacteristics(priority);
    CoUninitialize();r->result=hr;return FAILED(hr);
}
static int check_tap(const char *name,float *pcm,unsigned len,unsigned stride){
    int ok=1;
    for(int ch=0;ch<2;ch++){
        float *x=pcm+stride*ch;
        float peak=0;
        for(unsigned i=0;i<len;i++)peak=fmaxf(peak,fabsf(x[i]));
        printf("TAP %s channel=%d frames=%u peak=%.7f\n",name,ch,len,peak);
        if(!isfinite(peak)||peak<1.e-7f){ok=0;continue;}
        for(unsigned i=0;i<len;i++)x[i]*=.125f/peak;
        unsigned start=onset(x,len);
        if(start>HL_PCMHZ||len<start+4*HL_PCMHZ){ok=0;continue;}
        ok&=verify_code(x,len,start+HL_PCMHZ*5/2);
    }
    printf("TAP_RESULT %s %s\n",name,ok?"PASS":"REVIEW");
    return ok;
}
static int report_return(struct reader *r){
    struct timeline t={0};
    unsigned start=onset(r->pcm,r->total);
    unsigned marker=r->s->e->check==1?r->len:start+HL_PCMHZ*5/2;
    unsigned examples=0;
    for(unsigned i=0;i<r->count;i++){
        struct packet *p=&r->packets[i],*prev=i?p-1:NULL;
        observe(&t,p,prev,start,marker);
        if(i&&(p->flag||p->pos!=prev->pos+prev->n)&&examples<4){
            printf("PACKET at=%u frames=%u flag=%u pos_delta=%.0f qpc_delta_us=%.1f silent=%u invalid=%u\n",
                p->at,p->n,p->flag,(double)p->pos-prev->pos-prev->n,((double)p->qpc-prev->qpc)/10.,p->silent,p->bad);
            examples++;
        }
    }
    printf("CLOCK frames=%u packets=%u startup=%u flags=%u aligned=%u before=%u tone=%u after=%u code=%u silent=%u\n",
        r->total,t.packets,t.startup,t.flags,t.aligned,t.before,t.tone,t.after,t.marker,t.silent);
    printf("POSITION forward=%u backward=%u missing=%llu overlap=%llu invalid_ts=%u jitter=%u max_error_us=%.1f late_reads=%u max_read_interval_us=%.1f\n",
        t.forward,t.back,(unsigned long long)t.missing,(unsigned long long)t.overlap,t.invalid,t.jitter,t.max_us,t.late,t.wake_us);
    unsigned stop=marker>HL_PCMHZ/8?marker-HL_PCMHZ/8:0;
    if(stop>r->total||r->s->e->check==1)stop=r->total;
    int submitOk=1;
    if(r->submitted){
        submitOk=check_tap("submit",r->submitted,r->written,r->len);
        if(SUCCEEDED(r->probe)&&r->mix)check_tap("mix",r->mix->pcm,r->mix->total,r->len);
        else printf("TAP_RESULT mix unavailable_%08lx\n",(unsigned long)r->probe);
        printf("TAP return\n");
    }
    int signal=submitOk&&r->total==r->len&&!r->s->invalid;
    if(r->s->invalid)puts("FAIL level changed, unknown or muted");
    for(unsigned c=0;c<2;c++){
        float *x=r->pcm+c*r->len;
        printf("CHANNEL %u\n",c);
        signal&=assess(x,stop);
        if(r->s->steam&&!r->s->raw){
            float peak=0;
            for(unsigned j=0;j<stop;j++)peak=fmaxf(peak,fabsf(x[j]));
            float delta=20*log10f(fmaxf(1.e-7f,peak)/.125f);
            float expected=fminf(0,r->s->db[0]+r->s->db[1]);
            int match=fabsf(delta-expected)<=1;
            printf("HLCAL channel=%u measured_db=%.3f expected_db=%.3f match=%d\n",c,delta,expected,match);
            signal&=match;
        }
        if(r->s->e->check!=1)signal&=verify_code(x,r->total,marker);
    }
    int ok=signal&&!t.forward&&!t.back;
    int warn=t.flags||t.invalid||t.jitter||t.late;
    printf("VERDICT %s waveform=%s position=%s timing=%s\n",!ok?"FAIL":warn?"WARN":"PASS",
        signal?"PASS":"FAIL",t.forward||t.back?"MISMATCH":"CONTIGUOUS",warn?"REVIEW":"OK");
    r->s->e->warning=warn;
    return ok;
}
