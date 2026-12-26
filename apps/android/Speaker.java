// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.media.*;
import android.os.*;
import java.io.*;
import java.util.concurrent.*;

public final class Speaker {
    private static final int RATE=Wire.PCMHZ;
    private static final int STEREO=AudioFormat.CHANNEL_OUT_STEREO;
    private static final int FLOAT=AudioFormat.ENCODING_PCM_FLOAT;
    private static volatile long last;
    private static volatile boolean ended;
    private static volatile int dropped;
    private static final ArrayBlockingQueue<Packet> queue=new ArrayBlockingQueue<>(12);
    private static final ArrayBlockingQueue<Packet> free=new ArrayBlockingQueue<>(14);
    private static void read(){
        try(DataInputStream input=new DataInputStream(new BufferedInputStream(new FileInputStream(FileDescriptor.in),8192))){
            for(;;){
                Packet p=free.take();
                p.read(input);last=SystemClock.elapsedRealtime();
                while(!queue.offer(p)){
                    Packet old=queue.poll();
                    if(old!=null){dropped+=old.frames;free.offer(old);}
                }
            }
        }catch(Exception ignored){}finally{ended=true;}
    }
    private static void play(int ms)throws Exception{
        int target=RATE*ms/1000;
        int minimum=AudioTrack.getMinBufferSize(RATE,STEREO,FLOAT);
        if(minimum<=0)throw new IOException("unsupported");
        AudioTrack out=new AudioTrack.Builder()
            .setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA)
                .setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build())
            .setAudioFormat(new AudioFormat.Builder().setEncoding(FLOAT).setSampleRate(RATE).setChannelMask(STEREO).build())
            .setTransferMode(AudioTrack.MODE_STREAM).setBufferSizeInBytes(Math.max(minimum,8*(target+2*Wire.SPEAKERFRAMES)))
            .setPerformanceMode(AudioTrack.PERFORMANCE_MODE_LOW_LATENCY).build();
        try{
            if(out.getState()!=AudioTrack.STATE_INITIALIZED)throw new IOException("init");
            int size=out.setBufferSizeInFrames(target+Wire.SPEAKERFRAMES);
            if(size<=0)size=out.getBufferSizeInFrames();
            int prime=Math.max(1,Math.min(target,size-Wire.SPEAKERFRAMES));
            android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_AUDIO);
            for(int i=0;i<14;i++)free.add(new Packet());
            last=SystemClock.elapsedRealtime();
            Thread reader=new Thread(Speaker::read,"HoshiLink USB");
            reader.setDaemon(true);reader.start();
            Thread guard=new Thread(()->{
                while(!ended){
                    SystemClock.sleep(500);
                    if(SystemClock.elapsedRealtime()-last>5000)System.exit(3);
                }
            },"HoshiLink watchdog");
            guard.setDaemon(true);guard.start();
            long next=0,frames=0;int expected=0,gaps=0,primed=0,level=-1,under=0;
            boolean playing=false;
            while(!ended){
                Packet p=queue.poll(300,TimeUnit.MILLISECONDS);
                if(p==null)continue;
                if(p.sequence!=expected)gaps++;
                expected=p.sequence+1;
                if(level!=p.volume){
                    level=p.volume;
                    if(out.setVolume(level/100f)!=AudioTrack.SUCCESS)throw new IOException("volume");
                }
                if(p.frames==0){
                    if(playing||primed>0){out.pause();out.flush();playing=false;primed=0;}
                }else{
                    int u=out.getUnderrunCount();
                    if(playing&&u>under){out.pause();out.flush();playing=false;primed=0;}
                    under=u;
                    for(int i=0;i<p.frames*2;){
                        int n=out.write(p.data,i,p.frames*2-i,AudioTrack.WRITE_BLOCKING);
                        if(n<=0)throw new IOException("write");
                        i+=n;
                    }
                    frames+=p.frames;
                    if(!playing&&(primed+=p.frames)>=prime){out.play();playing=true;}
                }
                long now=SystemClock.elapsedRealtime();
                if(now>=next){
                    System.out.println("HLSP "+frames+" "+out.getUnderrunCount()+" "+gaps+" "+dropped+" "+size+" "+level);
                    System.out.flush();next=now+250;
                }
                free.offer(p);
            }
        }finally{out.release();}
    }
    public static void main(String[] args){
        int exit=0;
        try{
            Looper.prepareMainLooper();
            Class.forName("com.genymobile.scrcpy.Workarounds").getMethod("apply").invoke(null);
            play(Integer.parseInt(args[0]));
        }catch(Throwable ex){System.out.println("HLFAIL "+ex.getClass().getSimpleName());exit=1;}
        System.exit(exit);
    }
}
