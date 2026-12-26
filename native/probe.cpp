// SPDX-License-Identifier: Apache-2.0
// HoshiLink adaptation of the MF52 experimental camera bridge.
#include <initguid.h>
#include <mfapi.h>
#include <mferror.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <stdio.h>
#include <windows.h>
#define CHECK(x)                                                               \
  do {                                                                         \
    HRESULT hr = (x);                                                          \
    if (FAILED(hr)) {                                                          \
      printf("FAIL %s HRESULT=%08lx\n", #x, (unsigned long)hr);                \
      return 1;                                                                \
    }                                                                          \
  } while (0)
int main(int argc,char **argv) {
  CHECK(CoInitializeEx(nullptr, COINIT_MULTITHREADED));
  CHECK(MFStartup(MF_VERSION));
  IMFAttributes *a;
  CHECK(MFCreateAttributes(&a, 1));
  CHECK(a->SetGUID(MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE,
                   MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_GUID));
  IMFActivate **list;
  UINT32 n;
  CHECK(MFEnumDeviceSources(a, &list, &n));
  a->Release();
  IMFActivate *chosen = nullptr;
  for (UINT32 i = 0; i < n; i++) {
    WCHAR name[512] = {};
    if (SUCCEEDED(list[i]->GetString(MF_DEVSOURCE_ATTRIBUTE_FRIENDLY_NAME, name,
                                     512, nullptr)) &&
        wcsstr(name, L"scrcpy MF 5.2") && !chosen)
      chosen = list[i];
    else
      list[i]->Release();
  }
  CoTaskMemFree(list);
  if (!chosen) {
    puts("FAIL scrcpy MF 5.2 not found; start pattern or camera first.");
    return 2;
  }
  puts("PASS enumeration");
  IMFMediaSource *src;
  CHECK(chosen->ActivateObject(IID_IMFMediaSource, (void **)&src));
  IMFSourceReader *r;
  CHECK(MFCreateSourceReaderFromMediaSource(src, nullptr, &r));
  puts("PASS reader created");
  DWORD width=0,height=0,bytes=0,step=1;
  if(argc==2){
    bool found=false;
    for(DWORD i=0;;i++){
      IMFMediaType *type=nullptr;
      HRESULT hr=r->GetNativeMediaType(MF_SOURCE_READER_FIRST_VIDEO_STREAM,i,&type);
      if(hr==MF_E_NO_MORE_TYPES)break;
      CHECK(hr);
      GUID sub;UINT64 size,rate;
      CHECK(type->GetGUID(MF_MT_SUBTYPE,&sub));CHECK(type->GetUINT64(MF_MT_FRAME_SIZE,&size));
      CHECK(type->GetUINT64(MF_MT_FRAME_RATE,&rate));
      bool match=size==((1280ULL<<32)|720) && (rate>>32)==30*(UINT64)(DWORD)rate &&
         sub==(!strcmp(argv[1],"YUY2")?MFVideoFormat_YUY2:MFVideoFormat_NV12);
      if(match){CHECK(r->SetCurrentMediaType(MF_SOURCE_READER_FIRST_VIDEO_STREAM,NULL,type));found=true;}
      type->Release();
      if(found)break;
    }
    if(!found){printf("FAIL requested 1280x720 30 %s unavailable\n",argv[1]);return 5;}
  }
  IMFMediaType *active;CHECK(r->GetCurrentMediaType(MF_SOURCE_READER_FIRST_VIDEO_STREAM,&active));
  GUID sub;UINT64 size,rate;
  CHECK(active->GetGUID(MF_MT_SUBTYPE,&sub));CHECK(active->GetUINT64(MF_MT_FRAME_SIZE,&size));
  CHECK(active->GetUINT64(MF_MT_FRAME_RATE,&rate));active->Release();
  width=size>>32;height=(DWORD)size;
  if(sub==MFVideoFormat_YUY2)step=2;
  else if(sub==MFVideoFormat_RGB32)step=4;
  else if(sub!=MFVideoFormat_NV12)return 6;
  bytes=step==1?width*height*3/2:width*height*step;
  printf("MF selected %lux%lu %lu/%lu %s\n",width,height,(DWORD)(rate>>32),(DWORD)rate,step==1?"NV12":step==2?"YUY2":"RGB32");
  if(argc==2&&(width!=1280||height!=720||(rate>>32)!=30*(UINT64)(DWORD)rate||step!=(!strcmp(argv[1],"YUY2")?2:1)))return 7;
  int frames = 0, nonblack = 0, changes = 0;
  unsigned last = 0;
  for (int i = 0; i < 100 && frames < 60; i++) {
    DWORD flags = 0;
    IMFSample *s = nullptr;
    CHECK(r->ReadSample(MF_SOURCE_READER_FIRST_VIDEO_STREAM, 0, nullptr, &flags,
                        nullptr, &s));
    if (!s)
      continue;
    IMFMediaBuffer *b;
    CHECK(s->ConvertToContiguousBuffer(&b));
    BYTE *p;
    DWORD len;
    CHECK(b->Lock(&p, nullptr, &len));
    if (len < bytes) {
      printf("FAIL length %lu\n", len);
      return 3;
    }
    unsigned hash = 0;
    bool visible = false;
    for (unsigned j = 0; j < width*height*step; j += 257*step) {
      hash = hash * 31 + p[j];
      if (p[j] > 30)
        visible = true;
    }
    nonblack += visible;
    changes += frames && last != hash;
    last = hash;
    CHECK(b->Unlock());
    b->Release();
    s->Release();
    frames++;
  }
  printf("frames=%d nonblack=%d changes=%d\n", frames, nonblack, changes);
  r->Release();
  chosen->ShutdownObject();
  src->Release();
  chosen->Release();
  MFShutdown();
  CoUninitialize();
  if (frames != 60 || !nonblack || !changes) {
    puts("FAIL no live motion. Check frame access and lighting.");
    return 4;
  }
  puts("PASS moving video through Windows MF");
  return 0;
}
