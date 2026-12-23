"""Giant squid. +x is the arm end, which is where it strikes from; it cruises the other way."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *
def skin(name,scale=1.,deep='#3c0a10',mid='#8e2a24',pale='#d8866a',belly=True):
    m=Mat(name); n=m.noise(.9*scale,5,.6,warp=.6); f=m.noise(7*scale,4); dots=m.cells(26*scale).step(.34,.12); big=m.cells(9*scale).step(.42,.2)
    c=m.mix(mid,deep,n.step(.42,.62)); c=m.mix(c,pale,(1-n.step(.30,.44))*.55); 
    if belly: c=m.mix(c,pale,(1-m.v.step(.02,.42))*.6)
    c=m.mix(c,'#22040a',dots*.4); c=m.mix(c,'#e8a07c',big*.22*f.step(.45,.6)); m.col=c; m.rough=.24+f*.3; wr=m.noise(5*scale,5,.6,vec=m.vec(m.x*.35,m.y,m.z)); m.bump=wr*.7+m.cells(30*scale)*.10; m.depth=.05/scale; return m.done()
def suckers(m0='#e6b79a'):
    m=Mat('Suckers'); m.col=m.mix(m0,'#5a1a1c',m.u.step(.55,.2)); m.rough=.35; return m.done()
def arm(i,n,base,ang,L,r0,mat,smat,kind=.5,club=0,cone=.34,cup=1.,rows=34,seg=40,sides=9,start=.0,curl=.5):
    """One arm: tube, then two rows of suckers on the inner side."""
    g=np.linspace(0,1,seg); rad=np.array([0,np.cos(ang),np.sin(ang)]); spread=base+L*(cone*(g**1.25)*.62-curl*.10*np.sin(g*np.pi*1.3)); C=np.stack([start+L*g*np.sqrt(1-cone**2*.35),0*g,0*g],-1)+rad*spread[:,None]; tan=np.array([0,-np.sin(ang),np.cos(ang)]); C+=tan*(np.sin(g*4.2+i*1.7)*.05*L*g)[:,None]
    r=r0*(1-g)**.75*.93+r0*.05
    if club: r=r0*(.62+.0*g); r=r+r0*1.25*np.exp(-((g-.92)/.055)**2)*(1); r*=1-ss(.965,1.,g)*.86
    M=np.stack([g,0*g+(ang/TAU)%1,0*g+kind,0*g],-1); objs=[tube(f'Arm{i}',C,r,sides,mat,None,M,part=1,flat=1.25 if club else 1.)]
    T=np.gradient(C,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); V=[];F=[];Mm=[];Bb=[]; k=7
    for j in range(rows):
        q=(.05+.92*(j/rows)**.9) if not club else .845+.13*(j/rows); a=q*(seg-1); l=int(a); f=a-l; p=C[l]*(1-f)+C[min(l+1,seg-1)]*f; t=T[l]; rr=np.interp(q,g,r); inn=-(rad-t*np.dot(rad,t)); inn/=np.linalg.norm(inn); side=np.cross(t,inn)
        for s in(-1,1):
            d=inn*.80+side*s*.60; d/=np.linalg.norm(d); e1=np.cross(d,t); e1/=np.linalg.norm(e1); e2=np.cross(d,e1); R=rr*.40*cup; c=p+d*rr*.86; an=np.arange(k)/k*TAU; n0=len(V); rings=((R*.55,0,.7),(R,R*.55,.9),(R*.72,R*.70,.6),(R*.30,R*.34,.0))
            for(q0,h,b)in rings:
                for w in an: V.append(c+d*h+q0*(np.cos(w)*e1+np.sin(w)*e2)); Mm.append([q,(ang/TAU)%1,kind,0]); Bb.append([b,0,5,0])
            for z in range(3): F+=[[n0+z*k+w,n0+z*k+(w+1)%k,n0+(z+1)*k+(w+1)%k,n0+(z+1)*k+w] for w in range(k)]
            F.append([n0+3*k+w for w in range(k)])
    objs.append(mesh(f'Suckers{i}',V,F,smat,None,Mm,Bb)); return objs
def squid():
    sk=skin('SquidSkin',.8); sm=suckers(); ob=[]
    t=np.linspace(0,1,46); x=-.35-5.6*t; R=curve([(0,.70),(.05,.80),(.25,.90),(.5,.80),(.75,.52),(.92,.20),(1,.03)])(t); body=loft('Mantle',t,x,R,R*.94,R*.96,0*t,40,1,sk); ob.append(smooth(body))
    t=np.linspace(0,1,8); ob.append(loft('Collar',t,-.36-.22*t,.70+.13*np.sin(t*np.pi)**.5+0*t,.66+.12*np.sin(t*np.pi)**.5,.68+.13*np.sin(t*np.pi)**.5,0*t,40,1,sk))
    t=np.linspace(0,1,20); R=curve([(0,.52),(.3,.60),(.62,.66),(.85,.58),(1,.46)])(t); ob.append(smooth(loft('Head',t,-.75+1.65*t,R*.94,R*.92,R*1.02,0*t,32,1,sk)))
    em=eye('SquidEye','#3a2a18','#c9b48a',.215,.36,'#1a0508',.35)
    lid=skin('Lid',1.4,'#2a060c','#7a201e','#b05a48',False)
    for s in(1,-1): c=np.array([.28,s*.56,.10]); ob.append(ball(f'Eye{s}',c,.33,(.16,s,.04),em,3,seg=32,rings=20,cut=.75)); ob.append(tube(f'Lid{s}',c+np.array([.05,s*.10,0])+np.stack([np.cos(np.linspace(0,TAU,29))*.34,np.linspace(0,TAU,29)*0,np.sin(np.linspace(0,TAU,29))*.31],-1),.075,8,lid,caps=False))
    g=np.linspace(0,1,9); ob.append(tube('Funnel',np.stack([-.7+1.0*g,0*g,-.58-.10*np.sin(g*2.4)],-1),.27-.11*g,14,sk))
    # tail fins: one broad arrowhead
    for s in(1,-1):
        u=np.linspace(0,1,26); bx=-3.7-2.25*u; by=np.interp(bx,[-5.95,-5.1,-3.7],[.02,.30,.66]); w=1.75*np.sin(np.pi*np.clip(u*.94+.03,0,1))**.85*(1-.25*u); base=np.stack([bx,s*by*.9,0*u],-1); tip=np.stack([bx-.38*np.sin(u*np.pi),s*(by+w),.05*np.sin(u*9)],-1); ob.append(sheet(f'Fin{s}',base,tip,sk,12,.075,1.4,1,rays=0))
    for i in range(8): ob+=arm(i,8,.34,(i+.5)/8*TAU,4.3+.5*np.cos((i+.5)/8*TAU*2),.215,sk,sm,start=.72)
    for i,a in enumerate((.02,np.pi-.02)): ob+=arm(8+i,2,.30,a,8.6,.105,sk,sm,1.,club=1,cone=.10,rows=22,seg=64,start=.72,cup=1.15,curl=.25)
    bk=Mat('Beak'); bk.col='#120808'; bk.rough=.25; bk=bk.done(); ob.append(ball('BeakTop',(.95,0,.03),.20,(1,0,.0),bk,4,seg=14,rings=9,squash=1.7)); ob.append(ball('BeakLow',(.92,0,-.09),.17,(1,0,.25),bk,4,seg=14,rings=9,squash=1.4))
    finish(ob,'squid','creatures',2048,views=((.7,-1,.35),(1,-.32,.10)))
if __name__=='__main__': run(dict(squid=squid))
