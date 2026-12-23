"""The iron ship: a rusted freighter that never reached the floor. She hangs between two peaks, and her chains still reach down into the dark.
  build.sh iron.py:iron_ship ; build.sh iron.py:iron_chain ; then env.py:terrain, which carves both into the collision field.
Ship space: x along her (bow at +32), y to port, z up from the keel. Placed by SHIP."""
import sys,os,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *
from mathutils import Matrix, Euler
from mathutils.bvhtree import BVHTree
SHIP=dict(p=(17,-69.5,-117.2),yaw=5,roll=-15,pitch=-8); L=32.; ROUND=2.2
HATCH=[(-26.5,-20.5),(-18.5,-13.5),(9.5,15.5),(18.5,23.5)]; HOUSE=(-11.5,-2.5)
# where each chain leaves the ship, and how far the current has carried its foot
CHAINS=[((26.5,4.6,8.0),(1.5,5.)),((25.5,-4.4,8.0),(-1.5,2.)),((16.5,6.0,8.6),(-2.,6.5)),((8.8,6.0,5.0),(1.,9.)),((1.5,6.2,8.4),(4.,12.)),((-29.5,3.6,9.2),(-3.,5.))]
def turnm(c=SHIP): return np.array((Matrix.Translation(c['p'])@Euler([math.radians(c.get(k,0)) for k in('roll','pitch','yaw')]).to_matrix().to_4x4()))
def out(v,M=None): M=turnm() if M is None else M; return np.asarray(v,float)@M[:3,:3].T+M[:3,3]
def height(u): u=np.asarray(u,float); return 8.5+u*u*np.where(u>0,2.0,1.2)
def half(u,h): u=np.asarray(u,float); return 5.6*(1-np.abs(u)**np.where(u>0,3.4,4.5)*np.where(u>0,.985,.72))*(1-(.62*ss(.52,1,u)+.62*ss(.66,1,-u))*(1-np.clip(h,0,1))**1.2)
def section(u,v):
    """A point of her side: v runs from the keel line round the bilge and up to the deck."""
    H=height(u); v=np.asarray(v,float); a=np.clip((v-.24)/.14,0,1)*np.pi/2; z=np.where(v<.24,0,np.where(v<.38,ROUND*(1-np.cos(a)),ROUND+(H-ROUND)*(v-.38)/.62)); w=half(u,z/H); return np.stack([u*L+ss(.8,1,u)*z*.16,np.where(v<.24,(w-ROUND*.8)*v/.24,np.where(v<.38,w-ROUND*.8*(1-np.sin(a)),w)).clip(.05),z],-1)
WOUND=[(.10,1,.62,.19,.52),(.14,-1,.70,.14,.40),(-.62,1,.52,.09,.13),(.60,1,.60,.07,.11),(-.30,-1,.45,.10,.12)]     # u, side, v, half sizes: torn holes
def torn(u,s,v): d=9+0*u*v; [d.__setitem__(Ellipsis,np.minimum(d,np.hypot((u-a)/r,(v-c)/q)-1)) for a,b,c,r,q in WOUND if b==s]; return d+.20*noise3(np.stack([u*14,v*7,0*u+s*3],-1),1.,5,3)
def iron(Q):
    """Her walls, decks and house as simple volumes for the collision field."""
    x,y,z=Q[...,0],Q[...,1],Q[...,2]; u=np.clip(x/L,-1,1); H=height(u); w=half(u,z/H); qy,qz=np.abs(y)-w+ROUND,np.abs(z-H/2)-H/2+ROUND; d=np.hypot(np.maximum(qy,0),np.maximum(qz,0))+np.minimum(np.maximum(qy,qz),0)-ROUND; d=np.maximum(d,np.abs(x)-L); shell=np.abs(d)-.6; v=.38+.62*np.clip((z-ROUND)/(H-ROUND),-.5,1); 
    for a,b,c,r,q in WOUND: shell=np.maximum(shell,-np.maximum((np.hypot((u-a)/r,(v-c)/q)-1)*3.,-y*b-1.))
    deck=np.maximum(np.maximum(np.abs(z-H)-.6,np.abs(y)-w),np.abs(x)-L); hole=1e3+0*x
    for a,b in HATCH: hole=np.minimum(hole,np.maximum(np.abs(x-(a+b)/2)-(b-a)/2-.1,np.abs(y)-3.0))
    hole=np.minimum(hole,(np.hypot((x-3.4)/6.2,(y-3)/5)-1)*4); shell=np.maximum(shell,-np.maximum(hole,-(z-H+1.6))); deck=np.maximum(deck,-hole); house=np.maximum(np.maximum(np.abs(x+7)-4.6,np.abs(y)-4.2),np.maximum(z-15.2,8-z)); fun=np.maximum(np.hypot(x+8.4,y)-1.5,np.maximum(z-21.5,14-z)); mast=np.minimum(np.maximum(np.hypot(x-17,y)-.7,np.maximum(z-25,8-z)),np.maximum(np.hypot(x+19.5,y)-.7,np.maximum(z-22,8-z))); wall=np.minimum(np.abs(x+12.5),np.abs(x-17))-.6; wall=np.maximum(np.maximum(wall,d),-(np.hypot(y,z-4.2)-2.8)); return np.minimum(np.minimum(np.minimum(shell,deck),np.minimum(house,fun)),np.minimum(mast,wall))
