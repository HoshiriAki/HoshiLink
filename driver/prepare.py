"""Generate a single-endpoint derivative of Microsoft's MS-PL SimpleAudioSample."""
from pathlib import Path as P
import hashlib,sys,zipfile,re,shutil
v='bc620750290b6bd463a8168ade5e54255ab9cac7'
root=P('work/wave')
out=P('work/unsigned')
out.mkdir(exist_ok=True,parents=True)
with zipfile.ZipFile(sys.argv[1]) as z:
    assert z.comment.decode()==v
    prefix=z.namelist()[0]+'audio/simpleaudiosample/Source/'
    names=sorted(n for n in z.namelist() if n.startswith(prefix) and not n.endswith('/'))
    assert hashlib.sha256(b''.join(z.read(n) for n in names)).hexdigest()=='7095bd383aeb1281a3861e141da223bb118f91b3efd8bcb548460782cbc52218'
    for n in names:
        f=root/n[len(prefix):]
        f.parent.mkdir(exist_ok=True,parents=True)
        f.write_bytes(z.read(n))
    (out/'Microsoft-LICENSE.txt').write_bytes(z.read(z.namelist()[0]+'LICENSE'))
def edit(name,a,b):
    f=root/name
    s=f.read_text(encoding='latin1')
    assert s.count(a)==1,a
    f.write_bytes(s.replace(a,b).encode('latin1'))
edit('Main/adapter.cpp','ntStatus = InstallAllRenderFilters(DeviceObject, Irp, pAdapterCommon);','ntStatus = STATUS_SUCCESS;')
s='Main/minwavertstream.cpp'
f=root/s
t=f.read_text(encoding='latin1')
t=t[:t.index('        ReadRegistrySettings();',t.index('m_plPeakMeter = (PLONG)'))]+'''        if(m_pWfExt->Format.nBlockAlign!=2 || m_pWfExt->Format.nSamplesPerSec!=48000)
            return STATUS_INVALID_PARAMETER;
'''+t[t.index('    }\n    else if (!g_DoNotCreateDataFiles)',t.index('m_ToneGenerator.Init')):]
f.write_bytes(t.encode('latin1'))
edit(s,'m_ToneGenerator.GenerateSine(', 'extern void HoshiCapture(BYTE*,ULONG);\n        HoshiCapture(')
edit('Main/minwavert.cpp','#include "micarraywavtable.h"', '#include "mic_ring.h"\n#include "feed.hpp"\n#include "micarraywavtable.h"')
w='Filters/micarraywavtable.h'
for a,b in [('2       // Channels','1       // Channels'),('2       // Max channels','1       // Max channels'),('32      // 32 Bits','16      // 16 Bits'),('2,\n                48000,\n                384000,\n                8,\n                32,','1,\n                48000,\n                96000,\n                2,\n                16,'),('32,\n            KSAUDIO_SPEAKER_STEREO','16,\n            KSAUDIO_SPEAKER_MONO')]:edit(w,a,b)
edit(w,'static\nSIMPLEAUDIOSAMPLE_PROPERTY_ITEM PropertiesMicArrayWaveFilter[] =\n{','''#include "mic_ring.h"
NTSTATUS FeedProperty(PPCPROPERTY_REQUEST);
static const GUID hoshiProperty = HL_FEED_GUID;
static
SIMPLEAUDIOSAMPLE_PROPERTY_ITEM PropertiesMicArrayWaveFilter[] =
{
    { { &hoshiProperty, 1, KSPROPERTY_TYPE_GET | KSPROPERTY_TYPE_SET, FeedProperty },
      0,0,NULL,NULL,NULL,NULL,0 },''')
edit('Filters/micarray1toptable.h','&KSNODETYPE_MICROPHONE_ARRAY,','&KSNODETYPE_MICROPHONE,')
# The endpoint has neither an array geometry nor measured analog sensitivity.
top=root/'Filters/micarray1toptable.h'
table=top.read_text(encoding='latin1')
i=table.index('    {\n        &KSPROPSETID_Audio,\n        KSPROPERTY_AUDIO_MIC_ARRAY_GEOMETRY')
top.write_bytes((table[:i]+table[table.index('};',i):]).encode('latin1'))
inf=(root/'Main/SimpleAudioSample.inx').read_text(encoding='utf-16')
inf=re.sub(r'(?ms)^\[SignatureAttributes\].*?(?=^\[Manufacturer\])|^\[SIMPLEAUDIOSAMPLE.I.WaveSpeaker\].*?(?=^\[SIMPLEAUDIOSAMPLE_SA.NT\])','',inf)
inf='\n'.join(l for l in inf.splitlines() if 'speaker' not in l.lower())
inf=re.sub(r'(?im)^((?:ProviderName|MfgName|MsCopyRight)\s*=\s*).*',r'\1"HoshiriAki"',inf)
inf=re.sub(r'(?im)^((?:.*DeviceDesc|.*SvcDesc|.*szPname|MicArray1CustomName)\s*=\s*)".*"',r'\1"HoshiLink Microphone"',inf)
inf=re.sub('SimpleAudioSample','HoshiLinkMic',inf,flags=re.I).replace('$ARCH$','amd64').replace('$KMDFVERSION$','1.33').replace('02/22/2016, 1.0.0.1','01/01/2026,1.0.12.0')
assert 'ROOT\\HoshiLinkMic' in inf and 'KSCATEGORY_RENDER%,' not in inf and inf.count('AddInterface=%KSCATEGORY_CAPTURE%')==1
(out/'HoshiLinkMic.inf').write_text(inf,encoding='utf-16',newline='\r\n')
