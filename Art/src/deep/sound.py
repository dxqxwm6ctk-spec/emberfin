"""Sound for The Deep. Shares the instruments in ../audio.py without rendering that file's own score."""
import os,shutil
H=os.path.dirname(os.path.abspath(__file__)); src=open(H+'/../audio.py',encoding='utf-8').read(); cut=src.index("\nmusic('mus_"); __file__=H+'/../audio.py'; exec(src[:cut])
def sweep(f0,f1,d): t=np.arange(int(d*R))/R; return np.sin(2*np.pi*np.cumsum(f0*(f1/f0)**(t/d))/R)
T=lambda d:np.arange(int(d*R))/R; N=lambda d:rng.standard_normal(int(d*R)); names=[]
def out(n,x,peak=.85,ogg=False): save(n,x,ogg,peak); names.append(n+('.ogg' if ogg else '.wav'))
def glide(p,d): t=T(d); f=np.interp(t/d,np.linspace(0,1,len(p)),p); return np.cumsum(f)*2*np.pi/R,t
def voice(p,d,harm=6,soft=1.3,breath=.05,lo=30,hi=1400): ph,t=glide(p,d); x=sum(np.sin(ph*k+rng.random()*6)/k**soft for k in range(1,harm)); return filt(x*(1+.12*np.sin(t*5.1))+breath*N(d)*3,lo,hi)*np.sin(np.pi*np.clip(t/d,0,1))**.6
pad0=lambda x,s:np.r_[x,np.zeros(int(s*R))]
t=T(2.2); x=sweep(1180,1120,2.2)*np.exp(-t*3.2)+.5*sweep(590,560,2.2)*np.exp(-t*2.4)+.5*sweep(90,46,2.2)*np.exp(-t*4); out('deep_pulse',verb(pad0(x*np.clip(t*90,0,1),1.2),3.2,.5))
x=np.zeros(int(2.8*R)); [put(x,bell(m,2.4,1.7)*.45,.09*i) for i,m in enumerate([62,69,74,78,81])]; out('deep_found',verb(x,2.4,.45),.8)
t=T(3.4); out('deep_dread',verb(filt(np.sin(2*np.pi*(41*t+.6*np.sin(t*2.1)))*1.2+np.sin(2*np.pi*43.6*t)+.5*np.sin(2*np.pi*61.5*t)+.35*N(3.4),25,240)*np.sin(np.pi*t/3.4)**1.4,2.6,.4))
t=T(1.2); out('deep_warn',verb(pad0((voice([210,150,120,96],1.2,9,.9,.2,60,1700)*(.6+.4*np.sin(2*np.pi*27*t)))*np.clip(t*7,0,1),.6),1.4,.3))
t=T(1.7); out('deep_rush',filt(N(1.7),50,900)*np.sin(np.pi*np.clip(t/1.7,0,1)**.55)**1.5+.7*sweep(60,130,1.7)*np.sin(np.pi*t/1.7))
out('deep_flinch',verb(pad0(voice([420,610,380,190,120],1.3,8,.8,.35,120,3200),.9),1.8,.4))
t=T(1.1); out('deep_hit',sweep(140,34,1.1)*np.exp(-t*4.4)*1.3+.9*filt(N(1.1),60,1400)*np.exp(-t*11)+.3*filt(N(1.1),900,5000)*np.exp(-t*34))
t=T(.5); out('deep_bite',sweep(240,80,.5)*np.exp(-t*13)+.8*filt(N(.5),500,3800)*np.exp(-t*38)+.6*np.roll(filt(N(.5),900,5200)*np.exp(-t*50),3000))
t=T(4.6); x=filt(pad(38,4.6,300)+.7*pad(39,4.6,260),30,420)+.7*sweep(150,36,4.6)*np.exp(-t*.9); out('deep_lost',verb(x*np.clip(t*3,0,1),3.4,.5))
for n,p,d in(('deep_blue',[27,26,24.5,23],7.5),('deep_whale',[62,96,88,54,47],5.2)):
    v=voice(p,d,14,.75,.02,20,520); out(n,verb(pad0(v,1.5),4.5,.5))
