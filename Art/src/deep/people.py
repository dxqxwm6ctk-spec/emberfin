"""The three people who came down in the submarine: the captain, a scientist and a boy.
Bodies start from Blender Studio's Human Base Meshes 1.4.1 (CC0, Art/deep/visitors/humans.npz: a man and a woman with the same
vertex order at three levels of detail). Everything that makes them these three people is done here: proportions, faces, expression,
the seated pose, clothes simulated as cloth, hair, skin.
Axes: +x forward, +y the person's left, +z up, metres until the seat."""
import sys,os,json,heapq; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *
from mathutils import Matrix
from mathutils.kdtree import KDTree
Z=np.load(SRC+'visitors/humans.npz'); ax=lambda v:np.stack([-v[...,1],v[...,0],v[...,2]],-1).astype(float)
FACES=[Z[f'l{i}'] for i in(0,1,2)]; COUNT=[Z[f'n{i}'] for i in(0,1,2)]; SETS=Z['sets']; ST=[np.r_[0,np.cumsum(c)] for c in COUNT]
polys=lambda lv:[FACES[lv][a:b] for a,b in zip(ST[lv],ST[lv][1:])]
P0=polys(0); N0=len(Z['m0_v'])
def edges(P): e=np.concatenate([np.stack([p,np.roll(p,-1)],1) for p in P]); return np.unique(np.sort(e,1),axis=0)
E0=edges(P0); NB=[[] for _ in range(N0)]
for a,b in E0: NB[a].append(b); NB[b].append(a)
def walk(seed,V,far=.25):
    """Distance along the skin."""
    d=np.full(len(V),9.); q=[(0.,int(s)) for s in seed]; [d.__setitem__(s,0) for _,s in q]
    while q:
        a,i=heapq.heappop(q)
        if a>d[i] or a>far: continue
        for j in NB[i]:
            b=a+float(np.linalg.norm(V[i]-V[j]))
            if b<d[j]: d[j]=b; heapq.heappush(q,(b,j))
    return d
def finer(lv,**A):
    """Carries per-vertex numbers of the coarse body to a finer level, in the same vertex order Blender uses."""
    if lv==0: return A
    me=bpy.data.meshes.new('w'); me.from_pydata(ax(Z['m0_v']).tolist(),Z['em'].tolist(),[p.tolist() for p in P0]); K=list(A)
    for k in K: a=np.asarray(A[k],np.float32).reshape(N0,-1); [me.attributes.new(f'{k}_{j}','FLOAT','POINT').data.foreach_set('value',a[:,j].copy()) for j in range(a.shape[1])]
    o=bpy.data.objects.new('w',me); bpy.context.collection.objects.link(o); m=o.modifiers.new('s','SUBSURF'); m.levels=m.render_levels=lv; m.subdivision_type='SIMPLE'; apply(o); out={}
    for k in K:
        n=np.asarray(A[k]).reshape(N0,-1).shape[1]; r=np.empty((len(o.data.vertices),n),np.float32)
        for j in range(n): q=np.empty(len(r),np.float32); o.data.attributes[f'{k}_{j}'].data.foreach_get('value',q); r[:,j]=q
        out[k]=r[:,0] if np.ndim(A[k])==1 else r
    bpy.data.objects.remove(o); return out
def rbf(P,Q,far=None,soft=2e-4):
    """Smooth space warp that carries points P to P+Q; the points in `far` stay."""
    if far is not None: P=np.r_[P,far]; Q=np.r_[Q,0*far]
    A=np.linalg.norm(P[:,None]-P[None],axis=-1)+np.eye(len(P))*soft*-1; n=len(P); B=np.zeros((n+4,n+4)); B[:n,:n]=A; B[:n,n]=1; B[:n,n+1:]=P; B[n:,:n]=B[:n,n:].T; w=np.linalg.solve(B,np.r_[Q,np.zeros((4,3))])
    def f(v): out=np.empty_like(v); [out.__setitem__(slice(i,i+20000),np.linalg.norm(v[i:i+20000,None]-P[None],axis=-1)@w[:n]+w[n]+v[i:i+20000]@w[n+1:]) for i in range(0,len(v),20000)]; return out
    return f
G=lambda v,c,r:np.exp(-np.sum(((v-np.array(c))/np.array(r))**2,-1))
SETV=lambda *s:np.unique(np.concatenate([P0[i] for i in np.flatnonzero(np.isin(SETS,s))])); HEAD=SETV(17,22,2,3,4,5,7,8)
# ---- the captain's face, measured: point on the base head and how far it moves (millimetres: x left, y back, z up)
CAPTAIN={'inner':(19.6,-130.1,1567.8,-1.6,-.6,-0.6),'outer':(47.0,-124.1,1572.5,1.5,1.4,-3.4),'lidT':(32.7,-134.6,1578.1,0.5,1.9,-3.4),'lidB':(32.8,-132.9,1566.2,0.1,2.0,-2.5),'crease':(33.1,-135.7,1581.9,1.3,1.6,0.6),'alar':(17.9,-149.4,1533.8,2.7,4.6,0.4),'alarB':(14.1,-144.7,1527.4,0.9,-1.4,-2.7),'corner':(29.1,-138.4,1502.5,-3.2,0.9,3.0),'peak':(5.2,-154.1,1512.2,4.1,1.2,3.6),'earT':(81.6,-42.9,1578.5,2.8,-0.9,3.0),'earB':(73.7,-51.2,1526.2,-0.2,1.9,0.2),'tragus':(77.0,-51.0,1553.0,-1.3,-1.3,-0.7),'jaw1':(66.0,-85.7,1520.0,-0.5,-2.3,-2.9),'jaw2':(61.6,-90.2,1500.8,-2.8,0.5,0.9),'jaw3':(51.6,-88.6,1480.2,-0.5,3.5,5.6),'jaw4':(38.6,-81.4,1467.7,-2.3,-4.9,1.8),'temple':(75.2,-60.9,1597.2,-0.6,0.5,0.4),'tip':(0.0,-164.2,1539.1,0.0,-6.2,-3.4),'sub':(0.0,-150.6,1527.1,-0.0,-5.2,-5.4),'nasion':(0.0,-140.8,1573.3,0.0,0.0,1.1),'upC':(0.0,-154.7,1510.0,0.0,-0.2,5.1),'line':(0.0,-153.1,1504.1,0.0,1.6,2.3),'lowB':(0.0,-153.3,1493.9,-0.0,0.8,1.5),'fold':(0.0,-145.6,1485.6,-0.0,-1.3,0.7),'chin':(0.0,-131.4,1458.3,-0.0,-2.9,-1.3)}
PRIVATE=os.environ.get('EMBERFIN_PRIVATE') or os.path.join(os.path.dirname(SRC.rstrip('/\\')),'..','..','Lumivore-private','captain')
def private(name):
    """Files made from the captain's photographs are kept beside the project, never in it; without them the captain is sculpted and painted by hand."""
    f=os.path.join(PRIVATE,name); return f if os.path.exists(f) else None
class Person: pass
def heads(who):
    """Shapes one person at all three levels. Returns levels of vertices, eye centres and eye size."""
    p=Person(); p.who=who; m,f=[[ax(Z[f'{s}{i}_v']) for i in(0,1,2)] for s in 'mf']; em,ef=ax(Z['m_eye']),ax(Z['f_eye']); lift=np.array([0,0,em[0,2]-ef[0,2]])
    if who=='captain': p.V=m; p.eye=em.copy(); p.er=.0118
    elif who=='scientist': p.V=f; p.eye=ef.copy(); p.eye[:,0]=p.eye[:,0].mean(); p.er=.0118
    else: p.V=[a*.42+(b+lift*0)*.58 for a,b in zip(m,f)]; p.eye=em*.42+ef*.58; p.er=.0118
    p.eye[:,1]=np.array([1,-1])*np.abs(p.eye[:,1]).mean(); c=p.eye.mean(0); V0=p.V[0]; far=HEAD[(V0[HEAD,0]<c[0]-.115)|(V0[HEAD,2]<c[2]-.165)]; far=V0[far[::23]]
    def warp(P,Q,soft=2e-4):
        lids=SETV(2,3); ring=[V0i for V0i in lids]; w=rbf(P,Q,far,soft)
        # the eyeball follows its lids as a rigid thing
        for k,s in enumerate((1,-1)):
            i=np.array([q for q in lids if p.V[0][q,1]*s>0 and np.linalg.norm(p.V[0][q]-p.eye[k])<p.er+.003]); p.eye[k]+=np.average(w(p.V[0][i]),axis=0)+[-.0011,0,0]
        hd=[v[:,2]>c[2]-.24 for v in p.V]
        for v,h in zip(p.V,hd): v[h]+=w(v[h])
    if who=='captain':
        L=np.array(list(CAPTAIN.values()))/1000; P=ax(L[:,:3]); Q=ax(L[:,3:]); mir=np.abs(P[:,1])>1e-3; P=np.r_[P,P[mir]*[1,-1,1]]; Q=np.r_[Q,Q[mir]*[1,-1,1]]; warp(P,Q)
    else:
        # the same landmarks sit on the same vertices of the other bodies
        M0=ax(Z['m0_v']); ix={k:int(np.argmin(np.linalg.norm(M0-ax(np.array(q[:3])/1000),axis=1))) for k,q in CAPTAIN.items()}; mv=dict(
          scientist=dict(alar=(-2.6,.6,.3),alarB=(-1.6,0,.2),tip=(0,.8,.4),sub=(0,0,0),nasion=(0,1.2,0),inner=(-.3,0,-.1),outer=(1.0,.2,.5),lidT=(.2,-.2,.9),lidB=(.1,0,-.3),crease=(.2,0,.9),corner=(-.5,0,.2),peak=(0,0,.3),jaw1=(-1.5,0,0),jaw2=(-2.6,0,0),jaw3=(-3.0,0,1.),jaw4=(-3.,0,.8),chin=(0,.6,1.2),temple=(0,0,0),earT=(-1,0,0),earB=(-1,0,0)),
          boy=dict(alar=(-4.0,4.6,2.6),alarB=(-2.8,2.6,3.2),tip=(0,7.0,3.4),sub=(0,2.8,3.8),nasion=(0,4.0,-1.6),inner=(-.7,.3,-.6),outer=(2.4,.7,.2),lidT=(.8,.2,2.0),lidB=(.6,.2,-1.7),crease=(.8,.4,1.7),corner=(-4.6,2.0,6.2),peak=(-1.3,2.4,5.0),upC=(0,2.6,5.2),line=(0,2.6,5.8),lowB=(0,2.8,6.6),fold=(0,2.4,8.),jaw1=(1.2,-1.6,6.),jaw2=(1.0,-1.8,9.),jaw3=(-.2,0,11.5),jaw4=(-1.6,1.2,12.5),chin=(0,4.6,13.),temple=(-.5,0,0),earT=(1.,0,-1.),earB=(1.,0,3.)))[who]
        P=np.array([V0[ix[k]] for k in mv]); Q=ax(np.array(list(mv.values()))/1000); P[np.array([abs(CAPTAIN[k][0])<.1 for k in mv]),1]=0; mir=np.array([abs(CAPTAIN[k][0])>.1 for k in mv]); P[mir,1]=np.abs(P[mir,1]); P=np.r_[P,P[mir]*[1,-1,1]]; Q=np.r_[Q,Q[mir]*[1,-1,1]]; warp(P,Q)
        if who=='boy':
            # soft full cheeks, a rounder forehead, no brow ridge
            c=p.eye.mean(0)
            for v in p.V:
                h=v[:,2]>c[2]-.2
                for s_ in(1,-1): v[h]+=np.array([.55,s_*.8,-.1])*(.0052*G(v[h],c+[-.012,s_*.040,-.040],(.040,.024,.026)))[:,None]
                v[h]+=np.array([1.,0,0])*(.0040*G(v[h],c+[.0,0,.055],(.06,.05,.034))-.0026*G(v[h],c+[.012,0,.020],(.03,.05,.012)))[:,None]
    if who=='boy':
        piv=np.array([-.02,0,1.455])
        def small(v): t=ss(-.045,.045,v[:,2]-(1.488-.24*(v[:,0]+.05)))*(v[:,2]>1.38); u=np.exp(-((v[:,2]-1.435-.0*v[:,0])/.035)**2)*(np.hypot(v[:,0]+.02,v[:,1])<.10); k=(.86+(.955-.86)*t)[:,None]; q=(v-piv)*k; q[:,:2]*=(1-.10*u*(1-t))[:,None]; return q+piv*.86
        p.V=[small(v) for v in p.V]; e=small(p.eye); p.eye=e; p.er*=.955
    if who=='captain':
        for lv,v in enumerate(p.V):
            m=ax(Z[f'm{lv}_v']); q=lambda y,z,ry,rz,x=.135:np.exp(-((np.abs(m[:,1])-y)/ry)**2-((m[:,2]-z)/rz)**2)*(m[:,0]>x-.03); v[:,0]+=.0012*np.exp(-(m[:,1]/.0065)**2-((m[:,2]-1.562)/.012)**2)*(m[:,0]>.12)-.0011*q(.0215,1.5405,.0026,.0075)-.0009*q(.0335,1.5140,.0030,.0120)+.0004*q(.031,1.5600,.012,.0030)-.0004*q(.031,1.5550,.012,.0022)
        # a slightly lower crown than the base head; wider nostrils
        for lv,v in enumerate(p.V):
            m=ax(Z[f'm{lv}_v'])
            for s_ in(1,-1): c=np.array([.1475,s_*.0088,1.5290]); g=G(m,c,(.0085,.0058,.0050))[:,None]; b=v[np.argsort(np.linalg.norm(m-c,axis=1))[:30]].mean(0); v+=g*((v-b)*[.34,.30,.10]+np.array([0,s_*.0003,-.0007]))
        for v in p.V: h=v[:,2]-p.eye[0,2]; v[:,2]-=.075*np.maximum(h-.055,0)*ss(.05,.09,h)
    face(p,who); return p
