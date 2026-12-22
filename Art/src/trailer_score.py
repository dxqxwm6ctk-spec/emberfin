# The trailer's own score, 104 bpm in A minor with the game's instruments: quiet water, a hunt, the Bloom, a landing.
import os, sys, wave, numpy as np
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'audio.py')).read(); __file__=os.path.abspath(__file__); exec(src[:src.index("music('mus_menu'")])
BPM=104; bl=60/BPM; bar=4*bl; N=13; T=N*bar+3.0; b=np.zeros(int(T*R)); a=b.copy(); d=b.copy(); r=np.random.default_rng(4)
Am,F,C,G,Dm,E_=[45,52,57,60,64],[41,48,57,60,65],[48,55,60,64,67],[43,50,59,62,67],[50,57,62,65,69],[40,52,56,59,64]
song=[Am,F, Am,F,Dm,E_, F,G,Am,C, F,G, Am]   # bars 0-1 calm, 2-5 hunt, 6-9 bloom, 10-11 lift, 12 landing
def at(buf,x,t):
    i=int(t*R); x=x[:max(0,len(buf)-i)]; buf[i:i+len(x)]+=x
def bass(m,L): n=int(L*R);t=np.arange(n)/R;f=hz(m);return np.tanh(2.2*(np.sin(2*np.pi*f*t)+.35*np.sin(4*np.pi*f*t)))*np.exp(-t*3.2)*np.clip(t*300,0,1)
def taiko(v=1): n=int(1.1*R);t=np.arange(n)/R;return v*(np.sin(2*np.pi*(46*t+5*(1-np.exp(-t*22))))*np.exp(-t*4.4)+.25*filt(r.standard_normal(n),90,900)*np.exp(-t*16))
def riser(L): n=int(L*R);k=np.linspace(0,1,n);x=r.standard_normal(n);lo,hi=filt(x,300,1500),filt(x,1800,7000);return (lo*(1-k)+hi*k)*k**2.2
def saw(m,L,br): n=int(L*R);t=np.arange(n)/R;x=sum(((hz(m+q)*t)%1)*2-1 for q in(-.08,.0,.09));return filt(x,90,br)*np.clip(t*14,0,1)*np.exp(-t*1.1)
for i,c in enumerate(song):
    big=6<=i<12; hunt=2<=i<6; end=i==12; L=bar*(2.2 if end else 1.35)
    for m in c: at(b,pad(m,L,1000 if big or end else 620)*(.15 if big else .12),max(0,i*bar-.12*bar))
    at(b,pad(c[0]-12,L,240)*.34,i*bar)
    if hunt or big:
        for q in range(8): at(d,bass(c[0]-12 if c[0]>42 else c[0],bl*.5)*(.30 if big else .22+.02*i)*(1 if q%2==0 else .7),i*bar+q*bl/2)
        for q,v in((0,1),(1.5,.55),(2.5,.7))+(((3.5,.5),) if i%2 else ()): at(d,taiko(v*(.85 if big else .6)),i*bar+q*bl)
        for q in range(16 if big else 8): h=filt(r.standard_normal(2400),6000)*np.exp(-np.arange(2400)/420); at(d,h*(.05 if big else .03)*(1+q%2),i*bar+q*(bl/4 if big else bl/2))
    if big:
        for q in(1,3): n=int(.3*R); at(d,filt(r.standard_normal(n),900,6500)*np.exp(-np.arange(n)/R*15)*.34,i*bar+q*bl)
        for m in c[2:]: at(b,saw(m,bar*1.02,2200)*.06,i*bar)
hook=[(0,76),(1,74),(1.5,72),(2.5,69),(4,72),(5,71),(5.5,67),(6.5,69)]
for rep in range(3):
    for t,m in hook:
        if rep==2: m+=0
        x=bell(m,2.8,1.9)*.42; s=6*bar+rep*2*bar+t*bl; at(a,x,s); at(a,bell(m+12,2.,2.6)*.13,s); at(a,x*.32,s+.75*bl)
for t,m in((0,69),(1.5,72),(3,76),(4,74),(5.5,72),(7,71)): x=bell(m)*.26; at(a,x,t*bl); at(a,x*.4,(t+.75)*bl)
for s in range(16): at(a,bell([57,60,64,69][s%4]+(12 if s%8>5 else 0),.7,6)*.13,2*bar+s*bl)
at(d,riser(bar*1.0)*.30,5*bar); at(d,riser(bar*.75)*.16,1.25*bar); at(d,riser(bar)*.24,11*bar)
for t,v in((2*bar,.9),(6*bar,1.35),(10*bar,.9),(12*bar,1.5)): at(d,taiko(v),t)
for m in(69,76,81,88): at(a,bell(m,3.5,1.1)*.30,12*bar)
q=int(.16*R); i=int(6*bar*R); b[i-q:i]*=np.linspace(1,0,q)
x=verb(b+a,3.2,.38)+verb(d,1.1,.12)*1.0; x[:int(.02*R)]*=np.linspace(0,1,int(.02*R))[:,None]; f=int(2.4*R); x[-f:]*=np.linspace(1,0,f)[:,None]**1.4
x=np.tanh(x/np.percentile(np.abs(x),99.7)*.9); O='../../Build/trailer'; os.chdir(os.path.dirname(__file__))
with wave.open(O+'/score.wav','wb') as w: w.setnchannels(2);w.setsampwidth(2);w.setframerate(R);w.writeframes((x*.9*32767).astype('<i2').tobytes())
print('bar',bar,'length',len(x)/R,'marks',[round(k*bar,2) for k in range(N)])
for k in range(N): s=x[int(k*bar*R):int((k+1)*bar*R)]; print(k,round(float(20*np.log10(np.sqrt((s**2).mean()))),1),end=' | ')
