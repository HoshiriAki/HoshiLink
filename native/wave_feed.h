// Explicit HoshiLink route only. Never write to a default render endpoint.
#include <setupapi.h>
#include <winioctl.h>
#include "mic_ring.h"
static const GUID wave_capture={0x65e8773d,0x8f56,0x11d0,{0xa3,0xb9,0,0xa0,0xc9,0x22,0x31,0x96}};
static int wave_property(HANDLE file,int write,void *value,DWORD size){
    struct {GUID set;DWORD id,flags;} prop={HL_FEED_GUID,1,write?2u:1u};
    DWORD n=0;
    return DeviceIoControl(file,CTL_CODE(0x0000002f,0,METHOD_NEITHER,FILE_ANY_ACCESS),
        &prop,sizeof(prop),value,size,&n,NULL)&&(write||n==size);
}
static HANDLE wave_open(void){
    HDEVINFO list=SetupDiGetClassDevsW(&wave_capture,NULL,NULL,DIGCF_PRESENT|DIGCF_DEVICEINTERFACE);
    if(list==INVALID_HANDLE_VALUE)return NULL;
    HANDLE result=NULL;
    SP_DEVICE_INTERFACE_DATA iface={.cbSize=sizeof(iface)};
    for(DWORD i=0;SetupDiEnumDeviceInterfaces(list,NULL,&wave_capture,i,&iface);i++){
        SP_DEVINFO_DATA dev={.cbSize=sizeof(dev)};
        union {SP_DEVICE_INTERFACE_DETAIL_DATA_W detail;BYTE bytes[4096];} d;
        d.detail.cbSize=sizeof(d.detail);
        WCHAR svc[80]={0};
        if(!SetupDiGetDeviceInterfaceDetailW(list,&iface,&d.detail,sizeof(d),NULL,&dev)||
           !SetupDiGetDeviceRegistryPropertyW(list,&dev,SPDRP_SERVICE,NULL,(BYTE*)svc,sizeof(svc)-2,NULL)||
           _wcsicmp(svc,L"HoshiLinkMic"))continue;
        HANDLE file=CreateFileW(d.detail.DevicePath,GENERIC_READ|GENERIC_WRITE,
            FILE_SHARE_READ|FILE_SHARE_WRITE,NULL,OPEN_EXISTING,0,NULL);
        if(file==INVALID_HANDLE_VALUE)continue;
        struct hl_report stats;
        if(wave_property(file,0,&stats,sizeof(stats))&&stats.abi==HL_ABI){
            if(result){CloseHandle(result);CloseHandle(file);result=NULL;break;}
            result=file;
        }else CloseHandle(file);
    }
    SetupDiDestroyDeviceInfoList(list);return result;
}
static int wave_run(struct engine *e){
    HANDLE file=wave_open();
    HANDLE timer=CreateWaitableTimerExW(NULL,NULL,2,TIMER_ALL_ACCESS);
    LARGE_INTEGER start={.QuadPart=-50000};
    struct hl_packet p={.abi=HL_ABI};
    DWORD index=0;
    HANDLE mm=NULL;
    if(!file||!timer||!SetWaitableTimer(timer,&start,5,NULL,NULL,FALSE)||
       !wave_property(file,1,&p,sizeof(p)))goto end;
    mm=AvSetMmThreadCharacteristicsW(L"Audio",&index);
    e->period=HL_QUANTUM;
    hl_line("HLBOUND hoshi 48000 1\n");SetEvent(e->ready);
    HANDLE waits[]={e->stop,timer};
    ULONGLONG stamp=0,heartbeat=0;
    unsigned baseline=0,dropped=0;
    int first=1;
    while(WaitForMultipleObjects(2,waits,FALSE,1000)==WAIT_OBJECT_0+1){
        struct hl_report s;
        if(!wave_property(file,0,&s,sizeof(s))||s.abi!=HL_ABI)break;
        if(first){baseline=s.missing;dropped=s.dropped;first=0;}
        ULONGLONG now=GetTickCount64();
        if(now-stamp>=1000){
            hl_line("HLWAVE %u %u %u %u\n",s.queued,s.missing-baseline,s.dropped-dropped,s.active);
            stamp=now;
        }
        // Follow the consumption clock. With no reader, drain at wall rate and keep only fresh PCM.
        unsigned batches=feed_batches(s.queued,s.active);
        while(batches--){
            float pair[HL_QUANTUM*2];
            EnterCriticalSection(&e->lock);
            pull(&e->queue,pair,HL_QUANTUM);
            LeaveCriticalSection(&e->lock);
            if(!s.active){
                if(now-heartbeat>=100){
                    p.frames=0;heartbeat=now;
                    if(!wave_property(file,1,&p,sizeof(p)))goto end;
                }
                continue;
            }
            p.frames=HL_QUANTUM;
            for(unsigned i=0;i<HL_QUANTUM;i++){
                float a=(pair[2*i]+pair[2*i+1])*16384.f;
                p.pcm[i]=(short)(a>32767?32767:a< -32768?-32768:a);
            }
            if(!wave_property(file,1,&p,sizeof(p)))goto end;
        }
    }
end:
    if(mm)AvRevertMmThreadCharacteristics(mm);
    if(timer)CloseHandle(timer);
    if(file){p.frames=0;p.release=1;wave_property(file,1,&p,sizeof(p));CloseHandle(file);}
    if(WaitForSingleObject(e->stop,0)!=WAIT_OBJECT_0)hl_line("HLERR WaveRT\n");
    return 0;
}
