// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.content.Context;
import android.media.*;
import android.media.audiofx.*;
import android.os.*;
import android.util.Pair;
import org.json.*;
import java.io.*;
import java.util.*;
import java.lang.reflect.Field;

// The capture factory, channel layout and uncompressed PCM match Directional.java.
public final class MicLab {
    static DataOutputStream out=new DataOutputStream(new BufferedOutputStream(new FileOutputStream(FileDescriptor.out)));
    static void send(JSONObject j)throws Exception{
        byte[] b=j.toString().getBytes("UTF-8");
        out.writeBytes("HLAB01");out.writeInt(b.length);out.write(b);out.flush();
    }
    static JSONArray vec(MicrophoneInfo.Coordinate3F c)throws Exception{
        return new JSONArray().put(c.x).put(c.y).put(c.z);
    }
    static JSONArray mics(List<MicrophoneInfo> list)throws Exception{
        JSONArray result=new JSONArray();
        for(MicrophoneInfo m:list){
            JSONArray mapping=new JSONArray(),response=new JSONArray();
            for(Pair<Integer,Integer> p:m.getChannelMapping())mapping.put(new JSONArray().put(p.first).put(p.second));
            for(Pair<Float,Float> p:m.getFrequencyResponse())response.put(new JSONArray().put(p.first.doubleValue()).put(p.second.doubleValue()));
            result.put(new JSONObject().put("id",m.getId()).put("type",m.getType()).put("location",m.getLocation())
                .put("group",m.getGroup()).put("index",m.getIndexInTheGroup()).put("position",vec(m.getPosition()))
                .put("orientation",vec(m.getOrientation())).put("directionality",m.getDirectionality())
                .put("sensitivity",m.getSensitivity()).put("minSpl",m.getMinSpl()).put("maxSpl",m.getMaxSpl())
                .put("channelMapping",mapping).put("response",response));
        }
        return result;
    }
    static JSONObject device(AudioDeviceInfo d)throws Exception{
        return new JSONObject().put("type",d.getType()).put("id",d.getId()).put("rates",new JSONArray(d.getSampleRates()))
            .put("encodings",new JSONArray(d.getEncodings())).put("channels",new JSONArray(d.getChannelCounts()))
            .put("channelMasks",new JSONArray(d.getChannelMasks())).put("indexMasks",new JSONArray(d.getChannelIndexMasks()));
    }
    static void active(JSONObject j,AudioRecord rec)throws Exception{
        try{j.put("active",mics(rec.getActiveMicrophones()));}
        catch(Exception e){j.put("activeError",e.getClass().getSimpleName());}
        if(rec.getRoutedDevice()!=null)j.put("route",device(rec.getRoutedDevice()));
        if(Build.VERSION.SDK_INT>=29)try{
            AudioRecordingConfiguration c=rec.getActiveRecordingConfiguration();
            if(c!=null)j.put("silenced",c.isClientSilenced()).put("deviceRate",c.getFormat().getSampleRate())
                .put("deviceChannels",c.getFormat().getChannelCount()).put("deviceEncoding",c.getFormat().getEncoding());
        }catch(Exception e){j.put("configError",e.getClass().getSimpleName());}
    }
    public static void main(String[] a)throws Exception{
        Looper.prepareMainLooper();
        Class.forName("com.genymobile.scrcpy.Workarounds").getMethod("apply").invoke(null);
        Context context=(Context)Class.forName("com.genymobile.scrcpy.FakeContext").getMethod("get").invoke(null);
        AudioManager am=(AudioManager)context.getSystemService(Context.AUDIO_SERVICE);
        JSONObject j=new JSONObject().put("schema",1).put("model",Build.MODEL).put("sdk",Build.VERSION.SDK_INT);
        if(a.length==0){
            try{j.put("physical",mics(am.getMicrophones()));}catch(Exception e){j.put("physicalError",e.getClass().getSimpleName());}
            JSONArray devices=new JSONArray();
            for(AudioDeviceInfo d:am.getDevices(AudioManager.GET_DEVICES_INPUTS))devices.put(device(d));
            j.put("inputs",devices).put("unprocessed",am.getProperty(AudioManager.PROPERTY_SUPPORT_AUDIO_SOURCE_UNPROCESSED))
               .put("aecAvailable",AcousticEchoCanceler.isAvailable()).put("nsAvailable",NoiseSuppressor.isAvailable())
               .put("agcAvailable",AutomaticGainControl.isAvailable());
            send(j);return;
        }
        if(a[0].equals("array")){ send(ArrayProbe.run(am));return; }
        String policy=a.length==5?a[4]:"legacy";
        j.put("reader",policy);
        int seconds=Integer.parseInt(a[3]);
        if(seconds<1||seconds>120)throw new IllegalArgumentException();
        Class<?> source=Class.forName("com.genymobile.scrcpy.audio.AudioSource");
        Class<?> capture=Class.forName("com.genymobile.scrcpy.audio.AudioDirectCapture");
        Object owner=capture.getConstructor(source).newInstance(source.getMethod("findByName",String.class).invoke(null,a[0]));
        boolean compact=policy.equals("compact");
        AudioRecord rec;
        if(compact){
            int min=AudioRecord.getMinBufferSize(Wire.PCMHZ,AudioFormat.CHANNEL_IN_STEREO,AudioFormat.ENCODING_PCM_16BIT);
            if(min<=0||!a[0].equals("mic"))throw new IOException("stereo min buffer");
            AudioRecord.Builder b=new AudioRecord.Builder();
            if(Build.VERSION.SDK_INT>=31)b.setContext(context);
            rec=b.setAudioSource(MediaRecorder.AudioSource.MIC).setAudioFormat(new AudioFormat.Builder()
                .setSampleRate(Wire.PCMHZ).setChannelMask(AudioFormat.CHANNEL_IN_STEREO)
                .setEncoding(AudioFormat.ENCODING_PCM_16BIT).build()).setBufferSizeInBytes(min).build();
            j.put("minBytes",min);
        }else{
            capture.getMethod("start").invoke(owner);
            Field f=capture.getDeclaredField("recorder");f.setAccessible(true);
            rec=(AudioRecord)f.get(owner);
        }
        try{
            if(compact)rec.startRecording();
            j.put("source",a[0]).put("direction",a[1]).put("zoom",Double.parseDouble(a[2])).put("seconds",seconds)
             .put("hz",rec.getSampleRate()).put("channels",rec.getChannelCount()).put("encoding",rec.getAudioFormat())
             .put("bufferFrames",rec.getBufferSizeInFrames()).put("sourceId",rec.getAudioSource());
            if(rec.getSampleRate()!=Wire.PCMHZ||rec.getChannelCount()!=2||rec.getAudioFormat()!=AudioFormat.ENCODING_PCM_16BIT)
                throw new IOException("unexpected format");
            if(!a[1].equals("system")&&Build.VERSION.SDK_INT>=29)try{
                boolean ok=rec.setPreferredMicrophoneDirection(a[1].equals("front")?MicrophoneDirection.MIC_DIRECTION_TOWARDS_USER:MicrophoneDirection.MIC_DIRECTION_AWAY_FROM_USER);
                j.put("accepted",ok);
                if(ok)j.put("focus",rec.setPreferredMicrophoneFieldDimension(Float.parseFloat(a[2])));
            }catch(Exception e){j.put("focusError",e.getClass().getSimpleName());}
            try(CaptureClock clock=new CaptureClock(context,policy)){
            active(j,rec);send(j);
            byte[] buf=new byte[1920];
            for(int left=seconds*Wire.PCMHZ*4;left>0;){
                int n=clock.read(rec,buf,Math.min(left,buf.length));
                if(n<=0||n%4!=0)throw new IOException("read");
                out.writeInt(n);out.writeLong(clock.last);out.write(buf,0,n);out.flush();left-=n;
            }
            JSONObject end=new JSONObject();active(end,rec);
            end.put("clock",clock.stats());out.writeInt(0);send(end);
            }
        }finally{if(compact)rec.release();else capture.getMethod("stop").invoke(owner);}
    }
}
