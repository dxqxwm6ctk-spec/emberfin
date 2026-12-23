"""Life of The Trench, 1000 to 4000 m."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *
from creatures import fishbody,teeth,simple,fin,tail,pecs,eyes,silver,membrane,softskin,web,softarm

def solid(o,a=1.):
    """K.a is how opaque a part of a glass animal is."""
    k=attr(o,'K').copy(); k[:,3]=a; setattr_(o,'K',k); return o
def sleeper_shark():
    """Somniosus: heavy, blunt, unhurried. Small milky eyes with a parasite trailing from each, a mouth set well behind the snout."""
    m=Mat('Shark'); n=m.noise(1.0,6,.62,warp=.6); w=m.noise(5,5,.6); c=m.mix('#343c3e','#868c88',n.step(.30,.70)); c=m.mix(c,'#b9bab0',w.step(.60,.76)*.40); c=m.mix(c,'#1a1e20',m.cells(2.2).step(.13,.05)*.45); c=m.mix(c,'#a8a99f',(1-m.v.step(.05,.42))*.35)
    bow=m.x+m.z*m.z*.55; gill=((bow*57.).sin()).step(-.72,-.95)*bow.step(1.13,1.15)*bow.step(1.68,1.66)*m.z.step(-.36,-.30)*m.z.step(.20,.12); scar=(m.noise(1.2,2,vec=m.vec(m.x*.7,m.y*5,m.z*5),warp=.4)-.5).abs().step(.013,.004)*m.noise(1.4).step(.49,.60); c=m.mix(c,'#c9cbc2',scar*.22); m.col=m.mix(c,'#0a0c0d',gill*.92); m.rough=.40+n*.25; m.bump=w*.5+m.cells(30)*.16-gill*2.0-scar*.08; m.depth=.04; sk=m.done(); mo=simple('Mouth','#5a2a2c',.35); tm=simple('Teeth','#d8dbcc',.2)
    ob,h,b=fishbody('b',5.5,[(0,.10),(.025,.20),(.08,.32),(.2,.47),(.36,.56),(.55,.45),(.75,.24),(.9,.14),(1,.10)],[(0,.13),(.025,.22),(.08,.33),(.2,.45),(.36,.52),(.55,.41),(.75,.21),(.9,.12),(1,.09)],[(0,.16),(.025,.27),(.08,.39),(.2,.48),(.36,.50),(.55,.37),(.75,.18),(.9,.08),(1,.035)],sk,(.150,-.075,-.150),mo,70,40,x0=2.62,snout=.50)
    # the lower jaw sits well behind the snout
    back=lambda v:np.stack([h[0]+(v[:,0]-h[0])*.60,v[:,1]*.90,v[:,2]],-1); tl=teeth(b,24,.050,tm,True,0,.93,.18)
    for o in ob+[tl]:
        k=attr(o,'K')[:,0]; low=(k>.05)[:,None]; up=(o.name.startswith('Teeth')); move(o,lambda q:np.where(low,back(q),np.where(up,back(q)+[0,0,.004],q)))
    ob+=[tl,fin(b,.40,.51,[(0,.02),(.35,.27),(.75,.22),(1,.05)],sk,1,.8,0,.03),fin(b,.69,.78,[(0,.02),(.35,.19),(.75,.15),(1,.04)],sk,1,.9,0,.024),fin(b,.60,.69,[(0,.02),(.4,.22),(.8,.16),(1,.04)],sk,0,.9,0,.026)]
    for s in(1,-1):
        u=np.linspace(0,1,20); base=np.stack([1.04-.46*u,0*u+s*.42,-.27-.03*u],-1); p=np.sin(np.pi*np.clip(u*.86+.11,0,1))**.55; ob.append(sheet('Pec',base,base+np.stack([-.40*p-.14*u,s*.82*p,-.36*p],-1),sk,10,.038,.15,1)); ob.append(ball('Eye',(1.96,s*.372,.110),.078,(.16,s,.12),eye('SEye','#a9bdb8','#d2ddd4',.0,.40,'#14181a',.34),3,seg=22,rings=14,cut=.7))
        g=np.linspace(0,1,16); K=np.zeros((16,4)); K[:,2]=g*.8; ob.append(tube('Parasite',np.stack([1.975-.36*g**1.2,s*(.449+.045*g),.118-.15*g**1.4],-1),.013*np.interp(g,[0,.2,.7,1],[.5,.7,1.1,.4]),6,simple('Copepod','#e0cfa6',.4),K))
    def lobe(lead,trail,n=20): q=np.linspace(0,1,4); u=np.linspace(0,1,n); f=lambda P:np.stack([curve(np.stack([q,np.array(P)[:,0]],-1))(u),0*u,curve(np.stack([q,np.array(P)[:,1]],-1))(u)],-1); ob.append(sheet('Tail',f(lead),f(trail),sk,9,.030,.12,0))
    lobe([(-2.60,.09),(-3.02,.42),(-3.42,.80),(-3.74,1.04)],[(-2.86,-.03),(-3.26,.14),(-3.58,.55),(-3.84,1.01)]); lobe([(-2.60,-.08),(-2.90,-.36),(-3.12,-.62),(-3.24,-.76)],[(-2.86,.02),(-3.20,-.02),(-3.32,-.36),(-3.31,-.75)])
    finish(ob,'sleeper_shark','creatures',2048,h,((.62,-1,.02),(1,-.62,-.10)))
def grenadier():
    sk=silver('Rattail','#3a3442','#7a7284','#94909c',.28,((.10,.02,18),),.35,'#8fc8ff',46,(.2,.5)); f=membrane('Fin','#3c3444','#6e6478'); mo=simple('Mouth','#5a2838')
    ob,h,b=fishbody('b',1.9,[(0,.025),(.03,.09),(.09,.145),(.2,.165),(.4,.085),(.7,.032),(1,.006)],[(0,.03),(.03,.10),(.09,.155),(.2,.17),(.4,.085),(.7,.030),(1,.005)],[(0,.03),(.03,.075),(.09,.11),(.2,.11),(.4,.05),(.7,.018),(1,.004)],sk,(.085,-.030,-.065),mo,56,26,x0=.75,snout=.35)
    ob+=[fin(b,.20,.27,[(0,.02),(.3,.20),(1,.04)],f,1,.6,5),fin(b,.30,.97,[(0,.01),(.3,.035),(1,.01)],f,1,.5,30,.003,50),fin(b,.27,.97,[(0,.02),(.2,.07),(1,.01)],f,0,.6,34,.003,50)]+pecs(b,.19,.1,.20,f,.6)+eyes(b,.060,.36,.041,eye('GEye','#0e2030','#3f6f8c',.29,.40,'#1a1622',.18),.52); g=np.linspace(0,1,8); K=np.zeros((8,4)); K[:,0]=1; K[:,2]=g; ob.append(tube('Barbel',np.stack([.66-.03*g,0*g,-.10-.12*g],-1),.007*(1-.6*g),5,f,K)); finish(ob,'grenadier','creatures',1024,h)
def fangtooth():
    m=Mat('Fang'); n=m.noise(4,6,.62,warp=.6); w=m.cells(30); c=m.mix('#120c0c','#4a3028',n.step(.32,.7)); c=m.mix(c,'#7a5040',w.step(.30,.08)*.35); m.col=c; m.rough=.32+n*.25; m.bump=w*.5+n*.6; m.depth=.028; sk=m.done(); mo=simple('Mouth','#5e1c28'); tm=simple('Teeth','#dfe2d4',.12); f=membrane('Fin','#1c1210','#5e4034')
    ob,h,b=fishbody('b',1.0,[(0,.088),(.03,.15),(.12,.225),(.26,.265),(.45,.22),(.7,.11),(.9,.055),(1,.05)],[(0,-.060),(.02,.05),(.06,.165),(.13,.245),(.28,.28),(.48,.22),(.7,.11),(.9,.055),(1,.05)],[(0,.035),(.02,.088),(.06,.130),(.15,.155),(.3,.15),(.5,.10),(.75,.05),(1,.012)],sk,(.26,.075,-.115),mo,48,32,x0=.5)
    ob+=[teeth(b,6,.080,tm,True,1,.95,.12),teeth({**b,'W':lambda q:b['W'](q)*.88},9,.045,tm,True,0,.95,.15),fin(b,.42,.66,[(0,.02),(.3,.15),(1,.04)],f,1,.7,8),fin(b,.62,.76,[(0,.02),(.4,.10),(1,.03)],f,0,.7,5),tail(b,.22,.19,f,.45,9)]+pecs(b,.36,.05,.18,f,.7,.0,.06)+eyes(b,.13,.58,.034,eye('FEye','#0a1618','#4e8c88',.26,.36,'#0c0808',.4),.45); finish(ob,'fangtooth','creatures',1024,h,((.5,-1,.1),(1,-.5,.1)))
def tripod_fish():
    sk=silver('Tripod','#4e4438','#a8987c','#c8bca0',.32,((.10,.02,1),),.0,'#ffffff',50,(.9,.91)); f=membrane('Fin','#6e6250','#c8b894'); mo=simple('Mouth','#5a2c30'); ray=simple('Ray','#c4b490',.35)
    ob,h,b=fishbody('b',1.5,[(0,.02),(.05,.065),(.15,.095),(.4,.10),(.7,.065),(.92,.04),(1,.04)],[(0,.03),(.05,.07),(.15,.095),(.4,.10),(.7,.065),(.92,.04),(1,.04)],[(0,.03),(.05,.06),(.15,.075),(.4,.07),(.7,.04),(1,.012)],sk,(.12,.0,-.035),mo,44,24,x0=.7,snout=0)
    ob+=[fin(b,.40,.52,[(0,.02),(.3,.20),(1,.05)],f,1,.5,7),fin(b,.62,.72,[(0,.02),(.4,.10),(1,.03)],f,0,.5,5),tail(b,.24,.18,f,.55,8)]+eyes(b,.055,.55,.016,eye('TEye','#101010','#8a8a70',.3,.4,'#2a241c',.1),.3)
    def rod(P,r): P=np.array(P,float); g=np.linspace(0,1,24); q=np.linspace(0,1,len(P)); C=np.stack([curve(np.stack([q,P[:,k]],-1))(g) for k in range(3)],-1); ob.append(tube('Rod',C,r*(1-.55*g),6,ray))
    for s in(1,-1):
        rod([(.22,s*.05,-.09),(.27,s*.24,-.46),(.30,s*.40,-1.02)],.016)
        for i in range(9): g=np.linspace(0,1,14); a=-.35+.17*i; K=np.zeros((14,4)); K[:,2]=g*.9; K[:,1]=g*.3; ob.append(tube('Feeler',np.stack([.40+.10*g+.55*g*np.cos(a)*.4,s*(.07+.42*g*np.cos(a*.6)),.05+.62*g*np.sin(a+.75)],-1),.007*(1-.6*g),4,ray,K))
    rod([(-.76,0,-.03),(-.92,0,-.45),(-1.02,0,-1.02)],.017); finish(ob,'tripod_fish','creatures',1024,h,((.5,-1,.15),(1,-.5,.05)))
def phantom_jelly():
    m=Mat('Phantom'); rad=(m.y*m.y+m.z*m.z)**.5; n=m.noise(3,5,.6,warp=.5); c=m.mix('#2c0410','#8e1428',(rad*.95+(n-.5)*.4).step(.1,.95)); vein=(m.v*24.).sin().abs().step(.20,.02); m.col=m.mix(c,'#ff5a5a',vein*.35*rad.step(.2,.9)); m.rough=.14; m.bump=n*.6+vein*.3; m.depth=.02; m.glow=rad.step(.90,1.02)*.30; sk=m.done(); r=Mat('Ribbon'); q=r.noise(3,5,.6,vec=r.vec(r.u*9,r.v*2,0)); r.col=r.mix(r.mix('#3a0614','#a81c30',q),'#ff8a7a',(r.v-.5).abs().step(.36,.5)*.55); r.rough=.18; r.bump=q; r.depth=.02; r.glow=(r.v-.5).abs().step(.40,.5)*.30; r=r.done()
    na=128; th=np.arange(na)/na*TAU; g=np.linspace(0,1,30); lob=np.cos(th*16)*.5+.5; R=(np.sin(g*np.pi*.5)**.72)[:,None]*(1+.045*lob*ss(.8,1,g)[:,None]); X=(.62*np.cos(g*np.pi*.5)**.85-.06*ss(.85,1,g))[:,None]-.04*lob*ss(.85,1,g)[:,None]; A=np.stack([X,R*np.cos(th),R*np.sin(th)],-1); Bk=np.stack([X*.72-.05,R*.95*np.cos(th),R*.95*np.sin(th)],-1); P=np.concatenate([A,Bk[::-1]]); M=np.zeros(P.shape[:2]+(4,)); M[...,0]=np.concatenate([g,g[::-1]])[:,None]**2*.16; M[...,1]=th/TAU; M[...,2]=.5; Bb=np.zeros_like(M); Bb[...,0]=np.concatenate([g,g[::-1]])[:,None]; Bb[...,1]=th/TAU; ob=[grid('Bell',P,sk,None,M,Bb,True)]
    for i in range(4):
        a=(i+.5)/4*TAU; rad=np.array([0,np.cos(a),np.sin(a)]); tan=np.array([0,-np.sin(a),np.cos(a)]); g=np.linspace(0,1,90); w=np.linspace(-1,1,11); L=9.2-.8*(i%2); C=np.stack([.12-L*g,0*g,0*g],-1)+rad*(.26+.55*np.sin(g*2.6+i*.5)*g+.10*np.sin(g*13+i))[:,None]+tan*(.42*np.sin(g*4.2+i*1.9)*g)[:,None]; tw=.9*np.sin(g*3.1+i)+i; W=np.interp(g,[0,.05,.3,.8,1],[.12,.26,.36,.24,.03]); d=tan*np.cos(tw)[:,None]+rad*np.sin(tw)[:,None]; e=rad*np.cos(tw)[:,None]-tan*np.sin(tw)[:,None]; P=C[:,None]+d[:,None]*(W[:,None]*w[None])[...,None]+e[:,None]*(.13*W[:,None]*np.sin(g[:,None]*64+w[None]*2)*np.abs(w[None])**1.6)[...,None]; M=np.zeros((90,11,4)); M[...,0]=.12+.88*g[:,None]; M[...,1]=i/4+.125; M[...,2]=.5; Bb=np.zeros((90,11,4)); Bb[...,0]=g[:,None]; Bb[...,1]=w*.5+.5; ob.append(grid('Ribbon',P,r,None,M,Bb))
    finish(ob,'phantom_jelly','creatures',1024,(0,0),((.35,-1,.2),(-.2,-1,-.1)))
def bigfin_squid():
    sk=softskin('Bigfin','#5a1820','#a8483c','#e8a088',2.2,.2,dep=.015); arm=Mat('Filament'); arm.col=arm.mix('#c8685a','#f4c8b4',arm.u); arm.rough=.25; arm.glow=arm.u.step(.35,1.)*.16; arm=arm.done(); finm=membrane('BFin','#8a3038','#f0b0a0'); t=np.linspace(0,1,30); R=curve([(0,.01),(.08,.075),(.35,.135),(.7,.135),(.88,.10),(1,.085)])(t); ob=[loft('Mantle',t,-1.15+1.2*t,R,R,R,0*t,24,1,sk)]; t2=np.linspace(0,1,12); R2=np.interp(t2,[0,.4,.8,1],[.085,.12,.10,.05]); ob.append(loft('Head',t2,.02+.30*t2,R2,R2,R2,0*t2,22,1,sk))
    for s in(1,-1):
        u=np.linspace(0,1,26); base=np.stack([-1.12+.88*u,0*u+s*.03,.05+0*u],-1); w=.72*np.sin(np.pi*np.clip(u*.94+.03,0,1))**.62; o=sheet('Fin',base,base+np.stack([-.10*w+.0*u,s*w,.16*w],-1),finm,12,.012,1.1,1); ob.append(o); ob.append(ball('Eye',(.17,s*.105,.02),.052,(.1,s,.05),eye('BfEye','#14303c','#8fd0d8',.25,.42,'#5a1820',.3),3,seg=18,rings=12,cut=.72))
    for i in range(10):
        a=(i+.5)/10*TAU; rad=np.array([0,np.cos(a),np.sin(a)]); g=np.linspace(0,1,70); out_=.95+.18*np.sin(i*2.3); L=7.6+1.1*np.sin(i*1.7); e=.17; r_=np.where(g<e,.05+out_*np.sin(g/e*np.pi/2)**.9,.05+out_*(1+.05*np.sin((g-e)*9+i))); x_=.28+np.where(g<e,.24*np.sin(g/e*np.pi*.5)**3,.24+L*(g-e)/(1-e)); C=np.stack([x_,0*g,0*g],-1)+rad*r_[:,None]; C[:,1]+=.12*np.sin(g*7+i)*g; C[:,2]+=.12*np.cos(g*6+i*2)*g; M=np.stack([g,0*g+(i+.5)/10,0*g+.5,0*g],-1); ob.append(tube('Arm',C,.024*np.interp(g,[0,e,.4,1],[1.4,1.0,.55,.22]),6,arm,None,M,1))
    finish(ob,'bigfin_squid','creatures',1024,(0,0),((.1,-1,.2),(-.45,-1,.25)))
def sea_cucumber():
    g_=Mat('Jelly'); n=g_.noise(3,5,.6,warp=.5); g_.col=g_.mix(g_.mix('#7a0c22','#d8344a',n.step(.3,.7)),'#ff9a90',g_.cells(16).step(.12,.05)*.6); g_.rough=.10; g_.bump=g_.noise(9,4); g_.depth=.012; g_.glow=g_.cells(16).step(.10,.04)*.35; sk=g_.done(); gut=simple('Gut','#4a2410',.35); gold=simple('Gold','#e8a040',.3,.12)
    t=np.linspace(0,1,40); R=curve([(0,.03),(.06,.20),(.25,.34),(.55,.38),(.8,.30),(.93,.20),(1,.12)])(t); x=-.85+1.45*t; ob=[solid(loft('Body',t,x,R,R*.92,R,.0*t,40,1,sk),.25)]; q=np.linspace(0,1,80); ob.append(solid(tube('Gut',np.stack([.48-1.05*np.sin(q*np.pi*.5)**1.2+.55*ss(.55,1,q),.12*np.sin(q*9),.05+.13*np.cos(q*8.5)],-1),.062*(1+.18*np.sin(q*40))*np.sin(np.pi*np.clip(q*.94+.03,0,1))**.3,10,gut)))
    for s in(1,-1): q=np.linspace(0,1,20); ob.append(solid(tube('Gonad',np.stack([.2-.5*q,s*(.12+.06*np.sin(q*5)),.12+.05*np.sin(q*8)],-1),.028*(1+.4*np.sin(q*30)),7,gold)))
    v=web(12,.72,1.05,sk,.44,.17,.95,per=8,scal=.42,thick=.012,seg=14); ob.append(solid(v,.35))
    for i in range(20): a=i/20*TAU; q=np.linspace(0,1,8); d=np.array([0,np.cos(a),np.sin(a)]); M=np.stack([.1+.25*q,0*q+a/TAU,0*q+.5,0*q],-1); ob.append(solid(tube('Mouth',np.array([.58,0,0])+d*(.05+.10*np.sin(q*2.4))[:,None]+np.stack([.16*q,0*q,0*q],-1),.022*(1-.4*q),6,gold,None,M),.9))
    for i in range(14): q=.12+.7*i/14; [ob.append(solid(ball('Foot',(-.85+1.45*q,s*np.interp(q,t,R)*.62,-np.interp(q,t,R)*.72),.035,(0,s*.5,-1),sk,4,None,8,6,squash=1.8),.7)) for s in(1,-1)]
    finish(ob,'sea_cucumber','creatures',1024,(0,0),((.6,-1,.2),(1,-.4,.1)))
def glass_squid():
    g_=Mat('Glass'); d=g_.cells(13).step(.13,.09); g_.col=g_.mix(g_.mix('#7fb8c8','#d8f4ff',g_.noise(3)),'#b8402c',d); g_.rough=.06; g_.bump=g_.noise(6,4); g_.depth=.01; sk=g_.done(); liver=simple('Liver','#e08a34',.25,.25); arm=softskin('GArm','#8a3a34','#d8887a','#ffd8c8',3,.2,dep=.008); f=membrane('GFin','#a0c8d4','#e8fcff')
    t=np.linspace(0,1,40); R=curve([(0,.015),(.05,.07),(.2,.21),(.5,.33),(.78,.31),(.93,.20),(1,.14)])(t); x=-1.2+1.3*t; ob=[solid(loft('Mantle',t,x,R,R,R,0*t,40,1,sk),.06)]; q=np.linspace(0,1,24); ob.append(solid(loft('Liver',q,-.62+.62*q,*(3*[.012+.062*np.sin(np.pi*np.clip(q*.96+.02,0,1))]),.02+0*q,14,1,liver))); ob.append(solid(tube('Pen',np.stack([-1.18+1.25*q,0*q,.0+np.interp(q,[0,.2,.5,.8,1],[0,.18,.31,.29,.14])],-1),.010,5,liver),.6))
    for s in(1,-1): q=np.linspace(0,1,18); ob.append(solid(tube('Gill',np.stack([-.45+.38*q,s*(.13+.05*np.sin(q*4)),-.05+0*q],-1),.030*np.sin(np.pi*np.clip(q*.9+.05,0,1)),8,arm),.7))
    q=np.linspace(0,1,10); ob.append(solid(loft('Head',q,.06+.20*q,*(3*[np.interp(q,[0,.5,1],[.10,.125,.09])]),0*q,20,1,arm),.75))
    for s in(1,-1):
        ob.append(solid(ball('Eye',(.17,s*.165,.02),.095,(.25,s,.05),eye('GsEye','#3a2410','#e0b060',.25,.44,'#2a3a40',.35),3,seg=24,rings=16,cut=.74))); u=np.linspace(0,1,14); base=np.stack([-1.19+.12*u,0*u+s*.02,0*u],-1); w=.20*np.sin(np.pi*np.clip(u*.9+.05,0,1))**.6; ob.append(solid(sheet('Fin',base,base+np.stack([-.10+0*u,s*w,.02+0*u],-1),f,7,.007,1.2,1),.5))
    for i in range(8): 
        for o in softarm(i,8,.55 if i%4 else .75,.62,.028,arm,.22,.07,seg=16): ob.append(solid(o,.9))
    for s in(1,-1): g=np.linspace(0,1,30); M=np.stack([g,0*g+(.0 if s>0 else .5),0*g+1.,0*g],-1); ob.append(solid(tube('Tent',np.stack([.24+1.35*g,s*(.06+.22*np.sin(g*2.4)),-.02-.10*np.sin(g*3)],-1),.013*np.interp(g,[0,.8,.92,1],[1,.8,1.9,.5]),6,arm,None,M),.9))
    finish(ob,'glass_squid','creatures',1024,(0,0),((.35,-1,.25),(1,-.7,.1)))
def yeti_crab():
    m=Mat('Shell'); n=m.noise(5,5,.6); m.col=m.mix('#c8b49a','#fff4e0',n.step(.3,.7)); m.rough=.38; m.bump=m.cells(22)*.4+n*.5; m.depth=.014; sk=m.done(); hair=Mat('Setae'); hair.col=hair.mix('#a08a5c','#fff0c4',hair.u); hair.rough=.6; hair=hair.done(); rng=np.random.default_rng(6); t=np.linspace(0,1,22); ob=[loft('Carapace',t,-.42+.92*t,np.interp(t,[0,.2,.6,.9,1],[.07,.17,.17,.09,.03]),np.interp(t,[0,.2,.8,1],[.04,.08,.07,.02]),np.interp(t,[0,.15,.5,.85,1],[.14,.27,.28,.14,.03]),0*t,26,.85,sk),loft('Abdomen',t,-.40-.26*t,.10*(1-t*.6),.05+0*t,.20*(1-t*.55),-.02-.04*t,20,.9,sk)]
    def limb(P,r,hairs,taper=.5):
        P=np.array(P,float); g=np.linspace(0,1,26); q=np.linspace(0,1,len(P)); C=np.stack([np.interp(g,q,P[:,k]) for k in range(3)],-1); C[1:-1]=(C[:-2]+C[1:-1]*2+C[2:])/4; K=np.zeros((26,4)); K[:,2]=g*.35; rr=r*(1-taper*g)*(1+.22*np.abs(np.sin(g*np.pi*(len(P)-1)))**8); ob.append(tube('Limb',C,rr,9,sk,K))
        for i in range(hairs): u=rng.uniform(.12,.96); p=np.array([np.interp(u,g,C[:,k]) for k in range(3)]); d=rng.normal(0,1,3); d[2]-=.5; d/=np.linalg.norm(d); l=rng.uniform(.10,.19); f=np.linspace(0,1,5); Kh=np.zeros((5,4)); Kh[:,2]=u*.35+f*.5; ob.append(tube('Hair',p+d*np.interp(u,g,rr)*.7+(d*l*f[:,None])+np.stack([0*f,0*f,-.05*f**2],-1),.0062*(1-.6*f),3,hair,Kh,caps=False))
        return C
    for s in(1,-1):
        C=limb([(.30,s*.17,.0),(.52,s*.40,.10),(.98,s*.46,.02),(1.30,s*.26,-.04)],.068,150,.15); e=C[-1]
        for k in(1,-1): g=np.linspace(0,1,12); ob.append(tube('Claw',e+np.stack([.34*g,s*(-.05*g),k*(.052*np.sin(np.pi*np.clip(g*.85+.15,0,1)))],-1),.050*(1-.75*g),8,sk))
        for i in range(3): x=.16-.17*i; limb([(x,s*.24,-.02),(x+.05-.08*i,s*.52,.15),(x+.04-.14*i,s*.76,.0),(x-.02-.18*i,s*.88,-.24)],.040,38,.62)
        g=np.linspace(0,1,14); K=np.zeros((14,4)); K[:,2]=g; ob.append(tube('Antenna',np.stack([.46+.36*g,s*(.06+.30*g),.05+.12*np.sin(g*2.5)],-1),.008*(1-.6*g),5,sk,K))
    finish(ob,'yeti_crab','creatures',1024,(0,0),((.7,-1,.55),(1,-.25,.45)))

# ------------------------------------------------------------------ things people left, and what grows below
def brass(n,a='#3a2a14',b='#c89a4a'): m=Mat(n); q=m.noise(2.2,6,.62,warp=.4); m.col=m.mix(m.mix(a,b,q.step(.38,.66)),'#3e7a6a',m.noise(1.5,5,.6).step(.54,.70)*.75); m.rough=.34+q*.35; m.bump=q*.6+m.noise(12,4)*.3; m.depth=.03; return m.done()
def ring(C,R,r,mat,n=48,axis=2): a=np.linspace(0,TAU,n); P=np.zeros((n,3)); k=[i for i in range(3) if i!=axis]; P[:,k[0]]=np.cos(a)*R; P[:,k[1]]=np.sin(a)*R; return tube('Ring',np.array(C)+P,r,9,mat,caps=False)
def diving_bell():
    """The Rose's own bell: open below, air still caught inside, three thick windows and one lamp."""
    br=brass('Brass'); ir=brass('Iron','#16181a','#5a4c40'); gl=simple('Lit','#ffca78',.2,1.); ob=[]; z=np.array([-1.5,-1.3,-.4,.6,1.2,1.65,1.95,2.1]); r=np.array([1.62,1.55,1.48,1.36,1.18,.84,.42,.06]); f=curve(np.stack([z,r],-1)); zz=np.linspace(-1.5,2.1,40); a=np.arange(56)/56*TAU; A=np.stack([f(zz)[:,None]*np.cos(a),f(zz)[:,None]*np.sin(a),np.broadcast_to(zz[:,None],(40,56))],-1); In=np.stack([(f(zz)[:,None]-.10).clip(.02)*np.cos(a),(f(zz)[:,None]-.10).clip(.02)*np.sin(a),np.broadcast_to(zz[:,None]-.06,(40,56))],-1); ob.append(grid('Bell',np.concatenate([A,In[::-1]]),br,None,None,None,True))
    for q in(-1.42,-.35,.72): ob.append(ring((0,0,q),float(f(q))+.03,.075,ir))
    for i in range(24): 
        for q in(-1.42,-.35,.72): w=i/24*TAU; ob.append(ball('Rivet',((f(q)+.10)*np.cos(w),(f(q)+.10)*np.sin(w),q),.040,(np.cos(w),np.sin(w),0),ir,0,None,8,5))
    for i in range(3): w=i/3*TAU+.5; n=np.array([np.cos(w),np.sin(w),.10]); c=n*float(f(.2))+np.array([0,0,.1]); u=np.array([-np.sin(w),np.cos(w),0]); v=np.cross(n,u); b=np.linspace(0,TAU,28); ob.append(tube('Port',c+.36*(np.cos(b)[:,None]*u+np.sin(b)[:,None]*v)+n*.02,.075,8,ir,caps=False)); ob.append(ball('Pane',c-n*.02,.33,n,gl,0,None,22,8,squash=.22))
    ob.append(ring((0,0,2.30),.24,.06,ir,28,1)); q=np.linspace(0,1,60); ob.append(tube('Chain',np.stack([.10*np.sin(q*60),.10*np.cos(q*60),2.5+7*q],-1),.055,6,ir)); ob.append(ring((0,0,-1.95),1.35,.085,ir)); 
    for i in range(6): w=i/6*TAU; ob.append(tube('Strut',np.stack([1.45*np.cos(w)*np.linspace(1,.93,6),1.45*np.sin(w)*np.linspace(1,.93,6),np.linspace(-1.45,-1.95,6)],-1),.05,7,ir))
    ob.append(ball('Lamp',(0,0,.55),.26,(0,0,1),gl,0,None,18,12)); finish(ob,'diving_bell','props',1024,views=((-.5,-1,.1),(.8,-.8,-.35)))
