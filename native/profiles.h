// SPDX-License-Identifier: Apache-2.0
#pragma once
struct Mode {
    unsigned w,h,fps,pixel;
    GUID subtype() const {
        return pixel==0?MFVideoFormat_NV12:pixel==1?MFVideoFormat_YUY2:MFVideoFormat_RGB32;
    }
    UINT64 size() const {return ((UINT64)w<<32)|h;}
    unsigned stride() const {return w*(pixel==0?1:pixel==1?2:4);}
    unsigned bytes() const {return pixel==0?w*h*3/2:stride()*h;}
    HRESULT create(IMFMediaType **o) const {
        Ptr<IMFMediaType> t;
        TRY(MFCreateMediaType(t.out()));
        TRY(t->SetGUID(MF_MT_MAJOR_TYPE,MFMediaType_Video));
        TRY(t->SetGUID(MF_MT_SUBTYPE,subtype()));
        TRY(t->SetUINT64(MF_MT_FRAME_SIZE,size()));
        TRY(t->SetUINT64(MF_MT_FRAME_RATE,((UINT64)fps<<32)|1));
        TRY(t->SetUINT64(MF_MT_PIXEL_ASPECT_RATIO,(1ULL<<32)|1));
        TRY(t->SetUINT32(MF_MT_INTERLACE_MODE,MFVideoInterlace_Progressive));
        TRY(t->SetUINT32(MF_MT_DEFAULT_STRIDE,stride()));
        TRY(t->SetUINT32(MF_MT_SAMPLE_SIZE,bytes()));
        UINT64 bits=(UINT64)bytes()*fps*8;
        if(bits<=0xffffffffu)TRY(t->SetUINT32(MF_MT_AVG_BITRATE,(DWORD)bits));
        TRY(t->SetUINT32(MF_MT_FIXED_SIZE_SAMPLES,1));
        TRY(t->SetUINT32(MF_MT_ALL_SAMPLES_INDEPENDENT,1));
        return t.get(o);
    }
    void black(BYTE *p) const {
        if(pixel==0){memset(p,16,w*h);memset(p+w*h,128,w*h/2);}
        else{
            DWORD fill=pixel==1?0x80108010u:0xff000000u;
            for(unsigned i=0;i<bytes()/4;i++)((DWORD*)p)[i]=fill;
        }
    }
    static BYTE clip(int x){return (BYTE)(x<0?0:x>=65536?255:x>>8);}
    void convert(BYTE *out,const BYTE *src,unsigned sw,unsigned sh) const {
        unsigned dw=w,dh=h;
        if(sw*h>sh*w)dh=(sh*w/sw)&~1u;
        else dw=(sw*h/sh)&~1u;
        if(dw!=w||dh!=h)black(out);
        if(!dw||!dh)return;
        unsigned dx=((w-dw)/2)&~1u,dy=((h-dh)/2)&~1u;
        unsigned col[HL_MAXAXIS];
        for(unsigned x=0;x<dw;x++)col[x]=x*sw/dw;
        for(unsigned y=0;y<dh;y++){
            unsigned row=y*sh/dh;
            const BYTE *l=src+row*sw,*uv=src+sw*sh+row/2*sw;
            BYTE *dst=out+(dy+y)*stride();
            if(!pixel){
                for(unsigned x=0;x<dw;x++)dst[dx+x]=l[col[x]];
                if(!(y&1)){
                    BYTE *d=out+w*h+(dy+y)/2*w+dx;
                    for(unsigned x=0;x<dw;x+=2){
                        unsigned k=col[x]&~1u;d[x]=uv[k];d[x+1]=uv[k+1];
                    }
                }
            }else if(pixel==1){
                for(unsigned x=0;x<dw;x+=2){
                    unsigned k=col[x]&~1u;
                    BYTE *d=dst+2*(dx+x);
                    d[0]=l[col[x]];d[1]=uv[k];d[2]=l[col[x+1]];d[3]=uv[k+1];
                }
            }else{
                for(unsigned x=0;x<dw;x++){
                    unsigned k=col[x]&~1u;
                    int a=298*(l[col[x]]-16)+128,u=uv[k]-128,v=uv[k+1]-128;
                    BYTE *d=dst+4*(dx+x);
                    d[0]=clip(a+516*u);d[1]=clip(a-100*u-208*v);d[2]=clip(a+409*v);d[3]=255;
                }
            }
        }
    }
};
static constexpr Mode modes[]={
#include "video.inc"
};
static Frame *openFrame(DWORD *capacity){
    HANDLE file=frameFile(FALSE);
    if(file==INVALID_HANDLE_VALUE)return nullptr;
    LARGE_INTEGER len={};
    HANDLE map=nullptr;
    if(GetFileSizeEx(file,&len)&&len.QuadPart>HL_FRAMEHEADER&&len.QuadPart<=HL_FRAMEHEADER+HL_MAXPIXELS*3/2)
        map=CreateFileMappingW(file,nullptr,PAGE_READONLY,0,0,nullptr);
    CloseHandle(file);
    if(!map)return nullptr;
    Frame *f=(Frame*)MapViewOfFile(map,FILE_MAP_READ,0,0,(SIZE_T)len.QuadPart);
    CloseHandle(map);
    *capacity=(DWORD)len.QuadPart-HL_FRAMEHEADER;
    if(f&&(f->magic!=HL_FRAMEMAGIC||f->capacity!=*capacity)){UnmapViewOfFile(f);return nullptr;}
    return f;
}
