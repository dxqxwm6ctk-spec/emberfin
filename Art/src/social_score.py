# Sound for the social film, 120 bpm: two stems of 21.5 s, music.wav and effects.wav, in Build/social.
import os, wave, numpy as np
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'audio.py')).read(); __file__=os.path.abspath(__file__); exec(src[:src.index("music('mus_menu'")])
os.chdir(os.path.dirname(__file__)); T=21.5; N=int(T*R); r=np.random.default_rng(8); b,a,d,k,x_,wt=[np.zeros(N+4*R) for _ in range(6)]
def at(buf,x,t): i=int(t*R); x=x[:len(buf)-i]; buf[i:i+len(x)]+=x
tt=lambda L:np.arange(int(L*R))/R
def boom(v=1,f=44,L=1.6): t=tt(L); return v*(np.sin(2*np.pi*(f*t+7*(1-np.exp(-t*20))))*np.exp(-t*3.2)+.3*filt(r.standard_normal(len(t)),70,900)*np.exp(-t*18))
def kick(v=1): t=tt(.32); return v*np.sin(2*np.pi*(50*t+5.5*(1-np.exp(-t*34))))*np.exp(-t*11)
def clap(v=1): t=tt(.25); return v*filt(r.standard_normal(len(t)),900,6000)*np.exp(-t*19)
def hat(v=1): t=tt(.06); return v*filt(r.standard_normal(len(t)),6500)*np.exp(-t*70)
def bass(m,L=.24): t=tt(L); f=hz(m); return np.tanh(2.6*(np.sin(2*np.pi*f*t)+.4*np.sin(4*np.pi*f*t)))*np.exp(-t*4)*np.clip(t*300,0,1)*np.clip((L-t)*90,0,1)
def riser(L): q=np.linspace(0,1,int(L*R)); n=r.standard_normal(len(q)); return (filt(n,300,1500)*(1-q)+filt(n,1800,7000)*q)*q**2.4
def string(m,L,br=1800): t=tt(L); w=sum(((hz(m+q)*t)%1)*2-1 for q in(-.09,0,.1)); return filt(w,90,br)*np.clip(t*3,0,1)*np.clip((L-t)*3,0,1)
def wav(n):
    w=wave.open(f'../out/audio/{n}.wav'); y=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768; y=y.reshape(-1,w.getnchannels()).mean(1); f=w.getframerate(); return y if f==R else np.interp(np.arange(0,len(y),f/R),np.arange(len(y)),y)
# the light's own tune: innocent the first time, a threat the second, a full stomach the last
tune=[(0,81),(.5,76),(1.0,77),(1.5,72)]
for t,m in tune: at(a,bell(m,2.4,2)*.34,t+.02); at(a,bell(m,2.,2)*.10,t+.40)
at(b,pad(45,5.0,300)*.30,0); at(b,pad(57,2.6,500)*.12,0)
for m in(45,46,51,57): at(b,string(m,2.35,1100)*.055,2.2)                  # the dark gets a face
at(d,boom(.9),2.2); at(d,boom(.75),3.0); at(d,boom(.8),3.5); at(d,riser(1.75)*.34,2.9)
for i in range(4): at(k,kick(.55),4.0+i*.14)
# 4.66 - 5.5: nothing at all
for t,m in((5.75,57),(6.0,60),(6.25,64),(6.5,69),(6.625,72),(6.75,76)): at(a,bell(m,.6,3)*.26,t)
at(d,riser(.8)*.26,6.2)
seq=[45,48,41,43,45,48,50,52]; tops=[(69,72,76),(72,76,79),(69,72,77),(71,74,79),(72,76,81),(72,79,84),(74,77,81),(76,80,83)]
for i in range(8):                                                       # eight seas, eight bites
    t=7+i*.5; at(k,kick(1),t); at(k,clap(.36),t+.25); at(d,boom(.45 if i%2 else .75,48,.7),t); v=.8+.03*i
    for q in range(4): at(k,hat(.10 if q%2 else .055),t+q*.125); at(k,bass(seq[i]-12+(12 if q==3 else 0),.12)*.42,t+q*.125)
    for j,m in enumerate(tops[i]): at(a,bell(m,1.1,2)*.20*v,t+j*.125); at(b,string(m-12,.52,2600)*.075*v,t)
    at(a,bell(tops[i][2],.8,2)*.16,t+.375)
at(d,boom(1.),11); 
for c,t,L in(((53,60,64,69),11,1.45),((55,62,67,71),12.42,1.6)):
    for m in c: at(b,pad(m,L,900)*.17,t); at(b,string(m,L,2400 if t>12 else 1300)*.05,t)
for i in range(6): at(a,bell([72,76,81,84][i%4],.9,2)*.15,11.0+i*.25)
at(d,riser(.9)*.26,11.52); at(d,boom(1.1),12.42)
for i in range(6): at(k,kick(.9),12.5+i*.25) if i%2==0 else at(k,clap(.3),12.5+i*.25)
for i in range(12): at(k,bass(43 if i<6 else 40,.12)*.38,12.5+i*.125)
for i,m in enumerate((79,83,86,88)): at(a,bell(m,1.2,2)*.22,12.5+i*.25)
for t,m in tune[:3]: at(a,bell(m-12,2.2,1.4)*.30,14.05+t*1.0)               # 14.0 the same light
at(b,pad(45,3.0,280)*.34,13.95)
for m in(45,51,57,58): at(b,string(m,2.1,1300)*.06,14.8)
for i,t in enumerate((14.8,15.3,15.75,16.05,16.3,16.5,16.65)): at(d,boom(.55+.05*i,42,.8),t)
at(d,riser(1.3)*.36,15.55)
# 16.87 - 17.5: nothing at all
for c,t,L in(((57,64,69,73),17.55,1.6),((50,57,66,69),18.6,1.2),((45,57,61,64),19.6,1.9)):
    for m in c: at(b,pad(m,L,800)*.17,t)