def face(p,who):
    """Expression, and the soft weights for the jaw and the eyelids. The mouth of the base is closed but has an inside, so it can open."""
    p.c=c=p.eye.mean(0); V=p.V[0]; M0=ax(Z['m0_v']); at=lambda x,z,y=None:int(np.argmin(np.linalg.norm(M0-np.array([y,x,z]),axis=1))) if y else int(HEAD[np.argmin(np.hypot(M0[HEAD,1]-x,M0[HEAD,2]-z)-M0[HEAD,0]*.6)])
    up=[at(x,1.5088) for x in(-.012,-.006,0,.006,.012)]; lo=[at(x,1.4929) for x in(-.012,-.006,0,.006,.012)]; du,dl=walk(up,V),walk(lo,V); r=(du-dl)/(du+dl+1e-5); p.mouth=(V[up].mean(0)+V[lo].mean(0))/2; mz=p.mouth[2]
    hinge=np.array([c[0]-.082,0,c[2]-.030]); p.hinge=hinge; x,y,z=V.T; front=ss(-.050,.012,x-hinge[0]); jaw=ss(-.30,.42,r)*front*ss(.07,.0,z-mz)*ss(-.075,-.048,z-mz+.55*np.maximum(hinge[0]+.075-x,0)); skull=np.isin(np.arange(N0),HEAD); jaw=np.where(skull,jaw,0)
    for _ in range(2): jaw=np.where(np.abs(r)<.75,smoothed(jaw),jaw)     # soft everywhere but across the lips
    lid=np.zeros(N0)
    for k in(0,1):
        q=V-p.eye[k]; a=np.degrees(np.arctan2(q[:,2],q[:,0])); d=np.linalg.norm(q,axis=1); lid=np.maximum(lid,ss(p.er+.0085,p.er+.0030,d)*ss(46,24,a)*ss(-6,9,a)*ss(1.35,.85,np.abs(q[:,1])/p.er))
    lid=smoothed(lid); tone=dict(captain=(.0018,.0030,-.005),scientist=(.0050,.0046,-.003),boy=(.0040,.0046,-.003))[who]; corner=at(.0291,1.5025); cz=V[corner]; dc=np.minimum(walk([corner],V),walk([at(-.0291,1.5025)],V)); S=np.where(y>0,1,-1); pull=np.exp(-(dc/.017)**2)*skull; near=np.where(y>0,1,1)
    D=np.stack([-.0018*pull,S*tone[0]*.85*pull,tone[0]*.95*pull],-1)                       # corners out, back and up
    for s_ in(1,-1): ck=c+[-.006,s_*.036,-.036]; g=G(V,ck,(.030,.018,.017))*skull; D+=np.array([.45,s_*.45,.75])*(tone[1]*g)[:,None]; g=G(V,p.eye[0 if s_>0 else 1]+[.010,0,-.0068],(.012,.016,.0046))*skull; D[:,2]+=(.0002 if who=='captain' else .0011)*g; g=G(V,p.eye[0 if s_>0 else 1]+[.012,-s_*.002,.0245],(.03,.022,.011))*skull; D[:,2]+=(.0 if who=='captain' else .0030)*g
    A=dict(D=D,jaw=jaw,lid=lid,r=r); p.calm=[v.copy() for v in p.V]     # calm = before the smile
    for lv in(0,1,2): q=finer(lv,**A); p.V[lv]=p.V[lv]+q['D']; setattr(p,f'W{lv}',q)
    p.open=tone[2]; p.rest=dict(captain=.075,scientist=.105,boy=.085)[who]
def smoothed(a,n=1,k=.5):
    for _ in range(n): q=np.zeros_like(a); np.add.at(q,E0[:,0],a[E0[:,1]]); np.add.at(q,E0[:,1],a[E0[:,0]]); a=a*(1-k)+k*q/(DEG if a.ndim==1 else DEG[:,None])
    return a
def tile(u,v):
    """The two halves of a head side by side in one picture twice as wide as high; -1 = not part of it."""
    t=np.floor(v+1e-6); k=(u>=0)&(u<1)&((t==0)|(t==2)); return np.where(k,(u+(t==2))*.5,-1.),np.where(k,v-t,-1.)
_UV={}
def loopuv(lv):
    """Texture coordinates of the finer levels, corner by corner."""
    if lv not in _UV:
        me=bpy.data.meshes.new('w'); me.from_pydata(ax(Z['m0_v']).tolist(),Z['em'].tolist(),[p.tolist() for p in P0]); l=me.uv_layers.new(name='UV'); l.data.foreach_set('uv',np.asarray(Z['uv'],np.float32).ravel()); o=bpy.data.objects.new('w',me); bpy.context.collection.objects.link(o)
        if lv: m=o.modifiers.new('s','SUBSURF'); m.levels=m.render_levels=lv; m.subdivision_type='SIMPLE'; m.uv_smooth='NONE'; apply(o)
        n=len(o.data.loops); u=np.empty(n*2,np.float32); o.data.uv_layers[0].data.foreach_get('uv',u); vi=np.empty(n,np.int32); o.data.loops.foreach_get('vertex_index',vi); assert np.array_equal(vi,FACES[lv]),'corner order'; _UV[lv]=u.reshape(-1,2).astype(float); bpy.data.objects.remove(o)
    return _UV[lv]
def uvface(o,lv,faces):
    """Gives a cut-out of the body its share of the coordinates, laid out for the face picture."""
    u=loopuv(lv).reshape(-1,4,2)[faces].reshape(-1,2); a,b=tile(u[:,0],u[:,1]); l=o.data.uv_layers.new(name='Face'); l.data.foreach_set('uv',np.stack([a,b],-1).astype(np.float32).ravel()); return o
DEG=np.bincount(E0.ravel(),minlength=N0).astype(float)
def swing(v,w,o,axis,a):
    """Turns points about an axis through o, by angle a times their weight."""
    axis=np.asarray(axis,float); axis/=np.linalg.norm(axis); t=(np.asarray(w)*a)[:,None]; q=v-o; return o+q*np.cos(t)+np.cross(axis,q)*np.sin(t)+axis*(q@axis)[:,None]*(1-np.cos(t))
def show(ps,name,cams,res=(543,724),lens=None,lv=2,samples=24):
    """Clay heads from given cameras."""
    s=bpy.context.scene; s.cycles.samples=samples; s.render.resolution_x,s.render.resolution_y=res; m=Mat('Clay'); m.col='#c79a78'; m.rough=.5; k=m.done(); w=plain('White','#f0ece4',.1); ir=plain('Iris','#2a1a10',.1)
    for p in ps:
        q_=getattr(p,f'W{lv}'); v=swing(p.V[lv],q_['jaw'],p.hinge,(0,1,0),p.open+getattr(p,'gape',0)); v=swing(v,q_['lid'],p.eye.mean(0),(0,1,0),getattr(p,'blink',0)); h=v[:,2]>p.c[2]-.22; q=FACES[lv].reshape(-1,4); q=q[h[q].all(1)]; u,i=np.unique(q,return_inverse=True); mesh('Head',v[u],i.reshape(-1,4),k)
        for e in p.eye: ball('Eye',e,p.er,(1,0,0),w,0,None,40,24); ball('Iris',e+[.0006,0,0],p.er,(1,0,0),ir,0,None,24,8,cut=.17)
    wd=bpy.data.worlds.new('w'); s.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.35,.37,.4,1); c=ps[0].c
    for d,e in(((.5,-.5,.6),5),((.6,.6,.2),2.4),((-.5,.3,.6),3)): light(tuple(c+np.array(d)),tuple(c),e,(1,1,1),.4)
    cd=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cd); bpy.context.collection.objects.link(co); s.camera=co; cd.clip_start=.01
    for i,(M,f) in enumerate(cams): co.matrix_world=M; cd.sensor_width=36; cd.sensor_fit='HORIZONTAL'; cd.lens=f*36; s.render.filepath=f'{PRE}{name}_{i}.png'; bpy.ops.render.render(write_still=True)
def plain(name,c,r=.5,glow=None): m=Mat(name); m.col=c; m.rough=r; m.glow=glow; return m.done()

# ------------------------------------------------------------------ bones of the body, seated
ring=lambda V,a,b:V[np.intersect1d(SETV(*np.atleast_1d(a)),SETV(*np.atleast_1d(b)))].mean(0)
FING={1:((9,76,77,78,79),(9,72,73,74,75),(9,68,69,70,71),(9,64,65,66,67),(9,80,81,82,83)),-1:((10,88,89,90,91),(10,92,93,94,95),(10,96,97,98,99),(10,100,101,102,103),(10,84,85,86,87))}   # index, middle, ring, little, thumb
TREE=['hips','belly','chest','neck','head']+[f'{b}{s}' for s in 'LR' for b in('upper','fore','hand','thigh','shin','foot')]+[f'f{i}{j}{s}' for s in 'LR' for i in range(5) for j in range(3)]; ID={n:i for i,n in enumerate(TREE)}
def parent(n): return {'hips':None,'belly':'hips','chest':'belly','neck':'chest','head':'neck','upper':'chest','fore':'upper','hand':'fore','thigh':'hips','shin':'thigh','foot':'shin'}.get(n) if n in('hips','belly','chest','neck','head') else {'upper':'chest','thigh':'hips'}.get(n[:-1]) or ({'fore':'upper','hand':'fore','shin':'thigh','foot':'shin'}[n[:-1]]+n[-1] if n[0]!='f' or n[:4] in('fore','foot') else ('hand'+n[-1] if n[2]=='0' else f'f{n[1]}{int(n[2])-1}{n[-1]}'))
def rig(p):
    """Joints where the parts of the body meet, and how much each vertex follows each of them."""
    V=p.V[0]; dz=p.c[2]-1.5737; J={}; p.J0=.86*1.02 if p.who=='boy' else 1.; J['hips']=np.array([0,0,.900+dz*.8 if p.who!='boy' else .900*.86]); J['belly']=ring(V,18,19)*[0,0,1]+[.0,0,0]; J['chest']=ring(V,1,19)*[0,0,1]; J['neck']=ring(V,1,17); J['head']=p.c+[-.112,0,-.030]
    for s,t,(up,fo,ha,th,sh,ft) in((1,'L',(21,12,9,24,15,14)),(-1,'R',(20,11,10,23,16,13))):
        el=ring(V,up,fo); a=ring(V,1,up); J['upper'+t]=a+(a-el)*.16+[0,-s*.008,0]; J['fore'+t]=el; J['hand'+t]=ring(V,fo,ha); J['thigh'+t]=np.array([.0,s*.092*(V[:,2].max()/1.69),J['hips'][2]]); J['shin'+t]=ring(V,th,sh); J['foot'+t]=ring(V,sh,ft)
        for i,f in enumerate(FING[s]):
            for j in range(3): J[f'f{i}{j}{t}']=ring(V,f[j],f[j+1])
            J[f'f{i}3{t}']=V[SETV(f[4])].mean(0)
    n=len(TREE); W=np.zeros((N0,n)); w=lambda k,*s:W.__setitem__((SETV(*s),ID[k]),1); w('chest',1); w('belly',19); w('hips',18); W[HEAD,ID['neck']]=1
    for t,(up,fo,ha,th,sh,ft) in(('L',(21,12,9,24,15,14)),('R',(20,11,10,23,16,13))):
        s=1 if t=='L' else -1; W[:,ID['upper'+t]][SETV(up)]=1
        for k,q in(('upper',(up,)),('fore',(fo,)),('hand',(ha,)+tuple(x for f in FING[s] for x in f[1:])),('thigh',(th,)),('shin',(sh,)),('foot',(ft,)+(tuple(range(46,64))+(25,) if t=='L' else tuple(range(26,46))))): i=SETV(*q); W[i]=0; W[i,ID[k+t]]=1
    # the hip bends at the groin in front and under the seat behind
    h=SETV(18); q=V[h]; g=ss(.045,-.045,q[:,2]-(J['hips'][2]-.030)+(-.45)*q[:,0]); l=ss(-.025,.025,q[:,1]); W[h]=0; W[h,ID['hips']]=1-g; W[h,ID['thighL']]=g*l; W[h,ID['thighR']]=g*(1-l); W=smoothed(W,9)
    z=(V[:,2]-(p.J0*(1.500)+(dz if p.who!='boy' else 0)-.24*(V[:,0]+.05))); hw=ss(-.040,.022,z)*(W[:,ID['neck']]+W[:,ID['head']]); W[:,ID['neck']]-=hw; W[:,ID['head']]+=hw; W=np.clip(W,0,1)
    for s,t in((1,'L'),(-1,'R')):
        F=np.zeros((N0,16)); F[:,0]=1
        for i,f in enumerate(FING[s]):
            for j in range(3): k=SETV(*(f[j+1:j+2] if j<2 else f[3:])); F[k]=0; F[k,1+i*3+j]=1
        F=smoothed(F,2); hnd=W[:,ID['hand'+t]].copy(); W[:,ID['hand'+t]]=hnd*F[:,0]
        for i in range(5):
            for j in range(3): W[:,ID[f'f{i}{j}{t}']]=hnd*F[:,1+i*3+j]
    W/=W.sum(1,keepdims=True); p.J=J; p.B=[W,None,None]; return p
def quat(R): return Matrix(R.tolist()).to_quaternion()
def basis(a,b): a=a/np.linalg.norm(a); b=b-a*(a@b); b/=np.linalg.norm(b); return np.stack([a,b,np.cross(a,b)],1)
ARM={}
def target(p,hands,t=1.):
    """World turn of every bone for the seated pose at time t (0 = standing with the arms out)."""
    J=p.J; R={}; I=np.eye(3); rot=lambda a,q:np.array(Matrix.Rotation(math.radians(q),3,Vector(a))); R['hips']=rot((0,1,0),-7); R['belly']=rot((0,1,0),-2); R['chest']=rot((0,1,0),3); R['neck']=rot((0,1,0),6); R['head']=rot((0,1,0),1)
    for s,k in((1,'L'),(-1,'R')):
        toe=np.array([1.,s*.30,0]); a=basis(J['shin'+k]-J['thigh'+k],toe); R['thigh'+k]=basis(np.array([1.,s*.17,-.035]),np.array([0,0,1.]))@a.T; a=basis(J['foot'+k]-J['shin'+k],toe); R['shin'+k]=R['foot'+k]=basis(np.array([.10,s*.03,-1.]),np.array([1.,s*.12,0]))@a.T
        d1=np.array([.55,s*.22,-.80]); d2=np.array([.93,-s*.16,.12]); d1/=np.linalg.norm(d1); d2/=np.linalg.norm(d2); u,f=J['fore'+k]-J['upper'+k],J['hand'+k]-J['fore'+k]; n=np.cross(u,f); m=np.cross(d1,d2); R['upper'+k]=basis(d1,m)@basis(u,n).T; R['fore'+k]=basis(d2,m)@basis(f,n).T
        pose=hands[0 if s<0 else 1]; R['hand'+k]=rot(d2,s*{'point':52,'rest':78,'open':70}[pose])@R['fore'+k]
        for i in range(5):
            q=[J[f'f{i}{j}{k}'] for j in range(4)]; e=np.cross(q[1]-q[0],q[2]-q[1])+np.cross(q[2]-q[1],q[3]-q[2]); e/=np.linalg.norm(e); lat=J['f30'+k]-J['f00'+k]; lat/=np.linalg.norm(lat); lat*=np.sign(lat@e) if i<4 else 1; e=(e*.35+lat*.65) if i<4 else e; e/=np.linalg.norm(e); pal=np.cross(q[1]-q[0],e); pal/=np.linalg.norm(pal)
            bend={'point':((-4,-9,-6),(66,84,40),(70,86,42),(72,84,40),(30,34,30)),'rest':((8,8,4),(12,12,6),(16,14,8),(20,16,8),(6,8,6)),'open':((-12,-10,-8),(-9,-12,-8),(-8,-12,-8),(-8,-12,-6),(-10,-8,-6))}[pose][i]; fan={'point':0,'rest':0,'open':(-9,-3,4,11,-14)[i]}[pose]; H=R['hand'+k]@rot(pal,fan*(1 if s>0 else -1)); 
            if i==4 and pose=='point': H=H@rot(q[1]-q[0],-s*18)
            for j in range(3): H=H@rot(e,bend[j]); R[f'f{i}{j}{k}']=H
    if t<1: R={k:np.array(quat(I).slerp(quat(v),t).to_matrix()) for k,v in R.items()}
    # joints travel with their parents
    T={}
    for n in TREE:
        q=parent(n); T[n]=J[n] if q is None else T[q]+R[q]@(J[n]-J[q])
    return R,T
