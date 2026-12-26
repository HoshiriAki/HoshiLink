// SPDX-License-Identifier: Apache-2.0
// HoshiLink adaptation of the MF52 experimental camera bridge.
#include <windows.h>
#include <initguid.h>
#include <mfapi.h>
#include <mferror.h>
#include <mfidl.h>
#include <mftransform.h>
#include <windows.h>
#include "shared.h"
void *operator new(size_t n) {
  void *p = HeapAlloc(GetProcessHeap(), HEAP_ZERO_MEMORY, n);
  if (!p)
    RaiseFailFastException(nullptr, nullptr, 0);
  return p;
}
void operator delete(void *p) noexcept { HeapFree(GetProcessHeap(), 0, p); }
void operator delete(void *p, size_t) noexcept { ::operator delete(p); }
template <class T> struct Ptr {
  T *p = nullptr;
  ~Ptr() {
    if (p)
      p->Release();
  }
  T **out() { return &p; }
  T *operator->() const { return p; }
  HRESULT get(T **v) {
    if (!v)
      return E_POINTER;
    *v = p;
    if (!p)
      return MF_E_SHUTDOWN;
    p->AddRef();
    return S_OK;
  }
};
#define TRY(expr)                                                              \
  do {                                                                         \
    HRESULT result = (expr);                                                   \
    if (FAILED(result))                                                        \
      return result;                                                           \
  } while (0)
static LONG instances;
#define REFCOUNT(T)                                                            \
  LONG refs = 1;                                                               \
  T() { InterlockedIncrement(&instances); }                                    \
  ULONG WINAPI AddRef() override { return InterlockedIncrement(&refs); }       \
  ULONG WINAPI Release() override {                                            \
    LONG n = InterlockedDecrement(&refs);                                      \
    if (!n) {                                                                  \
      delete this;                                                             \
      InterlockedDecrement(&instances);                                        \
    }                                                                          \
    return n;                                                                  \
  }
#define EVENTS                                                                 \
  Ptr<IMFMediaEventQueue> q;                                                   \
  HRESULT WINAPI GetEvent(DWORD f, IMFMediaEvent **e) override {               \
    return q->GetEvent(f, e);                                                  \
  }                                                                            \
  HRESULT WINAPI BeginGetEvent(IMFAsyncCallback *c, IUnknown *u) override {    \
    return q->BeginGetEvent(c, u);                                             \
  }                                                                            \
  HRESULT WINAPI EndGetEvent(IMFAsyncResult *r, IMFMediaEvent **e) override {  \
    return q->EndGetEvent(r, e);                                               \
  }                                                                            \
  HRESULT WINAPI QueueEvent(MediaEventType t, REFGUID g, HRESULT h,            \
                            const PROPVARIANT *p) override {                   \
    return q->QueueEventParamVar(t, g, h, p);                                  \
  }
static GUID stream2 = {0xc5bc37d6,
                       0x75c7,
                       0x46a1,
                       {0xa1, 0x32, 0x81, 0xb5, 0xf7, 0x23, 0xc2, 0x0f}};
static GUID allocator = {0xda62b958,
                         0x3a38,
                         0x4a97,
                         {0xbd, 0x27, 0x14, 0x9c, 0x64, 0x0c, 0x07, 0x71}};
static GUID category = {
    0x2939e7b8, 0xa62e, 0x4579, {0xb6, 0x74, 0xd4, 7, 0x3d, 0xfa, 0xbb, 0xba}};
static GUID pin = {
    0xfb6c4281, 0x0353, 0x11d1, {0x90, 0x5f, 0, 0, 0xc0, 0xcc, 0x16, 0xba}};
static GUID streamid = {
    0x11bd5120, 0xd124, 0x446b, {0x88, 0xe6, 0x17, 6, 2, 0x57, 0xff, 0xf9}};
