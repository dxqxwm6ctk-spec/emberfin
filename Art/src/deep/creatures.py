"""The Deep's discoverable life, except the squid."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *

# ------------------------------------------------------------------ bony fish share one body plan
def fishbody(name,L,top,bot,wid,skin,mouth,jawmat,nr=44,sides=30,mid=None,pw=1.,gape=.0,x0=.5,snout=None):
    """Head opens along a mouth line: upper shell, lower jaw, inner mouth. Returns parts, hinge and samplers."""
    T,B,W=curve(top),curve(bot),curve(wid); md=curve(mid) if mid else (lambda q:0*np.asarray(q,float)); tm,m0,m1=mouth; t=np.concatenate([np.linspace(0,1,12)**1.6*tm,tm+(1-tm)*np.linspace(0,1,nr-11)[1:]]); X=lambda q:x0-L*np.asarray(q,float); ml=lambda q:np.where(q<tm,m0+(m1-m0)*q/tm,m1*np.clip(1-(q-tm)/tm,0,1)); hinge=(float(X(tm)),float(md(tm)+m1)); ob=[]
    for up in(1,0):
        a=np.linspace(0,np.pi,sides//2+1); c,s=np.cos(a),np.sin(a); w=W(t)[:,None]; line=(md(t)+ml(t))[:,None]; h=((T(t)+md(t))[:,None]-line) if up else (line-(md(t)-B(t))[:,None]); h=np.maximum(h,.0005); y=w*np.sign(c)*np.abs(c)**pw; z=line+(1 if up else -1)*h*s**pw
        P=np.stack([np.broadcast_to(X(t)[:,None],y.shape),y,z],-1); K=np.zeros(P.shape[:2]+(4,)); K[...,0]=0 if up else ss(tm*1.35,tm*.8,t)[:,None]; Bb=np.zeros_like(K); Bb[...,0]=t[:,None]; Bb[...,1]=(z-(md(t)-B(t))[:,None])/((T(t)+B(t))[:,None]+1e-6)
        o=grid('Upper' if up else 'Lower',P if up else P[:,::-1],skin,K if up else K[:,::-1],None,Bb if up else Bb[:,::-1]); ob.append(o)
        n=12; f=np.linspace(-1,1,9); w2=w[:n]*.96; P2=np.stack([np.broadcast_to(X(t[:n])[:,None],(n,9)),w2*f,line[:n]+(1 if up else -1)*h[:n]*.72*np.cos(f*np.pi/2)**.7],-1); K2=np.zeros((n,9,4)); K2[...,0]=K[:n,:1,0]; ob.append(grid('Mouth',P2[:,::-1] if up else P2,jawmat,K2))
    if snout is not None:
        # a closed nose: the tip gets a rounded cap, and skin runs under it back to where the lips begin
        P=[]; t0=t[:1]; c=np.array([float(X(0)),0,float(md(0)+ml(0))]); hu=float(T(0)-ml(0)); hl=float(ml(0)+B(0)); w0=float(W(0)); a=np.arange(sides)/sides*TAU
        rise=max(float(W(.012)-W(0))/(.012*L),.35); long=.5*w0/rise
        for r in(1,.93,.82,.66,.45,.22): P.append(c+np.stack([0*a+long*(1-r*r),w0*r*np.sign(np.cos(a))*np.abs(np.cos(a))**1.,r*np.where(np.sin(a)>0,hu*np.abs(np.sin(a))**pw,-hl*np.abs(np.sin(a))**pw)],-1))
        P=np.array(P); K=np.zeros(P.shape[:2]+(4,)); Bb=np.zeros_like(K); Bb[...,1]=np.sin(a)*.5+.5; ob.append(grid('Nose',P,skin,K,None,Bb,True,True))
        if snout>0: q=np.linspace(0,tm*snout,12); f=np.linspace(-1,1,15); z=(md(q)+ml(q))[:,None]; hh=np.maximum((md(q)+ml(q))-(md(q)-B(q)),.002)[:,None]; P=np.stack([np.broadcast_to(X(q)[:,None],(12,15)),W(q)[:,None]*f,z-hh*.85*np.sqrt(np.clip(1-f**2,0,1))*np.linspace(1,.55,12)[:,None]],-1); K=np.zeros((12,15,4)); Bb=np.zeros((12,15,4)); Bb[...,0]=q[:,None]; ob.append(grid('Snout',P[:,::-1],skin,K,None,Bb))
    return ob,hinge,dict(X=X,T=T,B=B,W=W,md=md,ml=ml,tm=tm)
def teeth(b,n,h,mat,both=True,fang=0,inset=.93,r=.17):
    V=[];F=[];K=[]
    for up in((1,0) if both else (0,)):
        for i in range(n):
            q=b['tm']*(.03+.90*(i+.5*(1-up))/n); hh=h*(1-.5*i/n)*(1.9 if fang and i==1-up else 1)*(.75+.5*((i*7)%5)/5); x=float(b['X'](q)); y=float(b['W'](q))*inset; z=float(b['md'](q)+b['ml'](q)); d=-1 if up else 1
            for s in(1,-1):
                o=len(V); a=np.arange(5)/5*TAU
                for g,k in((-.04,1),(.5,.66)): V+= [[x+np.cos(w)*hh*r*k-hh*.12*g,s*y+np.sin(w)*hh*r*k,z+d*hh*g] for w in a]
                V.append([x-hh*.25,s*y*.97,z+d*hh]); K+=[[0 if up else 1,0,0,0]]*11; F+=[[o+w,o+(w+1)%5,o+5+(w+1)%5,o+5+w] for w in range(5)]+[[o+5+w,o+5+(w+1)%5,o+10] for w in range(5)]
    return mesh('Teeth',V,F,mat,K)
def simple(name,c,rough=.3,glow=None): m=Mat(name); m.col=c; m.rough=rough; m.glow=glow; return m.done()
def fin(b,a,e,h,mat,up=1,sweep=.5,rays=9,thick=.004,n=26,flut=1.): 
    u=np.linspace(0,1,n); t=a+(e-a)*u; z=b['md'](t)+(b['T'](t) if up else -b['B'](t)); H=curve(h)(u); base=np.stack([b['X'](t),0*u,z-(1 if up else -1)*.012],-1); return sheet('Fin',base,base+np.stack([-sweep*H,0*u,(1 if up else -1)*H],-1),mat,7,thick,flut,0,rays)
def tail(b,L,span,mat,fork=.5,rays=8,at=1.,thick=.004,n=29):
    u=np.linspace(-1,1,n); H=float(b['T'](at)+b['B'](at))*.45; x=float(b['X'](at)); m=float(b['md'](at)); base=np.stack([0*u+x+.05,0*u,m+u*H*1.1],-1); r=(1-fork)+fork*np.abs(u)**1.3; tip=np.stack([x-L*r,0*u,m+np.sign(u)*np.abs(u)**.9*span*r**.4],-1); return sheet('Tail',base,tip,mat,9,thick,.5,0,rays)
def pecs(b,t,lvl,L,mat,out=.6,down=.3,w=.05,rays=6,thick=.004):
    r=[]
    for s in(1,-1): u=np.linspace(0,1,16); y=float(b['W'](t))*.93*np.sqrt(1-lvl**2*.8); base=np.stack([b['X'](t)+(.5-u)*w,0*u+s*y,b['md'](t)-lvl*b['B'](t)+(u-.5)*-w*.5],-1); a=np.radians(-20+70*(u-.5)); d=np.stack([-np.cos(a)*np.sqrt(1-out**2),0*u+s*out,np.sin(a)*.9-down],-1); r.append(sheet('Pec',base,base+d*(L*(.6+.4*np.sin(np.pi*u)))[:,None],mat,7,thick,.7,1,rays))
    return r
def eyes(b,t,lvl,r,mat,sink=.4,axis=(.2,1,.05)):
    o=[]
    for s in(1,-1): y=float(b['W'](t))*np.sqrt(max(1-lvl**2,.05))-r*sink; o.append(ball('Eye',(float(b['X'](t)),s*y,float(b['md'](t)+lvl*b['T'](t))),r,(axis[0],s*axis[1],axis[2]),mat,3,seg=26,rings=16,cut=.7))
    return o
def silver(name,back,flank,belly,rough=.16,rows=((.10,.035,16),),glow=.9,gc='#8fe8ff',scale=60,range_=(.2,.95)):
    m=Mat(name); n=m.noise(5,4); c=m.mix(belly,flank,m.v.step(.12,.45)); c=m.mix(c,back,(m.v+(n-.5)*.2).step(.60,.86)); g=None
    for(v,r,k)in rows: du=((m.u*k).frac()-.5)/k; dv=m.v-v; d=(du*du*1.6+dv*dv*.30)**.5; e=d.step(r*.50,r*.24)*m.u.step(range_[0]-.01,range_[0]+.01)*m.u.step(range_[1]+.01,range_[1]-.01); c=m.mix(c,'#0a1822',d.step(r*.75,r*.5)*m.u.step(range_[0]-.01,range_[0]+.01)*m.u.step(range_[1]+.01,range_[1]-.01)*.8); c=m.mix(c,gc,e); g=e if g is None else g.max(e)
    m.col=c; m.rough=rough+n*.22; sc=m.cells(scale,vec=m.vec(m.x,m.y*.2,m.z)); m.bump=sc*.5+m.noise(9,4)*.4; m.depth=.006; m.glow=g*glow if g else None; return m.done()
def membrane(name,c0,c1,glow=None):
    m=Mat(name); r=((m.u*60).sin()*.5+.5); m.col=m.mix(c0,c1,m.v*.8+r*.2); m.rough=.4; m.bump=r; m.depth=.003; m.glow=m.v.step(.7,1.)*glow if glow else None; return m.done()

def hatchetfish():
    sk=silver('Silver','#12222e','#a9c4cc','#d8e6ea',.10,((.035,.06,18),(.20,.036,13)),1.,'#7fdcff',70,(.22,.66)); f=membrane('Fin','#8aa6b0','#3c5866'); mo=simple('Mouth','#5a1c2c')
    ob,h,b=fishbody('b',.80,[(0,.02),(.06,.10),(.2,.165),(.4,.17),(.6,.10),(.75,.062),(1,.042)],[(0,.03),(.05,.16),(.2,.34),(.38,.385),(.55,.29),(.68,.10),(.8,.055),(1,.042)],[(0,.02),(.08,.055),(.25,.075),(.45,.062),(.65,.032),(1,.012)],sk,(.10,.055,-.075),mo)
    ob+=[fin(b,.42,.62,[(0,.02),(.25,.17),(1,.03)],f,1,.7),fin(b,.66,.9,[(0,.02),(.3,.10),(1,.02)],f,0,.7),tail(b,.22,.20,f,.6)]+pecs(b,.30,.15,.24,f,.45,-.3)+eyes(b,.13,.62,.072,eye('Eye','#0e2a32','#6fb4b0',.27,.36,'#0c1a20',.35),.55,(.25,.75,.65)); finish(ob,'hatchetfish','creatures',1024,h)
def lanternfish():
    sk=silver('Lantern','#1a2c44','#5f86a0','#c2d6da',.18,((.07,.036,24),(.30,.030,11)),1.,'#a8f6ff',80,(.14,.92)); f=membrane('Fin','#6a8696','#2a4252'); mo=simple('Mouth','#4a1826')
    ob,h,b=fishbody('b',.82,[(0,.02),(.06,.075),(.2,.115),(.4,.115),(.7,.065),(1,.032)],[(0,.02),(.06,.075),(.2,.115),(.4,.12),(.7,.062),(1,.032)],[(0,.015),(.07,.05),(.22,.07),(.45,.062),(.75,.03),(1,.012)],sk,(.17,.0,-.045),mo,36,24)
    ob+=[fin(b,.36,.55,[(0,.02),(.25,.13),(1,.03)],f),fin(b,.55,.8,[(0,.02),(.3,.10),(1,.02)],f,0),tail(b,.20,.16,f,.7)]+pecs(b,.27,.3,.16,f)+eyes(b,.10,.25,.046,eye('Eye','#0a2230','#5fa8b4',.27,.36,'#0a141c',.3),.5); finish(ob,'lanternfish','creatures',512,h)
def viperfish():
    sk=silver('Viper','#0c141c','#2e4a52','#3c5a5a',.14,((.08,.05,34),(.24,.04,30)),1.,'#66f0ff',60,(.12,.97)); f=membrane('Fin','#22343c','#5c8088'); mo=simple('Mouth','#5e1a30'); tm=simple('Teeth','#d8e8e4',.12)
    ob,h,b=fishbody('b',1.30,[(0,.02),(.03,.07),(.09,.10),(.2,.088),(.5,.066),(.85,.03),(1,.02)],[(0,.03),(.03,.075),(.09,.10),(.2,.09),(.5,.066),(.85,.03),(1,.02)],[(0,.02),(.04,.05),(.1,.066),(.3,.052),(.6,.036),(1,.010)],sk,(.13,.03,-.045),mo,60,24,x0=.65)
    ob+=[teeth(b,7,.085,tm,True,1,1.04,.10),fin(b,.80,.92,[(0,.02),(.3,.08),(1,.02)],f),fin(b,.80,.94,[(0,.02),(.3,.09),(1,.02)],f,0),tail(b,.17,.10,f,.75)]+pecs(b,.17,.5,.15,f)+eyes(b,.066,.45,.028,eye('Eye','#0a3434','#7fd0c4',.22,.36,'#0a141c',.6),.45)
    g=np.linspace(0,1,30); x=float(b['X'](.17)); C=np.stack([x-.10*g+.62*g**2.0,.02*np.sin(g*3),.075+.42*np.sin(g*np.pi*.66)],-1); K=np.zeros((30,4)); K[:,2]=g**1.5; ob.append(tube('Lure',C,.007*(1-.55*g),6,f,K)); m=simple('Bulb','#9ffcff',.2,1.); ob.append(ball('Bulb',C[-1],.022,(1,0,0),m,0,(0,0,1),12,8)); finish(ob,'viperfish','creatures',1024,h)
def gulper():
    m=Mat('Gulper'); n=m.noise(4,5,.6,warp=.5); m.col=m.mix(m.mix('#0b0a12','#2c2438',n.step(.35,.7)),'#6a4a5c',(1-m.v.step(.0,.3))*m.u.step(.4,.1)*.55); m.rough=.22+n*.25; m.bump=m.noise(9,5,vec=m.vec(m.x,m.y*3,m.z*3)); m.depth=.018; sk=m.done()
    mo=Mat('Pouch'); r=((mo.x*70).sin()*.5+.5); mo.col=mo.mix('#5c1838','#a8506a',mo.noise(6)*.8+r*.15); mo.rough=.3; mo.bump=r; mo.depth=.008; mo=mo.done()
    ob,h,b=fishbody('b',2.5,[(0,.012),(.02,.035),(.06,.055),(.14,.085),(.19,.10),(.3,.085),(.6,.04),(1,.004)],[(0,.03),(.03,.14),(.09,.235),(.15,.22),(.21,.13),(.3,.085),(.6,.036),(1,.004)],[(0,.015),(.03,.085),(.09,.13),(.15,.13),(.22,.088),(.4,.05),(.7,.022),(1,.004)],sk,(.175,.005,-.035),mo,84,30,x0=1.0)
    f=membrane('Fin','#1c1826','#6a5a78'); ob+=[fin(b,.26,.94,[(0,.01),(.3,.06),(.8,.04),(1,.005)],f,1,.5,40,.003,70),fin(b,.30,.94,[(0,.01),(.3,.05),(.8,.035),(1,.005)],f,0,.5,40,.003,70)]+pecs(b,.21,.1,.06,f,.7,.2,.03)+eyes(b,.017,.5,.017,eye('Eye','#28485a','#cfeef0',.2,.4,'#06060a',.4),.2)+[teeth(b,22,.014,simple('Teeth','#d8d0c8',.2),True,0,1.0)]
    tp=simple('TailLamp','#ff6f9a',.2,1.); ob.append(ball('Lamp',(1-2.5,0,0),.022,(-1,0,0),tp,0,(0,0,.3),12,8,squash=2.4)); finish(ob,'gulper','creatures',1024,h,((-.35,-1,.18),(1,-.7,.15)))
def anglerfish():
    m=Mat('Angler'); n=m.noise(3.2,6,.62,warp=.7); w=m.cells(22).step(.35,.08); c=m.mix('#0d0b12','#3a2a30',n.step(.35,.68)); c=m.mix(c,'#6e4c40',w*.35); m.col=c; m.rough=.34+n*.3; m.bump=n*.8+w*.30+m.noise(18,4)*.25; m.depth=.045; sk=m.done(); mo=simple('Mouth','#6e1c30',.25); tm=simple('Teeth','#cfd8cc',.12); f=membrane('Fin','#1a1318','#5e423c')
    ob,h,b=fishbody('b',1.05,[(0,.05),(.03,.14),(.1,.23),(.25,.335),(.45,.31),(.7,.17),(.88,.08),(1,.05)],[(0,.10),(.03,.23),(.1,.33),(.28,.41),(.48,.38),(.7,.19),(.88,.085),(1,.07)],[(0,.10),(.04,.20),(.15,.26),(.32,.27),(.5,.21),(.72,.10),(.9,.04),(1,.014)],sk,(.27,.10,-.13),mo,52,34,x0=.6)
    for o in ob[:1]+ob[2:3]: move(o,lambda v:v+np.stack([noise3(v,5,3),noise3(v,5,4),noise3(v,5,5)],-1)*.022*(ss(.02,.16,.6-v[:,0])[:,None]))
    ob+=[teeth(b,11,.15,tm,True,0,.92,.10),teeth({**b,'W':lambda q:b['W'](q)*.86},8,.09,tm,True,0,.95,.12),fin(b,.66,.90,[(0,.03),(.4,.20),(1,.06)],f,1,.8,5,.007),fin(b,.68,.90,[(0,.03),(.4,.16),(1,.05)],f,0,.8,4,.007),tail(b,.30,.21,f,-.12,8,1.,.007)]+pecs(b,.46,.2,.20,f,.7,.0,.08,7,.006)+eyes(b,.16,.60,.034,eye('Eye','#07181c','#3f8f8c',.24,.33,'#0a0a0e',.5),.45)
    g=np.linspace(0,1,34); x=float(b['X'](.17)); z=float(b['T'](.17)); C=np.stack([x-.05*g+.56*g**2.1,.03*np.sin(g*4),z-.02+.42*np.sin(g*np.pi*.62)],-1); K=np.zeros((34,4)); K[:,2]=g**1.6*.8; ob.append(tube('Rod',C,.019*(1-.6*g),8,sk,K)); e=C[-1]; gl=simple('Esca','#8dffe4',.15,1.); ob.append(ball('Esca',e,.052,(1,0,-.4),gl,0,(0,0,.8),18,12,squash=1.25))
    for i in range(7): a=i/7*TAU; q=np.linspace(0,1,9); D=np.stack([.02*np.cos(a)*q+.05*q,.09*np.sin(a)*q,-.03-.19*q+.05*np.cos(a)*q],-1); K=np.zeros((9,4)); K[:,2]=.8+q*.5; ob.append(tube('Thread',e+D,.0055*(1-.6*q),5,gl if i%2 else sk,K))
    rng=np.random.default_rng(4)
    for i in range(16): t=rng.uniform(.18,.85); a=rng.uniform(.2,2.94); p=np.array([b['X'](t),b['W'](t)*np.cos(a),b['T'](t)*np.sin(a)]); d=np.array([-.5,np.cos(a),np.sin(a)]); q=np.linspace(0,1,6)[:,None]; K=np.zeros((6,4)); K[:,2]=q[:,0]; ob.append(tube('Hair',p+d*q*rng.uniform(.06,.15),.005*(1-.8*q[:,0]),4,sk,K))
    finish(ob,'anglerfish','creatures',1024,h,((.4,-1,.12),(1,-.45,.1)))

# ------------------------------------------------------------------ whale
def whale():
    m=Mat('Whale'); n=m.noise(.8,5,.6,warp=.4); w=m.noise(2.2,5,.55,vec=m.vec(m.x*3.4,m.y*.7,m.z*.7)); rear=m.x.step(1.6,.2); c=m.mix('#20262b','#4a545a',n.step(.3,.72)); c=m.mix(c,'#8a9294',(1-m.v.step(.02,.24))*.35); sc=m.cells(1.6); ring=(sc-.17).abs().step(.035,.012)*m.x.step(1.9,2.6)*m.noise(.7).step(.48,.55); ln=m.noise(1.1,2,vec=m.vec(m.x*.5,m.y*7,m.z*7),warp=.3); scratch=(ln-.5).abs().step(.014,.004)*m.noise(1.0,2).step(.45,.6); m.col=m.mix(m.mix(c,'#b4b8b4',ring*.75),'#a4aaa8',scratch*.55); m.rough=.36+n*.2; m.bump=w*rear*1.0+m.noise(6,4)*.12-ring*.25-scratch*.15; m.depth=.09; sk=m.done()
    t=np.linspace(0,1,90); x=5-10*t; T=curve([(0,.35),(.015,.62),(.06,.80),(.2,.86),(.33,.84),(.5,.80),(.62,.70),(.72,.52),(.85,.28),(1,.10)])(t); Bt=curve([(0,.40),(.015,.62),(.06,.74),(.18,.70),(.26,.74),(.4,.90),(.55,.82),(.7,.52),(.85,.26),(1,.09)])(t); W=curve([(0,.28),(.015,.46),(.06,.62),(.2,.72),(.35,.84),(.5,.78),(.65,.52),(.8,.26),(1,.06)])(t); pw=np.interp(t,[0,.05,.28,.4,1],[.62,.62,.72,.95,1]); body=loft('Body',t,x,T,Bt,W,0*t,44,pw,sk)
    # carve the mouth: the lower front narrows, the real jaw hangs below it
    def cut(v): u=5-v[:,0]; k=ss(.15,.5,u)*ss(3.3,2.6,u); low=v[:,2]<-.30; v[:,2]=np.where(low,v[:,2]*(1-k*.30),v[:,2]); v[:,1]=np.where(low,v[:,1]*(1-k*.18),v[:,1]); hump=sum(a*np.exp(-((v[:,0]-c)/w)**2)*np.exp(-(v[:,1]/.16)**2)*(v[:,2]>0) for a,c,w in((.30,-1.55,.42),(.12,-2.15,.22),(.09,-2.6,.2),(.06,-3.0,.18))); v[:,2]+=hump; return v
    move(body,cut); ob=[body]; g=np.linspace(0,1,34); r=np.interp(g,[0,.1,.7,1],[.05,.115,.16,.30]); C=np.stack([4.35-2.75*g,0*g,-.68-.02*np.sin(g*3)+.05*g],-1); K=np.zeros((34,4)); K[:,0]=ss(1.,.55,g); jaw=tube('Jaw',C,r,14,sk,K,flat=.8); ob.append(jaw); iv=simple('Ivory','#cfc6a8',.3)
    for i in range(17):
        for s in(1,-1): q=.03+.62*i/17; p=np.array([4.35-2.75*q,s*np.interp(q,g,r)*.55,-.68+np.interp(q,g,r)*.75]); o=ball('Tooth',p,.038,(0,0,1),iv,4,(1,),7,6,squash=2.); ob.append(o)
    for s in(1,-1):
        u=np.linspace(0,1,22); base=np.stack([2.0-.55*u,0*u+s*.74,-.42-.06*u],-1); tip=base+np.stack([-.55-.35*u,s*(.95*np.sin(np.pi*np.clip(u*.9+.08,0,1))**.45),-.55*np.sin(np.pi*np.clip(u*.9+.08,0,1))**.5],-1); ob.append(sheet('Flipper',base,tip,sk,10,.11,0,1)); 
        u=np.linspace(0,1,28); base=np.stack([-4.45-.60*u,0*u+s*.03,0*u],-1); sp=1.62*np.sin(np.pi*np.clip(.5+u*.5,0,1))**.55; tip=np.stack([-4.75-.72*np.interp(u,[0,.45,1],[.95,1.15,.40]),s*(np.interp(u,[0,.35,.7,1],[1.05,1.62,.85,.03])),.03*np.sin(u*5)],-1); ob.append(sheet('Fluke',base,tip,sk,12,.075,.0,.0))
        ob.append(ball('Eye',(1.88,s*.745,-.20),.055,(.1,s,0),eye('WEye','#1c1410','#5a4634',.24,.4,'#0c0c0c',.1),3,seg=16,rings=10))
    finish(ob,'whale','creatures',2048,(1.75,-.62),((.35,-1,.12),(1,-.55,-.15)))

def blue_whale():
    """Balaenoptera musculus: a long torpedo, a flat U of a head, pleats to the navel, a dorsal fin too small for it."""
    m=Mat('BlueWhale'); n=m.noise(.55,5,.6,warp=.4); mot=m.noise(3.4,4,.55,warp=.5); fine=m.noise(9,4); c=m.mix('#27506c','#5f8ba4',n.step(.3,.7)); c=m.mix(c,'#a9c6d2',mot.step(.52,.66)*.62); c=m.mix(c,'#1b3a52',mot.step(.44,.33)*.55)
    belly=1-m.v.step(.10,.44); ple=m.x.step(-.7,.5)*m.x.step(4.95,4.5)*(1-m.v.step(.36,.44)); ang=m.part; line=((m.y*1.0)._m('ARCTAN2',m.z*-1.)*17.).sin(); groove=line.step(-.35,-.92)*ple; c=m.mix(c,'#c3d3d4',belly*.35); c=m.mix(c,'#142c3e',groove*.8); scar=m.cells(2.1).step(.07,.035)*m.noise(1.3).step(.48,.6); c=m.mix(c,'#cfd9d6',scar*.6); lip=m.vec; m.col=c; m.rough=.28+fine*.22; m.bump=line*ple*.55+fine*.10+mot*.08-scar*.2; m.depth=.055; sk=m.done()
    t=np.linspace(0,1,110); x=5-10*t; T=curve([(0,.05),(.01,.11),(.05,.20),(.14,.33),(.22,.43),(.34,.52),(.48,.52),(.62,.43),(.76,.29),(.9,.15),(1,.07)])(t); Bt=curve([(0,.08),(.01,.20),(.05,.38),(.13,.56),(.24,.66),(.36,.64),(.5,.53),(.64,.40),(.78,.27),(.9,.15),(1,.07)])(t); W=curve([(0,.12),(.01,.27),(.04,.44),(.10,.55),(.2,.61),(.34,.62),(.5,.54),(.66,.36),(.8,.19),(.92,.085),(1,.05)])(t); pw=np.interp(t,[0,.1,.22,.4,1],[.72,.72,.85,.97,1]); body=loft('Body',t,x,T,Bt,W,0*t,56,pw,sk)
    def carve(v):
        u=5-v[:,0]; az=v[:,2]; yy=np.abs(v[:,1]); head=ss(2.35,1.9,u); lineh=.02-.10*ss(.0,1.2,u)-.34*ss(1.25,2.2,u); g=np.exp(-((az-lineh)/.045)**2)*head*ss(.03,.2,yy); v[:,1]*=1-g*.085; bulge=ss(0,.10,lineh-az)*head*.05; v[:,1]*=1+bulge
        ridge=np.exp(-(v[:,1]/.07)**2)*(az>0)*ss(.25,.8,u)*ss(2.25,1.7,u)*.055; guard=np.exp(-((u-2.05)/.18)**2)*np.exp(-(v[:,1]/.16)**2)*(az>0)*.13; v[:,2]+=ridge+guard; return v
    move(body,carve); ob=[body]; ob.append(sheet('Dorsal',np.stack([-2.62-.42*np.linspace(0,1,16),0*np.linspace(0,1,16),.27-.055*np.linspace(0,1,16)],-1),np.stack([-2.86-.40*np.linspace(0,1,16),0*np.linspace(0,1,16),.30+.21*np.sin(np.pi*np.linspace(.08,.92,16))**.7-.05*np.linspace(0,1,16)],-1),sk,8,.035,0,0))
    for s in(1,-1):
        u=np.linspace(0,1,26); base=np.stack([2.15-.44*u,0*u+s*.52,-.36-.05*u],-1); p=np.sin(np.pi*np.clip(u*.90+.07,0,1))**.5; tip=base+np.stack([-1.02*p-.10*u,s*.74*p,-.42*p],-1); ob.append(sheet('Flipper',base,tip,sk,12,.075,0,1))
        u=np.linspace(0,1,32); base=np.stack([-4.56-.52*u,0*u+s*.02,0*u],-1); tip=np.stack([-4.80-.52*np.interp(u,[0,.45,1],[.62,1.25,.30]),s*np.interp(u,[0,.35,.7,1],[.86,1.36,.72,.02]),.03*np.sin(u*5)],-1); ob.append(sheet('Fluke',base,tip,sk,13,.055,0,0))
        ob.append(ball('Eye',(2.86,s*.585,-.30),.040,(.1,s,-.05),eye('BEye','#0c1218','#3c5262',.24,.4,'#0c1014',.1),3,seg=16,rings=10)); ob.append(ball('Blowhole',(3.02-.02,s*.045,.475),.045,(0,.2*s,1),simple('Hole','#0b1c28',.5),4,None,12,8,squash=.6))
    finish(ob,'blue_whale','creatures',2048,(2.6,-.35),((.4,-1,-.12),(1,-.62,.28)))
def humpback():
    """Megaptera, from the author's own Dreamloom model: its full mesh becomes the normal map of a light one."""
    import humpback_base as hb
    def straight(s,phase,swim): return (np.asarray(s)-.42)*hb.L,0*np.asarray(s,float),0*np.asarray(s,float)
    hb.spine=straight; hi=hb.make(); k=-10/hb.L; eyes=list(hi.children)
    for e in eyes: e.parent=None
    V=points(hi)*[k,k,-k]; V[:,0]-=.17; hi.data.vertices.foreach_set('co',V.astype(np.float32).ravel()); hi.data.update(); skin=hb.living(); hi.data.materials.append(skin); part=np.empty(len(V),np.float32); hi.data.attributes['part'].data.foreach_get('value',part); K=np.zeros((len(V),4)); K[:,1]=(part==1)*np.clip((np.abs(V[:,1])-.75)/3.4,0,1); 
    for n in 'KMB': hi.data.color_attributes.new(n,'FLOAT_COLOR','POINT')
    setattr_(hi,'K',K); lo=hi.copy(); lo.data=hi.data.copy(); bpy.context.collection.objects.link(lo); m=lo.modifiers.new('Reduce','DECIMATE'); m.ratio=.052; bpy.ops.object.select_all(action='DESELECT'); apply(lo); em=eye('HEye','#0c0a08','#3a2c20',.24,.4,'#0c0a0a',.1); ob=[lo]
    for e in eyes: p=np.array(e.location)*[k,k,-k]; p[0]-=.17; bpy.data.objects.remove(e); ob.append(ball('Eye',p,.062,(0,np.sign(p[1]),0),em,3,seg=14,rings=9))
    finish(ob,'humpback','creatures',2048,(2.6,-.3),((.5,-1,-.05),(1,-.62,.30)),hi=hi)
