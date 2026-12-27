// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.media.*;
import org.json.*;
import java.util.*;

// Index masks request individual channels. A successful open alone proves no geometry.
final class ArrayProbe {
    static JSONObject run(AudioManager am)throws Exception{
        JSONArray trials=new JSONArray();
        Set<Integer> masks=new LinkedHashSet<>(Arrays.asList(3,7,15));
        for(AudioDeviceInfo d:am.getDevices(AudioManager.GET_DEVICES_INPUTS))
            if(d.getType()==AudioDeviceInfo.TYPE_BUILTIN_MIC)
                for(int mask:d.getChannelIndexMasks())if(Integer.bitCount(mask)>=2&&Integer.bitCount(mask)<=8)masks.add(mask);
        for(int mask:masks){
            if(trials.length()>=6)break;
            JSONObject r=new JSONObject().put("mask",mask);trials.put(r);
            AudioRecord rec=null;
            try{
                AudioFormat fmt=new AudioFormat.Builder().setEncoding(AudioFormat.ENCODING_PCM_16BIT)
                    .setSampleRate(Wire.PCMHZ).setChannelIndexMask(mask).build();
                int n=Integer.bitCount(mask);
                AudioRecord.Builder builder=new AudioRecord.Builder();
                if(android.os.Build.VERSION.SDK_INT>=31)builder.setContext((android.content.Context)Class.forName("com.genymobile.scrcpy.FakeContext").getMethod("get").invoke(null));
                rec=builder.setAudioSource(MediaRecorder.AudioSource.MIC).setAudioFormat(fmt)
                    .setBufferSizeInBytes(n*Wire.PCMHZ/2).build();
                rec.startRecording();MicLab.active(r,rec);
                r.put("actualMask",rec.getFormat().getChannelIndexMask()).put("channels",rec.getChannelCount());
                if(rec.getChannelCount()!=n||rec.getFormat().getChannelIndexMask()!=mask)throw new IllegalStateException();
                short[] pcm=new short[n*Wire.PCMHZ];
                for(int at=0;at<pcm.length;){
                    int k=rec.read(pcm,at,pcm.length-at);
                    if(k<=0)throw new IllegalStateException();
                    at+=k;
                }
                JSONArray pairs=new JSONArray();
                for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
                    double aa=0,bb=0,ab=0;int diff=0;
                    for(int k=0;k<pcm.length;k+=n){
                        double a=pcm[k+i],b=pcm[k+j];aa+=a*a;bb+=b*b;ab+=a*b;
                        if(a!=b)diff++;
                    }
                    JSONObject pair=new JSONObject().put("a",i).put("b",j).put("differentFrames",diff)
                        .put("rmsA",Math.sqrt(aa/Wire.PCMHZ)).put("rmsB",Math.sqrt(bb/Wire.PCMHZ));
                    if(aa*bb>0)pair.put("corr",ab/Math.sqrt(aa*bb));
                    pairs.put(pair);
                }
                JSONObject end=new JSONObject();MicLab.active(end,rec);
                r.put("pairs",pairs).put("end",end).put("status","measured");
            }catch(Exception ex){r.put("status","unavailable").put("error",ex.getClass().getSimpleName());}
            finally{if(rec!=null)rec.release();}
        }
        return new JSONObject().put("trials",trials).put("physicalIndependence","unverified");
    }
}