def log_tube():
    """A page of the captain's log, sealed in brass and glass."""
    br=brass('Brass'); wax=simple('Wax','#8a1a1a',.35); pa=Mat('Page'); ink=(pa.u*46.).sin().step(.35,.75)*pa.noise(9,3,vec=pa.vec(pa.x*2.4,pa.y*30,pa.z*30)).step(.40,.52)*pa.u.step(.06,.10)*pa.u.step(.95,.90); pa.col=pa.mix(pa.mix('#e8c78a','#fff0cc',pa.noise(3)),'#4a2c18',ink*.85); pa.rough=.22; pa.glow=(1-ink)*.55; pa=pa.done()
    cap=lambda x0,x1,r:(np.array([x0,x0,x0+.012,x0+.035,x0+.05,x1-.05,x1-.035,x1-.012,x1,x1]),np.array([.004,r-.045,r-.02,r-.004,r,r,r-.004,r-.02,r-.045,.10])); ob=[]
    for x0,x1 in((-.55,-.32),(.32,.55)): x,r=cap(x0,x1,.172); ob.append(loft('Cap',np.linspace(0,1,10),x,r,r,r,0*x,36,1,br)); [ob.append(ring((q,0,0),.172,.013,br,36,0)) for q in(x0+.07,x1-.07)]
    t=np.linspace(0,1,20); r=.128+0*t; ob.append(loft('Page',t,-.335+.67*t,r,r,r,0*t,28,1,pa))
    for i in range(4): a=i/4*TAU+.4; q=np.linspace(0,1,6); ob.append(tube('Bar',np.stack([-.34+.68*q,.146*np.cos(a)+0*q,.146*np.sin(a)+0*q],-1),.013,8,br))
    ob.append(ring((-.615,0,0),.07,.018,br,24,1)); ob.append(ball('Seal',(0,0,.138),.052,(0,0,1),wax,0,None,16,8,squash=.38)); finish(ob,'log_tube','props',512,views=((-.4,-1,.4),(.8,-.8,.3)))
