// SPDX-License-Identifier: Apache-2.0
// HoshiLink adaptation of the MF52 experimental camera bridge.
#include "trait/frame_sink.h"
#include "util/log.h"
#include <mfapi.h>
#include <windows.h>
#include "shared.h"
#include <stdlib.h>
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
      SecureZeroMemory(frame, sizeof(Frame));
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
static bool startvc(struct sc_frame_sink *s, const AVCodecContext *c,
                    const struct sc_stream_session *v) {
  char raw[96]={0};
  DWORD count=GetEnvironmentVariableA("HOSHI_MAP",raw,sizeof(raw));
  if(count>=sizeof(raw))return false;
  if (!owner && count) {
    HANDLE h=OpenFileMappingA(FILE_MAP_WRITE,FALSE,raw);
    if(!h)return false;
    frame = MapViewOfFile(h, FILE_MAP_WRITE, 0, 0, sizeof(Frame));
    CloseHandle(h);
    if (!frame) {
      LOGE("MF bridge map failed");
      return false;
    }
    LOGI("MF session attached to persistent host");
    return true;
  }
  HRESULT hr = CoInitializeEx(NULL, COINIT_MULTITHREADED);
  if (FAILED(hr))
    goto bad;
  com = TRUE;
  hr = MFStartup(MF_VERSION, MFSTARTUP_FULL);
  if (FAILED(hr))
    goto bad;
  mf = TRUE;
  file = frameFile(TRUE);
  if (file == INVALID_HANDLE_VALUE)
    goto systemerr;
  HANDLE mapping =
      CreateFileMappingA(file, NULL, PAGE_READWRITE, 0, sizeof(Frame), count ? raw : NULL);
  if(mapping && count && GetLastError()==ERROR_ALREADY_EXISTS){CloseHandle(mapping);goto systemerr;}
  if (!mapping)
    goto systemerr;
  frame = MapViewOfFile(mapping, FILE_MAP_WRITE, 0, 0, sizeof(Frame));
  if (owner)
    bridge = mapping;
  else
    CloseHandle(mapping);
  if (!frame)
    goto systemerr;
  char mode[16];
  DWORD mlen=GetEnvironmentVariableA("HOSHI_PROFILE",mode,sizeof(mode));
  if(mlen && mlen<sizeof(mode))frame->preferred=(DWORD)atoi(mode);
  dll =
      LoadLibraryExW(L"mfsensorgroup.dll", NULL, LOAD_LIBRARY_SEARCH_SYSTEM32);
  if (!dll)
    goto systemerr;
  CreateVC create = (CreateVC)GetProcAddress(dll, "MFCreateVirtualCamera");
  if (!create)
    goto systemerr;
  hr = create(0, 0, 0, L"scrcpy MF 5.2", CLSID_TEXT, NULL, 0, &cam);
  if (FAILED(hr))
    goto bad;
  hr = cam->ops->start(cam, NULL);
  if (FAILED(hr))
    goto bad;
  LOGI("MF camera started (current user, session only)");
  return true;
systemerr:
  hr = HRESULT_FROM_WIN32(GetLastError());
bad:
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
  InterlockedIncrement(&frame->seq);
  frame->activeWidth=WIDTH;frame->activeHeight=HEIGHT;
  BYTE *p = frame->data;
  if(f->width!=WIDTH||f->height!=HEIGHT){
    // Keep the MF media type and preserve the input aspect ratio.
    int w=WIDTH,h=HEIGHT;
    if(f->width*HEIGHT>f->height*WIDTH)h=(f->height*WIDTH/f->width)&~1;
    else w=(f->width*HEIGHT/f->height)&~1;
    if(w<2)w=2;
    if(h<2)h=2;
    frame->activeWidth=w;frame->activeHeight=h;
    int dx=((WIDTH-w)/2)&~1,dy=((HEIGHT-h)/2)&~1,cols[WIDTH];
    for(int x=0;x<w;x++)cols[x]=x*f->width/w;
    memset(p,16,YLEN);memset(p+YLEN,128,YLEN/2);
    for(int y=0;y<h;y++){
      int sy=y*f->height/h;
      BYTE *dst=p+(dy+y)*WIDTH+dx,*src=f->data[0]+sy*f->linesize[0];
      for(int x=0;x<w;x++)dst[x]=src[cols[x]];
      if(y&1)continue;
      dst=p+YLEN+((dy+y)/2)*WIDTH+dx;
      BYTE *u=f->data[1]+(sy/2)*f->linesize[1];
      for(int x=0;x<w;x+=2){
        int k=cols[x]>>1;
        if(f->format==AV_PIX_FMT_NV12){dst[x]=u[2*k];dst[x+1]=u[2*k+1];}
        else{dst[x]=u[k];dst[x+1]=f->data[2][(sy/2)*f->linesize[2]+k];}
      }
    }
  }else{
  for (int y = 0; y < HEIGHT; y++, p += WIDTH)
    memcpy(p, f->data[0] + y * f->linesize[0], WIDTH);
  for (int y = 0; y < HEIGHT / 2; y++, p += WIDTH) {
    BYTE *u = f->data[1] + y * f->linesize[1];
    if (f->format == AV_PIX_FMT_NV12)
      memcpy(p, u, WIDTH);
    else {
      BYTE *v = f->data[2] + y * f->linesize[2];
      for (int x = 0; x < WIDTH / 2; x++) {
        p[2 * x] = u[x];
        p[2 * x + 1] = v[x];
      }
    }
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
