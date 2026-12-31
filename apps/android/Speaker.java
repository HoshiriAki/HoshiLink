// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.media.*;
import android.net.LocalServerSocket;
import android.net.LocalSocket;
import android.os.*;
import java.io.*;
import java.util.concurrent.*;

public final class Speaker {
    private static final int RATE=Wire.PCMHZ;
    private static final int STEREO=AudioFormat.CHANNEL_OUT_STEREO;
    private static final int FLOAT=AudioFormat.ENCODING_PCM_FLOAT;
    private static final PrintStream log=new PrintStream(new FileOutputStream(FileDescriptor.out),true);
    private static String stage="boot";
    private static volatile long last;
    private static volatile InputStream stream;
    private static volatile boolean ended;
    private static volatile int dropped;
    private static final ArrayBlockingQueue<Packet> queue=new ArrayBlockingQueue<>(12);
    private static final ArrayBlockingQueue<Packet> free=new ArrayBlockingQueue<>(14);
    private static void read(){
        try(DataInputStream input=new DataInputStream(new BufferedInputStream(stream,8192))){
            for(;;){
                Packet p=free.take();
                p.read(input);last=SystemClock.elapsedRealtime();
                while(!queue.offer(p)){
                    Packet old=queue.poll();
                    if(old!=null){dropped+=old.frames;free.offer(old);}
                }
            }
        }catch(Exception e){log.println("HLFAIL read "+e.getClass().getSimpleName());}finally{ended=true;}
    }
    private static void play(int ms)throws Exception{
        stage="format";
        int target=RATE*ms/1000;
        int minimum=AudioTrack.getMinBufferSize(RATE,STEREO,FLOAT);
        if(minimum<=0)throw new IOException("unsupported");
        stage="build";
        AudioTrack.Builder builder=new AudioTrack.Builder();
        if(Build.VERSION.SDK_INT>=34){
            try{
                Object context=Class.forName("com.genymobile.scrcpy.FakeContext").getMethod("get").invoke(null);
                builder.setContext((android.content.Context)context);
            }catch(Exception ignored){}
        }
        AudioTrack out=builder
            .setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA)
                .setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build())
            .setAudioFormat(new AudioFormat.Builder().setEncoding(FLOAT).setSampleRate(RATE).setChannelMask(STEREO).build())
            .setTransferMode(AudioTrack.MODE_STREAM).setBufferSizeInBytes(Math.max(minimum,8*(target+2*Wire.SPEAKERFRAMES)))
            .setPerformanceMode(AudioTrack.PERFORMANCE_MODE_LOW_LATENCY).build();
        try{
            stage="configure";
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
            stage="write";
            long next=0,frames=0;int expected=0,gaps=0,primed=0,level=-1,under=0;
            boolean playing=false;
            AudioTimestamp stamp=new AudioTimestamp();
            long written=0,reportAt=0,validAfter=0;
            int epoch=0;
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
                    if(playing||primed>0){out.pause();out.flush();playing=false;primed=0;written=0;epoch++;validAfter=System.nanoTime();}
                }else{
                    int u=out.getUnderrunCount();
                    if(playing&&u>under){out.pause();out.flush();playing=false;primed=0;written=0;epoch++;validAfter=System.nanoTime();}
                    under=u;
                    for(int i=0;i<p.frames*2;){
                        int n=out.write(p.data,i,p.frames*2-i,AudioTrack.WRITE_BLOCKING);
                        if(n<=0)throw new IOException("write");
                        i+=n;
                    }
                    frames+=p.frames;written+=p.frames;
                    if(!playing&&(primed+=p.frames)>=prime){out.play();playing=true;}
                }
                long now=SystemClock.elapsedRealtime();
                if(now>=reportAt){
                    reportAt=now+100;
                    long pos=-1,ns=0;
                    int route=-1;
                    try{
                        if(playing&&out.getTimestamp(stamp)&&stamp.nanoTime>validAfter&&Math.abs(System.nanoTime()-stamp.nanoTime)<500000000L){
                            pos=stamp.framePosition;ns=stamp.nanoTime;
                        }
                        AudioDeviceInfo dev=out.getRoutedDevice();
                        if(dev!=null)route=dev.getType();
                    }catch(RuntimeException ignored){}
                    log.println("HLPLAY "+p.sequence+" "+written+" "+pos+" "+ns+" "+queue.size()+" "+route+" "+epoch+" "+out.getUnderrunCount()+" "+gaps+" "+dropped+" "+level+" "+size);
                }
                if(now>=next){
                    log.println("HLSP "+frames+" "+out.getUnderrunCount()+" "+gaps+" "+dropped+" "+size+" "+level);
                    log.flush();next=now+250;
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
            stage="listen";
            last=SystemClock.elapsedRealtime();
            Thread timeout=new Thread(()->{SystemClock.sleep(12000);if(stream==null)System.exit(4);});
            timeout.setDaemon(true);timeout.start();
            try(LocalServerSocket server=new LocalServerSocket("scrcpy_"+args[1])){
                log.println("HLREADY");
                try(LocalSocket peer=server.accept()){
                    stage="handshake";
                    int uid=peer.getPeerCredentials().getUid();
                    if(uid!=2000&&uid!=0)throw new SecurityException();
                    peer.getOutputStream().write(args[1].getBytes("US-ASCII"));
                    stream=peer.getInputStream();
                    play(Integer.parseInt(args[0]));
                }
            }
        }catch(Throwable ex){log.println("HLFAIL "+stage+" "+ex.getClass().getSimpleName());exit=1;}
        System.exit(exit);
    }
}
