"""Original synthesised score and SFX. Music loops are rendered circularly, so they are seamless."""
import numpy as np, os, subprocess, wave
R=44100; O=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','out','audio'); os.makedirs(O,exist_ok=True); rng=np.random.default_rng(11)
def save(n,x,ogg=False,peak=.89):
    x=np.asarray(x,float); x=x/(np.abs(x).max()+1e-9)*peak; ch=1 if x.ndim==1 else 2; p=f'{O}/{n}.wav'
    with wave.open(p,'wb') as w: w.setnchannels(ch);w.setsampwidth(2);w.setframerate(R);w.writeframes((x*32767).astype('<i2').tobytes())
    if ogg: subprocess.run(['ffmpeg','-y','-loglevel','error','-i',p,'-c:a','libvorbis','-q:a','5',f'{O}/{n}.ogg'],check=True); os.remove(p)
def filt(x,lo=0,hi=20000,s=.35):
    X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/R)+1e-9; m=1/(1+(f/hi)**(2/s)); 
    if lo: m=m/(1+(lo/f)**(2/s))
    return np.fft.irfft(X*m,len(x))
def verb(x,t=3.,wet=.4):
    n=len(x); k=np.arange(n)/R; out=[]
    for c in range(2): h=rng.standard_normal(n)*np.exp(-k*6.9/t); h[int(R*.0)]=0; h=filt(h,180,4200); h/=np.sqrt((h**2).sum()); out.append(x*(1-wet)+wet*np.fft.irfft(np.fft.rfft(x)*np.fft.rfft(h),n))
    return np.stack(out,1)
hz=lambda m:440*2**((m-69)/12)
def put(b,x,t):
    i=(int(t*R)+np.arange(len(x)))%len(b); np.add.at(b,i,x)
def pad(m,d,br=900):
    n=int(d*R);t=np.arange(n)/R;x=0
    for dt in(-.09,.0,.08,12.03): f=hz(m+dt); x=x+sum(np.sin(2*np.pi*f*k*t+rng.random()*6)/k**1.4 for k in range(1,7))*(.35 if dt>1 else 1)
    return filt(x,60,br)*np.sin(np.pi*np.clip(t/d,0,1))**.7
def bell(m,d=2.6,b=2.2): n=int(d*R);t=np.arange(n)/R;f=hz(m);return np.exp(-t*b)*(np.sin(2*np.pi*f*t+1.6*np.exp(-t*7)*np.sin(2*np.pi*f*3.01*t))+.3*np.sin(2*np.pi*f*2*t)*np.exp(-t*3))*np.clip(t*220,0,1)
def drum(f=52,d=.6): n=int(d*R);t=np.arange(n)/R;return np.sin(2*np.pi*(f*t+14*(1-np.exp(-t*26))/6))*np.exp(-t*7)
def music(name,chords,scale,bpm,br,dens,beat,rev,seed):
    r=np.random.default_rng(seed); bl=60/bpm; bar=4*bl; L=bar*len(chords)*2; b=np.zeros(int(L*R)); a=b.copy()
    for i,c in enumerate(chords*2):
        for m in c: put(b,pad(m,bar*1.45,br)*.16,i*bar-.2*bar)
        put(b,pad(c[0]-12,bar*1.3,260)*.42,i*bar)
        last=r.integers(len(scale))
        for s in range(8):
            if r.random()<dens: last=int(np.clip(last+r.integers(-2,3),0,len(scale)-1)); x=bell(scale[last])*r.uniform(.12,.3); put(a,x,i*bar+s*bl/2); put(a,x*.4,i*bar+s*bl/2+.75*bl); put(a,x*.18,i*bar+s*bl/2+1.5*bl)
        if beat:
            for q in((0,1),(1.5,.5),(2.5,.7)): put(b,drum()*q[1]*beat,i*bar+q[0]*bl)
            for q in range(8): h=filt(rng.standard_normal(2600),5000)*np.exp(-np.arange(2600)/500); put(b,h*.05*beat*(1+(q%2)),i*bar+q*bl/2)
    sea=filt(np.random.default_rng(1).standard_normal(len(b)),40,420); sea*=1+.5*np.sin(2*np.pi*np.arange(len(b))/len(b)*5); save(name,verb(b+a,rev,.42)+(sea/np.abs(sea).max()*.09)[:,None],True,.8)
