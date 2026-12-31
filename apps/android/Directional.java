// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.media.*;
import android.media.audiofx.AcousticEchoCanceler;
import android.net.LocalServerSocket;
import android.net.LocalSocket;
import android.os.Looper;
import java.io.*;
import java.lang.reflect.Field;

// Optional microphone-only peer for the scrcpy 5.2 forward/raw socket.
// Use the original capture factory and OEM compatibility layer.
public final class Directional {
    public static void main(String[] args)throws Exception{
        String id=null,source="mic",dir="front";
        for(String arg:args){
            if(arg.startsWith("scid="))id=arg.substring(5);
            if(arg.startsWith("audio_source="))source=arg.substring(13);
            if(arg.startsWith("direction="))dir=arg.substring(10);
        }
        Looper.prepareMainLooper();
        Class.forName("com.genymobile.scrcpy.Workarounds").getMethod("apply").invoke(null);
        Class<?> type=Class.forName("com.genymobile.scrcpy.audio.AudioSource");
        Object value=type.getMethod("findByName",String.class).invoke(null,source);
        Class<?> capture=Class.forName("com.genymobile.scrcpy.audio.AudioDirectCapture");
        Object owner=capture.getConstructor(type).newInstance(value);
        AcousticEchoCanceler effect=null;
        try(LocalServerSocket server=new LocalServerSocket("scrcpy_"+id);LocalSocket peer=server.accept()){
            int uid=peer.getPeerCredentials().getUid();
            if(uid!=2000&&uid!=0)throw new SecurityException();
            DataOutputStream out=new DataOutputStream(peer.getOutputStream());
            out.writeByte(0);
            byte[] name=new byte[64];name[0]='H';out.write(name);
            out.writeInt(0x00726177);
            capture.getMethod("start").invoke(owner);
            Field field=capture.getDeclaredField("recorder");field.setAccessible(true);
            AudioRecord rec=(AudioRecord)field.get(owner);
            // Microphone.cs reserves scid bit 30 for an explicit request.
            if(id!=null && (Integer.parseInt(id,16) & (1<<30))!=0){
                String state="unavailable";
                try{
                    if(AcousticEchoCanceler.isAvailable()){
                        effect=AcousticEchoCanceler.create(rec.getAudioSessionId());
                        if(effect!=null){
                            if(!effect.getEnabled())effect.setEnabled(true);
                            state=effect.getEnabled()?"enabled":"declined";
                        }
                    }
                }catch(RuntimeException ignored){state="declined";}
                System.out.println("HLAEC "+state);System.out.flush();
            }
            int count=-1;boolean accepted=false,focus=false;
            try{
                if(dir.equals("system")||android.os.Build.VERSION.SDK_INT<29)throw new UnsupportedOperationException();
                accepted=rec.setPreferredMicrophoneDirection(dir.equals("front")?MicrophoneDirection.MIC_DIRECTION_TOWARDS_USER:MicrophoneDirection.MIC_DIRECTION_AWAY_FROM_USER);
                if(accepted)focus=rec.setPreferredMicrophoneFieldDimension(0.65f);
                count=rec.getActiveMicrophones().size();
            }catch(Exception ignored){}
            if(!dir.equals("system"))System.out.println("HLDIR "+accepted+" "+focus+" "+count);System.out.flush();
            byte[] buf=new byte[1920];long frames=0;
            android.content.Context context=(android.content.Context)Class.forName("com.genymobile.scrcpy.FakeContext").getMethod("get").invoke(null);
            try(CaptureClock clock=new CaptureClock(context,"live")){
            while(true){
                int n=clock.read(rec,buf,buf.length);
                if(clock.blocks%20==0){
                    int route=-1,buffer=-1;
                    try{
                        AudioDeviceInfo dev=rec.getRoutedDevice();
                        if(dev!=null)route=dev.getType();
                        buffer=rec.getBufferSizeInFrames();
                    }catch(RuntimeException ignored){}
                    long valid=clock.lastTime>0&&Math.abs(System.nanoTime()-clock.lastTime)<500000000L?clock.lastTime:0;
                    System.out.println("HLREC "+clock.position+" "+valid+" "+buffer+" "+route+" "+clock.timestampGaps+" "+clock.positionBackwards+" "+clock.late+" "+clock.maxGap/1000);System.out.flush();
                }
                if(clock.blocks%500==0){
                    System.out.println("HLREAD "+clock.stats());System.out.flush();
                }
                if(n<=0||n%4!=0)break;
                out.writeLong(frames*1000000L/Wire.PCMHZ);out.writeInt(n);out.write(buf,0,n);
                frames+=n/4;
            }
            }
        }finally{
            try{if(effect!=null)effect.release();}catch(RuntimeException ignored){}
            finally{capture.getMethod("stop").invoke(owner);}
        }
    }
}
