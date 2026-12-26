// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import android.content.Context;
import android.hardware.camera2.*;
import android.hardware.camera2.params.StreamConfigurationMap;
import android.media.*;
import android.os.Looper;
import android.util.*;
import java.io.*;

// Metadata only. Do not open any camera or allocate a codec during discovery.
public final class CameraLimits {
    public static void main(String[] args)throws Exception{
        Looper.prepareMainLooper();
        Class.forName("com.genymobile.scrcpy.Workarounds").getMethod("apply").invoke(null);
        Context context=(Context)Class.forName("com.genymobile.scrcpy.FakeContext").getMethod("get").invoke(null);
        CameraManager manager=(CameraManager)context.getSystemService(Context.CAMERA_SERVICE);
        PrintStream out=new PrintStream(new FileOutputStream(FileDescriptor.out),true);
        MediaCodecInfo.VideoCapabilities avc=null;
        for(MediaCodecInfo info:new MediaCodecList(MediaCodecList.REGULAR_CODECS).getCodecInfos()){
            if(!info.isEncoder())continue;
            try{
                avc=info.getCapabilitiesForType("video/avc").getVideoCapabilities();
                if(avc!=null)break;
            }catch(IllegalArgumentException ignored){}
        }
        for(String id:manager.getCameraIdList())try{
            CameraCharacteristics ch=manager.getCameraCharacteristics(id);
            StreamConfigurationMap map=ch.get(CameraCharacteristics.SCALER_STREAM_CONFIGURATION_MAP);
            Range<Integer>[] ranges=ch.get(CameraCharacteristics.CONTROL_AE_AVAILABLE_TARGET_FPS_RANGES);
            for(Size size:map.getOutputSizes(MediaCodec.class)){
                long ns=map.getOutputMinFrameDuration(MediaCodec.class,size);
                StringBuilder row=new StringBuilder("HLCAP "+id+" "+size);
                for(Range<Integer> range:ranges){
                    int fps=range.getUpper();
                    if(range.getLower()!=fps)continue; // scrcpy requests [fps, fps]
                    if(ns>0&&ns*fps>1001000000L)continue;
                    if(avc!=null&&!avc.areSizeAndRateSupported(size.getWidth(),size.getHeight(),fps))continue;
                    row.append(" ").append(fps);
                }
                out.println(row);
            }
        }catch(Exception ignored){}
    }
}