def path(k,floorz,n=60):
    """The line one chain hangs along, in the world: straight down at first, then drifting to its foot."""
    a,(dx,dy)=CHAINS[k]; T=out(a); g=np.linspace(0,1,n); z1=floorz-.4; return np.stack([T[0]+dx*g**1.7,T[1]+dy*g**1.7,T[2]+(z1-T[2])*g],-1)
def feet(): return json.load(open(SRC+'place/iron_feet.json'))
def links(P):
    """Collision for the chains, in the world."""
    d=1e3+0*P[...,0]
    for k,z in enumerate(feet()):
        C=path(k,z,9)
        for a,b in zip(C,C[1:]): e=b-a; h=np.clip(((P-a)@e)/(e@e),0,1); d=np.minimum(d,np.linalg.norm(P-a-h[...,None]*e,axis=-1)-.75)
    return d
def boxuv(o,size=3.2):
    """Rust plates laid on by the side each face looks to."""
    me=o.data; v=points(o); lay=me.uv_layers.get('UV') or me.uv_layers.new(name='UV'); n=len(me.loops); vi=np.empty(n,np.int32); me.loops.foreach_get('vertex_index',vi); nf=len(me.polygons); N=np.empty(nf*3,np.float32); me.polygons.foreach_get('normal',N); tot=np.empty(nf,np.int32); me.polygons.foreach_get('loop_total',tot); ax=np.repeat(np.argmax(np.abs(N.reshape(-1,3)),1),tot); p=v[vi]/size; uv=np.where((ax==0)[:,None],p[:,[1,2]],np.where((ax==1)[:,None],p[:,[0,2]],p[:,[0,1]])); lay.data.foreach_set('uv',uv.astype(np.float32).ravel())
def sheetmesh(name,P,keep,ob):
    """A plate: a grid with some of its cells gone."""
    a,b=P.shape[:2]; i=np.arange(a*b).reshape(a,b); F=np.stack([i[:-1,:-1],i[:-1,1:],i[1:,1:],i[1:,:-1]],-1)[keep]; u,k=np.unique(F,return_inverse=True); o=mesh(name,P.reshape(-1,3)[u],k.reshape(-1,4),None); ob.append(o); return o
def slab(name,c,s,ob,rot=(0,0,0)): 
    V=[(i*s[0]/2,j*s[1]/2,k*s[2]/2) for i in(-1,1) for j in(-1,1) for k in(-1,1)]; R=np.array(Euler(rot).to_matrix()); o=mesh(name,np.array(V)@R.T+c,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],None,smooth=False); ob.append(o); return o