def carry(p,v,W,R,T):
    """Dual quaternion skinning: joints keep their volume when they bend."""
    k=len(TREE); Q=np.zeros((k,4)); D=np.zeros((k,4))
    for i,n in enumerate(TREE):
        q=quat(R[n]); q=np.array([q.w,q.x,q.y,q.z]); q*=1 if i==0 or q@Q[ID[parent(n)]]>=0 else -1; t=T[n]-R[n]@p.J[n]; w,x,y,z=q; a,b,c=t; Q[i]=q; D[i]=.5*np.array([-a*x-b*y-c*z,a*w+b*z-c*y,-a*z+b*w+c*x,a*y-b*x+c*w])
    q=W@Q; d=W@D; l=np.linalg.norm(q,axis=1,keepdims=True); q/=l; d/=l; w,u=q[:,:1],q[:,1:]; a,e=d[:,:1],d[:,1:]; return v+2*np.cross(u,np.cross(u,v)+w*v)+2*(w*e-a*u+np.cross(u,e))
def sit(p,hands):
    for i in(1,2): p.B[i]=np.clip(finer(i,B=p.B[0])['B'],0,1)
    p.hands=hands; p.R,p.T=target(p,hands); p.S=[carry(p,p.V[i],p.B[i],p.R,p.T) for i in(0,1,2)]; return p

# ------------------------------------------------------------------ clothes: a loose shell round the standing body, then real cloth while it sits down
SUIT=(1,19,18,20,21,11,12,23,24,15,16)
def shell(p,sets,gap,lv=1,it=46):
    """The smooth envelope that stays at least `gap` outside the body: how a loose garment hangs."""
    fs=np.repeat(SETS,COUNT[0] if lv==1 else COUNT[0]*4); q=FACES[lv].reshape(-1,4)[np.isin(fs,sets)]; u,F=np.unique(q,return_inverse=True); F=F.reshape(-1,4); B=p.V[lv][u]; me=bpy.data.meshes.new('s'); me.from_pydata(B.tolist(),[],F.tolist()); n=np.empty(len(u)*3,np.float32); me.vertex_normals.foreach_get('vector',n); n=n.reshape(-1,3).astype(float); e=np.unique(np.sort(np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,3]],F[:,[3,0]]]),1),axis=0); g=np.bincount(e.ravel(),minlength=len(u)).astype(float)[:,None]
    ec=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,3]],F[:,[3,0]]]); k,c=np.unique(np.sort(ec,1),axis=0,return_counts=True); rim=np.unique(k[c==1]); d=gap(B)[:,None] if callable(gap) else np.full((len(u),1),gap)
    def sm(a): o=np.zeros_like(a); np.add.at(o,e[:,0],a[e[:,1]]); np.add.at(o,e[:,1],a[e[:,0]]); return o/g
    ns=n.copy(); [ns.__setitem__(slice(None),sm(ns)) for _ in range(6)]; ns/=np.linalg.norm(ns,axis=1,keepdims=True); X=B+ns*d
    for i in range(it): Y=X*.45+sm(X)*.55; Y[rim]=X[rim]*.8+Y[rim]*.2; v=d[:,0]-np.sum((Y-B)*ns,1); X=Y+ns*np.maximum(v,0)[:,None]*(1 if i<it-4 else .6)
    return X,F,u,rim,sm
def keyed(o,frames,every):
    """Absolute shape keys: the mesh passes through these positions one after another."""
    o.shape_key_add(name='0',from_mix=False)
    for i,v in enumerate(frames): k=o.data.shape_keys.key_blocks[0] if i==0 else o.shape_key_add(name=str(i),from_mix=False); k.data.foreach_set('co',np.asarray(v,np.float32).ravel()); k.interpolation='KEY_LINEAR'
    sk=o.data.shape_keys; sk.use_relative=False; n=len(frames)-1; fr=[b.frame for b in sk.key_blocks]; sk.eval_time=fr[0]; sk.keyframe_insert('eval_time',frame=6); sk.eval_time=fr[-1]; sk.keyframe_insert('eval_time',frame=6+every*n)
def drape(p,sets,gap,steps=14,every=3,rest=16,slack=.05,stiff=12.,pin=None,bend=.6):
    """Runs the cloth from standing to seated and returns it as it settled."""
    X,F,u,rim,sm=shell(p,sets,gap); W=p.B[1][u]; ps=[target(p,p.hands,ss(0,1,i/steps)) for i in range(steps+1)]; s=bpy.context.scene; s.frame_start=1; s.frame_end=6+every*steps+rest
    q=FACES[0]; body=mesh('Body',p.V[0],P0); keyed(body,[carry(p,p.V[0],p.B[0],*a) for a in ps],every); body.modifiers.new('hit','COLLISION'); c=body.collision; c.thickness_outer=.004; c.cloth_friction=9
    o=mesh('Cloth',X,F); keyed(o,[carry(p,X,W,*a) for a in ps],every); g=o.vertex_groups.new(name='pin'); w=np.full(len(u),.0); w[rim]=1; k=w.copy(); [k.__setitem__(slice(None),np.maximum(w,sm(k[:,None])[:,0]*.92)) for _ in range(3)]; w=np.where(k>.15,k,0)
    if pin: w=np.maximum(w,pin(p.V[1][u],W))
    for i in np.flatnonzero(w>.004): g.add([int(i)],float(min(w[i],1)),'REPLACE')
    m=o.modifiers.new('cloth','CLOTH'); a=m.settings; a.quality=5; a.mass=.25; a.tension_stiffness=a.compression_stiffness=stiff; a.shear_stiffness=stiff*.35; a.bending_stiffness=bend; a.tension_damping=a.compression_damping=6; a.air_damping=2; a.vertex_group_mass='pin'; a.pin_stiffness=1.; a.shrink_min=-slack; a.use_dynamic_mesh=False; m.collision_settings.distance_min=.003; m.collision_settings.collision_quality=3; m.collision_settings.use_self_collision=False; m.point_cache.frame_start=1; m.point_cache.frame_end=s.frame_end
    for f in range(1,s.frame_end+1): s.frame_set(f)
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=e.to_mesh(); v=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',v); v=v.reshape(-1,3).astype(float); rest_=carry(p,X,W,*ps[-1]); bpy.data.objects.remove(o); bpy.data.objects.remove(body); far=np.linalg.norm(v-rest_,axis=1); print('cloth',p.who,len(u),'moved mean mm',(far.mean()*1000).round(1),'max',(far.max()*1000).round(0),flush=True)
    return Cloth(X,v,F,W,p.V[1][u])

from mathutils.bvhtree import BVHTree
class Cloth:
    """A garment twice: as it hung on the standing body (X) and as it settled on the seated one (V)."""
    def __init__(s,X,V,F,W,B,fid=None): s.X,s.V,s.F,s.W,s.B,s.fid=X,V,F,W,B,fid; s.fresh()     # fid: which faces of the body each face came from
    def fresh(s): s.tri=np.concatenate([s.F[:,[0,1,2]],s.F[:,[0,2,3]]]); s.bvh=BVHTree.FromPolygons(s.X.tolist(),s.tri.tolist()); n=np.zeros_like(s.V); f=np.cross(s.V[s.tri[:,1]]-s.V[s.tri[:,0]],s.V[s.tri[:,2]]-s.V[s.tri[:,0]]); [np.add.at(n,s.tri[:,i],f) for i in range(3)]; s.N=n/(np.linalg.norm(n,axis=1,keepdims=True)+1e-12)
    def keep(s,f):
        """The same garment with only the faces f."""
        u,i=np.unique(s.F[f],return_inverse=True); return Cloth(s.X[u],s.V[u],i.reshape(-1,4),s.W[u],s.B[u],None if s.fid is None else s.fid[f])
    def whole(s):
        """Drops loose scraps: only the biggest connected piece is the garment."""
        g=np.arange(len(s.X))
        while True:
            m=g[s.F].min(1); h=g.copy(); [np.minimum.at(h,s.F[:,i],m) for i in range(4)]
            if (h==g).all(): break
            g=h
        q=g[s.F[:,0]]; k,c=np.unique(q,return_counts=True); return s if len(k)==1 else s.keep(q==k[np.argmax(c)])
    def onto(s,O,D,lift=0.):
        """Where rays through the standing garment land, carried over to the seated one. Returns points, normals and bone weights."""
        O=np.asarray(O,float); sh=O.shape[:-1]; D=np.broadcast_to(np.asarray(D,float),O.shape).reshape(-1,3); O=O.reshape(-1,3); L=np.broadcast_to(np.asarray(lift,float),sh).ravel(); P=[];N=[];W=[]
        for o,d,l in zip(O,D,L):
            h=s.bvh.ray_cast(Vector(o),Vector(d),3.); 
            if h[0] is None: h=s.bvh.find_nearest(Vector(o))
            t=s.tri[h[2]]; a,b,c=s.X[t]; q=np.array(h[0]); M=np.stack([a-c,b-c],1); w=np.linalg.lstsq(M,q-c,rcond=None)[0]; w=np.clip(np.array([w[0],w[1],1-w.sum()]),0,1); w/=w.sum(); n=w@s.N[t]; n/=np.linalg.norm(n)+1e-9; P.append(w@s.V[t]+n*l); N.append(n); W.append(w@s.W[t])
        return np.array(P).reshape(sh+(3,)),np.array(N).reshape(sh+(3,)),np.array(W).reshape(sh+(-1,))
    def chest(s,y,z,lift=0.): y,z=np.broadcast_arrays(np.asarray(y,float),np.asarray(z,float)); return s.onto(np.stack([0*y+.6,y,z],-1),(-1,0,0),lift)
    def rims(s):
        """The open edges as ordered loops: neck, wrists, ankles."""
        e=np.concatenate([s.F[:,[i,(i+1)%4]] for i in range(4)]); k,i,c=np.unique(np.sort(e,1),axis=0,return_index=True,return_counts=True); nx={int(a):int(b) for a,b in e[i[c==1]]}; out=[]
        while nx:
            a=next(iter(nx)); l=[a]; b=nx.pop(a)
            while b!=a and b in nx: l.append(b); b=nx.pop(b)
            out.append(np.array(l))
        return out
def suitfaces(sets): return np.flatnonzero(np.isin(np.repeat(SETS,COUNT[0]),sets))
def dressed(p,**kw):
    """Simulating takes a while, so the settled cloth is kept beside the source."""
    import zlib; f=SRC+f'visitors/cloth_{p.who}.npz'; key=repr(sorted((k,str(v)) for k,v in kw.items() if not callable(v)))+repr(p.hands)+str(zlib.crc32(np.round(p.S[0][p.V[0][:,2]<p.J['neck'][2]-.03],3).astype(np.float32).tobytes()))
    if os.path.exists(f):
        z=np.load(f)
        if str(z['key'])==key: return Cloth(z['X'],z['V'],z['F'],z['W'],z['B'],suitfaces(kw['sets'])).whole()
    g=drape(p,**kw); np.savez_compressed(f,X=g.X,V=g.V,F=g.F,W=g.W,B=g.B,key=key); g.fid=suitfaces(kw['sets']); return g.whole()

# ------------------------------------------------------------------ hair by hair
def strands(name,R,D,L,r,mat,K=5,sides=3,bendto=None,bow=.0,curl=None,tip=.15,Q=None):
    """Many fine hairs in one mesh: roots R, directions D, lengths L. curl = (radius, turns, phase, side vector) winds them."""
    n=len(R); g=np.linspace(0,1,K); D=D/np.linalg.norm(D,axis=1,keepdims=True); L=np.broadcast_to(L,n); C=R[:,None]+D[:,None]*(L[:,None]*g)[...,None]
    if bendto is not None: C=C+(np.asarray(bendto)[:,None]*(L[:,None]*bow*g**2)[...,None])
    a=np.cross(D,[.31,.12,.94]); a/=np.linalg.norm(a,axis=1,keepdims=True); b=np.cross(D,a)
    if curl is not None: cr,tn,ph=curl; w=ph[:,None]+g*tn[:,None]*TAU; C=C+(np.cos(w)-np.cos(ph)[:,None])[...,None]*cr[:,None,None]*a[:,None]+(np.sin(w)-np.sin(ph)[:,None])[...,None]*cr[:,None,None]*b[:,None]
    T=np.gradient(C,axis=1); T/=np.linalg.norm(T,axis=-1,keepdims=True)+1e-9; A=np.cross(T,b[:,None]); A/=np.linalg.norm(A,axis=-1,keepdims=True)+1e-9; Bn=np.cross(T,A); q=np.arange(sides)/sides*TAU; rr=np.broadcast_to(r,n)[:,None]*np.interp(g,[0,.6,1],[1,.85,tip]); P=C[:,:,None]+rr[...,None,None]*(np.cos(q)[None,None,:,None]*A[:,:,None]+np.sin(q)[None,None,:,None]*Bn[:,:,None]); V=P.reshape(-1,3); i=np.arange(n*K*sides).reshape(n,K,sides); j=np.roll(i,-1,2); F=np.stack([i[:,:-1],j[:,:-1],j[:,1:],i[:,1:]],-1).reshape(-1,4)
    me=bpy.data.meshes.new(name); me.vertices.add(len(V)); me.vertices.foreach_set('co',V.astype(np.float32).ravel()); me.loops.add(F.size); me.loops.foreach_set('vertex_index',F.ravel().astype(np.int32)); me.polygons.add(len(F)); me.polygons.foreach_set('loop_start',np.arange(0,F.size,4,dtype=np.int32)); me.polygons.foreach_set('use_smooth',np.ones(len(F),bool)); me.update(calc_edges=True); B=np.zeros((n,K,sides,4),np.float32); B[...,0]=g[None,:,None]; B[...,1]=np.random.default_rng(n).random(n)[:,None,None]
    me.color_attributes.new('B','FLOAT_COLOR','POINT').data.foreach_set('color',B.ravel()); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); me.materials.append(mat); return o
def blades(name,C,W,side,mat):
    """Tufts for the outline: flat tapering strips along centre lines C (n,k,3), half widths W (n,k), lying across `side` (n,3)."""
    n,k=C.shape[:2]; T=np.gradient(C,axis=1); s_=np.cross(T,np.broadcast_to(side[:,None],T.shape)); s_/=np.linalg.norm(s_,axis=-1,keepdims=True)+1e-9; P=np.stack([C-s_*W[...,None],C+s_*W[...,None]],2); i=np.arange(n*k*2).reshape(n,k,2); F=np.stack([i[:,:-1,0],i[:,:-1,1],i[:,1:,1],i[:,1:,0]],-1).reshape(-1,4); B=np.zeros((n,k,2,4)); B[...,0]=np.linspace(0,1,k)[None,:,None]; B[...,1]=np.array([0,1.])[None,None]; B[...,2]=np.random.default_rng(3).random(n)[:,None,None]; return mesh(name,P.reshape(-1,3),F,mat,B=B)

# ------------------------------------------------------------------ painting and planting, all in the head's own map: angle round the skull (0 = nose, 90 = ear) and millimetres above the eyes
AXIS=-.085
def chart(p,v): return np.degrees(np.arctan2(v[...,1],v[...,0]-p.c[0]-AXIS)),(v[...,2]-p.c[2])*1000
def normals(v,F):
    F=np.asarray(F).reshape(-1,4); n=np.cross(v[F[:,2]]-v[F[:,0]],v[F[:,3]]-v[F[:,1]]); N=np.zeros_like(v); [np.add.at(N,F[:,i],n) for i in range(4)]; return N/(np.linalg.norm(N,axis=1,keepdims=True)+1e-12)
