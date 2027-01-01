// One outstanding request. Only the USB bus drives pull() while recording.
// An abandoned response cannot overwrite the next one until acknowledged.
struct usb_feed { LONG request, frames, complete, depth; short pcm[6144]; };
static int usb_run(struct engine *e){
    char name[128];const char *id=getenv("HOSHI_USB");
    HANDLE file=NULL,ask=NULL,done=NULL,mm=NULL;
    struct usb_feed *p=NULL;
    DWORD index=0;
    if(!id||!*id||strlen(id)>100)goto end;
    file=OpenFileMappingA(FILE_MAP_WRITE,FALSE,id);
    if(!file||!(p=MapViewOfFile(file,FILE_MAP_WRITE,0,0,sizeof(*p))))goto end;
    snprintf(name,sizeof(name),"%s-ask",id);
    ask=OpenEventA(SYNCHRONIZE,FALSE,name);
    snprintf(name,sizeof(name),"%s-done",id);
    done=OpenEventA(EVENT_MODIFY_STATE,FALSE,name);
    if(!ask||!done)goto end;
    mm=AvSetMmThreadCharacteristicsW(L"Audio",&index);
    hl_line("HLBOUND usbmic 48000 1\n");SetEvent(e->ready);
    HANDLE waits[]={e->stop,ask};
    for(;;){
        DWORD state=WaitForMultipleObjects(2,waits,FALSE,200);
        if(state==WAIT_TIMEOUT)continue;
        if(state!=WAIT_OBJECT_0+1)break;
        LONG seq=InterlockedCompareExchange(&p->request,0,0),n=p->frames;
        if(n<0||n>6144)break;
        EnterCriticalSection(&e->lock);
        if(!n){
            e->period=0;
            init_fifo(&e->queue,e->ms);
        }else{
            e->period=n;
            for(LONG offset=0;offset<n;offset+=HL_QUANTUM){
                float pair[2*HL_QUANTUM]={0};
                struct hl_packet packet;
                unsigned count=n-offset<HL_QUANTUM?n-offset:HL_QUANTUM;
                pull(&e->queue,pair,count);
                feed_mix(&packet,pair);
                memcpy(p->pcm+offset,packet.pcm,count*sizeof(short));
            }
        }
        p->depth=e->queue.size;
        LeaveCriticalSection(&e->lock);
        InterlockedExchange(&p->complete,seq);
        SetEvent(done);
    }
end:
    if(mm)AvRevertMmThreadCharacteristics(mm);
    if(p)UnmapViewOfFile(p);
    if(file)CloseHandle(file);
    if(ask)CloseHandle(ask);
    if(done)CloseHandle(done);
    if(WaitForSingleObject(e->stop,0)!=WAIT_OBJECT_0)hl_line("HLERR USBIP\n");
    return 0;
}
