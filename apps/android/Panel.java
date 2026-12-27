// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.content.Context;
import android.os.PowerManager;
import android.hardware.display.DisplayManager;

// Explicit user request only. Do not unlock a device or change settings.
final class Panel implements AutoCloseable {
    final Context context;
    final PowerManager power;
    PowerManager.WakeLock display;
    boolean owned,denied;
    Panel(Context c){
        context=c;power=(PowerManager)c.getSystemService(Context.POWER_SERVICE);
    }
    private boolean set(boolean on){
        try{
            return Boolean.TRUE.equals(Class.forName("com.genymobile.scrcpy.device.Device")
                .getMethod("setDisplayPower",int.class,boolean.class).invoke(null,0,on));
        }catch(Exception|LinkageError ignored){return false;}
    }
    synchronized String apply(boolean request){
        if(!request){denied=false;close();return owned?"restore_failed":"normal";}
        if(denied)return "unavailable";
        try{
            if(!power.isInteractive()||((DisplayManager)context.getSystemService(Context.DISPLAY_SERVICE)).getDisplays().length!=1)
                throw new IllegalStateException();
            if(display==null){
                display=power.newWakeLock(PowerManager.SCREEN_DIM_WAKE_LOCK|PowerManager.ON_AFTER_RELEASE,"HoshiLink:Panel");
                display.setReferenceCounted(false);
            }
            display.acquire(20000);
            if(!owned){
                if(!set(false))throw new IllegalStateException();
                owned=true;
            }
            return "requested";
        }catch(RuntimeException e){denied=true;close();return owned?"restore_failed":"unavailable";}
    }
    public synchronized void close(){
        if(owned&&set(true))owned=false;
        if(display!=null&&display.isHeld())display.release();
    }
}