class Skin:
    """The finest level of one head at rest, mouth as this person holds it."""
    def __init__(s,p,lv=2,gape=0.,blink=0.,calm=False):
        q=getattr(p,f'W{lv}'); v=swing((p.calm if calm else p.V)[lv],q['jaw'],p.hinge,(0,1,0),(0 if calm else p.open)+gape); v=swing(v,q['lid'],p.eye.mean(0),(0,1,0),blink+p.rest); fs=np.repeat(SETS,COUNT[0]*4**(lv-1) if lv else 1); s.p=p; s.lv=lv; s.v=v; s.F=FACES[lv].reshape(-1,4) if lv else None; s.fs=fs
        if lv: s.N=normals(v,s.F); s.hf=np.flatnonzero(np.isin(fs,HEADSETS)); s.a,s.z=chart(p,v); s.aa=np.abs(s.a)
    def sets(s,*k,soft=0):
        m=np.zeros(len(s.v)); m[np.unique(s.F[np.isin(s.fs,k)])]=1
        for _ in range(soft): m=s.blur(m)
        return m
    def blur(s,m,k=.5):
        o=np.zeros(len(m)); g=np.zeros(len(m))
        for i in range(4): a,b=s.F[:,i],s.F[:,(i+1)%4]; np.add.at(o,a,m[b]); np.add.at(o,b,m[a]); np.add.at(g,a,1); np.add.at(g,b,1)
        return m*(1-k)+k*o/np.maximum(g,1)
    def scatter(s,mask,n,seed=0):
        """n points on the skin, as thick as the mask says."""
        r=np.random.default_rng(seed); f=s.F[s.hf]; ar=np.linalg.norm(np.cross(s.v[f[:,2]]-s.v[f[:,0]],s.v[f[:,3]]-s.v[f[:,1]]),axis=1)*.5; w=ar*mask[f].mean(1); k=f[r.choice(len(f),n,p=w/w.sum())]; a,b=r.random((2,n)); W=np.stack([(1-a)*(1-b),a*(1-b),a*b,(1-a)*b],1); g=lambda x:np.einsum('ij,ij...->i...',W,x[k]); N=g(s.N); return g(s.v),N/np.linalg.norm(N,axis=1,keepdims=True),g,r
HEADSETS=(17,22,2,3,4,5,7,8)
def flat(d,N): d=d-N*np.sum(d*N,1,keepdims=True); return d/(np.linalg.norm(d,axis=1,keepdims=True)+1e-9)
I_=lambda x,p:np.interp(x,[q[0] for q in p],[q[1] for q in p])
# the captain's lines, measured
B_FRONT=[(-96,19),(-90,21.5),(-80,24.5),(-70,26),(-59,30.5),(-48,39),(-37,45.5),(-27,49),(-17,52),(-7,54.5),(22,53)]; B_BACK=[(-94,51),(-86,59),(-77,63.5),(-60,65),(-26,65),(-10,64),(20,68)]; B_LOW=[(0,-123),(10,-121.5),(20,-118),(30,-111),(40,-104),(51,-96),(58,-89),(66,-77)]; B_TOP=[(0,-93),(8,-95),(15,-95.5),(19,-93)]
M_TOP=[(0,-48.5),(3,-46.5),(6,-48),(8.5,-51),(12.5,-54.5),(15.5,-58),(17.6,-63.5)]; M_LOW=[(0,-55.5),(3,-54.8),(5,-56.2),(8,-58.6),(10,-61),(14.7,-65.6),(17.6,-67.5)]
HAIRLINE=[(0,58),(10,58.5),(20,58.5),(28,56),(34,48),(40,37),(46,30),(51,24),(54,17),(56,4),(68,4),(74,8),(84,12),(100,8),(108,-10),(118,-40),(140,-66),(180,-74)]; FULL=[(0,58),(28,56),(34,48),(41,40),(50,37),(61,33),(72,27),(84,24),(100,14),(125,-8),(150,-22),(180,-28)]
BROWS=dict(captain=([(5.6,10.6),(11.5,11.4),(18.5,13.2),(24,13.7),(30,13.2),(40,10.8),(49.5,8.8)],[(5.6,18.8),(8,21.4),(13,23.8),(18.5,25.6),(24,26.4),(31,21.2),(40,14.6),(49.5,9.9)]),
  scientist=([(8,14.5),(13,16.0),(20,18.8),(27,19.4),(34,17.0),(41,13.2),(46,10.8)],[(8,20.0),(13,22.0),(20,24.4),(27,24.6),(34,20.6),(41,15.2),(46,11.6)]),
  boy=([(8,14.4),(13,15.2),(20,16.2),(27,16.2),(34,14.6),(41,12.2),(46,10.6)],[(8,19.6),(13,20.6),(20,21.6),(27,21.2),(34,18.8),(41,15.0),(46,11.8)]))
LOOKS=dict(captain=dict(skin='#c08e6e',deep='#865640',red='#b96752',lipU='#965850',lipL='#b9626a',iris=('#120804','#2e190d'),freckle=.25,rosy=.35),scientist=dict(skin='#bf9270',deep='#84543f',red='#b55c4a',lipU='#8f4540',lipL='#ab5652',iris=('#1f1108','#4e3018'),freckle=.12,rosy=.55),boy=dict(skin='#b5845f',deep='#7d4f37',red='#ac5b45',lipU='#96604f',lipL='#a86a5c',iris=('#1c1208','#5a3d1e'),freckle=.12,rosy=.60))
def paint(s,look):
    """Skin colour by region: where blood shows, where it is thin, where a beard has been shaved."""
    p,a,z,aa=s.p,s.a,s.z,s.aa; v=s.v; c=p.c; L_=lambda h:np.array(lin(h)); C=np.tile(L_(look['skin']),(len(v),1)); mixin=lambda C,h,m:C+(L_(h)-C)*np.clip(m,0,1)[:,None]; mz=(p.mouth[2]-c[2])*1000; sy=np.abs(v[:,1]); fx=v[:,0]-c[0]; r=look['rosy']; g=lambda cy,cz,ry,rz:np.exp(-((sy*1000-cy)/ry)**2-((z-cz)/rz)**2)*(fx>-.05)
    n1=noise3(v,28,3,3); n2=noise3(v,90,5,3); mo=.15 if p.who=='captain' else 1.; C=C*(1+mo*(.10*n1+.075*n2+.05*noise3(v,260,8,2)))[:,None]; C=mixin(C,look['deep'],mo*.20*ss(.1,.8,n1))
    C=mixin(C,look['red'],r*(.62*g(33,mz*.55,17,15)+.55*g(0,mz*.52,13,13)+.40*g(17,mz*.60,8,9)+.16*g(0,mz-26,16,10))*(1+.5*n2)); C=mixin(C,look['red'],(.42+.2*n2)*s.sets(4,5,soft=3)*ss(-.03,.03,s.N[:,0]+.35))
    e=np.min([np.linalg.norm((v-q)*[1,1,1.25],axis=1) for q in p.eye],0)*1000; dk=.55 if p.who=='captain' else 1.; C=mixin(C,look['deep'],(.50*ss(25,14.5,e)+.30*g(29,-9,13,6))*dk); C=mixin(C,look['red'],.45*ss(14.8,12.6,e))
    C=mixin(C,look['deep'],.22*ss(-104,-128,z)+.10*ss(30,60,z)); lU,lL=lips(s); lip=np.clip(lU+lL,0,1); cr=noise3(v*[1,1,.12],420,7,2); C=mixin(C,look['lipU'],lU*(.86+.10*n2)); C=mixin(C,look['lipL'],lL*(.84+.12*n2)); C=C*(1-.20*lip*np.clip(cr,0,1))[:,None]; meet=np.exp(-((ax(Z['m2_v'] if s.lv==2 else Z[f'm{s.lv}_v'])[:,2]-1.5026)/.0011)**2)*(lip>.02); C=C*(1-.45*meet)[:,None]
    if p.who=='captain': C=mixin(C,'#d6a18a',.40*np.exp(-(sy*1000/8.5)**2)*ss(-52,-40,z)*ss(12,-6,z)*(fx>0)+.28*g(0,-38,13,8)); C=mixin(C,'#7d5238',.40*g(16.5,3,6.5,9)+.16*g(33,13,16,6)); C=mixin(C,'#bb9062',.26*g(0,38,46,17)); C=mixin(C,'#b06450',.30*np.clip(noise3(v,120,17,2)-.35,0,1)*3*g(38,-32,20,22))
    ins=s.inside=np.clip(ss(.10,.62,s.sets(7,8,22,soft=0)*0+deepin(s)),0,1); C=mixin(C,'#4a1614',ins); R=.56+.04*n2-.10*g(0,mz*.5,13,16)-.05*g(0,45,40,20)-.16*lip+.0*z; R=R*(1-ins)+.30*ins
    if look.get('freckle'): f=np.clip(noise3(v,330,9,2)-.28,0,1)*2.2*(g(20,mz*.45,26,14)+.35*g(0,45,45,18)); C=mixin(C,'#7c452c',f*look['freckle'])
    # openings go dark: nostrils, the corners of the eyes, behind the ear
    if s.lv==2: s.cave=cavity(s); C=mixin(C,'#2b130e' if p.who!='captain' else '#0b0403',ss(*((.62,.92) if p.who!='captain' else (.50,.80)),s.cave)*(np.abs(v[:,1])<.024)*(np.abs(z-(p.mouth[2]-c[2])*1000*.62)<16)); C=C*(1-.30*ss(.35,.9,s.cave))[:,None]
    rim=np.min([np.abs(np.linalg.norm(v-q,axis=1)-p.er) for q in p.eye],0); C=mixin(C,'#3a211a' if p.who!='captain' else '#84594e',ss(.0024,.0006,rim)*(fx>-.03)*dict(boy=.40,captain=.9).get(p.who,.62))
    s.lip=lip; s.C=np.clip(C,0,1); s.R=R; return s
LIP_LOW=[(0,-77.4),(4,-77.0),(8,-74.6),(11,-71.0),(14.0,-67.8),(16,-66)]
def lips(s):
    """Red of the lips, by distance along the skin from the line where they meet; the captain's outline is measured, the others follow their own shape."""
    p=s.p; q=getattr(p,f'W{s.lv}'); r0=q['r']; V=p.V[0]; M0=ax(Z['m0_v']); at=lambda x,z:int(HEAD[np.argmin(np.hypot(M0[HEAD,1]-x,M0[HEAD,2]-z)-M0[HEAD,0]*.6)]); k=dict(captain=1.,scientist=.98,boy=.74)[p.who]
    up=[(-.0285,1.5030),(-.022,1.5062),(-.015,1.5092),(-.010,1.5118),(-.0052,1.5132),(0,1.5112),(.0052,1.5132),(.010,1.5118),(.015,1.5092),(.022,1.5062),(.0285,1.5030)]; lo=[(-.0285,1.5022),(-.022,1.4992),(-.015,1.4955),(-.008,1.4931),(0,1.4924),(.008,1.4931),(.015,1.4955),(.022,1.4992),(.0285,1.5022)]
    # base-head coordinates carried to this level: the outline sits on the same skin whatever the face did afterwards
    m=ax(Z['m0_v']) if s.lv==0 else ax(Z[f'm{s.lv}_v']); y,z=m[:,1],m[:,2]; f=(m[:,0]>.125)&(np.abs(y)<.032); U=np.interp(y,[a for a,_ in up],[b for _,b in up]); L=np.interp(y,[a for a,_ in lo],[b for _,b in lo]); e=ss(.0300,.0268,np.abs(y))*f; above=r0<0; a=ss(.0012,-.0012,z-1.5026-(U-1.5026)*k)*e*above; b=ss(-.0014,.0012,z-1.5026-(L-1.5026)*k)*e*(~above)*ss(.0285,.015,np.abs(y)); return a,b
def cavity(s,n=14,reach=.018):
    """How shut in each point of the face is, by short rays."""
    r=np.random.default_rng(3); d=r.normal(0,1,(n,3)); d/=np.linalg.norm(d,axis=1,keepdims=True); f=s.F[s.hf]; bv=BVHTree.FromPolygons(s.v.tolist(),f.tolist()); out=np.zeros(len(s.v)); idx=np.unique(f); idx=idx[(s.v[idx,0]>s.p.c[0]-.075)&(s.v[idx,2]>s.p.c[2]-.10)&(s.v[idx,2]<s.p.c[2]+.02)]
    for i in idx: N=s.N[i]; o=Vector(s.v[i]+N*.0004); q=d+N*1.05; q/=np.linalg.norm(q,axis=1,keepdims=True); out[i]=sum(bv.ray_cast(o,Vector(x),reach)[0] is not None for x in q)/n
    return s.blur(s.blur(out))
def deepin(s):
    """How far inside the mouth a vertex is (the lining behind the lips)."""
    p=s.p; r0=getattr(p,f'W{s.lv}'); q=s.v; m=p.mouth; d=(m[0]-.006)-q[:,0]; inn=(d>0)&(np.abs(q[:,1])<.034)&(np.abs(q[:,2]-m[2])<.040); n=s.N; toward=(np.array([m[0]-.03,0,m[2]-.004])-q); toward/=np.linalg.norm(toward,axis=1,keepdims=True)+1e-9; return np.where(inn,np.clip(np.sum(n*toward,1)*1.2,0,1),0)
def painted(name,v,F,C,R,extra=None):
    """A mesh that carries its colour and roughness on the vertices."""
    o=mesh(name,v,F); c=np.ones((len(v),4),np.float32); c[:,:3]=C; c[:,3]=R; o.data.color_attributes.new('C','FLOAT_COLOR','POINT').data.foreach_set('color',c.ravel()); return o
def skinmat(name,pores=1.,moles=(),lines=True,sss=.12,photo=None):
    m=Mat(name); t=m.t; a=t.nodes.new('ShaderNodeAttribute'); a.attribute_name='C'; n=m.noise(1500,2,.6); w=m.noise(420,3,.6); k=m.cells(1150); col=S(t,a.outputs['Color']); fine=None
    if photo: u=t.nodes.new('ShaderNodeUVMap'); u.uv_map='Face'; i=t.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(photo,check_existing=True); i.interpolation='Cubic'; i.image.alpha_mode='CHANNEL_PACKED'; t.links.new(u.outputs[0],i.inputs[0]); al=S(t,i.outputs['Alpha']); fine=S(t,i.outputs['Color']); col=m.mix(col,fine,al)
    tint=m.mix('#000000','#ffffff',n*.16+w*.10+.80); mm=t.nodes.new('ShaderNodeMix'); mm.data_type='RGBA'; mm.blend_type='MULTIPLY'; mm.inputs[0].default_value=1; t.links.new(col.k,mm.inputs[6]); t.links.new(tint.k,mm.inputs[7]); q=S(t,mm.outputs[2])
    for (x,y,z),r in moles: d=((m.x-x)**2+(m.y-y)**2+(m.z-z)**2)**.5; q=m.mix(q,'#5a2a1e',d.step(r,r*.45)*.85)
    if photo: tint=None; q=col
    m.col=q; m.rough=S(t,a.outputs['Alpha'])+(n-.5)*.10; m.bump=k.step(.0,.55)*.30*pores+n*.16*pores+w*.30+(fine*(al.step(.55,1.))*2.6 if photo else 0); m.depth=.00030; mt=m.done(); m.p.inputs['Subsurface Weight'].default_value=sss; m.p.inputs['Subsurface Radius'].default_value=(1.,.35,.2); m.p.inputs['Subsurface Scale'].default_value=.004; return mt
