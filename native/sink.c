// SPDX-License-Identifier: Apache-2.0
// HoshiLink adaptation of the MF52 experimental camera bridge.
#include "trait/frame_sink.h"
#include "util/log.h"
#include <mfapi.h>
#include <windows.h>
#include "shared.h"
#include <stdlib.h>
#include <stdio.h>
// Windows SDK IMFVirtualCamera inherits IMFAttributes. MinGW lacks
// mfvirtualcamera.h.
typedef struct Camera Camera;
typedef HRESULT(WINAPI *Action)(Camera *);
typedef struct {
  IMFAttributesVtbl base;
  void *add[3];
  HRESULT(WINAPI *start)(Camera *, void *);
  Action stop, remove;
  void *other[4];
  Action shutdown;
} CameraOps;
struct Camera {
  CameraOps *ops;
};
typedef HRESULT(WINAPI *CreateVC)(int, int, int, LPCWSTR, LPCWSTR, const GUID *,
                                  ULONG, Camera **);
static Camera *cam;
static HANDLE bridge;
static BOOL owner;
static Frame *frame;
static DWORD payload;
static Frame plan;
static int configure(void){
  char raw[24576];
  DWORD n=GetEnvironmentVariableA("HOSHI_MODES",raw,sizeof(raw));
  if(n>=sizeof(raw))return 0;
  plan.magic=HL_FRAMEMAGIC;
  plan.capacity=LEN;
  if(n){
    for(char *t=raw;*t;){
      Profile p;
      if(plan.count==HL_MAXMODES||sscanf(t,"%lux%lu@%lu/%lu",&p.w,&p.h,&p.fps,&p.pixel)!=4||!validProfile(p))return 0;
      plan.profiles[plan.count++]=p;
      t=strchr(t,';');if(!t)break;t++;
    }
    char cap[32];
    n=GetEnvironmentVariableA("HOSHI_CAPACITY",cap,sizeof(cap));
    if(!n||n>=sizeof(cap))return 0;
    plan.capacity=strtoul(cap,NULL,10);
    if(!plan.capacity||plan.capacity>HL_MAXPIXELS*3/2)return 0;
  }
  payload=plan.capacity;
  return 1;
}
static HANDLE file = INVALID_HANDLE_VALUE;
static HMODULE dll;
static BOOL com, mf;
static void finish(struct sc_frame_sink *s) {
  if (cam) {
    cam->ops->stop(cam);
    cam->ops->shutdown(cam);
    cam->ops->base.Release((IMFAttributes *)cam);
    cam = NULL;
  }
  if (dll) {
    FreeLibrary(dll);
    dll = NULL;
  }
  if (bridge) {
    CloseHandle(bridge);
    bridge = NULL;
  }
  if (frame) {
    if (file != INVALID_HANDLE_VALUE)
      SecureZeroMemory(frame, HL_FRAMEHEADER+payload);
    UnmapViewOfFile(frame);
    frame = NULL;
  }
  if (file != INVALID_HANDLE_VALUE) {
    CloseHandle(file);
    file = INVALID_HANDLE_VALUE;
  }
  if (mf) {
    MFShutdown();
    mf = FALSE;
  }
  if (com) {
    CoUninitialize();
    com = FALSE;
  }
}
static const char *startupStage="configuration";
static HRESULT startupCode=E_INVALIDARG;
static void reportStartup(void){
  printf("HLMF %s %08lx\n",startupStage,(unsigned long)startupCode);fflush(stdout);
}
static bool startvc(struct sc_frame_sink *s, const AVCodecContext *c,
                    const struct sc_stream_session *v) {
  char raw[96]={0};
  DWORD count=GetEnvironmentVariableA("HOSHI_MAP",raw,sizeof(raw));
  if(count>=sizeof(raw))return false;
  if(!configure())return false;
  if (!owner && count) {
    HANDLE h=OpenFileMappingA(FILE_MAP_WRITE,FALSE,raw);
    if(!h)return false;
    frame = MapViewOfFile(h, FILE_MAP_WRITE, 0, 0, HL_FRAMEHEADER+payload);
    CloseHandle(h);
    if (!frame) {
      LOGE("MF bridge map failed");
      return false;
    }
    if(frame->magic!=HL_FRAMEMAGIC||frame->capacity!=payload){UnmapViewOfFile(frame);frame=NULL;return false;}
    LOGI("MF session attached to persistent host");
    return true;
  }
  startupStage="com";
  HRESULT hr = CoInitializeEx(NULL, COINIT_MULTITHREADED);
  if (FAILED(hr))
    goto bad;
  com = TRUE;
  startupStage="mf";
  hr = MFStartup(MF_VERSION, MFSTARTUP_FULL);
  if (FAILED(hr))
    goto bad;
  mf = TRUE;
  startupStage="frame_file";
  // Frame Server may still be releasing the previous session. Never unlink a live file.
  for(unsigned attempt=0;;attempt++){
    file=frameFile(TRUE);
    if(file!=INVALID_HANDLE_VALUE)break;
    DWORD error=GetLastError();
    if(attempt>=8 || (error!=ERROR_SHARING_VIOLATION && error!=ERROR_FILE_EXISTS &&
       error!=ERROR_ALREADY_EXISTS && error!=ERROR_ACCESS_DENIED)){
      SetLastError(error);break;
    }
    Sleep(200);
  }
  if (file == INVALID_HANDLE_VALUE)
    goto systemerr;
  startupStage="mapping";
  HANDLE mapping =
      CreateFileMappingA(file, NULL, PAGE_READWRITE, 0, HL_FRAMEHEADER+payload, count ? raw : NULL);
  if(mapping && count && GetLastError()==ERROR_ALREADY_EXISTS){CloseHandle(mapping);SetLastError(ERROR_ALREADY_EXISTS);goto systemerr;}
  if (!mapping)
    goto systemerr;
  startupStage="view";
  frame = MapViewOfFile(mapping, FILE_MAP_WRITE, 0, 0, HL_FRAMEHEADER+payload);
  if (owner)
    bridge = mapping;
  else
    CloseHandle(mapping);
  if (!frame)
    goto systemerr;
  memcpy(frame,&plan,sizeof(plan));
  char mode[16];
  DWORD mlen=GetEnvironmentVariableA("HOSHI_PROFILE",mode,sizeof(mode));
  if(mlen && mlen<sizeof(mode))frame->preferred=(DWORD)atoi(mode);
  startupStage="library";
  dll =
      LoadLibraryExW(L"mfsensorgroup.dll", NULL, LOAD_LIBRARY_SEARCH_SYSTEM32);
  if (!dll)
    goto systemerr;
  startupStage="symbol";
  CreateVC create = (CreateVC)GetProcAddress(dll, "MFCreateVirtualCamera");
  if (!create)
    goto systemerr;
  startupStage="create";
  hr = create(0, 0, 0, L"scrcpy MF 5.2", CLSID_TEXT, NULL, 0, &cam);
  if (FAILED(hr))
    goto bad;
  startupStage="start";
  hr = cam->ops->start(cam, NULL);
  if (FAILED(hr))
    goto bad;
  LOGI("MF camera started (current user, session only)");
  return true;
systemerr:
  hr = HRESULT_FROM_WIN32(GetLastError());
bad:
  startupCode=hr;
  LOGE("MF startup failed 0x%08lx. Check setup, camera privacy and other "
       "sessions.",
       (unsigned long)hr);
  finish(s);
  return false;
}
static enum sc_sink_result sendframe(struct sc_frame_sink *s,
                                     const AVFrame *f) {
  if (f->width<2 || f->height<2 || f->width>16384 || f->height>16384 || (f->width&1) || (f->height&1) ||
      (f->format != AV_PIX_FMT_YUV420P && f->format != AV_PIX_FMT_YUVJ420P &&
       f->format != AV_PIX_FMT_NV12)) {
    LOGE("Expected even dimensions I420/NV12, got %dx%d fmt=%d", f->width, f->height,
         f->format);
    return SC_SINK_KO;
  }
  int w=f->width,h=f->height;
  if(!validSize(w,h)||(unsigned)(w*h*3/2)>payload)return SC_SINK_KO;
  InterlockedIncrement(&frame->seq);
  frame->activeWidth=w;frame->activeHeight=h;
  BYTE *p=pixels(frame);
  for(int y=0;y<h;y++,p+=w)memcpy(p,f->data[0]+y*f->linesize[0],w);
  for(int y=0;y<h/2;y++,p+=w){
    BYTE *u=f->data[1]+y*f->linesize[1];
    if(f->format==AV_PIX_FMT_NV12)memcpy(p,u,w);
    else{
      BYTE *v=f->data[2]+y*f->linesize[2];
      for(int x=0;x<w/2;x++){p[2*x]=u[x];p[2*x+1]=v[x];}
    }
  }
  frame->stamp = GetTickCount();
  InterlockedIncrement(&frame->seq);
  if (frame->seq == 2)
    LOGI("MF first video frame published");
  return SC_SINK_OK;
}
static const struct sc_frame_sink_ops ops = {
    .open = startvc, .close = finish, .push = sendframe};
struct sc_frame_sink win_mf_sink = {&ops};