def rod(name,P,r,ob,sides=6): o=tube(name,np.array(P,float),r,sides); ob.append(o); return o
def occlude(o,rays=18,far=7.,seed=4):
    o.data.calc_loop_triangles(); f=np.empty(len(o.data.loop_triangles)*3,np.int32); o.data.loop_triangles.foreach_get('vertices',f); V=points(o); n=np.empty(len(V)*3,np.float32); o.data.vertex_normals.foreach_get('vector',n); n=n.reshape(-1,3).astype(float); bv=BVHTree.FromPolygons(V.tolist(),f.reshape(-1,3).tolist()); r=np.random.default_rng(seed).normal(size=(rays,3)); r/=np.linalg.norm(r,axis=1,keepdims=True); ao=np.zeros(len(V))
    # plates are open on both sides: take the freer one
    for i in range(len(V)):
        c=[0,0]; m=[0,0]
        for d in r: k=0 if d@n[i]>0 else 1; m[k]+=1; c[k]+=bv.ray_cast(Vector(V[i]+n[i]*(.07 if k==0 else -.07)),Vector(d),far)[0] is None
        ao[i]=max(c[0]/max(m[0],1),c[1]/max(m[1],1)*.8)
    return V,n,ao
def iron_ship():
    rng=np.random.default_rng(21); ob=[]; drip=[]; M=turnm(); down=M[:3,:3].T@np.array([0,0,-1.])
    # ---- plating, torn where she broke
    us=np.r_[np.linspace(-1,-.30,24),np.linspace(-.27,.38,40),np.linspace(.42,1,20)]; vs=np.r_[0,.12,.24,.29,.335,np.linspace(.38,1,17)]
    for s in(1,-1):
        U,V_=np.meshgrid(us,vs,indexing='ij'); P=section(U,V_)*[1,s,1]; t=torn(U,s,V_); lip=np.exp(-np.maximum(t,0)*5.); P[...,1]+=s*lip*(.55+.9*noise3(P,.5,3,2)); P[...,2]-=lip*.35*np.abs(noise3(P,.7,9,2)); P+=noise3(P,.30,13,3)[...,None]*np.array([0,.16*s,0]); c=(t[:-1,:-1]+t[1:,1:]+t[:-1,1:]+t[1:,:-1])/4; keep=c>.0; sheetmesh('Plate',P,keep,ob)
        e=np.argwhere((c<.22)&(c>0)); [drip.append((P[i,j],rng.uniform(.5,2.2))) for i,j in e if rng.random()<.55]; [drip.append((P[i,-1]+[0,s*.05,-.1],rng.uniform(.5,2.0))) for i in range(len(us)) for _ in range(2) if keep[min(i,len(us)-2),-1] and rng.random()<.6]
        # ribs, stringers and the bulwark
        for x in np.arange(-29.4,29.5,2.1):
            v=np.linspace(.05,1,12); C=section(x/L+0*v,v)*[1,s,1]; C[:,1]-=s*.32; tt=torn(x/L+0*v,s,v); k=len(v) if tt.min()>0 else max(5,int(np.argmax(tt<rng.uniform(-.6,.05)) or len(v))); C=C[:k]; C[-1]+=[rng.uniform(-.5,.5) if k<12 else 0,0,0]; rod('Rib',C,.17,ob,4)
        for v in(.55,.78): u=np.linspace(-.96,.95,40); C=section(u,v+0*u)*[1,s,1]-[0,s*.25,0]; ok=torn(u,s,v+0*u)>-.12; b=np.flatnonzero(np.diff(np.r_[0,ok,0])); [rod('Stringer',C[i:j],.13,ob,4) for i,j in zip(b[::2],b[1::2]) if j-i>2]
        u=np.linspace(-.99,.985,46); C=section(u,1+0*u)*[1,s,1]; ok=torn(u,s,1+0*u)>.05; b=np.flatnonzero(np.diff(np.r_[0,ok,0]))
        for i,j in zip(b[::2],b[1::2]):
            if j-i<3: continue
            rod('Sheer',C[i:j]+[0,0,.05],.20,ob,5); q=C[i:j]+[0,-s*.12,1.05]; q[:,2]+=.10*noise3(q,.6,8,2); rod('Rail',q,.055,ob,4); rod('Wire',q-[0,0,.45],.03,ob,3); [rod('Post',[C[k],q[k-i]],.05,ob,4) for k in range(i,j)]; [drip.append((q[k-i],rng.uniform(.25,.9))) for k in range(i,j) if rng.random()<.7]
        # portholes: a proud ring round a hole that swallows light
        for x in np.r_[np.arange(-28,-12,2.6),np.arange(11,27,2.6)]:
            p=section(np.array(x/L),np.array(.80))*[1,s,1]; a=np.linspace(0,TAU,11); w=float(half(x/L+.02,.7)-half(x/L-.02,.7))/(.04*L); T=np.array([1,s*w,0]); T/=np.linalg.norm(T); 
            if torn(np.array([x/L]),s,np.array([.80]))[0]<.1: continue
            rod('Port',p+np.array([0,s*.10,0])+.36*(np.cos(a)[:,None]*T+np.sin(a)[:,None]*[0,0,1.]),.075,ob,4); o=mesh('Dark',p+np.array([0,s*.09,0])+.34*(np.cos(a[:-1])[:,None]*T+np.sin(a[:-1])[:,None]*[0,0,1.]),[list(range(10))],None); ob.append(o); drip.append((p+[0,s*.1,-.4],rng.uniform(.4,1.3)))
        # raised ends
        for a,b,h in((.76,1.0,2.2),(-1.0,-.80,2.0)): u=np.linspace(a,b,9); Q=section(u,1+0*u)*[1,s,1]; sheetmesh('End',np.stack([Q,Q+[0,0,h*.5],Q+[0,s*.1,h]],1),np.ones((8,2),bool),ob); [drip.append((q+[0,0,h],rng.uniform(.4,1.4))) for q in Q[::2]]
        # davits that still wait for their boat
        for x in(-10.2,-7.0,-3.8): g=np.linspace(0,1,8); rod('Davit',np.stack([0*g+x,s*(4.7+.1*g+1.5*ss(.55,1,g)),8.7+4.4*np.sin(g*1.75)],-1),.12,ob,5)
    # ---- decks with open hatches; the middle has fallen in
    x=np.linspace(-L*.985,L*.985,72); g=np.linspace(-1,1,13); X,G=np.meshgrid(x,g,indexing='ij'); u=X/L; w=half(u,1+0*u)*.99; D=np.stack([X,G*w,height(u)+.12-.10*G*G],-1); hole=np.zeros(X.shape,bool)
    for a,b in HATCH: hole|=(X>a)&(X<b)&(np.abs(D[...,1])<2.7)
    fall=np.hypot((X-3.4)/6.4,(D[...,1]-3)/5.4)-1+.25*noise3(D,.5,17,3); D[...,2]-=np.exp(-np.maximum(fall,0)*2.2)*1.7*(.6+.6*noise3(D,.4,19,2)); keep=~(hole[:-1,:-1]&hole[1:,1:]&hole[1:,:-1]&hole[:-1,1:])&((fall[:-1,:-1]+fall[1:,1:])/2>0); sheetmesh('Deck',D,keep,ob)
    for a,b,z in((.76,.985,2.2),(-.985,-.80,2.0)): u=np.linspace(a,b,9); X,G=np.meshgrid(u,np.linspace(-1,1,7),indexing='ij'); sheetmesh('EndDeck',np.stack([X*L,G*half(X,1+0*X),height(X)+z],-1),np.ones((8,6),bool),ob); uu=a if a>0 else b; w=float(half(uu,1.)); slab('EndWall',(uu*L,0,float(height(uu))+z/2),(.18,2*w,z),ob); [slab('Door',(uu*L-(.13 if a>0 else -.13),y,float(height(uu))+.95),(.12,.95,1.7),ob) for y in(-2,2.2)]
    for a,b in HATCH: h=float(height((a+b)/2/L)); [slab('Coaming',((a+b)/2,s*2.75,h+.45),(b-a+.3,.18,1.1),ob) for s in(1,-1)]; [slab('Coaming',(q,0,h+.45),(.18,5.5,1.1),ob) for q in(a,b)]; [rod('Beam',[(q,-2.7,h+.7),(q+rng.uniform(-.5,.5),0,h+.55-rng.uniform(0,.8)),(q,2.7,h+.7)],.16,ob,4) for q in np.linspace(a,b,4)[1:-1]]
    for q in(-12.5,17.): u=q/L; a=np.linspace(-np.pi,np.pi,25); r=2.8; H=float(height(u)); w=float(half(u,.6)); rr=1/np.maximum(np.abs(np.cos(a))/w,np.abs(np.sin(a))/(H/2)); C=np.stack([q+0*a,np.cos(a)*r,4.2+np.sin(a)*r],-1); E=np.stack([q+0*a,np.cos(a)*rr,H/2+np.sin(a)*rr],-1); sheetmesh('Wall',np.stack([C,E],1),np.ones((24,1),bool),ob)
    # ---- the house: three storeys, windows gone dark, bridge wings, a leaning funnel
    def storey(x0,x1,y,z0,z1,win): slab('House',((x0+x1)/2,0,(z0+z1)/2),(x1-x0,2*y,z1-z0),ob); slab('Eave',((x0+x1)/2,0,z1+.06),(x1-x0+.9,2*y+.9,.14),ob); [slab('Dark',(x1+.03,q,z0+(z1-z0)*.58),(.10,.9,.75),ob) for q in np.linspace(-y+.9,y-.9,win)]; [slab('Dark',(q,s*(y+.03),z0+(z1-z0)*.58),(.9,.10,.75),ob) for s in(1,-1) for q in np.linspace(x0+1,x1-1,max(2,win-1))]; [drip.append((np.array([q,s*(y+.45),z1]),rng.uniform(.4,1.6))) for s in(1,-1) for q in np.linspace(x0-.4,x1+.4,9)]; [drip.append((np.array([x1+.45,q,z1]),rng.uniform(.4,1.5))) for q in np.linspace(-y,y,8)]
    storey(-11.5,-2.6,4.2,8.6,11.2,6); storey(-10.6,-3.2,3.5,11.2,13.6,5); storey(-7.4,-3.6,2.9,13.6,15.6,5); slab('Wing',(-4.6,0,13.72),(1.9,10.6,.16),ob); [rod('WingPost',[(-4.6,s*5.1,13.7),(-4.6,s*4.9,8.7)],.09,ob,5) for s in(1,-1)]; [slab('WingFace',(-4.6,s*5.25,14.2),(1.9,.10,1.),ob) for s in(1,-1)]
    a=np.arange(17)/16*TAU; F=np.stack([np.stack([-8.6-.10*(z-13)+np.cos(a)*1.55*k,np.sin(a)*1.15*k,0*a+z],-1) for z,k in((13.4,1),(16,1),(18.6,1),(18.7,1.05),(19.2,1.05),(19.3,1),(20.8,1),(21,1.07),(21.2,.92),(19,.90))]); sheetmesh('Funnel',F,np.ones((9,16),bool),ob); [drip.append((F[7,i],rng.uniform(.5,1.6))) for i in range(0,16,2)]
    for x,y in((-1.4,2.6),(-1.4,-2.6),(-12.6,3.),(-12.6,-3.)): g=np.linspace(0,1,8); rod('Cowl',np.stack([x+.75*ss(.55,1,g),y+0*g,8.6+2.3*np.sin(np.minimum(g*1.6,1.5))],-1),np.interp(g,[0,.6,.85,1],[.26,.27,.40,.58]),ob,8)
    # ---- masts, booms brought down across the hatches, slack stays
    def boom(a,b,r): rod('Boom',np.array(a)+(np.array(b)-a)*np.linspace(0,1,5)[:,None],np.linspace(r,r*.7,5),ob,6)
    def stay(a,b,sag): q=np.linspace(0,1,9)[:,None]; C=np.array(a)*(1-q)+np.array(b)*q+down*sag*4*q*(1-q); rod('Stay',C,.045,ob,3); [drip.append((c,rng.uniform(.3,1.1))) for c in C[1:-1] if rng.random()<.8]
    for x,h in((17.,25.),(-19.5,22.)): z=float(height(x/L)); boom((x,0,z),(x-.3,.2,h),.42); rod('Yard',[(x,-2.6,h-4.6),(x,0,h-4.4),(x,2.6,h-4.6)],.16,ob,5); slab('Table',(x,0,z+1.2),(1.7,3.4,.2),ob); [slab('Winch',(x+q,s*1.5,z+.5),(.9,1.1,.8),ob) for q in(-1.8,1.8) for s in(1,-1)]
    boom((17.8,1.4,10.2),(9.2,2.6,12.6),.22); boom((16.4,-1.4,10.2),(8.6,-5.2,9.6),.22); boom((17.8,-1.2,10.4),(25.4,-1.0,15.),.22); boom((-18.8,1.4,10.),(-12.6,5.6,10.4),.20); boom((-20.4,-1.2,10.),(-27.4,-2.4,14.6),.20)
    stay((16.9,.2,24.),(31.,0,13.4),1.7); stay((16.9,.2,24.),(-5.4,0,16.),3.2); stay((-19.7,.2,21.4),(-9.8,0,20.8),1.4); [stay((16.8,s*.2,21),(13.4+2.6*k,s*5.4,9.1),.35) for s in(1,-1) for k in range(3)]; [stay((-19.7,s*.2,18.6),(-22.6+2.4*k,s*5.3,9.1),.3) for s in(1,-1) for k in range(3)]
    # ---- stem, rudder, screw, anchors
    u=np.linspace(0,1,10); rod('Stem',np.stack([L+.05+.16*u*10.5,0*u,u*12.6],-1),.26,ob,5); rod('Keel',[(-L*.95,0,-.1),(0,0,-.15),(L*.97,0,-.1)],.32,ob,4); slab('Rudder',(-L-1.1,0,3.6),(2.1,.32,5.6),ob,(0,0,.35)); rod('RudderPost',[(-L-.1,0,.4),(-L-.1,0,8.6)],.2,ob,5); hub=np.array([-L+.75,0,2.7]); rod('Hub',[hub-[1.2,0,0],hub-[.9,0,0],hub+[1.4,0,0]],[.1,.42,.34],ob,8)
    for k in range(4): a=k/4*TAU+.4; e,f=np.array([0,np.cos(a),np.sin(a)]),np.array([0,-np.sin(a),np.cos(a)]); g=np.linspace(0,1,6)[:,None]; tw=1.0-.6*g; ch=.35+.75*np.sin(g*2.7); A=(f*np.cos(tw)+np.array([1.,0,0])*np.sin(tw))*ch; C=hub-[.55,0,0]+e*(.3+2.1*g); sheetmesh('Blade',np.stack([C-A*.5,C+A*.5],1),np.ones((5,1),bool),ob)
    for s in(1,-1): p=section(np.array(.84),np.array(.86))*[1,s,1]+[0,s*.45,0]; rod('Shank',[p,p-[0,0,2.6]],.18,ob,6); w=np.linspace(-1.2,1.2,9); rod('Flukes',p-[0,0,2.7]+np.stack([1.25*np.sin(w),0*w,.9-.9*np.cos(w)],-1),.17*np.cos(w*.8)+.05,ob,5); a=np.linspace(0,TAU,11); rod('Hawse',p+np.array([0,-s*.3,0])+.45*np.stack([np.cos(a),0*a,np.sin(a)],-1),.12,ob,5)
    # ---- rusticles: iron that drips like wax, straight down whatever way she leans
    for p,l in drip:
        l=l*rng.uniform(.7,1.2); g=np.linspace(0,1,4); k=rng.uniform(.05,.12)*(.7+l*.35); C=np.asarray(p,float)+down*(l*g)[:,None]+np.array([rng.normal(0,.05),rng.normal(0,.05),0])*np.sin(g*3)[:,None]; o=tube('Drip',C,k*np.array([1.,.95,.6,.08]),3,caps=False); ob.append(o)
    dark={o.name for o in ob if o.name.startswith('Dark')}; n=[(o.name.startswith('Dark'),o.name.startswith('Drip'),len(o.data.vertices)) for o in ob]; tag=np.concatenate([np.full(c,2 if a else 1 if b else 0) for a,b,c in n]); weigh={}; [weigh.__setitem__(o.name.split('.')[0],weigh.get(o.name.split('.')[0],0)+sum(len(f.vertices)-2 for f in o.data.polygons)) for o in ob]; print('WEIGHT',sum(weigh.values()),sorted(weigh.items(),key=lambda t:-t[1])[:12],flush=True)
    o=join(ob,'iron_ship'); boxuv(o); triangulate(o); V,N,ao=occlude(o); up=N@-down; W=out(V); tone=.5+.5*noise3(V,.22,71,3); grow=np.clip(.5+.5*noise3(V,.30,73,3)+.22*np.abs(up)-.10,0,1); ao=.12+.88*ao; ao[tag==2]=.02; tone[tag==1]=np.minimum(1,tone[tag==1]+.35); grow[tag>0]=0
    # what settled on her: life where she faces up
    items=[]; free=np.flatnonzero((np.abs(up)>.72)&(ao>.62)&(tag==0)); rng.shuffle(free); took=[]
    for name,count,gap,s in(('coral_fan',26,4.2,(.8,1.9)),('anemone',44,2.6,(.5,1.2)),('glass_sponge',12,5.,(.6,1.2))):
        k=0
        for i in free:
            if k>=count: break
            p=W[i]
            if any(np.sum((p-q)**2)<gap*gap for q in took): continue
            took.append(p); k+=1; q=np.array([rng.normal(0,.18),rng.normal(0,.18),1.]); q/=np.linalg.norm(q); c=rng.uniform(*s); items.append(dict(n=name,p=[round(float(t),2) for t in(p-q*.08)[[0,2,1]]],u=[round(float(t),3) for t in q[[0,2,1]]],r=round(float(rng.uniform(0,360)),1),s=round(float(c),2)))
    os.makedirs(SRC+'place',exist_ok=True); json.dump(items,open(SRC+'place/iron_life.json','w')); setattr_(o,'K',np.stack([ao,tone,grow,1+0*ao],-1)); o.data.vertices.foreach_set('co',W.astype(np.float32).ravel()); o.data.update(); export(o,'iron_ship'); o.data.materials.append(rust()); picture(o,'iron_ship',(((-.75,1,.22),(17,-68,-108),52),((.55,1,-.35),(26,-66,-110),40),((.1,1,.5),(18,-68,-108),46),((-.1,.9,.12),(20,-66,-110),22))); bpy.context.preferences.filepaths.save_version=0; bpy.ops.wm.save_as_mainfile(filepath=SRC+'place/iron_ship.blend',compress=True)
