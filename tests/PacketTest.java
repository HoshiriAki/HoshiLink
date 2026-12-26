package link.hoshi;
import java.io.*;
import java.nio.*;
public class PacketTest {
    public static void main(String[] args)throws Exception{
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
