"""Offline, deterministic voiced-source proxy, no recordings. python check.py path/to/libHoshiAEC.so"""
import ctypes as C,sys,numpy as np
from scipy.signal import butter,sosfilt,correlate
lib=C.CDLL(sys.argv[1])
ptr=C.c_void_p
lib.hl_create.restype=ptr
lib.hl_process.argtypes=[ptr,ptr,ptr,C.c_int,C.c_int,ptr]
lib.hl_free.argtypes=[ptr]
rng=np.random.default_rng(19)
hz=48000
t=np.arange(hz*16)/hz
def source(f):
 p=np.cumsum(2*np.pi*(f+13*np.sin(15*t+f)+9*np.sin(5*t))/hz)
 wave=sum(np.sin(i*p)/i**.72 for i in range(1,30))
 z=sosfilt(butter(3,[480,6100],fs=hz,btype='band',output='sos'),rng.normal(size=len(t)))
 return (wave+.36*z)*np.clip(.6+.6*np.sin(t*22+f)+.2*np.sin(t*51),0,1)
far=source(131)*5200
voice=source(202)*2050*((t>=5)&(t<13))
room=np.roll(far,111)*.3+np.roll(far,772)*.11+np.roll(far,1596)*.035
def run(label,echo,near):
 h=lib.hl_create()
 x=stereo.astype("int16").reshape(-1,960)
 y=np.repeat((echo+near).astype('int16'),2).reshape(-1,960)
 st=np.zeros(3)
 for k,b in enumerate(y):
  ref=x[min(k+2,len(x)-1)]
  assert lib.hl_process(h,ref.ctypes.data,b.ctypes.data,20,0,st.ctypes.data)==0
 lib.hl_free(h)
 out=y[:,::2].flatten().astype(float)
 a=near[hz*5:hz*13]
 start=correlate(out[hz*5:hz*13+2400],a,mode='valid').argmax()
 b=out[hz*5+start:hz*13+start]
 db=lambda v:10*np.log10(max(1e-12,v))
 powr=lambda x:np.mean(x*x)
 def seg(x):return x.reshape(-1,960)
 gains=np.mean(seg(a)*seg(b),1)/np.maximum(1,np.mean(seg(a)**2,1))
 active=np.mean(seg(a)**2,1)>200**2
 leak=abs(np.mean((b-a*np.mean(b*a)/powr(a))*echo[hz*5:hz*13]))/max(1,powr(echo[hz*5:hz*13]))
 print(label,'coherent leak gain dB %.2f'%db(leak**2),'lag',start,'near gain dB %.2f'%(db((np.mean(b*a)/powr(a))**2)),'weak blocks %.1f%%'%(100*np.mean(gains[active]<.35)),'far attenuation dB %.2f'%db(powr(echo[hz*2:hz*5])/max(1e-5,powr(out[hz*2:hz*5]))),'post %.2f'%db(powr(echo[hz*14:hz*15])/max(1e-5,powr(out[hz*14:hz*15]))))
stereo=np.column_stack([far,far])
run('normal',room,voice)
run('soft',room,voice*.32)
run('no acoustic echo',room*0,voice)
run('distortion',np.tanh(room/2600)*2600,voice)
# Independent nonmusical broadband test signals. Common center, side energy,
# low-frequency transients, a high-frequency noise bed and dynamic compression.
def bed():
 z=rng.normal(size=len(t))
 return 4900*sosfilt(butter(3,[100,6200],fs=hz,btype='band',output='sos'),z)+18000*sosfilt(butter(3,150,fs=hz,output='sos'),z)*np.sin(t*13)**8+420*z
left,right=far*.75+bed(),far*.75+bed()
stereo=np.column_stack([left,right])
def path(x,d):
 return .28*np.roll(x,d)+.08*np.roll(x,d+573)+.04*np.roll(x,d+1018)
mix=path(left,105)+.78*path(right,132)
nonlinear=3600*np.tanh(mix/3600)
run('wide',mix,voice)
run('wide soft',mix,voice*.38)
run('wide nonlinear',nonlinear,voice)
run('wide nonlinear soft',nonlinear,voice*.38)