# ------------------------------------------------------------------ soft bodies
def softskin(name,deep,mid,pale,s=1.,rough=.2,glow=None,gc='#8fe8ff',spots=14,dep=.03):
    m=Mat(name); n=m.noise(2.4*s,5,.6,warp=.6); c=m.mix(m.mix(deep,mid,n.step(.32,.68)),pale,m.noise(5*s,4).step(.58,.75)*.4); m.rough=rough+n*.2; m.bump=m.noise(8*s,5)*.6; m.depth=dep
    if glow: d=m.cells(spots).step(.20,.09)*m.noise(3).step(.45,.55); c=m.mix(c,gc,d); m.glow=d*glow
    m.col=c; return m.done()
def web(n,L,cone,mat,x0,r0,depth=.62,seg=16,per=6,thick=.012,scal=.35):
    """Umbrella between the arms: arm-aligned ridges, scalloped edge."""
    na=n*per; th=np.arange(na)/na*TAU; g=np.linspace(0,1,seg); k=np.cos(th*n)*.5+.5; reach=depth*(1-scal*(1-k)); gg=g[:,None]*reach[None]; R=r0+L*(cone*gg**1.25*.62)*(1-.10*(1-k)[None]*g[:,None]); X=x0+L*gg*np.sqrt(1-cone**2*.35); rows=[]
    for s in(1,-1): rows.append(np.stack([X,(R+s*thick*(1-.7*g[:,None]))*np.cos(th),(R+s*thick*(1-.7*g[:,None]))*np.sin(th)],-1))
    P=np.concatenate([rows[0],rows[1][::-1]]); q=np.concatenate([gg,gg[::-1]]); M=np.zeros(P.shape[:2]+(4,)); M[...,0]=q; M[...,1]=(th/TAU)[None]; M[...,2]=.5; M[...,3]=1; Bb=np.zeros_like(M); Bb[...,0]=q; Bb[...,1]=k[None]; return grid('Web',P,mat,None,M,Bb,True)
