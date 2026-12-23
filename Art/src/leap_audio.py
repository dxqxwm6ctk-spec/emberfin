"""Two sounds for the leap: bursting out of the water and landing back in it. Writes straight into Assets/Lumivore/Audio."""
import numpy as np, os, wave
R=44100; O=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Assets','Lumivore','Audio'); rng=np.random.default_rng(23)
T=lambda d:np.arange(int(d*R))/R; N=lambda d:rng.standard_normal(int(d*R))
def band(x,lo,hi): X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/R)+1e-9; return np.fft.irfft(X/(1+(f/hi)**4)/(1+(lo/f)**4),len(x))
def drops(x,n,a,b,g):
    for _ in range(n): d=rng.uniform(.03,.08); t=T(d); f=rng.uniform(900,2600); i=int((a+(b-a)*rng.random()**1.6)*R); s=np.sin(2*np.pi*(f*t+f*3*t*t))*np.exp(-t*70)*g*rng.uniform(.3,1); m=min(len(s),len(x)-i); x[i:i+m]+=s[:m]
def save(n,x):
    x=x*np.clip(np.arange(len(x))/90,0,1)*np.clip((len(x)-np.arange(len(x)))/2000,0,1); x=x/np.abs(x).max()*.85
    with wave.open(os.path.join(O,n+'.wav'),'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x*32767).astype('<i2').tobytes())
t=T(.9); x=band(N(.9),700,6500)*np.exp(-((t-.07)/.09)**2)+.5*band(N(.9),1500,9000)*np.exp(-t*7)*np.clip(t*30,0,1); drops(x,22,.12,.8,.16); save('leap_out',x)
t=T(1.2); x=1.1*np.sin(2*np.pi*(62*t+9*(1-np.exp(-t*22))))*np.exp(-t*9)+band(N(1.2),250,3800)*np.exp(-t*11)+.45*band(N(1.2),1200,8000)*np.exp(-((t-.16)/.14)**2); drops(x,30,.15,1.05,.18); save('leap_in',x)
