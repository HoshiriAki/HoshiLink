// SPDX-License-Identifier: Apache-2.0
// HoshiLink adaptation of the MF52 experimental camera bridge.
#define CLSID_TEXT L"{C83EB462-5CCA-4312-8991-7BB46E130C92}"
#define WIDTH 1920
#define HEIGHT 1080
#define YLEN (WIDTH * HEIGHT)
#define LEN (YLEN * 3 / 2)
#include "frame.inc"
typedef struct { DWORD w,h,fps,pixel; } Profile;
typedef struct {
  volatile LONG seq;
  DWORD stamp,activeWidth,activeHeight;
  DWORD magic,capacity,preferred,count;
  Profile profiles[HL_MAXMODES];
} Frame;
static BYTE *pixels(Frame *f){return (BYTE*)f+HL_FRAMEHEADER;}
static int validSize(unsigned w,unsigned h){
  return w>=2 && h>=2 && w<=HL_MAXAXIS && h<=HL_MAXAXIS && !((w|h)&1) && w*h<=HL_MAXPIXELS;
}
static int validProfile(Profile p){
  return validSize(p.w,p.h)&&p.fps>0&&p.fps<=HL_MAXFPS&&p.pixel<3;
}
static HANDLE frameFile(BOOL write) {
  WCHAR path[MAX_PATH];
  DWORD n = GetEnvironmentVariableW(L"ProgramData", path, MAX_PATH);
  if (!n || n > MAX_PATH - 48)
    return INVALID_HANDLE_VALUE;
  lstrcatW(path, L"\\ScrcpyMF52-Frames\\live35.nv12");
  return CreateFileW(
      path, write ? GENERIC_READ | GENERIC_WRITE | DELETE : GENERIC_READ,
      FILE_SHARE_READ | FILE_SHARE_DELETE | (write ? 0 : FILE_SHARE_WRITE),
      NULL, write ? CREATE_NEW : OPEN_EXISTING,
      write ? FILE_ATTRIBUTE_TEMPORARY | FILE_FLAG_DELETE_ON_CLOSE
            : FILE_ATTRIBUTE_NORMAL,
      NULL);
}