def softarm(i,n,L,cone,r,mat,x0,r0,tipmat=None,seg=26,cirmat=None):
    g=np.linspace(0,1,seg); a=i/n*TAU; rad=np.array([0,np.cos(a),np.sin(a)]); C=np.stack([x0+L*g*np.sqrt(1-cone**2*.35),0*g,0*g],-1)+rad*(r0+L*cone*g**1.25*.62-.02*r)[:,None]; M=np.stack([g,0*g+i/n,0*g+.5,0*g],-1); o=[tube('Arm',C,r*(1-g)**.7+r*.06,8,mat,None,M,1)]
    V=C[None]; T=np.gradient(C,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); inn=-(rad-T*(T@rad)[:,None]); inn/=np.linalg.norm(inn,axis=1,keepdims=True); side=np.cross(T,inn)
    for j in range(3,seg-3,1):
        for s in(1,-1): p=C[j]; q=np.linspace(0,1,4)[:,None]; rr=r*(1-g[j])**.7; d=inn[j]*.7+side[j]*s; Mm=np.repeat([[g[j],i/n,.5,0]],4,0); o.append(tube('Cirrus',p+d*(rr*.6+q*r*1.3*(1-g[j]*.5)),r*.085*(1-.7*q[:,0]),4,cirmat or mat,None,Mm,6))
    if tipmat: M=np.array([[.97,i/n,.5,0]]); o.append(ball('Tip',C[-1],r*.42,(1,0,0),tipmat,0,None,10,8,squash=1.5,M=M[0]))
    return o