music('mus_menu',[[57,60,64,71],[53,57,60,67],[60,64,67,74],[55,59,62,69]],[69,72,74,76,79,81,84,86],62,1100,.42,0,4,1)
music('mus_reef',[[60,64,67,74],[57,60,64,71],[53,57,60,69],[55,59,62,67]],[72,74,76,79,81,84,86,88],92,1500,.62,.5,2.4,2)
music('mus_kelp',[[50,57,60,65],[46,53,58,62],[53,57,60,67],[48,55,60,64]],[62,65,67,69,72,74,77,79],84,1200,.52,.55,3,3)
music('mus_abyss',[[45,52,59,60],[41,48,55,57],[43,50,57,58],[40,47,52,56]],[69,71,72,76,77,81,83],70,650,.34,.35,5,4)
music('mus_vent',[[40,47,52,55],[41,48,53,57],[38,45,50,53],[40,47,52,56]],[64,65,68,71,72,76,77],104,800,.45,1.,2.6,5)
music('mus_dusk',[[53,57,60,67],[50,57,60,65],[58,62,65,69],[55,60,64,67]],[65,67,69,72,74,77,79,81],78,1300,.55,.4,3,6)
music('mus_city',[[50,57,62,64],[48,55,60,64],[46,53,58,62],[45,52,57,64]],[62,64,65,69,72,74,76],72,900,.44,.45,4.2,7)
music('mus_ice',[[52,59,64,66],[48,55,64,67],[55,62,66,71],[50,57,62,66]],[76,78,79,83,86,88,90,91],68,1700,.40,.2,5,8)
music('mus_crystal',[[49,56,61,64],[45,52,61,64],[52,59,64,68],[47,54,59,63]],[73,76,78,80,83,85,88],80,1000,.5,.55,4.6,9)
music('mus_dawn',[[55,62,67,71],[52,59,64,67],[48,60,64,67],[50,57,62,69]],[67,69,71,74,76,79,81,83],86,1600,.6,.45,3.2,10)
music('mus_n_reef',[[57,64,69,71],[53,60,64,69],[50,57,62,65],[52,59,64,67]],[69,71,72,76,79,81,83],70,900,.42,.3,4.4,21)
music('mus_n_kelp',[[47,54,59,62],[43,50,59,62],[50,57,62,66],[45,52,57,64]],[66,69,71,74,76,78,81],88,1000,.6,.5,3.6,22)
music('mus_n_dusk',[[46,53,58,62],[43,50,58,62],[51,58,63,67],[41,48,57,60]],[65,67,70,72,74,77,79],66,1000,.48,.25,4.6,23)
music('mus_n_city',[[45,52,57,60],[50,57,60,65],[43,50,59,62],[48,55,60,64]],[64,67,69,72,74,76,79],96,850,.5,.6,3.4,24)
music('mus_n_ice',[[54,61,66,68],[50,57,66,69],[57,64,69,73],[52,59,64,71]],[73,76,78,80,81,85,88],60,1600,.46,.15,5.4,25)
music('mus_n_abyss',[[38,45,50,53],[43,50,55,58],[34,41,50,53],[45,52,57,61]],[62,65,67,69,70,74,77],76,600,.36,.6,4.8,26)
music('mus_n_crystal',[[56,63,68,72],[53,60,65,68],[49,56,65,68],[51,58,63,67]],[72,75,77,80,82,84,87],82,1200,.58,.4,4.4,27)
music('mus_n_vent',[[37,44,49,52],[45,49,52,57],[42,49,54,57],[44,51,56,60]],[61,64,66,68,69,73,76],112,800,.42,1.,2.4,28)
music('mus_n_dawn',[[55,62,66,71],[52,59,67,71],[57,64,69,72],[50,57,66,69]],[71,74,76,78,79,81,83,86],74,1400,.62,.35,4.2,29)
T=lambda d:np.arange(int(d*R))/R; N=lambda d:rng.standard_normal(int(d*R))
def sweep(f0,f1,d): t=T(d); return np.sin(2*np.pi*np.cumsum(f0*(f1/f0)**(t/d))/R)
for i in range(3): t=T(.2); save(f'eat_{i}',(sweep(230+i*50,720+i*90,.2)*np.exp(-t*16)+.55*filt(N(.2),500,3200)*np.exp(-t*42)+.4*sweep(110,60,.2)*np.exp(-t*20))*np.clip(t*500,0,1))
t=T(.42); save('eat_big',sweep(150,52,.42)*np.exp(-t*7)+.8*filt(N(.42),250,2400)*np.exp(-t*24)+.5*np.roll(filt(N(.42),900,5000)*np.exp(-t*30),2600))
for i,m in enumerate([72,74,76,79,81,84,86,88]): save(f'chain_{i}',verb(np.r_[bell(m,.9,5),np.zeros(6000)],.8,.25))
t=T(.45); save('dash',filt(N(.45),220,1800)*np.sin(np.pi*np.clip(t/.45,0,1)**.45)+.2*sweep(180,420,.45)*np.exp(-t*8))
t=T(.6); save('hurt',sweep(320,70,.6)*np.exp(-t*6)+.7*filt(N(.6),80,900)*np.exp(-t*10))
x=np.zeros(int(3.*R)); [put(x,bell(m,2.2,1.8)*.5,.1*i) for i,m in enumerate([60,64,67,72,76,79,84])]; t=T(1.1); put(x,filt(N(1.1),300,3500)*(t/1.1)**2*.18,0); save('evolve',verb(x,2.2,.45))
x=np.zeros(int(3*R)); put(x,drum(42,1.4)*1.3,0); [put(x,bell(m,2.6,1.5)*.4,.02*i) for i,m in enumerate([64,71,76,83,88])]; t=T(1.6); put(x,filt(N(1.6),800,7000)*np.exp(-t*3)*.3,0); save('bloom',verb(x,2.5,.4))
x=np.zeros(int(3.4*R)); [put(x,bell(m,2.6,1.4)*.45,.16*i) for i,m in enumerate([67,72,76,79,84])]; save('win',verb(x,2.6,.4))
x=np.zeros(int(3.2*R)); [put(x,bell(m,2.6,1.2)*.45,.28*i) for i,m in enumerate([67,63,60,55])]; save('lose',verb(filt(x,40,1500),3,.5))
t=T(.09); save('tap',(sweep(520,880,.09)*np.exp(-t*50)),peak=.5)
save('pearl',verb(np.r_[bell(91,.5,8),np.zeros(3000)]+np.r_[np.zeros(3000),bell(96,.5,8)],.6,.2),peak=.6)
t=T(1.); save('alert',(sweep(70,58,1.)*(.6+.4*np.sin(2*np.pi*9*t))+.25*filt(N(1.),60,300))*np.sin(np.pi*t)**.6)
for i in range(2):
    x=np.zeros(int(.9*R)); 
    for _ in range(7): q=T(.09); f=rng.uniform(500,1500); put(x,sweep(f,f*1.7,.09)*np.exp(-q*40)*rng.uniform(.2,.7),rng.uniform(0,.75))
    save(f'bubbles_{i}',x,peak=.5)
print(len(os.listdir(O)))
