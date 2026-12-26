// Exercise the compiled media-source DLL without registration, hardware or a session camera.
#include <windows.h>
#include <initguid.h>
#include <mfapi.h>
#include <mfidl.h>
#include <stdio.h>
#include "shared.h"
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
    HANDLE map=CreateFileMappingW(file,NULL,PAGE_READWRITE,0,sizeof(Frame),NULL);REQUIRE(map);
    Frame *frame=(Frame*)MapViewOfFile(map,FILE_MAP_WRITE,0,0,sizeof(Frame));REQUIRE(frame);
    PROPVARIANT pos={};OK(src->Start(pd,&GUID_NULL,&pos));pd->Release();
    IMFMediaEvent *e;OK(src->GetEvent(0,&e));
    MediaEventType type;OK(e->GetType(&type));REQUIRE(type==MENewStream);
    PROPVARIANT v={};OK(e->GetValue(&v));REQUIRE(v.vt==VT_UNKNOWN);
    IMFMediaStream *st;OK(v.punkVal->QueryInterface(IID_IMFMediaStream,(void**)&st));
    PropVariantClear(&v);e->Release();
    OK(st->GetEvent(0,&e));OK(e->GetType(&type));REQUIRE(type==MEStreamStarted);e->Release();
    for(int n=0;n<62;n++){
        InterlockedIncrement(&frame->seq);
        memset(frame->data,16+n,YLEN);
        frame->data[0]=235;frame->data[WIDTH-1]=81;
        memset(frame->data+YLEN,128,LEN-YLEN);
        frame->data[YLEN]=90;frame->data[YLEN+1]=240;
        frame->stamp=GetTickCount()-(n==60?2000:0);
        InterlockedIncrement(&frame->seq);
        OK(st->RequestSample(NULL));OK(st->GetEvent(0,&e));
        OK(e->GetType(&type));REQUIRE(type==MEMediaSample);
        OK(e->GetValue(&v));REQUIRE(v.vt==VT_UNKNOWN);
        IMFSample *sample;OK(v.punkVal->QueryInterface(IID_IMFSample,(void**)&sample));
        IMFMediaBuffer *buf;OK(sample->ConvertToContiguousBuffer(&buf));
        BYTE *b;DWORD len;OK(buf->Lock(&b,NULL,&len));REQUIRE(len==LEN);
        if(n==60){REQUIRE(b[0]==16 && b[YLEN]==128);}
        else REQUIRE(!memcmp(b,frame->data,LEN));
        OK(buf->Unlock());buf->Release();sample->Release();PropVariantClear(&v);e->Release();
    }
    OK(src->Stop());st->Release();OK(src->Shutdown());src->Release();a->ShutdownObject();a->Release();
    UnmapViewOfFile(frame);CloseHandle(map);CloseHandle(file);
    MFShutdown();CoUninitialize();
    puts("PASS MF DLL 60 NV12 frames, stale black and resumed image");
}
