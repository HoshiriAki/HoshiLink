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
final class CaptureClock extends PcmPull implements AutoCloseable {
    final PowerManager power;
    PowerManager.WakeLock lock;
    final boolean paced;
    long last,maxGap,late;
    int off,blocks;
    boolean interactive=true,priority;
    CaptureClock(Context c,String policy){
        power=(PowerManager)c.getSystemService(Context.POWER_SERVICE);
        paced=policy.equals("paced");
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
    final android.media.AudioTimestamp stamp=new android.media.AudioTimestamp();
    long timestampGaps,positionBackwards,position,lastTime,maxStep;
    int stamps;
    private void sample(AudioRecord rec){
        try{
            if(rec.getTimestamp(stamp,android.media.AudioTimestamp.TIMEBASE_MONOTONIC)!=0)return;
            if(stamps>0){
                if(stamp.framePosition<position)positionBackwards++;
                if(stamp.nanoTime-lastTime>=120000000L)timestampGaps++;
                maxStep=Math.max(maxStep,stamp.framePosition-position);
            }
            position=stamp.framePosition;lastTime=stamp.nanoTime;stamps++;
        }catch(RuntimeException ignored){}
    }
    private AudioRecord recorder;
    long nanos(){return SystemClock.elapsedRealtimeNanos();}
    void pause(){SystemClock.sleep(2);}
    int receive(byte[] buf,int at,int size,boolean poll){
        return recorder.read(buf,at,size,poll?AudioRecord.READ_NON_BLOCKING:AudioRecord.READ_BLOCKING);
    }
    int read(AudioRecord rec,byte[] buf,int size)throws IOException{
        if(blocks%10==0)try{interactive=power.isInteractive();}catch(RuntimeException ignored){}
        recorder=rec;
        int at=collect(buf,size,paced&&!interactive,AudioRecord.ERROR_INVALID_OPERATION);
        long t=SystemClock.elapsedRealtimeNanos();
        if(last!=0){
            maxGap=Math.max(maxGap,t-last);
            if(t-last>=120000000L)late++;
        }
        last=t;blocks++;if(!interactive)off++;
        if(blocks%5==0)sample(rec);
        return at;
    }
    JSONObject stats()throws Exception{
        return new JSONObject().put("blocks",blocks).put("offBlocks",off).put("emptyReads",empty)
            .put("maxGapMs",maxGap/1.e6).put("late",late).put("pollGaps120",misses)
            .put("timestampSamples",stamps).put("timestampGaps120",timestampGaps)
            .put("positionBackwards",positionBackwards).put("maxPositionStep",maxStep)
            .put("bufferFrames",recorder.getBufferSizeInFrames()).put("source",recorder.getAudioSource())
            .put("priority",priority).put("fallback",fallback).put("labLock",lock!=null&&lock.isHeld());
    }
    public void close(){if(lock!=null&&lock.isHeld())lock.release();}
}
