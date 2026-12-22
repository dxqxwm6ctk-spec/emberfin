"""Lumivore fish generator: builds game meshes + painted atlases for every species.
Axes: +x nose, +y lateral, +z up. Body length ~1.
Vertex colour: R lower-jaw weight, G upper-head weight, B fin flutter, A paired-fin flag.
Atlas: body (0..1,.5..1) fins (0...5,0...5) eye (.5...75,.25...5) mouth (.75..1,.25...5) misc (.5..1,0...25)
"""
import numpy as np, json, os, sys
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import gaussian_filter, zoom
from PIL import Image
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','out','fish')
os.makedirs(OUT,exist_ok=True)
BL=0.80
def X(t): return 0.5-BL*np.asarray(t,float)
def curve(p):
    p=np.array(p,float); return PchipInterpolator(np.sqrt(p[:,0]),p[:,1])
def lin(p):
    p=np.array(p,float); return PchipInterpolator(p[:,0],p[:,1])
def ss(a,b,x):
    x=np.clip((np.asarray(x,float)-a)/(b-a),0,1); return x*x*(3-2*x)

class MB:
    def __init__(s): s.v=[];s.uv=[];s.c=[];s.f=[];s.n=0
    def add(s,v,uv,c,f):
        v=np.asarray(v,float).reshape(-1,3); s.v.append(v); s.uv.append(np.asarray(uv,float).reshape(-1,2))
        s.c.append(np.asarray(c,float).reshape(-1,4)); s.f.append(np.asarray(f,int).reshape(-1,3)+s.n); s.n+=len(v)
    def grid(s,V,UV,C,flip=False):
        a,b=V.shape[:2]; i=np.arange(a*b).reshape(a,b)
        q=np.stack([i[:-1,:-1],i[1:,:-1],i[1:,1:],i[:-1,1:]],-1).reshape(-1,4)
        f=np.concatenate([q[:,[0,1,2]],q[:,[0,2,3]]])
        if flip: f=f[:,::-1]
        s.add(V,UV,C,f)
    def done(s): return map(np.concatenate,(s.v,s.uv,s.c,s.f))

def body_uv(u,v): return np.stack([np.clip(u,.004,.996),.5+.5*np.clip(v,.008,.992)],-1)
def fin_uv(u,v): return np.stack([.01+.48*u,.01+.48*v],-1)

