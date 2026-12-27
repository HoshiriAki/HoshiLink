// SPDX-License-Identifier: Apache-2.0
// HoshiLink adaptation of the MF52 experimental camera bridge.
#include "sink.c"
#include <stdio.h>
static volatile LONG exiting;
static BOOL WINAPI signal_stop(DWORD reason) {
  InterlockedExchange(&exiting, 1);
  return TRUE;
}
int main(void) {
  static BYTE data[LEN];
  AVFrame f = {0};
  f.width = WIDTH;
  f.height = HEIGHT;
  f.format = AV_PIX_FMT_YUV420P;
  f.data[0] = data;
  f.data[1] = data + YLEN;
  f.data[2] = data + YLEN + YLEN / 4;
  f.linesize[0] = WIDTH;
  f.linesize[1] = f.linesize[2] = WIDTH / 2;
  const BYTE bars[3][8] = {{235, 210, 170, 145, 106, 81, 41, 16},
                           {128, 16, 166, 54, 202, 90, 240, 128},
                           {128, 146, 16, 34, 222, 240, 110, 128}};
  for (int i = 0; i < 3; i++)
    for (int y = 0; y < (i ? HEIGHT / 2 : HEIGHT); y++)
      for (int x = 0; x < f.linesize[i]; x++)
        f.data[i][y * f.linesize[i] + x] = bars[i][x * 8 / f.linesize[i]];
  SetConsoleCtrlHandler(signal_stop, TRUE);
  if (!startvc(NULL, NULL, NULL)){reportStartup();return 1;}
  puts("Open scrcpy MF 5.2 in Camera or VTube Studio. Expect color bars with "
       "moving marker. Ctrl+C stops.");
  for (int i = 0; !exiting; i = (i + 1) % 120) {
    HANDLE input=GetStdHandle(STD_INPUT_HANDLE);
    if(GetFileType(input)==FILE_TYPE_PIPE) {
      DWORD pending=0;
      if(!PeekNamedPipe(input,NULL,0,NULL,&pending,NULL) || pending) break;
    }
    for (int y = 980; y < 1050; y++) {
      memset(data + y * WIDTH, 16, WIDTH);
      memset(data + y * WIDTH + i * 16, 235, 16);
    }
    if (sendframe(NULL, &f) != SC_SINK_OK) {
      finish(NULL);
      return 2;
    }
    Sleep(33);
  }
  finish(NULL);
  return 0;
}