def vampire():
    sk=softskin('Vampire','#1c0308','#5a0f14','#8e2a22',1.6,.16,1.,'#7fe8ff',16); inside=softskin('Cloak','#120206','#3a0a12','#6e1c22',2,.3); tip=simple('TipLight','#8ff0ff',.2,1.); cir=simple('Cirri','#a8483c',.3)
    t=np.linspace(0,1,34); R=curve([(0,.02),(.06,.17),(.25,.33),(.55,.37),(.8,.30),(1,.24)])(t); ob=[loft('Body',t,-1.0+1.05*t,R,R*.95,R,0*t,32,1,sk)]
    ob.append(web(8,1.55,.62,inside,.02,.235,.78,per=8)); 
    for i in range(8): ob+=softarm(i,8,1.55,.62,.055,sk,.0,.235,tip,cirmat=cir)
    for s in(1,-1):
        ob.append(ball('Eye',(-.17,s*.27,.05),.125,(.15,s,.08),eye('VEye','#0c3a66','#7fd0ff',.2,.42,'#1a0408',.7),3,seg=28,rings=18,cut=.72)); u=np.linspace(0,1,18); base=np.stack([-.55-.20*u,0*u+s*.31,.06+0*u],-1); w=.36*np.sin(np.pi*np.clip(u*.9+.05,0,1))**.6; ob.append(sheet('Ear',base,base+np.stack([-.22+.0*u-.10*u,s*w,.10*np.sin(np.pi*u)],-1),sk,9,.035,1.3,1))
    finish(ob,'vampire_squid','creatures',1024,(0,0),((.25,-1,.22),(1,-.6,.2)))
