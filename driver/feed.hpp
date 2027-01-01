// Included once by minwavert.cpp. No allocation, user pointers or waiting in DMA.
static KSPIN_LOCK feedLock; // zero-initialized, single adapter
static hl_ring ring;
static ULONG_PTR writer;
static ULONGLONG lease;
NTSTATUS FeedProperty(PPCPROPERTY_REQUEST req){
    if(!req->Irp || !req->Value)return STATUS_INVALID_PARAMETER;
    PFILE_OBJECT file=IoGetCurrentIrpStackLocation(req->Irp)->FileObject;
    ULONG_PTR handleId=(ULONG_PTR)file;
    ULONGLONG now=KeQueryInterruptTime()/10000;
    KIRQL old;
    NTSTATUS status=STATUS_INVALID_PARAMETER;
    if(req->Verb==KSPROPERTY_TYPE_GET && req->ValueSize==sizeof(hl_report)){
        KeAcquireSpinLock(&feedLock,&old);
        feed_expire(&ring,now);
        hl_report info={HL_ABI,ring.count,ring.missing,ring.dropped,ring.consumed,
            (ring.readAt && now-ring.readAt<50)?1u:0u};
        KeReleaseSpinLock(&feedLock,old);
        RtlCopyMemory(req->Value,&info,sizeof(info));
        return STATUS_SUCCESS;
    }
    if(req->Verb!=KSPROPERTY_TYPE_SET || req->ValueSize!=sizeof(hl_packet) || !handleId || !file->WriteAccess)return status;
    hl_packet p;
    RtlCopyMemory(&p,req->Value,sizeof(p));
    if(p.abi!=HL_ABI || p.frames>HL_QUANTUM || p.release>1 || (p.release && p.frames))return status;
    KeAcquireSpinLock(&feedLock,&old);
    if(writer && handleId!=writer && now<lease)status=STATUS_DEVICE_BUSY;
    else {
        if(writer!=handleId)feed_clear(&ring);
        writer=p.release?0:handleId;lease=now+250;
        feed_write(&ring,&p,now);status=STATUS_SUCCESS;
    }
    KeReleaseSpinLock(&feedLock,old);
    req->ValueSize=0;
    return status;
}
void HoshiCapture(BYTE *dst,ULONG bytes){
    KIRQL old;
    KeAcquireSpinLock(&feedLock,&old);
    feed_read(&ring,(short*)dst,bytes/2,KeQueryInterruptTime()/10000);
    KeReleaseSpinLock(&feedLock,old);
}
