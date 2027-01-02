import unittest, numpy as np
from accept import estimate,marker,select_input,judge,Gate,snapshot,STATES
class Acceptance(unittest.TestCase):
    def test_signal(self):
        ref=marker()
        data=np.random.default_rng(7).normal(0,.0001,48000)
        data[6123:6123+len(ref)]+=ref
        self.assertEqual(estimate(data,ref)[0],6123)
        self.assertIsNone(estimate(np.zeros(48000),ref)[0])
        self.assertIsNone(estimate(np.r_[ref,np.zeros(5000),ref],ref)[0])
    def test_unique(self):
        d=dict(hostapi=2,max_input_channels=1,name='mic')
        self.assertEqual(select_input([d],2,'mic'),0)
        for devices in [[],[d,d],[dict(d,hostapi=0)]]:
            with self.assertRaises(Gate):select_input(devices,2,'mic')
    def test_triple(self):
        s={k:dict(State=v,Generation=1,Attempt=1) for k,v in STATES.items()}
        rows=[]
        for i in range(6):
            s['Mic']['Meter']=dict(Frames=48000*i,Route='usbmic',Reader='aaudio',Wave={'Data':[42,0,0,1]})
            s['Speaker']['Clock']=dict(Data=[0,0,48000*i])
            s['Camera']['VideoFrames']=30*i
            rows.append(snapshot(s,i))
        self.assertEqual(judge(rows,True,'aaudio'),[])
        rows[2]['video']=0;rows[-1]['usb'][2]=1;rows[1]['route']='cable'
        rows[3]['attempts'][0]=3
        self.assertEqual(set(judge(rows,True,'aaudio')),{'VIDEO_STALL','USB_SILENCE_OR_LATE','MIC_ROUTE','SESSION_RESTART'})
if __name__=='__main__':unittest.main()
