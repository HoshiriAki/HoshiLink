// Exercise the compiled media-source DLL without registration, hardware or a session camera.
#include <windows.h>
#include <initguid.h>
#include <mfapi.h>
#include <mfidl.h>
#include <stdio.h>
#include "shared.h"
#include "feedback.h"
#define CAPACITY (4000*3000*3/2)
#define OK(x) do{ HRESULT hr=(x); if(FAILED(hr)){printf("FAIL line %d HRESULT %08lx\n",__LINE__,(unsigned long)hr);return 1;} }while(0)
#define REQUIRE(x) do{ if(!(x)){printf("FAIL line %d\n",__LINE__);return 2;} }while(0)
int main(){
    OK(CoInitializeEx(NULL,COINIT_MULTITHREADED));
    OK(MFStartup(MF_VERSION));
    HMODULE dll=LoadLibraryW(L"ScrcpySource.dll"); REQUIRE(dll);
    auto factory=(HRESULT(WINAPI*)(REFCLSID,REFIID,void**))GetProcAddress(dll,"DllGetClassObject");
    REQUIRE(factory);
    GUID clsid;OK(CLSIDFromString(CLSID_TEXT,&clsid));
    IClassFactory *cf;OK(factory(clsid,IID_IClassFactory,(void**)&cf));
    IMFActivate *a;OK(cf->CreateInstance(NULL,IID_IMFActivate,(void**)&a));cf->Release();
    IMFMediaSource *src;OK(a->ActivateObject(IID_IMFMediaSource,(void**)&src));
    IMFPresentationDescriptor *pd;OK(src->CreatePresentationDescriptor(&pd));
    HANDLE file=frameFile(TRUE);REQUIRE(file!=INVALID_HANDLE_VALUE);
    HANDLE map=CreateFileMappingW(file,NULL,PAGE_READWRITE,0,HL_FRAMEHEADER+CAPACITY,NULL);REQUIRE(map);
    Frame *frame=(Frame*)MapViewOfFile(map,FILE_MAP_WRITE,0,0,HL_FRAMEHEADER+CAPACITY);REQUIRE(frame);
    frame->magic=HL_FRAMEMAGIC;frame->capacity=CAPACITY;
    frame->activeWidth=WIDTH;frame->activeHeight=HEIGHT;
    PROPVARIANT pos={};OK(src->Start(pd,&GUID_NULL,&pos));pd->Release();
    IMFMediaEvent *e;OK(src->GetEvent(0,&e));
    MediaEventType type;OK(e->GetType(&type));REQUIRE(type==MENewStream);
    PROPVARIANT v={};OK(e->GetValue(&v));REQUIRE(v.vt==VT_UNKNOWN);
    IMFMediaStream *st;OK(v.punkVal->QueryInterface(IID_IMFMediaStream,(void**)&st));
    PropVariantClear(&v);e->Release();
    OK(st->GetEvent(0,&e));OK(e->GetType(&type));REQUIRE(type==MEStreamStarted);e->Release();
    for(int n=0;n<62;n++){
        InterlockedIncrement(&frame->seq);
        memset(pixels(frame),16+n,YLEN);
        pixels(frame)[0]=235;pixels(frame)[WIDTH-1]=81;
        memset(pixels(frame)+YLEN,128,LEN-YLEN);
        pixels(frame)[YLEN]=90;pixels(frame)[YLEN+1]=240;
        frame->stamp=GetTickCount()-(n==60?2000:0);
        InterlockedIncrement(&frame->seq);
        OK(st->RequestSample(NULL));OK(st->GetEvent(0,&e));
        OK(e->GetType(&type));REQUIRE(type==MEMediaSample);
        OK(e->GetValue(&v));REQUIRE(v.vt==VT_UNKNOWN);
        IMFSample *sample;OK(v.punkVal->QueryInterface(IID_IMFSample,(void**)&sample));
        IMFMediaBuffer *buf;OK(sample->ConvertToContiguousBuffer(&buf));
        BYTE *b;DWORD len;OK(buf->Lock(&b,NULL,&len));REQUIRE(len==LEN);
        if(n==60){REQUIRE(b[0]==16 && b[YLEN]==128);}
        else REQUIRE(!memcmp(b,pixels(frame),LEN));
        OK(buf->Unlock());buf->Release();sample->Release();PropVariantClear(&v);e->Release();
    }
    // Request each type via a separate descriptor, so ignoring Start(pd) fails.
    IMFStreamDescriptor *desc;OK(st->GetStreamDescriptor(&desc));
    IMFMediaTypeHandler *catalog;OK(desc->GetMediaTypeHandler(&catalog));
    DWORD count;OK(catalog->GetMediaTypeCount(&count));REQUIRE(count==84);
    unsigned char seen[7][4][3]={};
    for(DWORD i=0;i<count;i++){
        IMFMediaType *mt;OK(catalog->GetMediaTypeByIndex(i,&mt));
        GUID sub;UINT64 size,rate;UINT32 stride;
        OK(mt->GetGUID(MF_MT_SUBTYPE,&sub));OK(mt->GetUINT64(MF_MT_FRAME_SIZE,&size));
        OK(mt->GetUINT64(MF_MT_FRAME_RATE,&rate));OK(mt->GetUINT32(MF_MT_DEFAULT_STRIDE,&stride));
        unsigned w=size>>32,h=(unsigned)size,fps=rate>>32;
        unsigned widths[]={1920,1280,960,640,1440,960,640},heights[]={1080,720,540,360,1080,720,480},rates[]={30,24,20,15};
        unsigned x=0,y=0,z=sub==MFVideoFormat_NV12?0:sub==MFVideoFormat_YUY2?1:sub==MFVideoFormat_RGB32?2:3;
        while(x<7&&(widths[x]!=w||heights[x]!=h))++x;
        while(y<4&&rates[y]!=fps)++y;
        REQUIRE(x<7&&y<4&&z<3&&(DWORD)rate==1&&!seen[x][y][z]++);
        REQUIRE(stride==(w<<z));
        IMFStreamDescriptor *own;OK(MFCreateStreamDescriptor(0,1,&mt,&own));
        IMFMediaTypeHandler *pick;OK(own->GetMediaTypeHandler(&pick));OK(pick->SetCurrentMediaType(mt));
        IMFPresentationDescriptor *request;OK(MFCreatePresentationDescriptor(1,&own,&request));
        OK(request->SelectStream(0));OK(src->Start(request,&GUID_NULL,&pos));
        request->Release();pick->Release();own->Release();mt->Release();
        OK(st->GetEvent(0,&e));OK(e->GetType(&type));REQUIRE(type==MEStreamStarted);e->Release();
        frame->stamp=GetTickCount();
        OK(st->RequestSample(NULL));OK(st->GetEvent(0,&e));OK(e->GetType(&type));
        REQUIRE(type==MEMediaSample);OK(e->GetValue(&v));e->Release();
        IMFSample *sample;OK(v.punkVal->QueryInterface(IID_IMFSample,(void**)&sample));
        LONGLONG duration;OK(sample->GetSampleDuration(&duration));REQUIRE(duration==10000000/fps);
        IMFMediaBuffer *buf;OK(sample->ConvertToContiguousBuffer(&buf));
        BYTE *b;DWORD bytes;OK(buf->Lock(&b,NULL,&bytes));
        REQUIRE(bytes==(z?stride*h:w*h*3/2));
        unsigned mid=(h/2)*stride+(w/2<<z);
        if(!z)REQUIRE(b[mid]==77&&b[w*h+w*h/4+w/2]==128);
        if(z==1)REQUIRE(b[mid]==77&&b[mid+1]==128&&b[mid+2]==77&&b[mid+3]==128);
        if(z==2)REQUIRE(b[mid]==71&&b[mid+1]==71&&b[mid+2]==71&&b[mid+3]==255);
        OK(buf->Unlock());buf->Release();sample->Release();PropVariantClear(&v);
    }
    catalog->Release();desc->Release();
    puts("PASS 84 independent MF selections: NV12 YUY2 RGB32, frame duration, stride, bytes and pixels");
    OK(src->Stop());st->Release();OK(src->Shutdown());src->Release();a->ShutdownObject();a->Release();
    HANDLE statsFile;Feedback *stats=openFeedback(TRUE,NULL,&statsFile);REQUIRE(stats);
    Profile cases[]={{4000,3000,15,0},{2992,2992,24,0},{1728,1080,30,0},{2032,1144,20,0},{1440,1440,24,0}};
    frame->count=sizeof(cases)/sizeof(cases[0]);
    memcpy(frame->profiles,cases,sizeof(cases));
    OK(factory(clsid,IID_IClassFactory,(void**)&cf));
    OK(cf->CreateInstance(NULL,IID_IMFActivate,(void**)&a));cf->Release();
    OK(a->ActivateObject(IID_IMFMediaSource,(void**)&src));
    OK(src->CreatePresentationDescriptor(&pd));
    BOOL chosen;OK(pd->GetStreamDescriptorByIndex(0,&chosen,&desc));REQUIRE(chosen);
    OK(desc->GetMediaTypeHandler(&catalog));OK(catalog->GetMediaTypeCount(&count));
    REQUIRE(count==frame->count);
    for(DWORD i=0;i<count;i++){
        Profile p=cases[i];
        IMFMediaType *mt;OK(catalog->GetMediaTypeByIndex(i,&mt));OK(catalog->SetCurrentMediaType(mt));mt->Release();
        OK(src->Start(pd,&GUID_NULL,&pos));
        if(!i){
            OK(src->GetEvent(0,&e));OK(e->GetValue(&v));REQUIRE(v.vt==VT_UNKNOWN);
            OK(v.punkVal->QueryInterface(IID_IMFMediaStream,(void**)&st));PropVariantClear(&v);e->Release();
        }
        OK(st->GetEvent(0,&e));OK(e->GetType(&type));REQUIRE(type==MEStreamStarted);e->Release();
        DWORD bytes=p.w*p.h*3/2;
        InterlockedIncrement(&frame->seq);
        frame->activeWidth=p.w;frame->activeHeight=p.h;
        for(DWORD j=0;j<bytes;j++)pixels(frame)[j]=(BYTE)(j*7+j/211);
        frame->stamp=GetTickCount();InterlockedIncrement(&frame->seq);
        OK(st->RequestSample(NULL));OK(st->GetEvent(0,&e));OK(e->GetType(&type));REQUIRE(type==MEMediaSample);
        OK(e->GetValue(&v));e->Release();
        IMFSample *sample;OK(v.punkVal->QueryInterface(IID_IMFSample,(void**)&sample));
        LONGLONG duration;OK(sample->GetSampleDuration(&duration));REQUIRE(duration==10000000/p.fps);
        IMFMediaBuffer *buf;OK(sample->ConvertToContiguousBuffer(&buf));
        BYTE *b;DWORD len;OK(buf->Lock(&b,NULL,&len));REQUIRE(len==bytes&&!memcmp(b,pixels(frame),len));
        OK(buf->Unlock());buf->Release();sample->Release();PropVariantClear(&v);
        REQUIRE(!memcmp(&stats->mode,&p,sizeof(p))&&stats->samples==i+1&&stats->black==0);
    }
    catalog->Release();desc->Release();pd->Release();
    OK(src->Stop());st->Release();OK(src->Shutdown());src->Release();a->ShutdownObject();a->Release();
    UnmapViewOfFile(stats);CloseHandle(statsFile);
    puts("PASS dynamic MF 5 profiles through 4000x3000 exact NV12 bytes, duration and delivery feedback");
    UnmapViewOfFile(frame);CloseHandle(map);CloseHandle(file);
    MFShutdown();CoUninitialize();
    puts("PASS MF DLL 60 NV12 frames, stale black and resumed image");
}