def dumbo():
    sk=softskin('Dumbo','#b8643c','#e8a070','#ffd8b0',1.2,.32,dep=.02); inside=softskin('DWeb','#8e3c34','#cf7c62','#f0b090',1.5,.35,dep=.02)
    t=np.linspace(0,1,34); R=curve([(0,.02),(.06,.20),(.28,.37),(.55,.38),(.8,.31),(1,.27)])(t); ob=[loft('Body',t,-.95+1.0*t,R,R*.95,R*1.04,0*t,32,1,sk),web(8,1.0,.95,inside,.02,.26,.86,per=8,scal=.2,thick=.02)]
    for i in range(8): ob+=softarm(i,8,1.0,.95,.075,sk,.0,.26)
    for s in(1,-1):
        ob.append(ball('Eye',(-.22,s*.335,.03),.085,(.2,s,.05),eye('DEye','#1a0c08','#4a2418',.27,.4,'#e8a070',.05),3,seg=24,rings=16,cut=.7)); u=np.linspace(0,1,20); base=np.stack([-.42-.20*u,0*u+s*.33,.12+0*u],-1); w=.62*np.sin(np.pi*np.clip(u*.88+.06,0,1))**.55; ob.append(sheet('Ear',base,base+np.stack([.05-.34*u,s*w*.8,w*.72],-1),sk,11,.045,1.2,1))
    finish(ob,'dumbo_octopus','creatures',1024,(0,0),((.45,-1,.2),(1,-.5,.15)))
