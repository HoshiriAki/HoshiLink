// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.content.Context;
import android.os.*;
import java.io.*;

// Session heartbeat. Display control requires a separate explicit request.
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
        Panel panel=new Panel(c);
        Runtime.getRuntime().addShutdownHook(new Thread(panel::close));
        last=SystemClock.elapsedRealtime();
        Thread monitor=new Thread(()->{
            String lastState="";
            BatteryManager bm=null;
            try{bm=(BatteryManager)c.getSystemService(Context.BATTERY_SERVICE);}catch(RuntimeException ignored){}
            int tick=0;
            while(!done){
                if(SystemClock.elapsedRealtime()-last>18000)System.exit(0);
                String state="HLPOWER "+(pm.isInteractive()?1:0)+" "+(pm.isDeviceIdleMode()?1:0)+" "+(lock.isHeld()?1:0);
                if(!state.equals(lastState)){out.println(state);lastState=state;}
                if(tick++%3==0){
                    int percent=-1,thermal=-1,saver=-1,charging=-1;
                    try{if(bm!=null){percent=bm.getIntProperty(BatteryManager.BATTERY_PROPERTY_CAPACITY);charging=bm.isCharging()?1:0;}}catch(RuntimeException ignored){}
                    try{if(Build.VERSION.SDK_INT>=29)thermal=pm.getCurrentThermalStatus();}catch(RuntimeException ignored){}
                    try{saver=pm.isPowerSaveMode()?1:0;}catch(RuntimeException ignored){}
                    out.println("HLDEVICE "+(pm.isInteractive()?1:0)+" "+(pm.isDeviceIdleMode()?1:0)+" "+(lock.isHeld()?1:0)+" "+percent+" "+charging+" "+thermal+" "+saver+" "+Build.VERSION.SDK_INT);
                }
                SystemClock.sleep(1000);
            }
        });
        monitor.setDaemon(true);monitor.start();
        try(BufferedReader in=new BufferedReader(new InputStreamReader(new FileInputStream(FileDescriptor.in)))){
            String command,status="";
            while((command=in.readLine())!=null&&(command.equals("1")||command.equals("panel"))){
                String next=panel.apply(command.equals("panel"));
                if(!status.equals(next)){out.println("HLPANEL "+next);status=next;}
                last=SystemClock.elapsedRealtime();
                try{lock.acquire(20000);}catch(SecurityException ignored){}
            }
        }finally{
            done=true;panel.close();
            if(lock.isHeld())lock.release();
        }
    }
}