def build(sp):
    m=MB(); top,bot,wid=curve(sp['top']),curve(sp['bot']),curve(sp['wid']); mid=lin(sp.get('mid',[(0,0),(1,0)]))
    tm=sp['mouth'][0]; ml=lin([(0,sp['mouth'][1]),(tm*.55,sp['mouth'][2]),(tm,sp['mouth'][3]),(tm*1.8,sp['mouth'][3]*.4),(1,0)])
    NM=13; NR=46; qs=np.concatenate([np.linspace(0,np.sqrt(tm),NM),np.sqrt(np.linspace(tm,1,NR-NM+1))[1:]]); T=qs**2
    HU=15; HL=13; pe=sp.get('pow',.9)
    def ring(t,part):
        # part: 'u' or 'l'; k 0..1 from right mouthline over top/bottom to left mouthline
        n=(HU if part=='u' else HL)*2-1; k=np.linspace(-1,1,n)
        a=k*np.pi/2; w=max(float(wid(np.sqrt(t))),0); c=float(mid(t)); L=c+float(ml(t))*min(1,1)
        hz=(float(top(np.sqrt(t)))+c-L) if part=='u' else (L-(c-float(bot(np.sqrt(t)))))
        hz=max(hz,0)
        y=w*np.sign(a)*np.abs(np.sin(a))**pe; z=hz*np.abs(np.cos(a))**pe
        z=L+z if part=='u' else L-z
        v=.5+.5*(1-np.abs(k)) if part=='u' else .5-.5*(1-np.abs(k))
        lip=sp.get('lip',.012)*np.exp(-((1-np.abs(k))/.16)**2)*ss(tm*1.12,tm*.8,t)
        y=y+np.sign(a)*lip*ss(0,.006,t)
        return np.stack([np.full(n,float(X(t))),y,z],-1),v
    hinge=(float(X(tm)),float(mid(tm))+float(ml(tm)))
    for part in 'ul':
        P=[ring(t,part) for t in T]; V=np.stack([p[0] for p in P]); vv=np.stack([p[1] for p in P])
        # blunt lip roll at the nose
        U=np.broadcast_to(T[:,None],vv.shape); C=np.zeros(V.shape[:2]+(4,))
        side=np.abs(vv-.5)*2
        if part=='l': C[...,0]=ss(tm*1.45,tm*.7,U+ .35*tm*(1-side))
        else: C[...,1]=ss(tm*2.2,tm*.5,U)
        m.grid(V,body_uv(U,vv),C,flip=(part=='l'))
        # inner mouth
        nin=9; f=np.linspace(0,1,nin); E0=V[:NM,0];E1=V[:NM,-1]
        W=E0[:,None]*(1-f[None,:,None])+E1[:,None]*f[None,:,None]
        hz=np.abs(V[:NM,V.shape[1]//2,2]-E0[:,2]); W[...,2]+=(1 if part=='u' else -1)*(np.sin(np.pi*f)**.7)[None]*hz[:,None]*.62
        UVm=np.stack([.76+.23*np.broadcast_to((T[:NM]/tm)[:,None],(NM,nin)),.26+.23*np.broadcast_to(f,(NM,nin))],-1)
        Ci=np.zeros((NM,nin,4)); Ci[...,0 if part=='l' else 1]=C[:NM,0,0 if part=='l' else 1][:,None]
        m.grid(W,UVm,Ci,flip=(part=='u'))
        if part=='u': up=W[-1].copy()
        else:
            wall=np.stack([up,W[-1]]); m.grid(wall,np.tile([.985,.37],(2,nin,1)),np.zeros((2,nin,4)))
        if sp.get('teeth'):
            nt,tl=sp['teeth']
            for sgn,e in((1,E1),(-1,E0)):
                for q in np.linspace(.04,.86,nt):
                    tq=(q*np.sqrt(tm)); i=np.interp(tq,qs[:NM],np.arange(NM)); a=int(i); fr=i-a; b=min(a+1,NM-1)
                    p=e[a]*(1-fr)+e[b]*fr; p=p*[1,.9,1]; h=tl*(1-.45*q)*(1 if part=='l' else 1.15)*(.75+.5*((int(q*97)%3)/2)); r=h*.24
                    d=-1 if part=='u' else 1
                    ang=np.linspace(0,2*np.pi,6)[:-1]; ba=p+np.stack([np.cos(ang)*r,np.sin(ang)*r*.7,np.full(5,-d*h*.12)],-1)
                    vs=np.vstack([ba,p+[-h*.18,0,d*h]]); fs=[[j,(j+1)%5,5] for j in range(5)]
                    if d<0: fs=[x[::-1] for x in fs]
                    ch=0 if part=='l' else 1; wt=float(np.interp(tq,qs[:NM],C[:NM,0,ch])); c=np.zeros((6,4)); c[:,ch]=wt
                    m.add(vs,np.tile([.53,.03],(6,1))+np.array([[0,0]]*5+[[0,.06]]),c,fs)
    surf=lambda t,k:(ring(t,'u')[0][int(round((k+1)/2*(HU*2-2)))])
    # ---- fins
    def strip(base,tip,u,flag=0,curve_=0.0,nv=9,flw=1.0,curl=None):
        g=np.linspace(0,1,nv); V=base[None]*(1-g[:,None,None])+tip[None]*g[:,None,None]
        if curl is not None: V=V+curl[None]*(np.sin(np.pi*g*.5)**2*g)[:,None,None]
        UV=fin_uv(np.broadcast_to(u,(nv,len(u))),np.broadcast_to(g[:,None],(nv,len(u))))
        C=np.zeros((nv,len(u),4)); C[...,2]=(g[:,None]**1.4)*flw; C[...,3]=flag
        m.grid(V,UV,C)
    for fn in sp.get('fins',[]):
        k=fn['k']; n=fn.get('n',33); u=np.linspace(0,1,n)
        if k in('dorsal','anal'):
            t=fn['a']+(fn['b']-fn['a'])*u; q=np.sqrt(t)
            s=1 if k=='dorsal' else -1; z=mid(t)+(top(q) if s>0 else -bot(q)); base=np.stack([X(t),0*t,z-s*.018],-1)
            h=lin(fn['h'])(u); spk=fn.get('spike',0); ph=u*fn.get('rays',10); saw=1-spk*np.abs(np.sin(np.pi*ph))**.6
            tip=base+np.stack([-fn.get('sweep',.5)*h,0*u,s*h*saw],-1); strip(base,tip,u)
        if k=='tail':
            H=float(top(1)+bot(1))*.42; z=(u*2-1); a=np.abs(z); L=fn['len']; fork=fn.get('fork',.5); sp_=fn['span']
            base=np.stack([np.full(n,X(1)+.03),0*u,mid(1)+z*H+0*u],-1)
            prof=(1-fork)+fork*a**fn.get('fp',1.6); r=1-.12*ss(.86,1,a)-fn.get('scal',.03)*np.abs(np.sin(u*np.pi*fn.get('rays',9)))
            up=1+fn.get('hetero',0)*(z>0)*a
            tip=np.stack([X(1)-L*prof*r*up,0*u,mid(1)+np.sign(z)*a**.85*sp_*up*r],-1)
            curl=np.stack([0*u,0*u,np.sign(z)*a*sp_*fn.get('flare',.12)],-1); strip(base,tip,u,curl=curl,nv=13)
        if k=='pec' or k=='pelvic':
            for sd in(1,-1):
                t0=fn['t']; wbase=fn.get('w',.05); tt=t0+(u-.5)*wbase; lvl=fn['z']
                yy=np.array([float(wid(np.sqrt(q))) for q in tt]); zz=mid(tt)+lvl*bot(np.sqrt(tt))
                yb=yy*np.sqrt(np.clip(1-lvl**2,.05,1))*.93
                base=np.stack([X(tt),sd*yb,zz+(u-.5)*-.02],-1)
                ang=fn.get('ang',-35)+(u-.5)*fn.get('fan',60); a=np.radians(ang); L=fn['len']*(.62+.38*np.sin(np.pi*np.clip(u*.8+.18,0,1)))*(1-fn.get('spike',0)*np.abs(np.sin(np.pi*u*8)))
                out=fn.get('out',.5); d=np.stack([-np.cos(a)*np.sqrt(1-out**2),sd*np.full(n,out),np.sin(a)*np.sqrt(1-out**2)],-1)
                strip(base,base+d*L[:,None],u,flag=1 if k=='pec' else 0,flw=1 if k=='pec' else .5)
    # ---- eyes
    e=sp['eye']; te=e['t']; r=e['r']; ny,nz=30,14
    for sd in(1,-1):
        zc=float(mid(te))+e['z']*float(top(np.sqrt(te))); kk=np.clip(e['z'],-.99,.99)
        yc=float(wid(np.sqrt(te)))*np.sqrt(1-kk**2)-r*e.get('sink',.35)
        th=np.linspace(0,np.pi*.62,nz); ph=np.linspace(0,2*np.pi,ny)
        TH,PH=np.meshgrid(th,ph,indexing='ij'); fwd=np.array([e.get('fwd',.22),sd,.06]); fwd=fwd/np.linalg.norm(fwd)
        ax=np.cross([0,0,1.],fwd); ax/=np.linalg.norm(ax); up=np.cross(fwd,ax)
        D=np.cos(TH)[...,None]*fwd+np.sin(TH)[...,None]*(np.cos(PH)[...,None]*ax*1+np.sin(PH)[...,None]*up)
        c=np.array([X(te),sd*yc,zc]); V=c+D*r
        rr=np.minimum(TH/(np.pi*.5),1)*.122; UV=np.stack([.625+rr*np.cos(PH),.375+rr*np.sin(PH)],-1)
        cc=np.zeros(V.shape[:2]+(4,)); cc[...,1]=float(ss(tm*2.2,tm*.5,te)); m.grid(V,UV,cc)
        lid=e.get('lid',0)
        if lid>0:
            tilt=e.get('tilt',0); upv=np.array([np.sin(tilt),0,np.cos(tilt)]); th2=np.linspace(0,np.pi*.5*lid*1.25,8)
            a1=np.cross(upv,[0,1.,0]); a1/=np.linalg.norm(a1); a2=np.cross(upv,a1)
            TH,PH=np.meshgrid(th2,ph,indexing='ij'); D=np.cos(TH)[...,None]*upv+np.sin(TH)[...,None]*(np.cos(PH)[...,None]*a1+np.sin(PH)[...,None]*a2)
            V=c+D*r*1.09; UV=np.broadcast_to(body_uv(np.array(te),np.array(.5+.5*min(.9,abs(e['z'])+.25))),V.shape[:2]+(2,)); 
            cc=np.zeros(V.shape[:2]+(4,)); cc[...,1]=float(ss(tm*2.2,tm*.5,te)); m.grid(V,UV,cc)
    # ---- angler lure
    if sp.get('lure'):
        t0=.2; p0=np.array([X(t0),0,float(mid(t0)+top(np.sqrt(t0)))-.01]); g=np.linspace(0,1,14)
        px=p0[0]+.02*g+.30*g**2.2; pz=p0[2]+.30*np.sin(g*np.pi*.62); rad=.011*(1-.6*g); an=np.linspace(0,2*np.pi,7)
        V=np.stack([np.stack([px[i]+0*an,rad[i]*np.cos(an),pz[i]+rad[i]*np.sin(an)],-1) for i in range(14)])
        cc=np.zeros((14,7,4)); cc[...,2]=(g**1.5)[:,None]*.5; m.grid(V,np.broadcast_to(body_uv(np.array(.4),np.array(.85)),(14,7,2)),cc)
        th=np.linspace(0,np.pi,9); TH,PH=np.meshgrid(th,np.linspace(0,2*np.pi,12),indexing='ij'); rr=.034
        V=np.stack([px[-1]+rr*np.sin(TH)*np.cos(PH),rr*np.sin(TH)*np.sin(PH),pz[-1]+rr*np.cos(TH)*1.2],-1)
        cc=np.zeros(V.shape[:2]+(4,)); cc[...,2]=.5; m.grid(V,np.tile([.68,.05],(9,12,1)),cc)
    if sp.get('spines'):
        rng=np.random.default_rng(3)
        for _ in range(sp['spines']):
            t=rng.uniform(.24,.86); k=rng.uniform(-1,1); part='u' if rng.random()<.6 else 'l'; V,_v=ring(t,part); j=int((k+1)/2*(len(V)-1)); p=V[j]
            cen=np.array([p[0],0,float(mid(t))]); d=(p-cen); d/=np.linalg.norm(d)+1e-6; d=d+[-.35,0,0]; d/=np.linalg.norm(d); a1=np.cross(d,[1,0,.1]); a1/=np.linalg.norm(a1); a2=np.cross(d,a1)
            an=np.linspace(0,2*np.pi,6)[:-1]; vs=np.vstack([p-d*.008+.008*(np.cos(an)[:,None]*a1+np.sin(an)[:,None]*a2),p+d*.05]); c=np.zeros((6,4))
            m.add(vs,np.tile([.53,.03],(6,1)),c,[[q,(q+1)%5,5] for q in range(5)])
    V,UV,C,F=m.done()
    # normals: area weighted, welded by position for shared shells
    tri=V[F]; fnv=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]); N=np.zeros_like(V)
    for i in range(3): np.add.at(N,F[:,i],fnv)
    key=np.round(V*2e4).astype(np.int64); isb=UV[:,1]>.5
    key=np.hstack([key,isb[:,None]]); _,inv=np.unique(key,axis=0,return_inverse=True); inv=inv.ravel()
    A=np.zeros((inv.max()+1,3)); np.add.at(A,inv,np.where(isb[:,None],N,0)); N=np.where(isb[:,None],A[inv],N)
    N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-12
    return V,UV,C,F,N,hinge