def atolla():
    m=Mat('Atolla'); rad=(m.y*m.y+m.z*m.z)**.5; n=m.noise(4,4); c=m.mix('#4a0610','#b8242a',(rad*1.7+(n-.5)*.4).step(.15,.85)); ring=(rad-.36).abs().step(.05,.015); c=m.mix(c,'#6fdcff',ring*.9); m.col=c; m.rough=.12; m.bump=m.noise(10,4); m.depth=.01; m.glow=ring*1.; sk=m.done(); te=Mat('Tent'); te.col=te.mix('#d8303a','#ffb0a0',te.u); te.rough=.2; te.glow=te.u.step(.75,1.)*.5; te=te.done()
    n=22; na=n*6; th=np.arange(na)/na*TAU; g=np.linspace(0,1,24); lob=np.cos(th*n)*.5+.5; prof=[]
    for q in g: r=.55*np.sin(q*np.pi*.5)**.8; prof.append((r,.24*(1-q**2.6)-.07*ss(.62,.72,q)*ss(.86,.76,q)))
    prof=np.array(prof); R=prof[:,0][:,None]*(1+.10*lob*ss(.75,1,g)[:,None]); X=prof[:,1][:,None]-.05*lob*ss(.8,1,g)[:,None]; A=np.stack([X,R*np.cos(th),R*np.sin(th)],-1); Bk=np.stack([X*.55-.05,R*.96*np.cos(th),R*.96*np.sin(th)],-1); P=np.concatenate([A,Bk[::-1]]); M=np.zeros(P.shape[:2]+(4,)); M[...,0]=np.concatenate([g,g[::-1]])[:,None]**2*.35; M[...,1]=(th/TAU); M[...,2]=.5; ob=[grid('Bell',P,sk,None,M,None,True)]
    for i in range(n+1):
        big=i==n; L=2.6 if big else .75+.25*((i*7)%5)/5; a=(i+.5)/n*TAU; q=np.linspace(0,1,34 if big else 22); r0=.54; C=np.stack([-.02-L*q*.92,(r0+.10*np.sin(q*5+i))*np.cos(a)*(1-.25*q),(r0+.10*np.cos(q*4+i*2))*np.sin(a)*(1-.25*q)],-1); M=np.stack([.35+.65*q,0*q+a/TAU,0*q+.5,0*q],-1); ob.append(tube('Tentacle',C,(.016 if big else .012)*(1-.7*q)+.001,6,te,None,M))
    ob.append(loft('Stomach',np.linspace(0,1,10),.10-.42*np.linspace(0,1,10),*(3*[.17*np.sin(np.linspace(.35,2.9,10))+.02]),0*np.linspace(0,1,10),18,1,sk)); finish(ob,'atolla','creatures',1024,(0,0),((.75,-1,.35),(-.6,-1,.1)))
