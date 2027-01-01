using System.IO.MemoryMappedFiles;

// One producer per Android attempt. The bus survives attempts, the PCM mapping never does.
sealed class UsbSource:IDisposable {
    public readonly string Name=@"Local\HoshiUSB-"+Guid.NewGuid().ToString("N");
    readonly MemoryMappedFile map;
    readonly MemoryMappedViewAccessor view;
    readonly EventWaitHandle ask,done;
    readonly Action<UsbSource> remove;
    readonly short[] pcm=new short[6144];
    int serial;
    bool reset=true;
    public int Depth {get;private set;}
    public UsbSource(Action<UsbSource> detach){
        remove=detach;
        map=MemoryMappedFile.CreateNew(Name,16+pcm.Length*2);
        view=map.CreateViewAccessor();
        ask=new(false,EventResetMode.AutoReset,Name+"-ask");
        done=new(false,EventResetMode.AutoReset,Name+"-done");
    }
    public void Dispose(){
        remove(this);done.Dispose();ask.Dispose();view.Dispose();map.Dispose();
    }
    bool Request(int frames){
        if(view.ReadInt32(8)!=serial)return false;
        done.Reset();
        view.Write(4,frames);view.Write(0,++serial);ask.Set();
        long end=Environment.TickCount64+6;
        do{
            if(view.ReadInt32(8)==serial)return true;
            int remaining=(int)(end-Environment.TickCount64);
            if(remaining<=0)return false;
            done.WaitOne(remaining);
        }while(true);
    }
    public void Reset(){reset=true;Depth=0;Request(0);}
    public bool Fill(Span<short> target){
        if(reset){if(!Request(0))return false;reset=false;}
        if(!Request(target.Length))return false;
        Thread.MemoryBarrier();
        Depth=view.ReadInt32(12);
        view.ReadArray(16,pcm,0,target.Length);
        pcm.AsSpan(0,target.Length).CopyTo(target);return true;
    }
}