static GUID shared = {0x1cb378e9,
                      0xb279,
                      0x41d4,
                      {0xaf, 0x97, 0x34, 0xa2, 0x43, 0xe6, 0x83, 0x20}};
static GUID color = {
    0x17145fd1, 0x1b2b, 0x423c, {0x80, 1, 0x2b, 0x68, 0x33, 0xed, 0x35, 0x88}};
struct Alloc : IUnknown {
  virtual HRESULT WINAPI SetDefaultAllocator(DWORD, IUnknown *) = 0;
  virtual HRESULT WINAPI GetAllocatorUsage(DWORD, DWORD *, int *) = 0;
};
struct Guard {
  SRWLOCK *l;
  Guard(SRWLOCK *p) : l(p) { AcquireSRWLockExclusive(l); }
  ~Guard() { ReleaseSRWLockExclusive(l); }
};
struct Stream : IMFMediaStream {
  IMFMediaSource *parent = nullptr;
  Ptr<IMFStreamDescriptor> desc;
  Frame *frame = nullptr;
  LONGLONG next = 0;
  LONG state = 0;
  SRWLOCK lock = SRWLOCK_INIT;
  ~Stream() {
    if (frame)
      UnmapViewOfFile(frame);
  }
  EVENTS
  ULONG WINAPI AddRef() override { return parent->AddRef(); }
  ULONG WINAPI Release() override { return parent->Release(); }
  HRESULT WINAPI QueryInterface(REFIID i, void **o) override {
    if (!o)
      return E_POINTER;
    *o = nullptr;
    if (i != IID_IUnknown && i != IID_IMFMediaEventGenerator &&
        i != IID_IMFMediaStream && i != stream2)
      return E_NOINTERFACE;
    *o = this;
    AddRef();
    return S_OK;
  }
  HRESULT WINAPI GetMediaSource(IMFMediaSource **o) override {
    if (!o)
      return E_POINTER;
    *o = parent;
    AddRef();
    return S_OK;
  }
  HRESULT WINAPI GetStreamDescriptor(IMFStreamDescriptor **o) override {
    return desc.get(o);
  }
  HRESULT WINAPI RequestSample(IUnknown *token) override {
    Guard guard(&lock);
    if (state != MF_STREAM_STATE_RUNNING)
      return MF_E_INVALIDREQUEST;
    LONGLONG now = MFGetSystemTime();
    if (next > now && next - now < 500000)
      Sleep((DWORD)((next - now) / 10000));
    now = MFGetSystemTime();
    next = (next > now - 333333 ? next : now) + 333333;
    Ptr<IMFSample> s;
    Ptr<IMFMediaBuffer> b;
    BYTE *p;
    TRY(MFCreateSample(s.out()));
    TRY(MFCreateMemoryBuffer(LEN, b.out()));
    TRY(b->Lock(&p, nullptr, nullptr));
    if (!frame) {
      HANDLE h = frameFile(FALSE);
      if (h != INVALID_HANDLE_VALUE) {
        HANDLE m = CreateFileMappingW(h, nullptr, PAGE_READONLY, 0, 0, nullptr);
        CloseHandle(h);
        if (m) {
          frame = (Frame *)MapViewOfFile(m, FILE_MAP_READ, 0, 0, sizeof(Frame));
          CloseHandle(m);
        }
      }
    }
    bool ok = false;
    if (frame) {
      for (int k = 0; k < 4; k++) {
        LONG seq = frame->seq;
        MemoryBarrier();
        if (!seq || (GetTickCount() - frame->stamp) > 1000)
          break;
        if (seq & 1) {
          Sleep(1);
          continue;
        }
        memcpy(p, frame->data, LEN);
        MemoryBarrier();
        if (seq == frame->seq) {
          ok = true;
          break;
        }
      }
      if (!ok) {
        UnmapViewOfFile(frame);
        frame = nullptr;
      }
    }
    if (!ok) {
      memset(p, 16, YLEN);
      memset(p + YLEN, 128, LEN - YLEN);
    }
    TRY(b->Unlock());
    TRY(b->SetCurrentLength(LEN));
    TRY(s->AddBuffer(b.p));
    TRY(s->SetSampleTime(now));
    TRY(s->SetSampleDuration(333333));
    if (token)
      TRY(s->SetUnknown(MFSampleExtension_Token, token));
    return q->QueueEventParamUnk(MEMediaSample, GUID_NULL, S_OK, s.p);
  }
  virtual HRESULT WINAPI SetStreamState(MF_STREAM_STATE v) {
    Guard guard(&lock);
    state = v;
    return S_OK;
  }
  virtual HRESULT WINAPI GetStreamState(MF_STREAM_STATE *v) {
    if (!v)
      return E_POINTER;
    Guard guard(&lock);
    *v = (MF_STREAM_STATE)state;
    return S_OK;
  }
};
static GUID kscontrol = {
    0x28f54685, 0x06fd, 0x11d2, {0xb2, 0x7a, 0, 0xa0, 0xc9, 0x22, 0x31, 0x96}};