def siphonophore():
    b=Mat('Bells'); b.col=b.mix('#3a7a9a','#d0f4ff',b.u); b.rough=.08; b.glow=b.u.step(.5,1.)*.45; b=b.done(); st=Mat('Stem'); r=((st.x*24).sin()*.5+.5); st.col=st.mix('#ff7a4a','#ffd0a0',r); st.rough=.25; st.glow=r*.8; st=st.done(); te=Mat('Threads'); te.col=te.mix('#ff8a5a','#9fe8ff',te.u); te.rough=.3; te.glow=te.u.step(.2,1.)*.75; te=te.done(); L=14.; g=np.linspace(0,1,170); C=np.stack([6.5-L*g,.35*np.sin(g*9),.30*np.sin(g*6.3+1)],-1); K=np.zeros((170,4)); ob=[tube('Stem',C,.055*(1-.6*g)+.008,8,st)]; rng=np.random.default_rng(2)
    at=lambda q:np.array([np.interp(q,g,C[:,k]) for k in range(3)])
    ob.append(ball('Float',at(0)+[.16,0,0],.13,(1,0,0),simple('Gas','#ff9a6a',.1,.7),0,None,16,12,squash=1.5))
    for i in range(26): q=.012+.17*i/26; a=i*np.pi+(i%4)*.35; d=np.array([.35,np.cos(a),np.sin(a)]); ob.append(ball('Bell',at(q)+d*.17,.15-.0018*i,d+np.array([.4,0,0]),b,0,None,14,9,squash=1.25))
    for i in range(110): 
        q=.20+.79*(i/110); p=at(q); a=rng.uniform(-.9,.9)-np.pi/2; l=rng.uniform(.5,1.7)*(1-.45*q); s=np.linspace(0,1,14); D=np.stack([-.25*s*l+.05*np.sin(s*9+i),np.cos(a)*s*l*.6+.04*np.sin(s*7+i*2),np.sin(a)*s*l],-1); Kk=np.zeros((14,4)); Kk[:,2]=s**1.3*2.2; ob.append(tube('Thread',p+D,.010*(1-.6*s)+.002,4,te,Kk,caps=False))
        if i%2==0: ob.append(ball('Bract',p+[0,.05*np.cos(i),.05*np.sin(i)],.055,(-1,np.cos(i),np.sin(i)),b,0,None,8,6,squash=1.6))
    finish(ob,'siphonophore','creatures',1024,(0,0),((-.2,-1,.15),(1,-.8,.2)))