def rust():
    m=Mat('Rust'); a=m.noise(.9,7,.65,warp=.4); b=m.noise(4,5); m.col=m.mix(m.mix('#2a1710','#8a431c',a.step(.32,.62)),'#c9772e',(a*b).step(.30,.42)*.6); m.rough=.8; m.bump=a*.6+b*.4; m.depth=.08; return m.done()
def picture(o,name,views):
    s=bpy.context.scene; w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.020,.055,.085,1); l=bpy.data.lights.new('s','SUN'); l.energy=1.4; l.color=(.55,.85,1); l.angle=.4; q=bpy.data.objects.new('s',l); q.rotation_euler=(.5,.2,0); bpy.context.collection.objects.link(q); light((0,-38,-104),(18,-66,-112),9000,(1,.86,.66),4.); cd=bpy.data.cameras.new('c'); cd.lens=30; cd.clip_end=2e3; c=bpy.data.objects.new('c',cd); bpy.context.collection.objects.link(c); s.camera=c; s.cycles.samples=24; os.makedirs(PRE,exist_ok=True)
    for i,(d,at,r) in enumerate(views): d=np.array(d,float); d/=np.linalg.norm(d); c.location=np.array(at)+d*r; c.rotation_euler=look_at(tuple(c.location),at); s.render.filepath=f'{PRE}{name}_{i}.png'; bpy.ops.render.render(write_still=True)
