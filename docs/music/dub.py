"""Rebuild the 30-second Low Gravity Dub mix in the current directory."""
from pathlib import Path
import subprocess as sp
import numpy as np

sr=44100
source = Path(__file__).with_name("04.mp3")
x=np.frombuffer(sp.check_output(["ffmpeg", "-v", "error", "-i", source, "-ar", str(sr),
                                "-ac", "2", "-f", "f32le", "-"]),'<f4').reshape(-1,2).copy()
lead=np.zeros_like(x)
beat=60/84
for start,midi,duration in [(3.5,67,.23),(4,72,.46),(13.5,69,.18),(14,62,.49),(19.5,67,.19),(20,72,.32),(21,74,.32),(29.5,69,.2),(30,62,.52)]:
    t=np.arange(int(duration*sr))/sr
    freq=440*2**((midi-69+5*np.exp(-t*68)+.12*np.sin(34*t)-1.4*(t/duration)**6)/12)
    p=2*np.pi*np.cumsum(freq)/sr
    tone=np.sin(p+1.65*np.exp(-11*t)*np.sin(3*p))+.46*np.sin(p*2.009)+.25*np.sin(p*3.99)
    note=.19*np.tanh(1.6*tone)*np.minimum(t/.005,1)*np.minimum((duration-t)/.05,1)*np.exp(-3.2*t)
    for j,pan in enumerate([(1,1),(.14,.39),(.23,.08),(.04,.11)]):
        pos=round((start+.75*j)*beat*sr)
        lead[pos:pos+len(t)] += note[:,None]*pan
# Keep the original full-lead mix's gain as a reference across revisions.
gain=.96/np.max(abs(x+lead))
# Emphasize the strums on offbeats in the stereo backing.
f=np.fft.rfftfreq(len(x),1/sr)
band=(1-1/(1+(f/390)**6))/(1+(f/4100)**6)
strums=np.fft.irfft(np.fft.rfft(x,axis=0)*band[:,None],n=len(x),axis=0)
offset=(np.arange(len(x))/sr)%beat-beat/2
window=np.exp(-((offset-.065)/.135)**4)
boost=10**((1.5+3*window)/20)-1
mix=gain*(x+boost[:,None]*strums+lead*10**(-9/20))
peak=np.abs(mix)
mix=np.sign(mix)*(np.minimum(peak,.82)+.14*np.tanh(np.maximum(peak-.82,0)/.14))
assert np.max(abs(mix))<1
sp.run(["ffmpeg", "-v", "error", "-n", "-f", "f32le", "-ar", str(sr), "-ac", "2",
        "-i", "-", "-b:a", "192k", "04d-rebuilt.mp3"], input=mix.astype('<f4').tobytes(),check=True)
