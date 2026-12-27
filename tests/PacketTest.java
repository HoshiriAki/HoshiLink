package link.hoshi;
import java.io.*;
import java.nio.*;
public class PacketTest {
    static final class Script extends PcmPull {
        long time=1;
        int pos,filled;
        int[] readings;
        Script(int... values){readings=values;}
        long nanos(){return time;}
        void pause(){time+=2000000;}
        int receive(byte[] b,int at,int n,boolean poll){
            if(fallback&&poll)throw new AssertionError();
            int value=pos<readings.length?readings[pos++]:0;
            for(int j=0;j<value;j++)b[at+j]=(byte)filled++;
            return value;
        }
    }
    public static void main(String[] args)throws Exception{
        byte[] out=new byte[1920];
        Script a=new Script(0,128,0,1792,1920);
        if(a.collect(out,1920,true,-3)!=1920||a.empty!=2)throw new AssertionError();
        for(int j=0;j<1920;j++)if(out[j]!=(byte)j)throw new AssertionError();
        a.time+=200000000L;
        if(a.collect(out,1920,true,-3)!=1920||a.misses!=1)throw new AssertionError();
        a=new Script(128,-3,1792);
        if(a.collect(out,1920,true,-3)!=1920||!a.fallback)throw new AssertionError();
        for(int j=0;j<1920;j++)if(out[j]!=(byte)j)throw new AssertionError();
        for(Script bad:new Script[]{new Script(),new Script(3),new Script(-6)}){
            try{bad.collect(out,1920,true,-3);throw new AssertionError();}catch(IOException expected){}
        }
        System.out.println("PASS Android PCM polling, partial reads, fallback, stalls and 200 ms scheduling");
        ByteBuffer b=ByteBuffer.allocate(1936).order(ByteOrder.LITTLE_ENDIAN);
        b.putInt(827085896).putInt(123).putInt(100).putInt(240);
        for(int i=0;i<480;i++)b.putFloat((i-240)/256f);
        Packet p=new Packet();
        for(int test=0;test<5;test++){
            byte[] raw=b.array().clone();
            if(test==1)raw[0]=0;
            if(test==2)raw[8]=101;
            if(test==3)raw[12]=(byte)241;
            if(test==4)raw=java.util.Arrays.copyOf(raw,1935);
            try{
                p.read(new DataInputStream(new ByteArrayInputStream(raw)));
                if(test!=0||p.sequence!=123||p.volume!=100||p.frames!=240)throw new AssertionError();
                for(int i=0;i<480;i++)if(p.data[i]!=(i-240)/256f)throw new AssertionError();
            }catch(IOException e){if(test==0)throw e;}
        }
        System.out.println("PASS Android float stereo identity and malformed packet rejection");
    }
}
