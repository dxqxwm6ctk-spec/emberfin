# No B-frames: with them Unity's player loses its place for a second after any loading hitch.
# Joins the splash frames and writes its sound.  python splash_cut.py  ->  Assets/Lumivore/Art/splash.mp4, Assets/Lumivore/Audio/splash.wav
import os, wave, subprocess, numpy as np
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'audio.py')).read(); __file__=os.path.abspath(__file__); exec(src[:src.index("music('mus_menu'")]); os.chdir(os.path.join(os.path.dirname(__file__),'../..'))
T=4.6; y=np.zeros((int(T*R),2)); r=np.random.default_rng(3)
def at(x,t,pan=0.): i=int(t*R); x=x[:len(y)-i]; y[i:i+len(x)]+=x[:,None]*np.array([1-pan,1+pan])*.7 if np.ndim(pan)==0 else np.stack([x*(1-pan[:len(x)]),x*(1+pan[:len(x)])],1)*.7
n=int(2.9*R); t=np.arange(n)/R; pan=np.interp(t,[0,1.7,2.0,2.9],[-.8,.8,.8,-.9]); e=np.interp(t,[0,.5,1.0,1.6,1.95,2.4,2.9],[0,.35,.45,.3,.35,1,0])
at(filt(r.standard_normal(n),180,1300)*e*.42,0,pan); at(filt(r.standard_normal(n),2500,7000)*e*np.clip(r.standard_normal(n//400+1).repeat(400)[:n],0,3)*.10,0,pan)       # water and the crackle of the ember
at(pad(45,3.6,300)*.34,0); at(pad(52,3.0,420)*.16,.5)
for i,m in enumerate((69,72,76)): at(bell(m,1.6,2)*.12,.35+i*.38,-.5+.5*i)
t=np.arange(int(1.4*R))/R; at((np.sin(2*np.pi*(44*t+6*(1-np.exp(-t*20))))*np.exp(-t*3))*.75,2.02)
for i,m in enumerate((57,64,69,73,76,81)): at(bell(m,2.4,1.6)*.24,2.05+i*.075,-.5+.2*i)
for m in(45,57,61,64,69): at(pad(m,2.2,950)*.15,2.05)
z=sum(verb(y[:,c],2.2,.3)[:len(y)] for c in(0,1))*.35+y*.7; z=np.tanh(z/np.percentile(np.abs(z),99.8)*.8)*.8; f=int(1.1*R); z[-f:]*=np.linspace(1,0,f)[:,None]**1.5; z[:300]*=np.linspace(0,1,300)[:,None]
with wave.open('Assets/Lumivore/Audio/splash.wav','wb') as w: w.setnchannels(2);w.setsampwidth(2);w.setframerate(R);w.writeframes((z*32767).astype('<i2').tobytes())
subprocess.run('ffmpeg -y -loglevel error -framerate 60 -i Build/splash/%04d.jpg -vf noise=alls=3:allf=t,scale=out_color_matrix=bt709:out_range=tv -c:v libx264 -profile:v high -level 4.2 -preset slow -crf 19 -maxrate 14M -bufsize 14M -bf 0 -g 15 -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 -movflags +faststart Assets/Lumivore/Art/splash.mp4'.split(),check=True); print(os.path.getsize('Assets/Lumivore/Art/splash.mp4')//1024,'KB')