# ------------------------------------------------------------------ painting
S=2; W=1024*S
def col(h): h=h.lstrip('#'); return (np.array([int(h[i:i+2],16) for i in(0,2,4)])/255.)
def noise(shape,cells,seed,oct=4):
    rng=np.random.default_rng(seed); out=np.zeros(shape); amp=1;tot=0
    for o in range(oct):
        cy,cx=max(2,int(cells[0]*2**o)),max(2,int(cells[1]*2**o)); g=rng.random((cy+3,cx+3))
        yy=np.linspace(0,cy,shape[0]);xx=np.linspace(0,cx,shape[1]); yi=yy.astype(int);xi=xx.astype(int); fy=(yy-yi);fx=(xx-xi); fy=fy*fy*(3-2*fy);fx=fx*fx*(3-2*fx)
        a=g[np.ix_(yi,xi)];b=g[np.ix_(yi,xi+1)];c=g[np.ix_(yi+1,xi)];d=g[np.ix_(yi+1,xi+1)]
        out+=amp*((a*(1-fx)+b*fx)*(1-fy[:,None])+(c*(1-fx)+d*fx)*fy[:,None]); tot+=amp; amp*=.5
    return out/tot
def mix(a,b,m): return a*(1-m[...,None])+b*m[...,None]
def paint(sp):
    P=sp['paint']; seed=sum(map(ord,sp['id'])); rgb=np.ones((W,W,3))*.5; em=np.zeros((W,W)); H=np.zeros((W,W)); gl=np.ones((W,W))*.5
    h,w=W//2,W; v=np.linspace(1,0,h)[:,None]*np.ones((1,w)); u=np.linspace(0,1,w)[None]*np.ones((h,1))
    n1=noise((h,w),(4,7),seed); n2=noise((h,w),(18,36),seed+1); n3=noise((h,w),(3,3),seed+5)
    vv=v+(n1-.5)*.16
    c=mix(np.ones((h,w,3))*col(P['belly']),np.ones((h,w,3))*col(P['flank']),ss(.16,.44,vv)); c=mix(c,np.ones((h,w,3))*col(P['back']),ss(.56,.9,vv))
    if 'head' in P: c=mix(c,np.ones((h,w,3))*col(P['head']),ss(.34,.12,u+(n1-.5)*.12)*P.get('headk',.8))
    if 'rear' in P: c=mix(c,np.ones((h,w,3))*col(P['rear']),ss(.55,.95,u+(n1-.5)*.12)*P.get('reark',.8))
    for pt in P.get('pat',[]):
        k=pt['k']; pc=np.ones((h,w,3))*col(pt['c']); a=pt.get('a',1.)
        if k=='bars':
            mk=np.zeros((h,w))
            for (cu,wd) in pt['at']:
                d=np.abs(u-cu+(v-.5)**2*pt.get('bend',.12)+(n1-.5)*.05)/(wd*(.75+.5*np.sin(np.pi*v))); mk=np.maximum(mk,ss(1,.78,d))
                if 'edge' in pt: c=mix(c,np.ones((h,w,3))*col(pt['edge']),ss(1.55,1.35,d)*ss(.8,1.,d)*.95)
        elif k=='lines':
            mk=np.zeros((h,w))
            for (cv,wd) in pt['at']: mk=np.maximum(mk,ss(1,.6,np.abs(v-cv+(n1-.5)*.05+(u-.5)**2*pt.get('bend',0))/wd))
            mk*=ss(pt.get('u0',0),pt.get('u0',0)+.1,u)
        elif k=='spots':
            rng=np.random.default_rng(seed+9); mk=np.zeros((h,w)); asp=pt.get('asp',2.)
            for _ in range(pt['n']):
                cu,cv=rng.uniform(*pt.get('u',(.2,1))),rng.uniform(*pt.get('v',(.45,.98))); r=pt['r']*rng.uniform(.6,1.35)
                d=np.hypot((u-cu)*asp,(v-cv))/r+(n2-.5)*.35; mk=np.maximum(mk,ss(1,.75,d)*(ss(.45,.65,d) if pt.get('ring') else 1))
        elif k=='net': q=noise((h,w),(9,20),seed+21,2); mk=ss(.075,.03,np.abs(q-.5))*ss(.3,.5,v)
        elif k=='mottle': q=noise((h,w),pt.get('cells',(6,13)),seed+33,4); mk=ss(.5,.58,q)*ss(pt.get('v0',.25),pt.get('v0',.25)+.2,v)
        elif k=='mask': mk=ss(pt['w'],pt['w']*.7,np.abs(u-sp['eye']['t']+(v-.7)*.12))*ss(.3,.42,v)
        c=mix(c,pc,mk*a)
        if pt.get('glow'): em[:h]=np.maximum(em[:h],mk*pt['glow'])
    # scales
    sd=sp.get('scale',46); su=u*sd*1.9; sv=v*sd*.62; row=np.floor(sv); ox=(row%2)*.5; fx=(su+ox)%1-.5; fy=sv%1
    def lobe(fx,fy,dy): return np.hypot(fx*1.0,(fy-dy)*.95)
    # overlapping arcs, open toward the tail
    sx=(u*sd*1.5); sy=v*sd*.85; r0=np.floor(sx); oy=(r0%2)*.5; gx=sx-r0; gy=(sy+oy)%1-.5; d=np.sqrt(gy**2*1.25+(gx*.72)**2); sc=ss(.62,.2,d)*.5+ (1-gx)*.18; edge=ss(.10,.0,np.abs(d-.56))
    smask=ss(.24,.36,u+(v-.5)**2*.35)*ss(1.,.93,u)*sp.get('scalek',1.)
    c=c*(1-(edge*.16*smask)[...,None])*(1+(((np.sin(r0*12.9+np.floor(sy+oy)*78.2)*43758.5)%1-.5)*.13*smask)[...,None]); hb=sc*smask*.9-edge*smask*.35
    # gill plate, lateral line, lips
    gu=sp.get('gill',.27)+.055*(1-((v-.46)/.30)**2); gm=ss(.02,.0,np.abs(u-gu))*ss(.32,.22,np.abs(v-.46)); c=c*(1-gm[...,None]*.42); hb-=gm*1.3; hb+=ss(.09,.0,gu-u)*(u<gu)*ss(.32,.2,np.abs(v-.46))*.5
    c=c*(1-(ss(.006,.002,np.abs(v-.60-.06*np.sin(u*3)))*.25*smask)[...,None])
    tm=sp['mouth'][0]; lp=ss(.075,.02,np.abs(v-.5))*ss(tm*1.1,tm*.85,u)
    if 'lip' in P: c=mix(c,np.ones((h,w,3))*col(P['lip']),lp*.85)
    c=c*(1-(ss(.014,.0,np.abs(v-.5))*ss(tm*1.08,tm*.96,u)*.6)[...,None])
    if P.get('blush'): c=mix(c,np.ones((h,w,3))*col(P['blush']),np.exp(-(((u-sp['eye']['t']-.05)/.045)**2+((v-.50)/.075)**2))*.55)
    e=sp['eye']; ev=.5+.5*np.clip(e['z'],0,1)*.86; du=np.hypot((u-e['t'])*BL,(v-ev)*float(curve(sp['top'])(np.sqrt(e['t'])))*2)/e['r']; c=c*(1-(ss(1.5,.95,du)*.45)[...,None])
    c=c*(.86+.28*n2[...,None])*(.93+.14*n3[...,None])
    for ph in P.get('photo',[]):  # photophore rows
        for i in range(ph['n']):
            q=i/(ph['n']-1); cu=ph['u'][0]+(ph['u'][1]-ph['u'][0])*q; cv=ph['v'][0]+(ph['v'][1]-ph['v'][0])*q+ph.get('arc',0)*np.sin(np.pi*q); r=ph['r']*(1-.45*q)
            d=np.hypot((u-cu)*2.1,v-cv)/r; g=np.exp(-d**2*.55); core=ss(1,.6,d); em[:h]=np.maximum(em[:h],np.maximum(core,g*.5)); c=mix(c,np.ones((h,w,3))*col(P['glow']),np.clip(core+.35*g,0,1))
    rgb[:h]=c; H[:h]=hb; gl[:h]=.62-.25*n2+.12*smask
    # fins
    q=W//2; fv=np.linspace(1,0,q)[:,None]*np.ones((1,q)); fu=np.linspace(0,1,q)[None]*np.ones((q,1)); fc=mix(np.ones((q,q,3))*col(P['fin0']),np.ones((q,q,3))*col(P['fin1']),ss(.05,.85,fv+(noise((q,q),(3,5),seed+7)-.5)*.3))
    if 'fin2' in P: fc=mix(fc,np.ones((q,q,3))*col(P['fin2']),ss(.80,.93,fv+(noise((q,q),(4,9),seed+8)-.5)*.1))
    ray=np.abs(((fu*26)%1)-.5)*2; ry=ss(.55,1,ray); fc=fc*(.72+.42*ry[...,None]); fc=fc*(.55+.45*ss(0,.25,fv))[...,None]
    if P.get('finspots'): 
        sv_=((fv*6)%1-.5);su_=((fu*13+np.floor(fv*6)*.5)%1-.5); sm=ss(.32,.2,np.hypot(sv_,su_))*ss(.2,.4,fv); fc=mix(fc,np.ones((q,q,3))*col(P['finspots']),sm*.8)
    rgb[q:,:q]=fc; H[q:,:q]=ry*.9; gl[q:,:q]=.35; fe=P.get('finglow',0); em[q:,:q]=np.maximum(em[q:,:q],fe*ss(.7,1,fv)*(.4+.6*ry))
    # eye
    g=W//4; yy,xx=np.mgrid[0:g,0:g]; yy=(yy/g-.5)*2;xx=(xx/g-.5)*2; r=np.hypot(xx,yy); a=np.arctan2(yy,xx); ec=np.ones((g,g,3))*col(P.get('sclera','#e9eef0')); ir=P.get('irisr',.52); pr=P.get('pupilr',.30)
    ic=mix(np.ones((g,g,3))*col(P['iris1']),np.ones((g,g,3))*col(P['iris0']),ss(pr,ir,r)); ic=ic*(.8+.4*(np.abs(np.sin(a*23+np.sin(a*7)*2))**.7)[...,None]); ic=ic*(1-.55*ss(.4,-.7,yy))[...,None]*1.15
    ec=ec*(1-.35*ss(.5,.95,r))[...,None]; ec=mix(ec,ic,ss(ir+.02,ir-.02,r)); ec=mix(ec,ec*.12,ss(.05,.0,np.abs(r-ir))*.8)
    pw=np.hypot(xx/P.get('slit',1.),yy); ec=mix(ec,np.zeros((g,g,3))+.012,ss(pr+.025,pr-.025,pw))
    ec=mix(ec,np.ones((g,g,3)),ss(.105,.075,np.hypot(xx+.17,yy+.19))); ec=mix(ec,np.ones((g,g,3))*.8,ss(.055,.035,np.hypot(xx-.15,yy-.17)))
    rgb[W//2:W//2+g,W//2:W//2+g]=np.clip(ec,0,1); gl[W//2:W//2+g,W//2:W//2+g]=1; 
    if P.get('eyeglow'): em[W//2:W//2+g,W//2:W//2+g]=ss(ir,ir-.1,r)*ss(pr-.02,pr+.04,pw)*P['eyeglow']
    mu=np.linspace(0,1,g)[None]*np.ones((g,1)); mc=mix(np.ones((g,g,3))*col(P.get('mouth0','#c9566a')),np.ones((g,g,3))*col('#1a040b'),ss(.05,.85,mu)); rgb[W//2:W//2+g,W//2+g:]=mc; gl[W//2:W//2+g,W//2+g:]=.7
    b=W//8; rgb[W-2*b:,W//2:W//2+2*b]=np.array([.96,.93,.84]); gl[W-2*b:,W//2:W//2+2*b]=.8
    rgb[W-2*b:,W//2+b:W//2+2*b]=col(P.get('glow','#7dfcff')); em[W-2*b:,W//2+b:W//2+2*b]=1
    dn=lambda a:a.reshape(1024,S,1024,S,*a.shape[2:]).mean((1,3))
    H=gaussian_filter(H,1.2); gy,gx=np.gradient(H); k=2.2*S; nx,ny=-gx*k,gy*k; l=np.sqrt(nx*nx+ny*ny+1); N=np.stack([nx/l*.5+.5,ny/l*.5+.5,1/l*.5+.5],-1)
    rgb,em,N,gl=map(dn,(np.clip(rgb,0,1),np.clip(em,0,1),N,np.clip(gl,0,1)))
    u8=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8)
    Image.fromarray(np.dstack([u8(rgb),u8(em)]),'RGBA').save(f"{OUT}/{sp['id']}_c.png"); Image.fromarray(np.dstack([u8(N[...,0]),u8(N[...,1]),u8(gl)]),'RGB').save(f"{OUT}/{sp['id']}_n.png")

from species import SPECIES
if __name__=='__main__':
    only=sys.argv[1:]
    for sp in SPECIES:
        if only and sp['id'] not in only: continue
        V,UV,C,F,N,h=build(sp); paint(sp)
        np.savez(f"{OUT}/{sp['id']}.npz",V=V,UV=UV,C=C,F=F,N=N,h=np.array(h))
        # Unity: (x,z,y), winding reversed
        with open(f"{OUT}/{sp['id']}.bytes",'wb') as f:
            np.array([len(V),len(F)],np.int32).tofile(f); np.array(h,np.float32).tofile(f)
            V[:,[0,2,1]].astype(np.float32).tofile(f); N[:,[0,2,1]].astype(np.float32).tofile(f); UV.astype(np.float32).tofile(f); C.astype(np.float32).tofile(f); F[:,::-1].astype(np.int32).tofile(f)
        print(sp['id'],len(V),'v',len(F),'t bounds',V.min(0).round(2),V.max(0).round(2),flush=True)
