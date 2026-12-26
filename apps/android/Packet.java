// SPDX-License-Identifier: Apache-2.0
package link.hoshi;
import java.io.*;
import java.nio.*;

final class Packet {
    private final byte[] header=new byte[Wire.SPEAKERHEADER];
    private final ByteBuffer h=ByteBuffer.wrap(header).order(ByteOrder.LITTLE_ENDIAN);
    private final byte[] bytes=new byte[Wire.SPEAKERFRAMES*8];
    private final FloatBuffer samples=ByteBuffer.wrap(bytes).order(ByteOrder.LITTLE_ENDIAN).asFloatBuffer();
    final float[] data=new float[Wire.SPEAKERFRAMES*2];
    int sequence,volume,frames;
    void read(DataInputStream in) throws IOException {
        in.readFully(header);
        sequence=h.getInt(4);volume=h.getInt(8);frames=h.getInt(12);
        if(h.getInt(0)!=Wire.SPEAKERMAGIC || volume<0 || volume>100 || frames<0 || frames>Wire.SPEAKERFRAMES)
            throw new IOException("bad frame");
        in.readFully(bytes,0,frames*8);
        samples.position(0);samples.get(data,0,frames*2);
    }
}
