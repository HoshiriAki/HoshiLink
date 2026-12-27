import sys,os
import pathlib,subprocess
p=pathlib.Path
s=p('sink.c').read_text()
body=s[s.index('static enum sc_sink_result sendframe'):s.index('static const struct sc_frame_sink_ops')]
test=r'''
#include "../tests/check.h"
#include <stdlib.h>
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
static DWORD payload=LEN,storage[(HL_FRAMEHEADER+LEN)/4];
static Frame *frame=(Frame*)storage;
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
 HL_CHECK(sendframe(0,&f)==SC_SINK_OK);
 for(int y=0;y<HEIGHT;y++)HL_CHECK(!memcmp(pixels(frame)+y*WIDTH,lum[y],WIDTH));
 for(int y=0;y<HEIGHT/2;y++)for(int x=0;x<WIDTH/2;x++){
 int j=YLEN+y*WIDTH+2*x;HL_CHECK(pixels(frame)[j]==(BYTE)y&&pixels(frame)[j+1]==(BYTE)x);}
 HL_CHECK(frame->seq==2*(k+1));}
 f.width=1280;f.height=960;HL_CHECK(sendframe(0,&f)==SC_SINK_OK);
 HL_CHECK(frame->activeWidth==1280&&frame->activeHeight==960&&!memcmp(pixels(frame)+1280,lum[1],1280));
 f.width=1279;HL_CHECK(sendframe(0,&f)==SC_SINK_KO);f.width=WIDTH;f.format=AV_PIX_FMT_RGB24;
 HL_CHECK(sendframe(0,&f)==SC_SINK_KO&&frame->seq==8);
 int dims[][2]={{4000,3000},{2992,2992},{1920,1440},{1728,1080},{2032,1144}};
 for(int i=0;i<5;i++){
    int w=dims[i][0],h=dims[i][1];
    payload=w*h*3/2;
    frame=calloc(1,HL_FRAMEHEADER+payload);
    BYTE *buf=malloc(payload);HL_CHECK(buf&&frame);
    for(unsigned j=0;j<payload;j++)buf[j]=(j*7+j/211)%256;
    AVFrame big={.width=w,.height=h,.format=AV_PIX_FMT_NV12,.data={buf,buf+w*h},.linesize={w,w}};
    payload--;HL_CHECK(sendframe(0,&big)==SC_SINK_KO&&frame->seq==0);payload++;
    HL_CHECK(sendframe(0,&big)==SC_SINK_OK&&frame->activeWidth==w&&frame->activeHeight==h);
    HL_CHECK(!memcmp(pixels(frame),buf,payload));free(buf);free(frame);
 }
 puts("PASS host sendframe: padded I420, YUVJ420P, NV12 byte comparison, native up to 4000x3000 and capacity, odd size and format rejected");
}
'''
p('host.c').write_text(test)
subprocess.run(([sys.executable,'-m','ziglang','cc','-target','x86_64-windows-gnu'] if os.name=='nt' else ['gcc'])+['-O2','-Iffmpeg-9.1','host.c','-o','host.exe' if os.name=='nt' else 'host'],check=True)
subprocess.run(['./host.exe' if os.name=='nt' else './host'],check=True)