def sea_lily():
    m=Mat('Lily'); b=((m.u*42.).sin()*.5+.5); m.col=m.mix(m.mix('#8a5a2c','#ffd890',b),'#ff9a6a',m.z.step(2.,3.4)); m.rough=.45; m.bump=b; m.depth=.012; m.glow=m.z.step(1.9,3.2)*.16; k=m.done(); q=np.linspace(0,1,40); C=np.stack([.35*np.sin(q*2.),.12*np.sin(q*3.),2.5*q-.15],-1); ob=[tube('Stalk',C,.040*np.interp(q,[0,.1,1],[1.6,1,.75]),7,k)]; top=C[-1]
    for i in range(12):
        a=i/12*TAU; g=np.linspace(0,1,16); d=np.array([np.cos(a),np.sin(a),0]); P=top+d*(.10+.62*np.sin(g*1.9))[:,None]+np.stack([0*g,0*g,.75*g-.10*g**3],-1); ob.append(tube('Arm',P,.024*(1-.7*g),5,k)); T=np.gradient(P,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); s_=np.cross(d,[0,0,1.])
        for j in range(2,16): 
            for s in(1,-1): f=np.linspace(0,1,3)[:,None]; ob.append(tube('Pinnule',P[j]+(s_*s*.17+T[j]*.09)*f*(1.1-.6*g[j]),.007,3,k,caps=False))
    from env import sway; o=join(ob,'sea_lily'); sway(o,.8); finish([o],'sea_lily','props',512,views=((-.5,-1,.25),(.8,-.8,.35)))