for t,m in((0,81),(.5,76),(1.5,78),(2.,73),(2.5,76),(3.,81)): at(a,bell(m,2.6,1.8)*.32,17.6+t)
# effects
def swim(L,v,lo=250,hi=1700): q=np.linspace(0,1,int(L*R)); return filt(r.standard_normal(len(q)),lo,hi)*np.sin(np.pi*q)**2*v
def snap(v=1): t=tt(.5); return v*(sum(np.sin(2*np.pi*f*t)*np.exp(-t*e)*g for f,e,g in((190,30,.8),(410,46,.6),(890,70,.5),(1630,95,.35)))+.8*filt(r.standard_normal(len(t)),500,5000)*np.exp(-t*85))
def crunch(v,n=9): 
    y=np.zeros(int(.5*R))
    for i in range(n): z=snap(v*(.5+.5*r.random())*.5)[:int(.12*R)]; s=int((i/n)**1.4*.26*R); y[s:s+len(z)]+=z[:len(y)-s]
    return y
def burp(): t=tt(.55); f=88-34*t/.55+7*np.sin(2*np.pi*23*t); s=((np.cumsum(f)/R)%1)*2-1; e=np.clip(t*30,0,1)*np.clip((.55-t)*7,0,1)*(.75+.25*np.sin(2*np.pi*27*t)); return (filt(s,260,620)+.7*filt(s,900,1500)+.5*filt(s,50,200))*e*1.5
at(x_,wav('bubbles_0')*.5,.1); at(x_,swim(1.3,.5),.2); at(x_,swim(.7,.35),1.3); hum=tt(16.8); hv=.05*(np.sin(2*np.pi*220*hum)+.5*np.sin(2*np.pi*331*hum))*(1+.3*np.sin(2*np.pi*7*hum))
at(x_,hv[:int(4*R)]*np.clip(hum[:int(4*R)]*3,0,1)*np.clip((4-hum[:int(4*R)])*4,0,1)*.7,0)
t=tt(1.7); at(x_,filt(((np.cumsum(38+20*t)/R)%1)*2-1,45,420)*np.clip(t*2,0,1)*np.clip((1.75-t)*5,0,1)*(.7+.3*np.sin(2*np.pi*17*t))*.75,2.3)   # jaw opening, a growl
at(x_,wav('alert')*.55,3.2); at(x_,swim(.62,.9,120,900),4.02); at(x_,snap(1.5),4.6); at(x_,boom(1.3,52,.9),4.6); at(x_,wav('bubbles_1')*.35,5.0)
for i in range(4): at(x_,snap(.22),5.82+i*.075)
at(x_,wav('bubbles_0')*.45,5.9); at(x_,wav('dash')*.9,6.25)
for i in range(8):
    t=7+i*.5; at(x_,swim(.4,.35+.03*i),t+.06); at(x_,wav(f'eat_{i%3}' if i<5 else 'eat_big')*(1.35+.05*i),t+.43); at(x_,wav(f'chain_{i}')*.6,t+.45)
at(x_,swim(.9,.7),10.95); at(x_,wav('evolve')*.55,12.38); at(x_,wav('bubbles_1')*.6,12.45); at(x_,swim(.75,.9,120,1200),13.15); at(x_,wav('eat_big')*1.1,13.86); at(x_,boom(.8,50,.8),13.88)
q=hum[:int(2.8*R)]; at(x_,hv[:len(q)]*np.clip(q*3,0,1)*np.where(q>1.9,(np.sin(2*np.pi*11*q)>.1)*1.3,.8)*np.clip((2.8-q)*9,0,1)*.8,14.02)
at(x_,swim(1.5,.6,60,500),14.7); at(x_,wav('alert')*.7,15.75); at(x_,swim(.45,1.2,100,1000),16.45); at(x_,wav('eat_big')*1.3,16.83); at(x_,snap(1.1),16.84); at(x_,boom(1.6,46,1.1),16.84)
at(x_,burp()*.62,18.43); at(x_,wav('bubbles_0')*.6,18.5); at(x_,hv[:int(.9*R)]*np.clip(hum[:int(.9*R)]*2,0,1),20.6)
def gate(y):                                                             # the two bites swallow the music whole
    t=np.arange(len(y))/R; g=np.ones(len(t))
    for p,q in((4.62,5.5),(16.86,17.5)): g*=1-np.clip((t-p)/.012,0,1)*(t<q)
    return y*(g[:,None] if y.ndim>1 else g)
m=gate(verb(b+a,2.4,.32)[:N+R]+verb(d,1.2,.14)[:N+R])+gate(np.stack([k,k],1)[:N+R]*.9); fx=verb(x_,1.0,.13)[:N+R]
for n,y,v in(('music',m,.8),('effects',fx,.8)):
    y=y[:N]; y=np.tanh(y/np.percentile(np.abs(y),99.8)*v); f=int(.03*R); y[-f:]*=np.linspace(1,0,f)[:,None]; y[:200]*=np.linspace(0,1,200)[:,None]
    with wave.open(f'../../Build/social/{n}.wav','wb') as w: w.setnchannels(2);w.setsampwidth(2);w.setframerate(R);w.writeframes((y*.9*32767).astype('<i2').tobytes())
    print(n,' '.join(f'{20*np.log10(np.sqrt((y[int(q*.5*R):int((q+1)*.5*R)]**2).mean())+1e-6):.0f}' for q in range(43)))