def hairmat(name,root,tip,rough=.38): m=Mat(name); m.col=m.mix(root,tip,m.u*.7+m.v*.45-.1); m.rough=rough; return m.done()
def eyes(p,look,seg=48):
    """Real eyeballs: white with fine veins, a sunk iris with fibres, a clear bulge in front of it."""
    out=[]
    for e in p.eye:
        m=Mat('Eye'); a=m.u; an=m.v; fib=m.noise(26,3,.6,vec=m.vec((an*TAU).sin()*1.2,((an+.25)*TAU).sin()*1.2,a*5)); ir=m.mix(look['iris'][1],look['iris'][0],a.step(.10,.188)*.9+(fib-.5)*1.1); ir=m.mix(ir,'#020202',a.step(.074,.066)); wh=m.mix('#c4b9b0','#9c6054',(m.noise(70,4,.7).step(.58,.72)*a.step(.20,.42))*.5+a.step(.26,.50)*.45); sh=(m.z-float(e[2]))*(1/p.er); q=m.mix(ir,wh,a.step(.183,.199)); m.col=m.mix(q,'#1c100c',sh.step(.18,.62)*.62+sh.step(-.40,-.72)*.30); m.rough=.06; mt=m.done(); m.p.inputs['Specular IOR Level'].default_value=.28; o=ball('Eye',e,p.er,(1,0,0),mt,0,None,seg,40,cut=.62)
        move(o,lambda v,e=e:v+np.array([1,0,0])*(.00062*ss(.52,.18,np.arccos(np.clip((v-e)[:,0]/np.linalg.norm(v-e,axis=1),-1,1))))[:,None]); out.append(o)
        t=Mat('Corner'); t.col=t.mix('#b08a80','#6e4039',((t.y-float(e[1])).abs()*(1/p.er)).step(.86,1.16)); t.rough=.25; o=ball('Eye',e+np.array([-.0034,0,0]),p.er,(1,0,0),t.done(),0,None,24,14,cut=.55); move(o,lambda v,e=e:e+(v-e)*[1.,1.24,.96]); out.append(o)
    return out
def lashes(s,mat,n=170,L=(.0070,.0038),seed=4):
    """Upper and lower lashes along the rims of the lids."""
    p=s.p; out=[]; r=np.random.default_rng(seed)
    for k,e in enumerate(p.eye):
        q=s.v-e; d=np.linalg.norm(q,axis=1); near=np.flatnonzero((np.abs(d-p.er)<.0022)&(q[:,0]>p.er*.25)); sg=1 if k==0 else -1
        for up in(1,-1):
            R=[]; D=[]; t=np.sort(r.uniform(-1,1,n if up>0 else int(n*.6)))
            for u in t:
                y=u*p.er*.98; b=near[np.abs(q[near,1]-y)<.0011]
                if len(b)<2: continue
                gap=q[b,2]; mid=np.median(q[near,2]); cand=b[(q[b,2]>mid) if up>0 else (q[b,2]<mid)]
                if not len(cand): continue
                i=cand[np.argmin(q[cand,2])] if up>0 else cand[np.argmax(q[cand,2])]; out_=u*sg; R.append(s.v[i]+[.0004,0,.0002*up]+r.normal(0,.00012,3)); D.append(np.array([1.,sg*(.10+.95*u*sg),(-.10 if up>0 else -.42)])+r.normal(0,.09,3))
            if len(R)<4: continue
            R,D=np.array(R),np.array(D); ln=(L[0] if up>0 else L[1])*r.uniform(.7,1.1,len(R))*np.interp(np.linspace(0,1,len(R)),[0,.15,1],[.7,1,1] if sg>0 else [1,1,.7]); out.append(strands('Lash',R,D,ln,.00008,mat,7,3,np.tile([-.15,0,1. if up>0 else -.3],(len(R),1)),.42,tip=.1))
    return out
def brow(s,mat,n,L=.0085,r_=.00010,seed=2):
    lo,hi=BROWS[s.p.who]; w=ss(-.4,2.6,s.z-I_(s.aa,lo))*ss(-.4,3.2,I_(s.aa,hi)-s.z)*ss(lo[0][0]-.5,lo[0][0]+6,s.aa)*(s.aa<lo[-1][0])*(np.abs(s.z)<45)*(1 if s.p.who!='captain' else np.interp(s.aa,[5,11,33,41,50],[.55,1,1,.55,.40]))*(s.v[:,0]>s.p.c[0]-.05); s.browm=w; s.C=s.C+(np.array(lin('#2a1a12'))-s.C)*((.55 if s.p.who=='captain' else .50)*w)[:,None]; R,N,g,r=s.scatter(w,n,seed); a,z=chart(s.p,R); S_=np.sign(a); u=np.clip((np.abs(a)-lo[0][0])/(lo[-1][0]-lo[0][0]),0,1); h=np.clip((z-I_(np.abs(a),lo))/(I_(np.abs(a),hi)-I_(np.abs(a),lo)+1e-6),0,1); up=np.interp(u,[0,.12,.35,.6,1],[1.6,.95,.42,.05,-.35])-(h-.45)*np.interp(u,[0,.2,1],[.1,.9,.7]); D=np.stack([-.10*np.ones(n),S_*1.,up],1)+r.normal(0,.16,(n,3)); D=flat(D,N)+N*r.uniform(.12,.30,n)[:,None]; return strands('Brow',R,D,L*r.uniform(.5,1.1,n)*np.interp(u,[0,.15,.7,1],[.75,1,.85,.55]),r_,mat,5,3,np.stack([0*u,S_*.6,-.8+0*u],1),.22,tip=.2)
def beard(s,mat,k=1.):
    """Close on the cheeks, longer on the chin, a thin moustache, a tuft under the lip."""
    aa,z=s.aa,s.z; out=[]; front=s.v[:,0]>s.p.c[0]-.10; out_=(1-s.inside)*(1-np.clip(s.lip*1.6,0,1))
    side=ss(-3,4,aa-I_(z,B_FRONT))*ss(-1.5,3,I_(z,B_BACK)-aa)*ss(26,10,z); chin=ss(1.5,-4,z-I_(aa,B_TOP))*(aa<26); m=np.maximum(side,chin)*ss(-3,4,z-I_(aa,B_LOW))*front*(aa<75)*out_; edge=I_(aa,B_LOW); low=ss(26,4,z-edge)
    dens=m*(.26+.74*np.maximum(low,ss(40,12,aa)))*ss(-.75,.1,noise3(s.v,70,3,2)+.35); fine=hairmat('BeardF','#17100c','#38281d',.60); kk=k+(1-k)*np.maximum(ss(9,1,z-edge),ss(-.30,-.65,s.N[:,2])); R,N,g,r=s.scatter(dens*kk,int(15500*np.sum(dens*kk)/np.sum(dens)),11); a,zz=chart(s.p,R); S_=np.sign(a); aa_=np.abs(a); ln=np.interp(aa_,[0,18,30,45,66],[.0105,.0100,.0080,.0052,.0040])*(.55+.45*g(low))*r.uniform(.55,1.2,len(R)); D=np.stack([.35*np.ones(len(R)),-S_*np.interp(aa_,[0,10,30,66],[0,.15,.35,.25]),-1.*np.ones(len(R))],1)+r.normal(0,.21,(len(R),3)); D=flat(D,N)+N*r.uniform(.20,.62,len(R))[:,None]; out.append(strands('Beard',R,D,ln*1.12,.000082,fine,7,3,-N,.25,(ln*.06,r.uniform(.3,.8,len(R)),r.uniform(0,TAU,len(R))),.25))
    thin=hairmat('Thin','#1a110c','#3a2a1e',.65); mo=ss(-.6,2.4,I_(aa,M_TOP)-z)*ss(-.2,1.6,z-I_(aa,M_LOW))*(aa<18.5)*front*out_*np.interp(aa,[0,1.2,6,9,12,16,18.5],[.9,.95,1,.48,.20,.17,.06]); R,N,g,r=s.scatter(mo,int(1250*k),12); a,_=chart(s.p,R); D=np.stack([.15+0*a,np.sign(a)*np.interp(np.abs(a),[0,3,10,17],[.10,.45,1.05,.85]),-1+0*a],1)+r.normal(0,.24,(len(R),3)); D=flat(D,N)+N*r.uniform(.12,.34,len(R))[:,None]; out.append(strands('Moustache',R,D,.0050*r.uniform(.5,1.15,len(R)),.000075,thin,5,3,-N,.2,tip=.2))
    so=ss(.6,-1,z+76.6)*ss(-85,-82,z)*ss(4.2,2.0,aa+np.maximum(-79-z,0)*.35)*front*out_; R,N,g,r=s.scatter(so,int(260*k),13); D=np.stack([.25+0*R[:,0],r.normal(0,.35,len(R)),-1+0*R[:,0]],1); D=flat(D,N)+N*.3; out.append(strands('Soul',R,D,.0058*r.uniform(.5,1.1,len(R)),.000075,thin,5,3,-N,.2,tip=.2))
    s.C0=s.C.copy(); s.fuzz=np.maximum(np.maximum(m,mo),so)
    if k<1: s.C=s.C+(np.array(lin('#2a1d17'))-s.C)*(.72*m*np.maximum(ss(9,1,z-edge),ss(-.30,-.65,s.N[:,2])))[:,None]
    s.C=s.C*(1-.42*np.clip(np.maximum(m*(.5+.5*low),np.maximum(mo,so)*.75),0,1))[:,None]+np.array(lin('#3b2c24'))*.42*np.clip(np.maximum(m*(.5+.5*low),np.maximum(mo,so)*.75),0,1)[:,None]*.9; return out
def scalp(s): return ss(-2.5,3,s.z-I_(s.aa,HAIRLINE))*(1-s.sets(4,5,soft=1))
def curls(s,mat,n=1900,per=9,seed=21):
    """Tight ringlets: a clump of hairs winds round one helix; short and straight where the sides are faded."""
    aa,z=s.aa,s.z; cap=scalp(s); full=ss(-3,16,z-I_(aa,FULL))*cap; out=[]; fade=cap*(1-full*.8); R,N,g,r=s.scatter(fade*(.25+.75*ss(-12,10,z-I_(aa,FULL))),8500 if s.p.who=='captain' and private('skin.png') else 15000,5); h=g(ss(-26,4,z-I_(aa,FULL))); D=N*np.interp(h,[0,1],[.45,.9])[:,None]+flat(np.tile([-.35,0,-1.],(len(R),1)),N)*.7+r.normal(0,.22,(len(R),3)); out.append(strands('Fade',R,D,(.0016+.0036*h)*r.uniform(.7,1.25,len(R)),.00010,mat,5,3,-N,.2,(.0010*h+.0001,r.uniform(.4,1.2,len(R)),r.uniform(0,TAU,len(R))),.3))
    R,N,g,r=s.scatter(full,n,seed); f=g(full); a,zz=chart(s.p,R); top=ss(30,95,zz); brow_=ss(52,20,np.abs(a))*ss(84,56,zz); ln=(.005+.0335*f*(.12+.88*top)+.005*brow_)*(1-.42*ss(36,70,np.abs(a))*ss(98,56,zz))*(1-.30*ss(-.055,-.115,R[:,0]-s.p.c[0]))*r.uniform(.78,1.22,n); lean=np.stack([.35*ss(50,0,np.abs(a))+.35*brow_,.0*a,.10*top-.12-.45*brow_],1); D=N+lean+r.normal(0,.22,(n,3)); D/=np.linalg.norm(D,axis=1,keepdims=True); rad=r.uniform(.0042,.0070,n)*(.50+.50*f*(.4+.6*top)); turn=np.maximum(ln/r.uniform(.0082,.0125,n),1.25); ph=r.uniform(0,TAU,n); i=np.repeat(np.arange(n),per); m=len(i); out.append(strands('Curls',R[i]+r.normal(0,.0003,(m,3))-N[i]*.001,D[i]+r.normal(0,.008,(m,3)),ln[i]*r.uniform(.90,1.04,m),.00013,mat,40,3,np.tile([.1,0,-1.],(m,1)),.14,(rad[i]*r.uniform(.965,1.035,m),turn[i],ph[i]+r.normal(0,.05,m)),.5)); s.roots=(R,D,ln,rad,turn,ph,N)
    k=70*8; q=r.integers(0,n,900); out.append(strands('Stray',R[q],D[q]+r.normal(0,.35,(900,3)),ln[q]*r.uniform(1.0,1.35,900),.00007,mat,30,3,None,0,(rad[q]*1.1,turn[q]*.8,ph[q]),.4))
    s.C=s.C+(np.array(lin('#15100e'))-s.C)*np.clip(.92*full+.62*fade*ss(-30,2,z-I_(aa,FULL)),0,1)[:,None]; return out

# ------------------------------------------------------------------ teeth, the boy's hair, the scarf
def teeth(p,k=None):
    """Real tooth shapes on two gums, the lower row hanging from the jaw."""
    z=np.load(SRC+'visitors/teeth.npz'); k=k or dict(captain=1.,scientist=1.0,boy=.88)[p.who]; v=ax(z['v'])*k; up=z['r']==1; m=p.mouth; fr=v[:,0].max(); v=v+[m[0]-.0078-fr,0,m[2]+.0004]; v[up]+=[0,0,-.0016*k]; v[~up]=swing(v[~up],np.ones((~up).sum()),p.hinge,(0,1,0),p.open); t=Mat('Enamel'); t.col=t.mix('#e9dfcd','#d8c4a2',t.noise(180,2)*.6); t.rough=.16; t=t.done(); g=Mat('Gum'); g.col=g.mix('#a8524e','#c4736a',g.noise(120,3)); g.rough=.28; g=g.done(); st=np.r_[0,np.cumsum(z['n'])]; out=[]
    for row in(True,False): i=np.flatnonzero(up==row); nw=np.full(len(v),-1); nw[i]=np.arange(len(i)); out.append(mesh('Teeth',v[i],[nw[z['l'][a:b]] for a,b in zip(st,st[1:]) if nw[z['l'][a]]>=0],t))
    a=np.linspace(-1.15,1.15,30); y=.0255*k*np.sin(a); x=m[0]-.0155+.034*k*(np.cos(a)-1)
    for s_ in(1,-1): C=np.stack([x,y,m[2]+s_*.0122*k+0*a],-1); C=C if s_>0 else swing(C,np.ones(30),p.hinge,(0,1,0),p.open); out.append(tube('Gum',C,.0056*k,10,g))
    q=np.linspace(0,1,12); C=np.stack([m[0]-.058+.040*q,0*q,m[2]-.017*k+.006*np.sin(q*np.pi)],-1); C=swing(C,np.ones(12),p.hinge,(0,1,0),p.open*.95); tg=Mat('Tongue'); tg.col=tg.mix('#8f3f40','#b25a56',tg.noise(60,3)); tg.rough=.35; o=tube('Tongue',C,.0062*k*np.interp(q,[0,.5,.9,1],[1,1.05,.8,.3]),14,tg.done(),flat=1.); move(o,lambda v:(v-[0,0,C[:,2].mean()])*[1,2.6,1]+[0,0,C[:,2].mean()]); out.append(o); return out
