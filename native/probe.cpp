// SPDX-License-Identifier: Apache-2.0
// HoshiLink adaptation of the MF52 experimental camera bridge.
#include <initguid.h>
#include <mfapi.h>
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
int main() {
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
    if (len < 1920 * 1080 * 3 / 2) {
      printf("FAIL length %lu\n", len);
      return 3;
    }
    unsigned hash = 0;
    bool visible = false;
    for (unsigned j = 0; j < 1920 * 1080; j += 257) {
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
