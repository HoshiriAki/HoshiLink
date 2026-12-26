// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.content.Context;
import android.os.*;
import java.io.*;

// Session-scoped CPU lock only. Never wake the display or modify device settings.
public final class Power {
    static volatile boolean done;
    static volatile long last;
    public static void main(String[] args)throws Exception{
        Looper.prepareMainLooper();
        Class.forName("com.genymobile.scrcpy.Workarounds").getMethod("apply").invoke(null);
        Context c=(Context)Class.forName("com.genymobile.scrcpy.FakeContext").getMethod("get").invoke(null);
        PowerManager pm=(PowerManager)c.getSystemService(Context.POWER_SERVICE);
        PrintStream out=new PrintStream(new FileOutputStream(FileDescriptor.out),true);
        PowerManager.WakeLock lock=pm.newWakeLock(PowerManager.PARTIAL_WAKE_LOCK,"HoshiLink:USB");
        lock.setReferenceCounted(false);
        last=SystemClock.elapsedRealtime();
        Thread monitor=new Thread(()->{
            String lastState="";
            while(!done){
                if(SystemClock.elapsedRealtime()-last>18000)System.exit(0);
                String state="HLPOWER "+(pm.isInteractive()?1:0)+" "+(pm.isDeviceIdleMode()?1:0)+" "+(lock.isHeld()?1:0);
                if(!state.equals(lastState)){out.println(state);lastState=state;}
                SystemClock.sleep(1000);
            }
        });
        monitor.setDaemon(true);monitor.start();
        try(BufferedReader in=new BufferedReader(new InputStreamReader(new FileInputStream(FileDescriptor.in)))){
            while("1".equals(in.readLine())){
                last=SystemClock.elapsedRealtime();
                try{lock.acquire(20000);}catch(SecurityException ignored){}
            }
        }finally{
            done=true;
            if(lock.isHeld())lock.release();
        }
    }
}