BOYLINE=[(0,46),(12,47),(24,46),(34,40),(42,26),(48,10),(53,-4),(58,-16),(66,-10),(74,6),(84,12),(100,8),(108,-10),(118,-40),(140,-66),(180,-72)]
def tousled(s,mat,n=900,per=20,seed=31):
    """Hair a few centimetres long that falls outwards from the crown in locks, over the forehead in front."""
    cap=ss(-3,4,s.z-I_(s.aa,BOYLINE))*(1-s.sets(4,5,soft=1)); s.C=s.C+(np.array(lin('#2a1a12'))-s.C)*(cap*.9)[:,None]; R,N,g,r=s.scatter(cap*(1+1.6*G(s.v,s.p.c+[-.125,.012,.098],(.05,.05,.05))),n,seed); a,z=chart(s.p,R); c=s.p.c; crown=c+[-.125,.012,.098]; T=flat(R-crown,N); sw=np.radians(28)*np.exp(-np.linalg.norm(R-crown,axis=1)/.07); T=T*np.cos(sw)[:,None]+np.cross(N,T)*np.sin(sw)[:,None]; side=ss(35,70,np.abs(a)); T=flat(T+np.stack([-.10*side,.62*(1-side)*ss(-30,40,a+40),-.55*side],1),N); D=N*(r.uniform(.30,.62,n)+.22*(1-side)*ss(90,50,z))[:,None]+T+r.normal(0,.10,(n,3)); D/=np.linalg.norm(D,axis=1,keepdims=True)
    ln=np.interp(z,[-70,-10,22,55,85,115],[.008,.011,.016,.034,.046,.048])*r.uniform(.72,1.22,n)*np.where((np.abs(a)<42)&(z<80),.86,1.); i=np.repeat(np.arange(n),per); m=len(i); u=r.normal(0,1,(m,3)); off=flat(u,N[i])*r.uniform(0,.0085,m)[:,None]; ends=-off*.75; bend=-N*.62+np.array([0,0,-.55]); rad=r.uniform(.0008,.0030,n); out=[strands('Locks',R[i]+off-N[i]*.0012,D[i]*1.+ends/ln[i][:,None]*.8+r.normal(0,.03,(m,3)),ln[i]*r.uniform(.80,1.04,m),.00017,mat,16,3,bend[i],.62,(rad[i],r.uniform(.5,1.1,n)[i],r.uniform(0,TAU,n)[i]+r.normal(0,.2,m)),.18)]; s.locks=(R,D,ln,bend,N); return out
def oval(p,a,z): return np.sqrt((a/50)**2+((z+30)/dict(scientist=86)[p.who])**2)
def settle(p,X,F,W,hits,pins,frames=34,slack=.06,stiff=8.,bend=.8,name='Scarf'):
    """Lets a cloth fall onto things that do not move."""
    s=bpy.context.scene; s.frame_start=1; s.frame_end=frames; ob=[]
    for v,f in hits: b=mesh('Hit',v,f); b.modifiers.new('hit','COLLISION'); b.collision.thickness_outer=.003; b.collision.cloth_friction=14; ob.append(b)
    o=mesh(name,X,F); g=o.vertex_groups.new(name='pin'); [g.add([int(i)],float(min(pins[i],1)),'REPLACE') for i in np.flatnonzero(pins>.004)]; m=o.modifiers.new('cloth','CLOTH'); a=m.settings; a.quality=6; a.mass=.2; a.tension_stiffness=a.compression_stiffness=stiff; a.shear_stiffness=stiff*.3; a.bending_stiffness=bend; a.tension_damping=a.compression_damping=8; a.air_damping=3; a.vertex_group_mass='pin'; a.shrink_min=-slack; m.collision_settings.distance_min=.003; m.collision_settings.collision_quality=4; m.point_cache.frame_start=1; m.point_cache.frame_end=frames
    for f in range(1,frames+1): s.frame_set(f)
    e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); v=np.empty(len(e.vertices)*3,np.float32); e.vertices.foreach_get('co',v); v=v.reshape(-1,3).astype(float); [bpy.data.objects.remove(q) for q in ob+[o]]; return v
def scarf(p,coat):
    """The scarf settles once; after that it is read back until the head, the pose or this code's recipe changes."""
    import zlib; f=SRC+'visitors/scarf_scientist.npz'; key=str(zlib.crc32(np.round(p.S[1][p.V[1][:,2]>1.2],3).astype(np.float32).tobytes()))+repr(p.hands)+'r4'
    if os.path.exists(f):
        z=np.load(f)
        if str(z['key'])==key: a,b=[Cloth(*[z[q+k] for k in 'XVFWB']) for q in 'hw']; a.face=z['face']; b.shape=tuple(z['shape']); return a,b
    a,b=drapedscarf(p,coat); np.savez_compressed(f,key=key,face=a.face,shape=b.shape,**{q+k:getattr(o,k) for q,o in(('h',a),('w',b)) for k in 'XVFWB'}); return a,b
def drapedscarf(p,coat):
    """A soft scarf: close round the face, over the hair, down into a loose wrap that lies on the collar."""
    V=p.V[1]; a,z=chart(p,V); fs=np.repeat(SETS,COUNT[0]); q=FACES[1].reshape(-1,4); J=p.J['neck']; o_=oval(p,np.abs(a),z); inner=(o_<1)&(V[:,0]>p.c[0]-.06); mouth=(np.abs(V[:,1])<.040)&(np.abs(V[:,2]-p.mouth[2])<.040)&(V[:,0]>p.mouth[0]-.075); keep=np.isin(fs,(17,22,4,5))&~inner[q].any(1)&~(mouth[q].all(1)&(o_[q]<1.05).any(1))&(V[q][...,2]>J[2]-.012).all(1); q=q[keep]; n=len(V); par=np.arange(n)
    def root(i):
        while par[i]!=i: par[i]=par[par[i]]; i=par[i]
        return i
    for t in q:
        r=root(t[0]); [par.__setitem__(root(b),r) for b in t[1:]]
    rr=np.array([root(t[0]) for t in q]); k,c=np.unique(rr,return_counts=True); q=q[rr==k[np.argmax(c)]]; u,F=np.unique(q,return_inverse=True); F=F.reshape(-1,4); B=V[u]; ed=np.concatenate([F[:,[i,(i+1)%4]] for i in range(4)]); e,c=np.unique(np.sort(ed,1),axis=0,return_counts=True); rim=np.unique(e[c==1]); g=np.bincount(e.ravel(),minlength=len(u)).astype(float)[:,None]; N=normals(B,F)
    def sm(x): o=np.zeros_like(x); np.add.at(o,e[:,0],x[e[:,1]]); np.add.at(o,e[:,1],x[e[:,0]]); return o/g
    au,zu=chart(p,B); ear=np.isin(u,np.unique(FACES[1].reshape(-1,4)[np.isin(fs,(4,5))])); face=np.intersect1d(rim,np.flatnonzero((B[:,0]>p.c[0]-.085)&(oval(p,np.abs(au),zu)<1.25))); d=.0065+.004*ss(-20,40,zu)+.026*G(B,p.c+[-.190,0,.012],(.05,.07,.055)); d[ear]=-.06; ns=N.copy()
    for _ in range(16): ns=sm(ns)
    ns/=np.linalg.norm(ns,axis=1,keepdims=True); X=B+ns*np.maximum(d,.002)[:,None]; 
    for _ in range(3):                                                 # slide the rim along the skin onto a true oval
        au_,zu_=chart(p,X[face]); k=1.03/oval(p,np.abs(au_),zu_); ang=np.radians(np.sign(au_)*np.abs(au_)*k); z_=(-30+(zu_+30)*k)/1000+p.c[2]; rr_=np.hypot(X[face][:,0]-p.c[0]-AXIS,X[face][:,1]); X[face]=np.stack([p.c[0]+AXIS+rr_*np.cos(ang),rr_*np.sin(ang),z_],-1); t_=BVHTree.FromPolygons(V.tolist(),FACES[1].reshape(-1,4)[np.isin(fs,(17,22))].tolist()); hh=[t_.find_nearest(Vector(x)) for x in X[face]]; X[face]=np.array([np.array(h[0])+np.array(h[1])*.0022 for h in hh])
    oth=np.setdiff1d(rim,face)
    for i in range(260):
        Y=X*.4+sm(X)*.6; Y[face]=X[face]; Y[oth]=X[oth]; v=d-np.sum((Y-B)*ns,1); v[face]=0; X=Y+ns*np.maximum(v,0)[:,None]*.8
    W=p.B[1][u]; S0=carry(p,X,W,p.R,p.T); w=np.zeros(len(u)); w[rim]=1; k=w.copy()
    for _ in range(2): k=np.maximum(w,sm(k[:,None])[:,0]*.9)
    w=np.where(k>.2,k,0); v=settle(p,S0,F,W,[(p.S[1],[t.tolist() for t in FACES[1].reshape(-1,4)])],w,26,.05,9.,1.6); 
    ec=[B[ear&(B[:,1]*s_>0)].mean(0) for s_ in(1,-1)]; near=np.maximum(*[G(X,q_,(.042,.05,.05)) for q_ in ec])[:,None]
    for i in range(60): v=v*(1-near*.6)+sm(v)*near*.6
    hood=Cloth(X,v,F,W,B); hood.face=face
    # the wrap: rings from under the chin out to the shoulders, with deep soft drapes
    m,nr=110,46; ph=np.linspace(0,TAU,m,endpoint=False); vv=np.linspace(0,1,nr)[:,None]; cs=np.cos(ph)[None]; sn=np.sin(ph)[None]; fr=ss(-.3,1,cs); R,T=p.R['chest'],p.T['chest']; ax0=J+[.004,0,0]; rx=.070+.010*fr; ry=.066; ztop=p.c[2]-(.100+.022*fr); zbot=J[2]-(.018+.064*fr**1.5)
    rad=np.interp(vv,[0,.12,.45,.75,1],[.0,.016,.042,.055,.050])+.0*cs; rad=rad*(1+.10*fr); q1=noise3(np.stack([cs*np.ones_like(vv),sn*np.ones_like(vv),vv*2.2*np.ones_like(cs)],-1).reshape(-1,3),1.6,4,3).reshape(nr,m); cr=lambda x:np.sign(np.sin(x))*np.abs(np.sin(x))**.72; fold=(.0082*cr(TAU*(1.75*vv+.46*np.sin(ph+.6)[None]+.13*np.sin(2*ph+1)[None]+.30*q1))+.0036*cr(TAU*(4.3*vv-.62*np.sin(ph+.2)[None]+.55*q1)))*ss(0,.10,vv)*(.50+.50*fr); P=np.stack([ax0[0]+(rx+rad+fold)*cs+.020*fr*vv,ax0[1]+(ry+rad+fold)*sn,ztop+(zbot-ztop)*vv**1.15+.006*np.sin(np.pi*vv)-fold*.35],-1); nz=noise3(P,24,6,3); P=P+np.stack([cs*nz,sn*nz,0*nz],-1)*.0035; P=P-ax0; P=ax0+P; hw=ss(.35,0,vv)*np.ones((1,m)); Wc=np.zeros((nr,m,len(TREE))); Wc[...,ID['head']]=hw*.8; Wc[...,ID['chest']]=1-hw*.8; q0=carry(p,P.reshape(-1,3),Wc.reshape(-1,len(TREE)),p.R,p.T)
    i=np.arange(nr*m).reshape(nr,m); j=np.roll(i,-1,1); Fc=np.stack([i[:-1],i[1:],j[1:],j[:-1]],-1).reshape(-1,4); wrap=Cloth(P.reshape(-1,3),q0,Fc,Wc.reshape(-1,len(TREE)),P.reshape(-1,3)); wrap.shape=(nr,m); print('scarf',len(u),'verts',flush=True); return hood,wrap

# ------------------------------------------------------------------ what turns a bare suit into a garment
def fabric(name,cols,weave=1.,rough=.82,rules=None,scale=1.):
    """Woven cloth. rules(m,col,bump) -> col,bump may add bands and panels from the B numbers (u along the arm, v standing height/2, part |y|*2)."""
    m=Mat(name); n=m.noise(9,4,.6); f=m.noise(55,3); w=(m.x*2600).sin()*(m.z*2600+m.y*2600).sin(); col=m.mix(cols[0],cols[1],n*.65+f*.35); b=w*.10*weave+m.noise(700,2)*.25+f*.5; m.rough=rough
    if rules: col,b=rules(m,col,b)
    m.col=col; m.bump=b; m.depth=.0011*scale; return m.done()
def tags(p,g):
    """Numbers the fabric reads: how far along the arm, how high when standing, how far to the side."""
    X=g.X; u=np.zeros(len(X)); arm=np.zeros(len(X))
    for s_,k in((1,'L'),(-1,'R')): a,b,c=p.J['upper'+k],p.J['fore'+k],p.J['hand'+k]; m=g.W[:,[ID[q+k] for q in('upper','fore','hand')]].sum(1)>.5; t=(b-a)/np.linalg.norm(b-a); t2=(c-b)/np.linalg.norm(c-b); q=(X-a)@t; l=np.linalg.norm(b-a); q=np.where((X-b)@(t+t2)>0,l+(X-b)@t2,q); hi=True; u=np.where(m&hi,np.maximum(u,q),u); arm=np.where(m&(q>.03),1.,arm)
    return np.stack([u,X[:,2]/2,arm,0*u],-1)
def plate(name,g,yz,lift,mat,edge=.0,th=.0035,B=None):
    """A sewn-on piece: a grid of standing (y,z) on the chest, raised with soft edges."""
    Y,Z_=yz; a,b=Y.shape; u=np.linspace(0,1,b)[None]; v=np.linspace(0,1,a)[:,None]; d=np.minimum(np.minimum(u,1-u)*b,np.minimum(v,1-v)*a); L=lift+th*np.clip(d/1.2,0,1)**.5; P,N,_=g.chest(Y,Z_,L); return grid(name,P,mat,B=np.stack([np.broadcast_to(u,Y.shape),np.broadcast_to(v,Y.shape),0*Y,0*Y],-1) if B is None else B)
def rect(c,w,h,nx=14,nz=14,round_=0.): y=np.linspace(-.5,.5,nx)[None]*np.ones((nz,1)); z=np.linspace(.5,-.5,nz)[:,None]*np.ones((1,nx)); return c[0]+y*w*(1-round_*np.clip(-z*2,0,1)**4),c[1]+z*h
def around(g,p,z,n=72,c=None,lift=.003):
    """A band that goes right round the body at standing height(s) z."""
    a=np.linspace(0,TAU,n,endpoint=False); O=np.stack([np.stack([np.cos(a),np.sin(a),0*a],-1)*.6+[(c if c is not None else 0),0,q] for q in z]); D=-np.stack([np.cos(a),np.sin(a),0*a],-1)[None]*np.ones((len(z),1,1)); return g.onto(O,D,lift)
def loops(g):
    out={}; 
    for l in g.rims(): c=g.X[l].mean(0); k='neck' if c[2]>1.2*(g.X[:,2].max()/1.45) else ('wrist' if c[2]>.55*(g.X[:,2].max()/1.45) else 'ankle')+('L' if c[1]>0 else 'R'); out[k]=l
    return out
def even(P,n,keep=.0,it=6):
    """A closed loop of points spread evenly and softened."""
    Q=np.r_[P,P[:1]]; u=np.r_[0,np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]; t=np.linspace(0,u[-1],n,endpoint=False); R=np.stack([np.interp(t,u,Q[:,j]) for j in range(3)],-1)
    for _ in range(it): R=R*.5+.25*(np.roll(R,1,0)+np.roll(R,-1,0))
    return R