def flower_basket():
    """Euplectella, grown past any size on record: a lattice of glass that carries light along its fibres. The oldest lantern in the sea."""
    m=Mat('Glass'); z=m.z; m.col=m.mix(m.mix('#d9f2ff','#fff6e0',m.noise(2.)),'#ffb45a',z.step(4.6,.4)*.75); m.rough=.12; m.glow=z.step(6.2,.2)*.55+m.noise(3,2).step(.55,.68)*.18; k=m.done(); H=6.4; R=lambda q:np.interp(q,[0,.05,.25,.6,.92,1],[.34,.46,.92,1.22,1.12,1.34]); lean=lambda q:.55*q**2; ob=[]; n=22; q=np.linspace(0,1,26)
    P=lambda a,q:np.stack([R(q)*np.cos(a)+lean(q),R(q)*np.sin(a),H*q],-1)
    for i in range(n):
        a=i/n*TAU; ob.append(tube('Up',P(a+0*q,q),.030,4,k,caps=False))
        for s in(1,-1): ob.append(tube('Slant',P(a+s*q*3.6,q),.021,3,k,caps=False))
    for j in range(27): u=(j+.5)/27; a=np.linspace(0,TAU,31); ob.append(tube('Hoop',P(a,u+0*a),.026,3,k,caps=False))
    for i in range(7): g=np.linspace(.12,.97,24); a=i/7*TAU+g*4.2; C=P(a,g); C[:,0]=lean(g)+(C[:,0]-lean(g))*1.05; C[:,1]*=1.05; ob.append(tube('Ridge',C,.055+.02*np.sin(g*40),5,k))
    a=np.linspace(0,TAU,61); ob.append(tube('Lip',np.stack([1.36*np.cos(a)+lean(1),1.36*np.sin(a),H+.10*np.sin(a*9)],-1),.075,6,k,caps=False)); rng=np.random.default_rng(3)
    for i in range(70): a=rng.uniform(0,TAU); g=np.linspace(0,1,7); r=.30; ob.append(tube('Root',np.stack([(r+.55*g**1.4*rng.uniform(.6,1.4))*np.cos(a+g*.6),(r+.55*g**1.4)*np.sin(a+g*.6),.25-.55*g],-1),.016*(1-.5*g),3,k,caps=False))
    heart=simple('Heart','#ffc070',.3,1.); q=np.linspace(0,1,20); ob.append(tube('Heart',np.stack([lean(q)*.8+.05*np.sin(q*9),.05*np.cos(q*7),.4+4.6*q],-1),.13*np.sin(np.pi*np.clip(q*.92+.06,0,1))+.01,9,heart)); finish(ob,'flower_basket','props',1024,views=((-.5,-1,.12),(.7,-.8,.5)))
if __name__=='__main__': run(dict(sleeper_shark=sleeper_shark,grenadier=grenadier,fangtooth=fangtooth,tripod_fish=tripod_fish,phantom_jelly=phantom_jelly,bigfin_squid=bigfin_squid,sea_cucumber=sea_cucumber,glass_squid=glass_squid,yeti_crab=yeti_crab,diving_bell=diving_bell,log_tube=log_tube,sea_lily=sea_lily,flower_basket=flower_basket))
