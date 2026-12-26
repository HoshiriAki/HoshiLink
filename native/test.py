import sys,os
import pathlib,subprocess
p=pathlib.Path
s=p('sink.c').read_text()
body=s[s.index('static enum sc_sink_result sendframe'):s.index('static const struct sc_frame_sink_ops')]
test=r'''
#include <assert.h>
#include <string.h>
#include <stdio.h>
#include <libavutil/frame.h>
typedef unsigned char BYTE;
typedef int LONG;
typedef unsigned DWORD;
struct sc_frame_sink;
enum sc_sink_result{SC_SINK_OK,SC_SINK_KO};
#define LOGI(...) ((void)0)
#define LOGE(...) ((void)0)
#define GetTickCount() 123
#define InterlockedIncrement(p) ++*(p)
'''+p('shared.h').read_text().split('static HANDLE')[0]+'''
static Frame storage,*frame=&storage;
'''+body+r'''
int main(){
 static BYTE lum[HEIGHT][WIDTH+16],a[HEIGHT/2][WIDTH+32],b[HEIGHT/2][WIDTH/2+8];
 AVFrame f={.width=WIDTH,.height=HEIGHT,.data={lum[0],a[0],b[0]},.linesize={WIDTH+16,WIDTH+32,WIDTH/2+8}};
 for(int y=0;y<HEIGHT;y++)for(int x=0;x<WIDTH;x++)lum[y][x]=(x+y)%256;
 int formats[]={AV_PIX_FMT_YUV420P,AV_PIX_FMT_YUVJ420P,AV_PIX_FMT_NV12};
 for(int k=0;k<3;k++){
 f.format=formats[k];
 for(int y=0;y<HEIGHT/2;y++)for(int x=0;x<WIDTH/2;x++){
  if(k==2){a[y][2*x]=y;a[y][2*x+1]=x;}else{a[y][x]=y;b[y][x]=x;}
 }
 assert(sendframe(0,&f)==SC_SINK_OK);
 for(int y=0;y<HEIGHT;y++)assert(!memcmp(frame->data+y*WIDTH,lum[y],WIDTH));
 for(int y=0;y<HEIGHT/2;y++)for(int x=0;x<WIDTH/2;x++){
 int j=YLEN+y*WIDTH+2*x;assert(frame->data[j]==(BYTE)y&&frame->data[j+1]==(BYTE)x);}
 assert(frame->seq==2*(k+1));}
 f.width=1280;f.height=960;assert(sendframe(0,&f)==SC_SINK_OK);
 assert(frame->data[0]==16 && frame->data[YLEN]==128 && frame->data[240]==lum[0][0]);
 f.width=1279;assert(sendframe(0,&f)==SC_SINK_KO);f.width=WIDTH;f.format=AV_PIX_FMT_RGB24;
 assert(sendframe(0,&f)==SC_SINK_KO&&frame->seq==8);
 puts("PASS host sendframe: padded I420, YUVJ420P, NV12 byte comparison, 4:3 letterbox, odd size and format rejected");
}
'''
p('host.c').write_text(test)
subprocess.run(([sys.executable,'-m','ziglang','cc','-target','x86_64-windows-gnu'] if os.name=='nt' else ['gcc'])+['-O2','-Iffmpeg-9.1','host.c','-o','host.exe' if os.name=='nt' else 'host'],check=True)
subprocess.run(['./host.exe' if os.name=='nt' else './host'],check=True)