def hem(name,g,loop,mat,r=.0024,deep=.016,n=56,inward=None,low=False):
    """The edge of a sleeve or leg: rolled over and turned in, so nobody looks into an empty tube."""
    P=even(g.V[loop],n); c=P.mean(0); nx=np.cross(P[n//4]-c,P[0]-c); nx/=np.linalg.norm(nx); body=g.V.mean(0); nx*=np.sign(nx@(c-g.V[np.argsort(np.linalg.norm(g.V-c,axis=1))[:900]].mean(0))); rd=P-c; rd-=nx*(rd@nx)[:,None]; l=np.linalg.norm(rd,axis=1,keepdims=True); rd/=l; S_=inward or .72; t=[(r*.9,-.012),(r*1.6,-.004),(r*1.2,.0025),(0,.0040),(-r*1.4,.002),(-r*2.0,-.004)]; Q=[P+rd*a+nx*b for a,b in t]+[c+rd*l*S_-nx*deep]; Q=np.stack(Q); B=np.zeros(Q.shape[:2]+(4,)); B[...,0]=0 if low else .5; B[...,1]=.04 if low else .55; return grid(name,Q[::-1],mat,B=B,close=True)
def neckring(p,g,n=96):
    """Where the garment ends at the neck, by angle (0 = front), standing."""
    l=loops(g)['neck']; P=g.X[l]; a=np.arctan2(P[:,1],P[:,0]-p.J['neck'][0]); o=np.argsort(a); a,P=a[o],P[o]; t=np.linspace(-np.pi,np.pi,n,endpoint=False); f=lambda y:np.interp(t,np.r_[a-TAU,a,a+TAU],np.r_[y,y,y]); r_,z=f(np.hypot(P[:,0]-p.J['neck'][0],P[:,1])),f(P[:,2])
    for _ in range(10): r_=r_*.5+.25*(np.roll(r_,1)+np.roll(r_,-1)); z=z*.5+.25*(np.roll(z,1)+np.roll(z,-1))
    return t,r_,z
def neckout(p,a,z):
    """Radius of the neck itself at an angle and height."""
    V=p.V[1]; f=FACES[1].reshape(-1,4)[np.isin(np.repeat(SETS,COUNT[0]),(17,22,1))]
    if not hasattr(p,'nb'): p.nb=BVHTree.FromPolygons(V.tolist(),f.tolist())
    a,z=np.broadcast_arrays(a,z); out=np.zeros(a.shape)
    for i in np.ndindex(a.shape): d=Vector((math.cos(a[i]),math.sin(a[i]),0)); h=p.nb.ray_cast(Vector((p.J['neck'][0],0,z[i])),d); out[i]=h[3] if h[0] else .06
    return out
def lay(p,P,head=None):
    """Carries standing points with the chest (and partly the head) to the seat."""
    s_=P.shape; q=P.reshape(-1,3); W=np.zeros((len(q),len(TREE))); h=np.zeros(len(q)) if head is None else np.broadcast_to(head,s_[:-1]).ravel(); W[:,ID['neck']]=h; W[:,ID['chest']]=1-h; return carry(p,q,W,p.R,p.T).reshape(s_)
def surface(p,a,r_,z): return np.stack([p.J['neck'][0]+r_*np.cos(a),r_*np.sin(a),z],-1)
def offcoat(g,P,gap):
    """Pushes standing points out of the garment they lie on."""
    q=P.reshape(-1,3).copy()
    for i,x in enumerate(q):
        h=g.bvh.find_nearest(Vector(x)); n=np.array(h[1]); o=np.array(h[0]); c=np.array([-.01,0,1.15]); n*=np.sign(n@(o-c)+1e-9); d=(x-o)@n
        if d<gap: q[i]=x+n*(gap-d)
    return q.reshape(P.shape)
def tee(p,g,mat,n=72,m=7,up=.012,fat=.0035):
    """The shirt underneath: from inside the opening up to a rib that hugs the neck."""
    t,r0,z0=neckring(p,g,n); v=np.linspace(0,1,m)[:,None]; zt=z0+up*(1-.5*ss(-.2,1,np.cos(t))); rn=neckout(p,t,zt)+.003; rn=np.minimum(rn,r0-.002); R=r0-.002+(rn-r0+.002)*v**.9; Z_=z0-.010+(zt-z0+.010)*v; P=surface(p,t[None]*np.ones((m,1)),R,Z_); rib=[surface(p,t,rn+fat*math.sin(q)*1.2,zt+fat*(1-math.cos(q))) for q in np.linspace(.3,3.4,7)]; P=np.concatenate([P,np.stack(rib)]); return grid('Tee',lay(p,P,.15),mat,B=np.zeros(P.shape[:2]+(4,)),close=True)
def collar(p,g,mat,n=88,stand=.030,fall=.046,gap=.17,open_=.30,tip=.018,m=22):
    """A folded collar with points at the front."""
    t0,r0,z0=neckring(p,g,240); v=np.linspace(0,1,m); u=np.linspace(-1,1,n); e=gap+open_*ss(.42,1,v)[:,None]; A=np.sign(u)*(e+(np.pi-e)*(1-np.abs(u)))[...]; A=np.where(u[None]==0,np.pi,A); fr=ss(.55,1,np.abs(u))[None]; r_=np.interp(A.ravel(),t0,r0,period=TAU).reshape(A.shape); z=np.interp(A.ravel(),t0,z0,period=TAU).reshape(A.shape); s1=.36; k1=np.clip(v/s1,0,1)[:,None]; k2=np.clip((v-s1)/(1-s1),0,1)[:,None]; st=stand*(1-.28*fr); zt=z+st; rn=neckout(p,A[0:1],z[0:1]+st[0:1])+.0065; top=np.minimum(np.maximum(rn,r_-.016),r_-.002); R=r_-.001+(top-r_+.001)*k1; H=z-.004+(st+.004)*k1; ln=fall+tip*fr; bend=.0045*np.sin(np.pi*np.clip(k2*3.,0,1)); R=np.where(k2>0,top+.0030+.0035*ss(0,.12,k2)+(r_+.012-top)*k2**1.15+ln*.42*k2*k2,R); H=np.where(k2>0,z+st+.0028*np.sin(np.pi*np.clip(k2*5,0,1))-(ln*.90)*k2,H); P=surface(p,A,R,H); f=v>s1+.06; P[f]=offcoat(g,P[f],.0035); B=np.zeros(P.shape[:2]+(4,)); B[...,0]=(u*.5+.5)[None]; B[...,1]=v[:,None]; return P,B
def hoodroll(p,g,n=84,m=30):
    """A hood lying in folds round the back of the neck."""
    t0,r0,z0=neckring(p,g,240); u=np.linspace(-1,1,n)[None]; v=np.linspace(0,1,m)[:,None]; A=np.pi+u*2.42; A=(A+np.pi)%TAU-np.pi; bk=np.cos(u*1.25)**1.2; r_=np.interp(A.ravel(),t0,r0,period=TAU).reshape(A.shape); z=np.interp(A.ravel(),t0,z0,period=TAU).reshape(A.shape); th=v*np.pi*1.42-.45; w=.010+.034*bk; h=.018+.026*bk; fold=.0050*np.sin(TAU*(2.3*v+.25*np.sin(u*3)))*bk+.0022*np.sin(TAU*(5.2*v+u*1.1)); R=r_+w*.55-w*np.cos(th)+fold+.012*bk*v; H=z+.004+h*np.sin(th)*1.05-.022*bk*ss(.55,1,v)+fold*.4; P=surface(p,A*np.ones_like(v),R*np.ones_like(u),H); P=P+noise3(P,26,8,3)[...,None]*np.array([.002,.002,.003]); P=offcoat(g,P,.003); B=np.zeros(P.shape[:2]+(4,)); B[...,0]=u*.5+.5; B[...,1]=v; return P,B
def boot(p,side,kind,upper,sole,lace,n=30,m=36,light=False):
    """A boot built the way a last is: sections along the real foot with room round them, a round toe, a shaft, a thick sole."""
    k='L' if side>0 else 'R'; tall=p.V[0][:,2].max()/1.7; an=p.J['foot'+k]; ids=np.unique(np.concatenate([P0[i] for i in np.flatnonzero(np.isin(SETS,((14,)+tuple(range(46,64))+(25,)) if side>0 else ((13,)+tuple(range(26,46)))))])); q=p.V[0][ids]; lo=q[:,2].min(); x0,x1=q[:,0].min()-.008*tall,q[:,0].max()+.012*tall; t=(1-np.cos(np.linspace(0,np.pi,n)))/2; xs=x0+(x1-x0)*t; W=[];H=[];C=[]
    for x in xs: d=q[np.abs(q[:,0]-x)<.014*tall]; d=d if len(d) else q[np.argsort(np.abs(q[:,0]-x))[:12]]; W.append(np.ptp(d[:,1])/2+.008*tall); H.append(min(d[:,2].max(),an[2]+.02*tall)-lo+.008*tall); C.append((d[:,1].max()+d[:,1].min())/2)
    W,H,C=[np.convolve(np.pad(v,2,'edge'),[.1,.22,.36,.22,.1],'valid') for v in(np.array(W),np.array(H),np.array(C))]; H=np.maximum(H,.040*tall); en=np.clip(1-np.abs(2*t-1)**7,0,1)**.42; a=np.linspace(0,TAU,m,endpoint=False); ca,sa=np.cos(a),np.sin(a); f=lambda v,e:np.sign(v)*np.abs(v)**e; S=np.stack([np.stack([0*a+xs[i],C[i]+f(ca,.80)*W[i]*(.25+.75*en[i]),lo+H[i]*(.5+.5*f(sa,.74)*(.40+.60*en[i]))-H[i]*.10*(1-en[i])],-1) for i in range(n)])
    foot=np.zeros((n*m,len(TREE))); foot[:,ID['foot'+k]]=1; L_=lambda P,w:carry(p,P.reshape(-1,3),w,p.R,p.T).reshape(P.shape); B=np.zeros(S.shape[:2]+(4,)); B[...,0]=t[:,None]; B[...,1]=(S[...,2]-lo)/.15; out=[grid('Upper',L_(S,foot),upper,B=B,close=True,caps=True)]; light or smooth(out[0],1)
    # sole
    d=np.stack([np.stack([xs[i]+0*ca[:2],C[i]+np.array([-1,1])*W[i]*(.30+.70*en[i])*1.05],-1) for i in range(n)]); ring=np.r_[d[:,0],d[::-1,1]]; sn=20 if light else 72; ring=even(np.c_[ring,0*ring[:,0]],sn,it=3)[:,:2]; c=ring.mean(0); up=.006*ss(x1-.05,x1,ring[:,0]); th=.026*tall; prof=[(.93,-th),(.99,-th+.001),(1.02,-th+.006),(1.02,-.004),(1.015,.004),(.97,.007),(.80,.007)]; So=np.stack([np.c_[c+(ring-c)*q_,lo+z+up] for q_,z in prof]); w=np.zeros((So.shape[0]*sn,len(TREE))); w[:,ID['foot'+k]]=1; out.append(grid('Sole',L_(So,w)[::-1],sole,close=True,caps=True))
    # shaft up the ankle, padded rim
    h=(.105 if kind=='boot' else .030)*tall; leg=p.V[0][np.unique(np.concatenate([P0[i] for i in np.flatnonzero(np.isin(SETS,(15,14) if side>0 else (16,13)))]))]; Z_=np.linspace(lo+.045*tall,an[2]+h,9); R=[]
    for z in Z_: d=leg[np.abs(leg[:,2]-max(z,an[2]+.004))<.012*tall]; d=d[d[:,0]<an[0]+.055*tall]; e=d.mean(0); R.append((e[0],e[1],np.ptp(d[:,0])/2+.010*tall,np.ptp(d[:,1])/2+.010*tall))
    R=np.array(R); P=np.stack([np.stack([x+rx*ca,y+ry*sa,0*a+z],-1) for (x,y,rx,ry),z in zip(R,Z_)]+[np.stack([R[-1,0]+(R[-1,2]+e)*ca,R[-1,1]+(R[-1,3]+e)*sa,0*a+Z_[-1]+g_],-1) for e,g_ in((.003,.003),(.002,.007),(-.003,.008),(-.006,.002))]); w=np.zeros((P.shape[0]*m,len(TREE))); hh=ss(an[2]-.01,an[2]+.06*tall,P[...,2]).ravel(); w[:,ID['foot'+k]]=1-hh; w[:,ID['shin'+k]]=hh; B=np.zeros(P.shape[:2]+(4,)); B[...,0]=.3; B[...,1]=(P[...,2]-lo)/.15; o=grid('Upper',L_(P,w),upper,B=B,close=True); light or smooth(o,1); out.append(o)
    if light: return out,None
    bv=BVHTree.FromPolygons(S.reshape(-1,3).tolist(),[(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j) for i in range(n-1) for j in range(m)])
    for i in range(5):
        y=np.linspace(-1,1,9)*.021*tall; x=an[0]+(.040+.019*i)*tall; Q=[]
        for y_ in y: hit=bv.ray_cast(Vector((x+.004*(1 if i%2 else -1)*np.sign(y_),np.interp(x,xs,C)+y_,lo+.3)),Vector((0,0,-1.)))[0]; Q.append(np.array(hit)+[0,0,.0028] if hit else [x,an[1]+y_,lo+.06])
        w=np.zeros((9,len(TREE))); w[:,ID['foot'+k]]=1; out.append(tube('Lace',L_(np.array(Q),w),.0022,6,lace))
    return out,None
def captain(s,L,skin=True):
    """Everything that grows on the captain's head, and the skin itself."""
    hm=hairmat('Hair','#0c0807','#2a1c14',.24); bm=hairmat('BeardM','#120c0a','#33241c',.42); ph=private('skin.png'); out=beard(s,bm,.26 if ph else 1.)+curls(s,hm)+[brow(s,bm,420 if ph else 2500,.0080,.00007)]+lashes(s,hm)+eyes(s.p,L); mol=[]; bv=BVHTree.FromPolygons(s.v.tolist(),s.F[s.hf].tolist()); p=s.p
    for (a,zz),r in zip([(-1.5,41.0),(30.9,-37.2),(25.2,-32.8)],(.0016,.0011,.0010)): d=np.array([math.cos(math.radians(a)),math.sin(math.radians(a)),0]); o=np.array([p.c[0]+AXIS,0,p.c[2]+zz/1000]); h=bv.ray_cast(Vector(o+d*.3),Vector(-d)); mol.append((tuple(h[0]),r))
    if skin: f=s.F[s.hf]; k,i=np.unique(f,return_inverse=True); o=painted('Head',s.v[k],i.reshape(-1,4),s.C[k],s.R[k]); uvface(o,s.lv,s.hf); o.data.materials.append(skinmat('SkinC',1.,() if ph else mol,photo=ph)); out.append(o)
    return out

# ------------------------------------------------------------------ the three of them, whole
COAT=dict(captain=dict(slack=.02,stiff=24.,bend=2.6),scientist=dict(slack=.03,stiff=22.,bend=2.2),boy=dict(slack=.03,stiff=22.,bend=2.2)); HANDS=dict(captain=('point','rest'),scientist=('point','rest'),boy=('point','open'))
GAP=lambda B:.013+.006*ss(.75,.45,B[:,2])
def seam(m,x,at,w=.0016): return ((x-at).abs()).step(w,w*.35)
def person(who):
    """All the finely modelled parts of one person, grouped by what they belong to: name -> objects."""
    p=sit(rig(heads(who)),HANDS[who]); L=LOOKS[who]; s=paint(Skin(p),L); G_={}; put=lambda k,*o:G_.setdefault(k,[]).extend([q for x in o for q in(x if isinstance(x,(list,tuple)) else [x])])
    R,T,J=p.R['head'],p.T['head'],p.J['head']; sit_=Matrix.Translation(Vector(T))@Matrix(R.tolist()).to_4x4()@Matrix.Translation(Vector(-J)); onhead=lambda o:setattr(o,'matrix_world',sit_)
    # ---- head
    if who=='captain': h=captain(s,L,skin=True); n=[o.name.split('.')[0] for o in h]; put('hair',*[o for o,k in zip(h,n) if k in('Fade','Curls','Stray')]); put('eyes',*[o for o,k in zip(h,n) if k=='Eye']); put('lash',*[o for o,k in zip(h,n) if k=='Lash']); put('head',*[o for o,k in zip(h,n) if k in('Beard','Moustache','Soul','Brow','Head')])
    else:
        hm=hairmat('Lashes','#0b0807','#1a110c',.3)
        if who=='scientist': put('head',brow(s,hairmat('BrowS','#21150e','#453024',.6),1500,.0074,.000075)); put('lash',lashes(s,hm,190,(.0086,.0044)))
        else: put('hair',tousled(s,hairmat('HairB','#160d08','#4a2f1e',.36))); put('head',brow(s,hairmat('BrowB','#21150e','#48331f',.6),1150,.0062,.000075)); put('lash',lashes(s,hm,120,(.0064,.0034)))
        put('eyes',eyes(p,L)); f=s.F[s.hf]; f=f[(oval(p,s.aa,s.z)<1.22)[f].all(1)] if who=='scientist' else f; p.headf=f; k,i=np.unique(f,return_inverse=True); o=painted('Head',s.v[k],i.reshape(-1,4),s.C[k],s.R[k]); o.data.materials.append(skinmat('Skin_'+who)); put('head',o)
    put('teeth',teeth(p))
    for k in('hair','eyes','lash','teeth'): [onhead(o) for o in G_.get(k,[])]
    for o in G_['head']:
        if o.name.startswith('Head'): k=np.unique(getattr(p,'headf',s.F[s.hf])); move(o,lambda v,k=k:carry(p,v,p.B[2][k],p.R,p.T))
        else: onhead(o)
    # ---- hands
    hs=np.isin(s.fs,(9,10)+tuple(range(64,104))); f=s.F[hs]; k,i=np.unique(f,return_inverse=True); C=handpaint(p,s,L,k); o=painted('Hands',carry(p,p.V[2][k],p.B[2][k],p.R,p.T),i.reshape(-1,4),C,np.full(len(k),.55)); o.data.materials.append(skinmat('SkinH_'+who,1.2)); put('hands',o)
    g=dressed(p,sets=SUIT,gap=GAP,**COAT[who]); dress(p,g,who,put); p.coat=g; p.skin=s; return p,G_
def handpaint(p,s,L,k):
    v=p.V[2][k]; L_=lambda h:np.array(lin(h)); C=np.tile(L_(L['skin']),(len(k),1)); n1,n2=noise3(v,40,3,3),noise3(v,120,5,3); C=C*(1+.09*n1+.07*n2)[:,None]; m=np.zeros(len(s.v)); m[np.unique(s.F[np.isin(s.fs,(9,10))])]=1; tips=np.zeros(len(s.v)); tips[np.unique(s.F[np.isin(s.fs,(67,71,75,79,83,87,91,95,99,103))])]=1; kn=np.zeros(len(s.v)); kn[np.unique(s.F[np.isin(s.fs,(65,69,73,77,81,85,89,93,97,101))])]=1; C=C*(.86 if p.who=='captain' else 1.); w=.28*tips[k]+.14*kn[k]+.10*np.clip(n2,0,1); C=C+(L_(L['red'])-C)*w[:,None]; return np.clip(C,0,1)
def dress(p,g,who,put):
    """What each of them wears over the simulated suit."""
    top=p.V[0][:,2].max()/1.70; hipz=p.J['hips'][2]; B=tags(p,g); arm=p.J['fore'+'L']-p.J['upperL']; L1=np.linalg.norm(arm); metal=plain('Metal','#b9bcbd',.28)
    if who=='captain':
        def rules(m,c,b):
            on=m.part.step(.90,.97); band=m.u.step(.150,.151)*m.u.step(.176,.175)*on; c=m.mix(c,'#c9cdc8',band); c=m.mix(c,'#e07b2c',(m.u.step(.143,.144)*m.u.step(.151,.150)+m.u.step(.175,.176)*m.u.step(.183,.182))*on); s1=seam(m,m.u,.018)+seam(m,m.v*2,1.055)+seam(m,m.v*2,1.41*top); c=m.mix(c,'#0d1420',s1*.6); return c,b-s1*1.2+band*.5
        k=fabric('CoatC',('#1b2b42','#2a3f5b'),1.,.82,rules); k2=fabric('Collar',('#1d2e46','#2c415e')); white=fabric('Tee',('#d9d8d2','#eceae4'),.6,.85); tape=fabric('Tape',('#10161f','#1a222e')); orange=plain('Patch','#d9702a',.6)
    elif who=='scientist':
        def rules(m,c,b):
            low=(m.v*2).step(hipz+.030,hipz+.028)*m.u.step(.001,.0); c=m.mix(c,m.mix('#2b2e33','#3c4046',m.noise(30,3)),low); s1=seam(m,m.u,.018)+seam(m,m.v*2,1.40*top)*m.u.step(.01,0); c=m.mix(c,'#5a2a14',s1*.55); return c,b-s1*1.2+(1-low)*1.6
        k=fabric('CoatS',('#94482a','#b05d36'),1.,.80,rules); k2=fabric('CollarS',('#8c4326','#a45632')); white=None; tape=fabric('TapeS',('#23282c','#32383d')); orange=plain('PatchS','#1f7076',.6)
    else:
        def rules(m,c,b):
            low=(m.v*2).step(hipz+.020,hipz+.018)*m.u.step(.001,.0); c=m.mix(c,m.mix('#22324a','#34496a',m.noise(26,4)),low); wr=m.u.step(.40*top*1.05,.405*top*1.05); st=m.u.step(.12,.121)*m.u.step(.150,.149)*m.part.step(.90,.97); c=m.mix(c,'#f0e6cf',st); s1=seam(m,m.u,.016)+seam(m,m.v*2,1.37*top)*m.u.step(.01,0); c=m.mix(c,'#6b4c10',s1*.5); return c,b-s1*1.2+(1-low)*1.6
        k=fabric('CoatB',('#b98a22','#d3a436'),1.,.80,rules); k2=fabric('HoodB',('#7f8488','#9a9fa3'),1.3,.9,None,1.6); white=fabric('TeeB',('#7f8488','#94999d'),.8,.9); tape=fabric('TapeB',('#2a2d30','#3a3e42')); orange=plain('PatchB','#2a6a78',.6)
    o=mesh('Coat',g.V,g.F,k,B=B); smooth(o,1); put('coat',o); L_=loops(g)
    for q,l in L_.items():
        if q!='neck': put('coat',hem('Hem',g,l,k,.0028 if 'wrist' in q else .0032,.022,60,.80 if 'wrist' in q else .86,'ankle' in q))
    # zip down the front
    zt=neckring(p,g,240)[2][120]-.006; z=np.linspace(zt,hipz+.045,90)[:,None]; y=np.linspace(-1,1,7)[None]*.0105; lift=np.array([.0010,.0036,.0042,.0028,.0042,.0036,.0010])[None]; P,_,_=g.chest(y*np.ones_like(z),z*np.ones_like(y),lift*np.ones_like(z)); put('coat',grid('Placket',P,k2,B=np.zeros(P.shape[:2]+(4,)))); P,N,_=g.chest(np.zeros(420),np.linspace(zt-.002,hipz+.05,420),.0040); tt=np.arange(420); rr=np.where(tt%2,.0014,.0024); put('coat',tube('Zip',P,rr,6,metal)); i=4; c=P[i]; n=N[i]; dn=P[i+14]-P[i]; dn/=np.linalg.norm(dn); sd=np.cross(n,dn); put('coat',slab('Slider',c+n*.004,(dn,sd,n),(.012,.009,.006),metal),slab('Pull',c+dn*.017+n*.0055,(dn,sd,n),(.024,.0065,.0018),metal))
    # pockets with flaps, and a round badge on the arm
    if who!='boy':
        for s_ in(1,-1): c=(s_*.080*top,1.235*top); put('coat',plate('Pocket',g,rect(c,.098*top,.112*top,16,18,.10),.0022,k2,th=.0030),plate('Flap',g,rect((c[0],c[1]+.054*top),.106*top,.036*top,16,9),.0052,k2,th=.0034)); P,N,_=g.chest(np.array([c[0]]),np.array([c[1]+.044*top]),.0095); put('coat',ball('Snap',P[0],.0040,N[0],metal,0,None,14,8,cut=.5,squash=.5))
    else: c=(.070*top,1.255*top); put('coat',plate('Mark',g,rect(c,.050,.050,12,12),.0024,orange,th=.0016))
    for s_,q in((1,'L'),):
        a,b=p.J['upper'+q],p.J['fore'+q]; t=(b-a)/np.linalg.norm(b-a); n=np.cross(t,[1.,0,0])*-s_; n/=np.linalg.norm(n); n*=np.sign(n[1]*s_); w=np.cross(n,t); c=a+t*.085*top; rr=np.linspace(0,1,9)[:,None]; aa=np.linspace(0,TAU,32,endpoint=False)[None]; O=c+n*.2+(rr*np.cos(aa))[...,None]*w*.032*top+(rr*np.sin(aa))[...,None]*t*.032*top; P,_,_=g.onto(O,-n,.0024*(1-ss(.88,1,rr))*np.ones_like(aa)+.0018); m=badge(orange); BB=np.stack([rr*np.cos(aa)*.5+.5,rr*np.sin(aa)*.5+.5,rr*np.ones_like(aa),0*rr*aa],-1); put('coat',grid('Badge',P,m,B=BB,close=True))
    # ---- round the neck
    if who=='captain':
        P,BB=collar(p,g,k2); put('collar',grid('Collar',lay(p,P),k2,B=BB)); edge=P[-3]; put('collar',tube('Stitch',lay(p,edge),.0008,5,tape)); put('tee',tee(p,g,white))
        a=np.linspace(0,TAU,96,endpoint=False); zz=np.linspace(-.019,.019,7); body=g.keep((B[g.F][...,0]<.02).all(1)); O=np.stack([np.stack([np.cos(a),np.sin(a),0*a],-1)*.6+[0,0,1.050*top+q] for q in zz]); P,N,_=body.onto(O,-np.stack([np.cos(a),np.sin(a),0*a],-1)[None]*np.ones((7,1,1)),(.0068-.0050*np.abs(np.linspace(-1,1,7))**6)[:,None]*np.ones((1,96))); put('coat',grid('Belt',P,tape,B=np.zeros(P.shape[:2]+(4,)),close=True)); c=P[3,0]; n=N[3,0]; put('coat',slab('Buckle',c+n*.004,(np.cross(n,[0,0,1.]),np.array([0,0,1.]),n),(.044,.040,.006),plain('Buckle','#8d9193',.35)))
    elif who=='scientist':
        hood,wrap=scarf(p,g); m=Mat('Scarf'); m.col=m.mix(m.mix('#17606a','#2b8084',m.noise(18,3)),'#0f454d',m.noise(6,2).step(.55,.8)*.5); m.rough=.74; w=(m.x*2300).sin()*(m.z*2300+m.y*2300).sin(); m.bump=w*.12+m.noise(600,2)*.25+m.noise(46,3)*.6; m.depth=.0011; m=m.done(); o=mesh('Scarf',hood.V,hood.F,m); smooth(o,1); o2=mesh('Wrap',wrap.V,wrap.F,m); smooth(o2,1); put('scarf',o); put('wrap',o2); l=max(hood.rims(),key=lambda l:hood.X[l][:,0].mean()); put('scarf',tube('ScarfHem',np.r_[(q:=even(hood.V[l],110,it=12)),q[:1]]+[.0012,0,0],.0030,8,m,caps=False)); p.hood,p.wrap=hood,wrap
    else:
        P,BB=hoodroll(p,g); o=grid('Hood',lay(p,P),k2,B=BB); smooth(o,1); put('collar',o); put('tee',tee(p,g,white,up=.020,fat=.0055)); p.hoodP=P
        for s_ in(1,-1): P,_,_=g.chest(s_*(.030+.006*np.linspace(0,1,16)**2),np.linspace(1.385*top,1.265*top,16),.0045); put('coat',tube('Cord',P,.0022,7,white))
    # ---- shoes
    if who=='boy': u,so,la=fabric('Shoe',('#c8c6be','#dcdad2'),1.2,.7),plain('SoleB','#e6e2d8',.6),fabric('LaceB',('#e9e6dc','#f2efe6'))
    else: u=Mat('Leather'); u.col=u.mix('#17130f','#2c241c',u.noise(40,4)); u.rough=.48; u.bump=u.noise(420,3)*.6+u.noise(30,3); u.depth=.0009; u,so,la=u.done(),plain('Sole','#0e0e0e',.8),fabric('Lace',('#22201c','#33302a'))
    p.boots=[]
    for s_ in(1,-1): o,t_=boot(p,s_,'boot' if who!='boy' else 'shoe',u,so,la); put('shoes',*o); p.boots.append(t_)
def slab(name,c,ax_,size,mat):
    """A small rounded block along three given directions."""
    x,y,z=[q*.5 for q in size]; V=[(i*x,j*y,k*z) for i in(-1,1) for j in(-1,1) for k in(-1,1)]; o=mesh(name,V,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],mat); b=o.modifiers.new('B','BEVEL'); b.width=min(size)*.35; b.segments=2; b.limit_method='NONE'; apply(o); A=np.stack([np.asarray(a,float)/np.linalg.norm(a) for a in ax_],1); return move(o,lambda v:v@A.T+np.asarray(c))
def badge(base):
    """Round cloth badge: a small bright fish in a dark sea, a light rim."""
    m=Mat('Badge'); x,y=(m.u-.5)*2,(m.v-.5)*2; r=m.part; body=((x*1.55)**2+((y)*3.1)**2)**.5; tail=(x+.62).abs()+(y.abs()-.0)*.0; t=((x+.86).step(.42,.36))*((x+.86).step(-.02,.02))*(y.abs()-(0.62-(x+.86))*.62).step(.02,-.02); fish=body.step(.80,.74).max(t); c=m.mix('#0f2d44','#f08a2e',fish); c=m.mix(c,'#0a0a0a',(((x-.24)**2+(y-.05)**2)**.5).step(.055,.04)); c=m.mix(c,'#e9dcc0',r.step(.86,.88)); m.col=c; m.rough=.7; m.bump=fish*.6+r.step(.84,.90)*.8+m.noise(900,2)*.3; m.depth=.0014; return m.done()