x=np.zeros(int(9*R)); at=.1
for p,d in(([260,410,395],1.5),([390,300,215],1.2),([180,185,330,520],1.4),([500,470,250],1.6)): put(x,voice(p,d,5,1.7,.015,90,1500)*.8,at); at+=d+.35
out('deep_song',verb(x,4.8,.6))
x=np.zeros(int(3.2*R)); q=T(.03); at=.05
for i in range(26): put(x,filt(N(.03),1800,11000)*np.exp(-q*260)*(.6+.4*rng.random()),at); at+=.17-.0045*i
out('deep_clicks',verb(x,1.8,.35),.7)
for n,p,d in(('deep_creak',[92,118,84,131,76],2.6),('deep_far',[52,58,44,39],4.4)): ph,t=glide(p,d); s=np.sign(np.sin(ph))*.5+np.sin(ph*2.01); s*=.5+.5*np.sin(2*np.pi*np.cumsum(np.interp(t/d,[0,.4,1],[13,22,9]))/R); out(n,verb(pad0(filt(s,45,520)*np.sin(np.pi*t/d)**.8,1.2),3.4,.55),.7)
# the trench: a shark that listens, your own heart, and things made of brass and glass
ph,t=glide([44,58,49,37],2.6); s=np.sin(ph)+.6*np.sin(ph*1.5+.4)+.35*np.sin(ph*2.02); out('deep_listen',verb(pad0(filt(s*(.55+.45*np.sin(2*np.pi*11*t))+.25*N(2.6),28,420)*np.sin(np.pi*t/2.6)**.9,1.2),3.0,.45),.8)
x=np.zeros(int(1.0*R)); q=T(.32); [put(x,sweep(74*k,38,.32)*np.exp(-q*13)*g,at_) for at_,g,k in((.02,1.,1.),(.26,.7,.86))]; out('deep_heart',filt(x,24,190),.8)
x=np.zeros(int(3.0*R)); [put(x,bell(m,2.2,2.3)*g,at_) for m,g,at_ in((74,.35,0),(81,.30,.16),(86,.22,.34),(93,.12,.55))]; out('deep_near',verb(x,3.0,.6),.55)
q=T(.55); x=np.zeros(int(2.6*R)); put(x,filt(N(.55),900,7000)*np.exp(-((q-.22)/.13)**2)*.5,.0); put(x,filt(N(.55),500,5200)*np.exp(-((q-.30)/.09)**2)*.45,.28); [put(x,bell(m,1.8,2.0)*.30,.45+.12*i) for i,m in enumerate((62,69,77))]; out('deep_page',verb(x,2.0,.4),.75)
q=T(.09); x=np.zeros(int(.42*R)); put(x,filt(N(.09),1400,9000)*np.exp(-q*75),.0); put(x,filt(N(.09),900,6500)*np.exp(-q*58)*.8,.085); put(x,sweep(190,90,.09)*np.exp(-q*50)*.5,.085); out('deep_shutter',x,.6)
t=T(9.); x=np.zeros(int(9*R)); rs=np.random.default_rng(9); [put(x,bell(int(rs.choice([74,76,81,83,86,88,93])),1.7,2.6)*.10*np.sin(np.pi*min(1,k/110)),float(8.*k/110)) for k in range(110)]; out('deep_rise',verb(x+filt(N(9.),300,1500)*np.sin(np.pi*t/9)**2*.10+pad(50,9.,600)*np.sin(np.pi*t/9)*.35,4.2,.55),.7)
# the visitors' motor (loops), and iron that still settles
t=T(6.); x=sum(g*np.sin(2*np.pi*f*t+p) for f,g,p in((48,.5,0),(96,.34,1),(144,.20,2),(288,.07,.5),(431,.035,0)))*(1+.10*np.sin(2*np.pi*t/3))+.10*filt(N(6.),200,900); w=int(.4*R); f=np.linspace(0,1,w); x[:w]=x[:w]*f+x[-w:]*(1-f); out('deep_sub',x[:-w],.4)
ph,t=glide([58,71,49,66,44],3.4); s=np.sign(np.sin(ph))*.4+np.sin(ph*1.51)*.6+.5*np.sin(ph*3.17); s*=.4+.6*np.sin(2*np.pi*np.cumsum(np.interp(t/3.4,[0,.3,.7,1],[7,15,10,5]))/R)**2; x=pad0(filt(s,38,680)*np.sin(np.pi*t/3.4)**.7,1.4); put(x,bell(38,2.4,3.1)*.35,.9); out('deep_iron',verb(x,4.6,.6),.75)
x=np.zeros(int(3.4*R)); at=.05
for i in range(11): put(x,bell(float(rng.uniform(52,66)),.5,2.7)*rng.uniform(.25,.6)*(1-i/14),at); put(x,filt(N(.05),700,5000)*np.exp(-T(.05)*90)*.35,at); at+=rng.uniform(.10,.30)
out('deep_chain',verb(x,3.6,.5),.7)
# score: almost no beat below, then a pulse that will not let go
music('mus_deep',[[38,45,52,57],[34,41,50,57],[36,43,50,55],[33,40,48,55]],[62,64,69,71,74,76,81],52,520,.20,.0,5.4,71); names.append('mus_deep.ogg')
music('mus_chase',[[38,45,50,51],[39,46,51,54],[38,44,50,53],[37,44,49,52]],[50,51,56,57,62,63,68],132,900,.34,1.5,1.8,72); names.append('mus_chase.ogg')
music('mus_trench',[[26,38,45,50],[25,37,44,49],[28,40,45,52],[24,36,43,51]],[57,62,63,69,70,74,75],44,380,.24,.0,7.5,73); names.append('mus_trench.ogg')
for n in names: shutil.copy(f'{O}/{n}',H+'/../../../Assets/Lumivore/Audio/'+n)
print(len(names),'sounds')