def iron_chain():
    """Six anchor chains. Each link is forged with a stud across it; every other one is turned a quarter. K.a = how far this point may swing."""
    F=np.load(SRC+'place/field_bare.npy').astype(np.float32); LO=np.array([-110,-110,-172]); foot=[]; ob=[]; rng=np.random.default_rng(9)
    for k,(a,(dx,dy)) in enumerate(CHAINS):
        T=out(a); z=T[2]-6
        while z>-168:      # the first rock under this chain
            g=(T[2]-z)/45; i=np.floor(np.array([T[0]+dx*min(g,1.2)**1.7,T[1]+dy*min(g,1.2)**1.7,z])-LO).astype(int)
            if F[tuple(np.clip(i,0,np.array(F.shape)-1))]<0: break
            z-=.5
        foot.append(float(z))
    os.makedirs(SRC+'place',exist_ok=True); json.dump(foot,open(SRC+'place/iron_feet.json','w')); print('feet',np.round(foot,1),'length',[round(float(out(a)[2]-z),1) for (a,_),z in zip(CHAINS,foot)],flush=True)
    A=np.arange(13)/12*TAU; ring=np.stack([np.sign(np.cos(A))*np.minimum(np.abs(np.cos(A))*1.28,1.)*0+np.cos(A)*1.0,np.sin(A)*.62],-1); ring[:,0]*=1.02; ring[:,1]*=1+.12*np.abs(np.sin(A)); PITCH=1.52
    for k,z in enumerate(foot):
        C=path(k,z,200); s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(C,axis=0),axis=1))]; n=int(s[-1]/PITCH); parts=[]
        for j in range(n+1):
            q=min(j*PITCH,s[-1]); p=np.array([np.interp(q,s,C[:,i]) for i in range(3)]); e=np.array([np.interp(min(q+.4,s[-1]),s,C[:,i])-np.interp(max(q-.4,0),s,C[:,i]) for i in range(3)]); e/=np.linalg.norm(e); b=np.cross(e,[np.cos(k*1.7),np.sin(k*1.7),0]); b/=np.linalg.norm(b); c=np.cross(e,b); w=(j%2)*np.pi/2+rng.normal(0,.16)+k; f=b*np.cos(w)+c*np.sin(w); R=p+ring[:-1,:1]*e+ring[:-1,1:]*f; nn=np.cross(e,f); m=5; h=np.arange(m)/m*TAU; o_=(R-p); o_/=np.linalg.norm(o_,axis=1,keepdims=True); rr=.185*(1+.20*rng.normal(0,.5,12)); P=R[:,None]+rr[:,None,None]*(np.cos(h)[None,:,None]*o_[:,None]+np.sin(h)[None,:,None]*nn); i=np.arange(12*m).reshape(12,m); i2=np.roll(i,-1,0); F_=np.stack([i,np.roll(i,-1,1),np.roll(i2,-1,1),i2],-1).reshape(-1,4); parts.append(mesh('Link',P.reshape(-1,3),F_,None)); parts.append(tube('Stud',[p-f*.60,p-f*.12,p+f*.12,p+f*.60],[.15,.10,.10,.15],5,caps=False))
            if rng.random()<.42: l=rng.uniform(.3,1.1); x=p+f*rng.uniform(-.5,.5)-e*0; parts.append(tube('Drip',x+np.array([0,0,-1.])*np.linspace(0,l,4)[:,None],np.array([.09,.10,.06,.01]),4,caps=False))
        # her last links lie where they fell
        for j in range(9):
            a=rng.uniform(0,TAU); d=np.array([np.cos(a),np.sin(a),0]); q=C[-1]+[rng.normal(0,1.3),rng.normal(0,1.3),.35+.25*(j%3)]; i=np.arange(12)/12*TAU; parts.append(tube('Heap',q+np.stack([np.cos(i),np.sin(i)*.62],-1)@np.stack([d,np.cross(d,[0,rng.normal(0,.3),1])]),.185,5,caps=False))
        o=join(parts,f'c{k}'); boxuv(o,2.2); v=points(o); g=np.clip((C[0,2]-v[:,2])/max(C[0,2]-C[-1,2],1),0,1); K=np.stack([.62+.38*np.random.default_rng(k).random(len(v)),.5+.5*noise3(v,.3,5,3),np.clip(.42+.5*noise3(v,.35,77,3),0,1),np.sin(np.pi*np.clip(g,0,1))],-1); setattr_(o,'K',K); ob.append(o)
    o=join(ob,'iron_chain'); triangulate(o); export(o,'iron_chain'); o.data.materials.append(rust()); picture(o,'iron_chain',(((-.4,1,.05),(22,-62,-130),44),((.2,1,.1),(33,-62,-116),9)))
if __name__=='__main__': run(dict(iron_ship=iron_ship,iron_chain=iron_chain))
