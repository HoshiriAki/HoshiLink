using System.Text.Json;

static class Measure {
    // HoshiLink's own canonical ten-second takes only. No network or device access.
    public static int Analyze(string path){
        try{
            using var f=File.OpenRead(path);
            Span<byte> header=stackalloc byte[44];
            f.ReadExactly(header);
            if(f.Length!=1920044 || !header[..4].SequenceEqual("RIFF"u8) ||
               !header[8..16].SequenceEqual("WAVEfmt "u8) || !header[36..40].SequenceEqual("data"u8) ||
               BitConverter.ToInt32(header[4..])!=1920036 || BitConverter.ToInt32(header[16..])!=16 ||
               BitConverter.ToInt16(header[20..])!=1 || BitConverter.ToInt16(header[22..])!=2 ||
               BitConverter.ToInt32(header[24..])!=48000 || BitConverter.ToInt32(header[28..])!=192000 ||
               BitConverter.ToInt16(header[32..])!=4 || BitConverter.ToInt16(header[34..])!=16 ||
               BitConverter.ToInt32(header[40..])!=1920000)throw new InvalidDataException();
            var samples=new short[960000];
            f.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(samples.AsSpan()));
            static double Db(double x)=>x==0?-120:Math.Round(20*Math.Log10(x/32768),2);
            object Channel(int c){
                double q=0,s=0;int peak=0,clips=0;
                for(int i=c;i<samples.Length;i+=2){
                    int a=samples[i];peak=Math.Max(peak,Math.Abs(a));
                    if(a is -32768 or 32767)clips++;
                    if(i<192000)q+=a*a;else s+=a*a;
                }
                return new{First2sDbFS=Db(Math.Sqrt(q/96000)),Last8sDbFS=Db(Math.Sqrt(s/384000)),PeakDbFS=Db(peak),FullScaleSamples=clips};
            }
            Console.WriteLine(JsonSerializer.Serialize(new{Hz=48000,Bits=16,Frames=480000,
                IdenticalChannels=Enumerable.Range(0,480000).All(i=>samples[i*2]==samples[i*2+1]),
                Left=Channel(0),Right=Channel(1)}));
            return 0;
        }catch(Exception ex){Console.Error.WriteLine("Expected HoshiLink 10s WAV · "+ex.GetType().Name);return 2;}
    }
}
