using System.Buffers.Binary;
using System.Text;

// UAC 1.0 capture only. Private lab identity, not allocated for distribution.
sealed class UsbAudio {
    public const int Vendor=0xfffe,Product=0x4813;
    static readonly byte[] Device=[18,1,0,2,0,0,0,64,Vendor&255,Vendor>>8,Product&255,Product>>8,0,1,1,2,3,1];
    static readonly byte[] Configuration=[
        9,2,109,0,2,1,0,128,50,
        9,4,0,0,0,1,1,0,0,
        9,36,1,0,1,39,0,1,1,
        12,36,2,1,1,2,0,1,0,0,0,0,
        9,36,6,2,1,1,3,0,0,
        9,36,3,3,1,1,0,2,0,
        9,4,1,0,0,1,2,0,0,
        9,4,1,1,1,1,2,0,0,
        7,36,1,3,1,1,0,
        11,36,2,1,1,2,16,1,128,187,0,
        9,5,129,5,98,0,4,0,0,
        7,37,1,1,0,0,0];
    static byte[] String(string s)=>[(byte)(2+s.Length*2),3,..Encoding.Unicode.GetBytes(s)];
    static byte[] OtherSpeed(){
        var b=Configuration.ToArray(); b[1]=7;b[^10]=1;return b;
    }
    byte configuration;
    short volume;
    float gain=1;
    bool muted;
    public bool Active {get;private set;}
    public byte[]? Control(ReadOnlySpan<byte> setup,ReadOnlySpan<byte> data){
        int value=BinaryPrimitives.ReadUInt16LittleEndian(setup[2..]);
        int index=BinaryPrimitives.ReadUInt16LittleEndian(setup[4..]);
        switch((setup[0],setup[1])){
            case (128,6):return value switch{
                256=>Device,512=>Configuration,768=>[4,3,9,4],
                769=>String("HoshiLink"),770=>String("HoshiLink USB Microphone"),
                771=>String("HOSHIW13MIC01"),1536=>[10,6,0,2,0,0,0,64,1,0],
                1792=>OtherSpeed(),_=>null};
            case (128 or 129 or 130,0):return [0,0];
            case (2,1) when value==0:return [];
            case (0,5):return [];
            case (0,9) when value<=1:configuration=(byte)value; Active=false;return [];
            case (128,8):return [configuration];
            case (129,10) when index<=1:return [(byte)(index==1&&Active?1:0)];
            case (1,11) when index==0&&value==0:return [];
            case (1,11) when index==1&&value<=1:Active=value==1;return [];
            case (162,129 or 130 or 131) when index==129&&value==256:return [128,187,0];
            case (162,132) when index==129&&value==256:return [0,0,0];
            case (34,1) when index==129&&value==256&&data is [128,187,0]:return [];
            case (161,129) when index==512&&value==256:return [(byte)(muted?1:0)];
            case (33,1) when index==512&&value==256&&data.Length==1:muted=data[0]!=0;return [];
            case (161,129 or 130 or 131 or 132) when index==512&&value==512:
                int v=setup[1] switch{129=>volume,130=>-50*256,131=>0,_=>256};
                return [(byte)v,(byte)(v>>8)];
            case (33,1) when index==512&&value==512&&data.Length==2:
                volume=(short)Math.Clamp((int)BinaryPrimitives.ReadInt16LittleEndian(data),-50*256,0);
                gain=MathF.Pow(10,volume/5120f);return [];
            default:return null;
        }
    }
    public void Apply(Span<short> pcm){
        if(!Active||muted)pcm.Clear();
        else if(volume!=0)for(int i=0;i<pcm.Length;i++)pcm[i]=(short)(pcm[i]*gain);
    }
}