def isopod():
    m=Mat('Shell'); n=m.noise(6,5,.6); m.col=m.mix(m.mix('#6e5a5a','#c8b4aa',n.step(.3,.7)),'#4a3440',m.v.step(.35,.05)*.6); m.rough=.3+n*.3; m.bump=m.cells(40)*.3+n*.6; m.depth=.012; sk=m.done(); leg=simple('Leg','#b09a90',.4); ob=[]
    for i in range(12):
        q=i/11; x=.46-.90*q; w=np.interp(q,[0,.12,.5,.8,1],[.15,.22,.27,.20,.15]); h=w*.62; l=.088 if i<11 else .20; t=np.linspace(0,1,7); a=np.linspace(-.06,np.pi+.06,19); y=np.cos(a)*w; z=np.sign(np.sin(a))*np.abs(np.sin(a))**.8*h; P=np.stack([np.broadcast_to((x+.02-l*1.2*t)[:,None],(7,19)),y[None]*(.97+.05*t[:,None])*(1-(.45*t[:,None]**3 if i==11 else 0)),z[None]*(.95+.09*t[:,None])*(1-(.6*t[:,None]**3 if i==11 else 0))-.02],-1); P2=P*[1,.9,.86]+[0,0,-.005]; Bb=np.zeros((14,19,4)); Bb[...,1]=np.sin(a)*.5+.5; ob.append(grid('Plate',np.concatenate([P,P2[::-1]])[:,::-1],sk,None,None,Bb))
        if 1<=i<=7:
            for s in(1,-1): C=np.array([[x,s*w*.8,-.01],[x+.03,s*(w+.10),.03],[x-.02+.012*i-.05,s*(w+.17),-.10],[x-.05,s*(w+.19),-.19]]); g=np.linspace(0,3,10); C=np.stack([np.interp(g,range(4),C[:,k]) for k in range(3)],-1); K=np.zeros((10,4)); K[:,2]=np.linspace(0,.5,10); ob.append(tube('Leg',C,np.linspace(.022,.006,10),6,leg,K))
    for s in(1,-1): g=np.linspace(0,1,16); K=np.zeros((16,4)); K[:,2]=g; ob.append(tube('Antenna',np.stack([.47+.30*g,s*(.08+.26*g**.8),.04+.06*np.sin(g*3)],-1),.011*(1-.7*g),6,leg,K)); ob.append(ball('Eye',(.45,s*.125,.05),.042,(.6,s,.3),eye('IEye','#7ad8d0','#e0fff8',.0,.5,'#2a2a2a',.5),3,seg=12,rings=8))
    ob.append(loft('Under',np.linspace(0,1,14),.45-.95*np.linspace(0,1,14),*(2*[.03+0*np.linspace(0,1,14)]),.2*np.sin(np.linspace(.6,2.7,14)),-.02+0*np.linspace(0,1,14),16,1,leg)); finish(ob,'isopod','creatures',512,(0,0),((.6,-1,.6),(1,-.3,.35)))
if __name__=='__main__': run(dict(hatchetfish=hatchetfish,lanternfish=lanternfish,viperfish=viperfish,gulper=gulper,anglerfish=anglerfish,whale=whale,blue_whale=blue_whale,humpback=humpback,vampire=vampire,dumbo=dumbo,atolla=atolla,siphonophore=siphonophore,isopod=isopod))
