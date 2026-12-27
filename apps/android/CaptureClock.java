// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.content.Context;
import android.media.AudioRecord;
import android.os.PowerManager;
import android.os.SystemClock;
import org.json.JSONObject;
import java.io.IOException;

// Avoid waiting for a large server notification when the display is off.
// Never pace cached audio artificially. Keep real completion times visible.
final class CaptureClock implements AutoCloseable {
    final PowerManager power;
    PowerManager.WakeLock lock;
    final boolean paced;
    long last,maxGap,empty,late,misses,previousPoll;
    int off,blocks;
    boolean fallback,interactive=true,priority;
    CaptureClock(Context c,String policy){
        power=(PowerManager)c.getSystemService(Context.POWER_SERVICE);
        paced=policy.equals("paced")||policy.equals("live");
        if(!policy.equals("legacy")){
            try{android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_AUDIO);priority=true;}
            catch(RuntimeException ignored){}
            // Live has a renewable lock in UsbWatch. Lab captures last at most 120 s.
            if(!policy.equals("live"))try{
                lock=power.newWakeLock(PowerManager.PARTIAL_WAKE_LOCK,"HoshiLink:Lab");
                lock.acquire(145000);
            }catch(RuntimeException ignored){lock=null;}
        }
    }
    int read(AudioRecord rec,byte[] buf,int size)throws IOException{
        if(blocks%10==0)try{interactive=power.isInteractive();}catch(RuntimeException ignored){}
        boolean poll=paced&&!interactive&&!fallback;
        int at=0;
        long begin=SystemClock.elapsedRealtimeNanos();
        do{
            long now=SystemClock.elapsedRealtimeNanos();
            if(poll&&previousPoll!=0&&now-previousPoll>120000000L)misses++;
            previousPoll=poll?now:0;
            int n=rec.read(buf,at,size-at,poll?AudioRecord.READ_NON_BLOCKING:AudioRecord.READ_BLOCKING);
            if(n<0&&poll&&n==AudioRecord.ERROR_INVALID_OPERATION){fallback=true;poll=false;continue;}
            if(n<0||n%4!=0||(!poll&&n==0))throw new IOException("PCM read "+n);
            if(n==0){
                if(now-begin>1500000000L)throw new IOException("PCM stall");
                empty++;SystemClock.sleep(2);
            }
            at+=n;
        }while(at<size&&poll);
        long t=SystemClock.elapsedRealtimeNanos();
        if(last!=0){
            maxGap=Math.max(maxGap,t-last);
            if(t-last>=120000000L)late++;
        }
        last=t;blocks++;if(!interactive)off++;
        return at;
    }
    JSONObject stats()throws Exception{
        return new JSONObject().put("blocks",blocks).put("offBlocks",off).put("emptyReads",empty)
            .put("maxGapMs",maxGap/1.e6).put("late",late).put("pollGaps120",misses)
            .put("priority",priority).put("fallback",fallback).put("labLock",lock!=null&&lock.isHeld());
    }
    public void close(){if(lock!=null&&lock.isHeld())lock.release();}
}