struct KSC : IUnknown {
  virtual HRESULT WINAPI KsProperty(void *, ULONG, void *, ULONG, ULONG *) = 0;
  virtual HRESULT WINAPI KsMethod(void *, ULONG, void *, ULONG, ULONG *) = 0;
  virtual HRESULT WINAPI KsEvent(void *, ULONG, void *, ULONG, ULONG *) = 0;
};
struct Source final : IMFMediaSourceEx,
                      Alloc,
                      IMFGetService,
                      KSC,
                      IMFAttributes {
#include "attrs.inc"
  HRESULT WINAPI GetService(REFGUID, REFIID, void **o) override {
    if (o)
      *o = nullptr;
    return MF_E_UNSUPPORTED_SERVICE;
  }
  static HRESULT unsupported(ULONG *n) {
    if (n)
      *n = 0;
    return HRESULT_FROM_WIN32(ERROR_SET_NOT_FOUND);
  }
  HRESULT WINAPI KsProperty(void *, ULONG, void *, ULONG, ULONG *n) override {
    return unsupported(n);
  }
  HRESULT WINAPI KsMethod(void *, ULONG, void *, ULONG, ULONG *n) override {
    return unsupported(n);
  }
  HRESULT WINAPI KsEvent(void *, ULONG, void *, ULONG, ULONG *n) override {
    return unsupported(n);
  }
  REFCOUNT(Source)
  EVENTS
  Stream stream;
  Ptr<IMFAttributes> attrs, sa;
  Ptr<IMFPresentationDescriptor> pd;
  SRWLOCK lock = SRWLOCK_INIT;
  bool closed = false, started = false;
  HRESULT init(IMFAttributes *a) {
    stream.parent = this;
    TRY(MFCreateEventQueue(q.out()));
    TRY(MFCreateEventQueue(stream.q.out()));
    TRY(MFCreateAttributes(attrs.out(), 8));
    TRY(a->CopyAllItems(attrs.p));
    TRY(attrs->SetGUID(MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE,
                       MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_GUID));
    TRY(MFCreateAttributes(sa.out(), 8));
    TRY(sa->SetGUID(category, pin));
    TRY(sa->SetUINT32(streamid, 0));
    TRY(sa->SetUINT32(shared, 1));
    TRY(sa->SetUINT32(color, 1));
    Ptr<IMFMediaType> mt;
    TRY(MFCreateMediaType(mt.out()));
    TRY(mt->SetGUID(MF_MT_MAJOR_TYPE, MFMediaType_Video));
    TRY(mt->SetGUID(MF_MT_SUBTYPE, MFVideoFormat_NV12));
    TRY(mt->SetUINT64(MF_MT_FRAME_SIZE, ((UINT64)WIDTH << 32) | HEIGHT));
    TRY(mt->SetUINT64(MF_MT_FRAME_RATE, ((UINT64)30 << 32) | 1));
    TRY(mt->SetUINT64(MF_MT_PIXEL_ASPECT_RATIO, (1ULL << 32) | 1));
    TRY(mt->SetUINT32(MF_MT_INTERLACE_MODE, MFVideoInterlace_Progressive));
    TRY(mt->SetUINT32(MF_MT_DEFAULT_STRIDE, WIDTH));
    TRY(mt->SetUINT32(MF_MT_SAMPLE_SIZE, LEN));
    TRY(mt->SetUINT32(MF_MT_FIXED_SIZE_SAMPLES, 1));
    TRY(mt->SetUINT32(MF_MT_ALL_SAMPLES_INDEPENDENT, 1));
    TRY(MFCreateStreamDescriptor(0, 1, &mt.p, stream.desc.out()));
    TRY(sa->CopyAllItems(stream.desc.p));
    Ptr<IMFMediaTypeHandler> mh;
    TRY(stream.desc->GetMediaTypeHandler(mh.out()));
    TRY(mh->SetCurrentMediaType(mt.p));
    TRY(MFCreatePresentationDescriptor(1, &stream.desc.p, pd.out()));
    return pd->SelectStream(0);
  }
  HRESULT WINAPI QueryInterface(REFIID i, void **o) override {
    if (!o)
      return E_POINTER;
    *o = nullptr;
    if (i == IID_IUnknown || i == IID_IMFMediaEventGenerator ||
        i == IID_IMFMediaSource || i == IID_IMFMediaSourceEx)
      *o = (IMFMediaSourceEx *)this;
    else if (i == kscontrol)
      *o = (KSC *)this;
    else if (i == IID_IMFGetService)
      *o = (IMFGetService *)this;
    else if (i == IID_IMFAttributes)
      *o = (IMFAttributes *)this;
    else if (i == allocator)
      *o = (Alloc *)this;
    else
      return E_NOINTERFACE;
    AddRef();
    return S_OK;
  }
  HRESULT WINAPI GetCharacteristics(DWORD *x) override {
    if (!x)
      return E_POINTER;
    *x = MFMEDIASOURCE_IS_LIVE;
    return S_OK;
  }
  HRESULT WINAPI
  CreatePresentationDescriptor(IMFPresentationDescriptor **o) override {
    return pd->Clone(o);
  }
  HRESULT WINAPI Start(IMFPresentationDescriptor *d, const GUID *g,
                       const PROPVARIANT *v) override {
    Guard guard(&lock);
    if (closed)
      return MF_E_SHUTDOWN;
    if (!d || !v)
      return E_POINTER;
    if (g && *g != GUID_NULL)
      return MF_E_UNSUPPORTED_TIME_FORMAT;
    TRY(stream.SetStreamState(MF_STREAM_STATE_RUNNING));
    TRY(q->QueueEventParamUnk(started ? MEUpdatedStream : MENewStream,
                              GUID_NULL, S_OK, &stream));
    started = true;
    PROPVARIANT t = {};
    t.vt = VT_I8;
    t.hVal.QuadPart = MFGetSystemTime();
    TRY(stream.QueueEvent(MEStreamStarted, GUID_NULL, S_OK, &t));
    return QueueEvent(MESourceStarted, GUID_NULL, S_OK, &t);
  }
  HRESULT WINAPI Stop() override {
    Guard guard(&lock);
    if (closed)
      return MF_E_SHUTDOWN;
    stream.SetStreamState(MF_STREAM_STATE_STOPPED);
    TRY(stream.QueueEvent(MEStreamStopped, GUID_NULL, S_OK, nullptr));
    return QueueEvent(MESourceStopped, GUID_NULL, S_OK, nullptr);
  }
  HRESULT WINAPI Pause() override { return MF_E_INVALID_STATE_TRANSITION; }
  HRESULT WINAPI Shutdown() override {
    Guard guard(&lock);
    if (closed)
      return S_OK;
    closed = true;
    stream.SetStreamState(MF_STREAM_STATE_STOPPED);
    stream.q->Shutdown();
    return q->Shutdown();
  }
  HRESULT WINAPI GetSourceAttributes(IMFAttributes **o) override {
    return attrs.get(o);
  }
  HRESULT WINAPI GetStreamAttributes(DWORD i, IMFAttributes **o) override {
    return i ? MF_E_INVALIDSTREAMNUMBER : sa.get(o);
  }
  HRESULT WINAPI SetD3DManager(IUnknown *) override { return S_OK; }
  HRESULT WINAPI SetDefaultAllocator(DWORD, IUnknown *) override {
    return S_OK;
  }
  HRESULT WINAPI GetAllocatorUsage(DWORD i, DWORD *in, int *u) override {
    if (!in || !u)
      return E_POINTER;
    *in = i;
    *u = 1;
    return S_OK;
  }
};
struct Activate final : IMFActivate {
  REFCOUNT(Activate)
  Ptr<IMFAttributes> attrs;
  Ptr<Source> src;
  SRWLOCK lock = SRWLOCK_INIT;
#include "attrs.inc"
  HRESULT WINAPI QueryInterface(REFIID i, void **o) override {
    if (!o)
      return E_POINTER;
    *o = nullptr;
    if (i != IID_IUnknown && i != IID_IMFAttributes && i != IID_IMFActivate)
      return E_NOINTERFACE;
    *o = this;
    AddRef();
    return S_OK;
  }
  HRESULT WINAPI ActivateObject(REFIID i, void **o) override {
    Guard guard(&lock);
    if (!src.p) {
      Ptr<Source> temp;
      temp.p = new Source;
      TRY(temp->init(attrs.p));
      src.p = temp.p;
      temp.p = nullptr;
    }
    return src->QueryInterface(i, o);
  }
  HRESULT WINAPI ShutdownObject() override {
    Guard guard(&lock);
    if (src.p) {
      src->Shutdown();
      src->Release();
      src.p = nullptr;
    }
    return S_OK;
  }
  HRESULT WINAPI DetachObject() override {
    Guard guard(&lock);
    if (src.p) {
      src->Release();
      src.p = nullptr;
    }
    return S_OK;
  }
};
struct Factory final : IClassFactory {
  REFCOUNT(Factory)
  HRESULT WINAPI QueryInterface(REFIID i, void **o) override {
    if (!o)
      return E_POINTER;
    *o = nullptr;
    if (i != IID_IUnknown && i != IID_IClassFactory)
      return E_NOINTERFACE;
    *o = this;
    AddRef();
    return S_OK;
  }
  HRESULT WINAPI CreateInstance(IUnknown *outer, REFIID i, void **o) override {
    if (outer)
      return CLASS_E_NOAGGREGATION;
    Ptr<Activate> a;
    a.p = new Activate;
    TRY(MFCreateAttributes(a->attrs.out(), 8));
    GUID id;
    TRY(CLSIDFromString(CLSID_TEXT, &id));
    TRY(a->SetGUID(MFT_TRANSFORM_CLSID_Attribute, id));
    return a->QueryInterface(i, o);
  }
  HRESULT WINAPI LockServer(BOOL b) override {
    InterlockedExchangeAdd(&instances, b ? 1 : -1);
    return S_OK;
  }
};
extern "C" __declspec(dllexport) HRESULT WINAPI DllCanUnloadNow() {
  return instances ? S_FALSE : S_OK;
}
extern "C" __declspec(dllexport) HRESULT WINAPI DllGetClassObject(REFCLSID c,
                                                                  REFIID i,
                                                                  void **o) {
  GUID id;
  TRY(CLSIDFromString(CLSID_TEXT, &id));
  if (c != id)
    return CLASS_E_CLASSNOTAVAILABLE;
  Ptr<Factory> f;
  f.p = new Factory;
  return f->QueryInterface(i, o);
}
