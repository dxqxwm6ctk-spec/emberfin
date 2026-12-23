"""The three of people.py made light enough for a phone: everything fine is baked onto about fourteen thousand triangles each, with bones to move them.
  blender -b --factory-startup -P crew.py -- captain        (or scientist, boy) writes crew_<who>.bytes, .json, _c.png, _n.png
Axes and size are the submarine's: origin in the middle of its dome, 1.7 units to a metre."""
import sys,os,json,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from people import *
import bmesh
SEAT=dict(captain=((-.58,0,-.10),0.),scientist=((.02,.60,-.36),.14),boy=((.02,-.60,-.30),-.14)); SIZE=1.7; ATLAS=dict(captain=2048,scientist=2048,boy=2048)
BONES=['root','torso','head','upR','foR','haR','upL','foL','haL','eyR','eyL','lids','jaw']; BI={b:i for i,b in enumerate(BONES)}
def follow(W,skin=False):
    """From the many bones of the seated pose to the thirteen the game moves."""
    o=np.zeros((len(W),13)); t=lambda *k:W[:,[ID[q] for q in k]].sum(1); b=t('belly'); n=t('neck'); o[:,0]=t('hips','thighL','thighR','shinL','shinR','footL','footR')+b*.45; o[:,1]=t('chest')+b*.55+n*(.5 if skin else 1); o[:,2]=t('head')+n*(.5 if skin else 0)
    for q in 'RL': o[:,BI['up'+q]]=t('upper'+q); o[:,BI['fo'+q]]=t('fore'+q); o[:,BI['ha'+q]]=t('hand'+q,*[f'f{i}{j}{q}' for i in range(5) for j in range(3)])
    return o/o.sum(1,keepdims=True)
class Part:
    """One piece of the light body and the fine pieces that are baked onto it."""
    def __init__(s,o,W,hi,cage,far,imp,skin=False,head=False): s.o,s.W,s.hi,s.cage,s.far,s.imp,s.skin,s.head=o,W,hi,cage,far,imp,skin,head
def uvs(o): u=np.empty(len(o.data.loops)*2,np.float32); o.data.uv_layers['UV'].data.foreach_get('uv',u); return u.reshape(-1,2).astype(float)
def put_uv(o,u): l=o.data.uv_layers.get('UV') or o.data.uv_layers.new(name='UV'); l.data.foreach_set('uv',np.asarray(u,np.float32).ravel())
def blank(name): m=bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes=True; return m
def piece(name,V,F,uv=None,tris=None,W=None):
    """A light mesh, thinned to a number of triangles; bone weights are read back from the full one."""
    o=mesh(name,V,F,blank('Light'))
    if uv is not None: put_uv(o,uv)
    if tris:
        n=sum(len(f)-2 for f in F); m=o.modifiers.new('d','DECIMATE'); m.ratio=min(1.,tris/n); m.use_collapse_triangulate=True; apply(o); T=np.concatenate([[(f[0],f[i],f[i+1]) for i in range(1,len(f)-1)] for f in F]); bv=BVHTree.FromPolygons(np.asarray(V).tolist(),T.tolist()); R=[]
        for x in points(o): h=bv.find_nearest(Vector(x)); t=T[h[2]]; a,b,c=np.asarray(V)[t]; q=np.array(h[0]); w=np.linalg.lstsq(np.stack([a-c,b-c],1),q-c,rcond=None)[0]; w=np.clip([w[0],w[1],1-w.sum()],0,1); R.append((w/w.sum())@W[t])
        W=np.array(R)
    return o,W
def lattice(name,P,close=False):
    """A light grid with its own flat map."""
    a,b=P.shape[:2]; c=b if close else b-1; q=lambda i,j:i*b+j%b; F=[(q(i,j),q(i,j+1),q(i+1,j+1),q(i+1,j)) for i in range(a-1) for j in range(c)]; Q=np.concatenate([P,P[:,:1]],1) if close else P; x=np.r_[0,np.cumsum(np.linalg.norm(np.diff(Q,axis=1),axis=-1).mean(0))]; y=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=-1).mean(1))]; uv=[(x[J],y[I]) for i in range(a-1) for j in range(c) for I,J in((i,j),(i,j+1),(i+1,j+1),(i+1,j))]; o=mesh(name,P.reshape(-1,3),F,blank('Light')); put_uv(o,uv)
    if close:      # a ring of cloth shows its outside
        n=np.empty(a*b*3,np.float32); o.data.vertex_normals.foreach_get('vector',n)
        if np.sum(n.reshape(a,b,3)*(P-P.mean(1,keepdims=True)))<0: o.data.flip_normals()
    return o
def unlid(o): bm=bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[max(bm.faces,key=lambda f:f.calc_area())],context='FACES_ONLY'); bm.to_mesh(o.data); bm.free()
def seat(o,skin):
    """The scarf's edge lies on the face, with no dark gap behind it."""
    e={}
    for f in o.data.polygons:
        for k in f.edge_keys: e[k]=e.get(k,0)+1
    v=points(o)
    for i in{i for k,c in e.items() if c==1 for i in k}:
        h=skin.find_nearest(Vector(v[i]),.03)
        if h[0]: v[i]=np.array(h[0])+np.array(h[1])*.0012
    o.data.vertices.foreach_set('co',v.astype(np.float32).ravel()); o.data.update()
def corners(lv,faces):
    if lv: return loopuv(lv).reshape(-1,4,2)[faces].reshape(-1,2)
    return np.concatenate([loopuv(0)[ST[0][f]:ST[0][f+1]] for f in faces])
def shellheight(V,N,C,reach=.0055,pc=86):
    """How far the hair stands off the skin over each point."""
    k=KDTree(len(C)); [k.insert(Vector(c),i) for i,c in enumerate(C)]; k.balance(); out=np.zeros(len(V))
    for i,(v,n) in enumerate(zip(V,N)):
        ids=[j for _,j,_ in k.find_range(Vector(v+n*.012),.032)]
        if len(ids)<4: continue
        d=C[ids]-v; a=d@n; l=np.linalg.norm(d-a[:,None]*n,axis=1); a=a[(l<reach)&(a>0)]; out[i]=np.percentile(a,pc) if len(a)>3 else 0
    return out
def light_parts(p,G_,who):
    tick=lambda n:print('  ',n,round(time.time()-T0,1),flush=True); s=p.skin; P=[]; R,T,J=p.R['head'],p.T['head'],p.J['head']; on=lambda v:(v-J)@R.T+T; one=lambda n,b:np.tile(np.eye(13)[BI[b]],(n,1)); aa,z=s.aa[:N0],s.z[:N0]; V0=s.v[:N0]; WB=p.B[2][:N0]; posed=carry(p,V0,WB,p.R,p.T); W=follow(WB,True); jw,ld=np.clip(p.W0['jaw'],0,1),np.clip(p.W0['lid'],0,1); W=W*(1-np.clip(jw+ld,0,1))[:,None]; W[:,BI['jaw']]+=jw; W[:,BI['lids']]+=ld; H=np.flatnonzero(np.isin(SETS,HEADSETS)); hair=G_.get('hair',[]); lash=G_['lash']; full=None
    if who=='scientist': q=oval(p,aa,z)<1.20; H=np.array([f for f in H if q[P0[f]].all()])
    else:
        full=ss(-3,16,z-I_(aa,FULL))*scalp(s)[:N0] if who=='captain' else ss(4,18,z-I_(aa,BOYLINE))*(1-s.sets(4,5,soft=1)[:N0]); H=np.array([f for f in H if not (full[P0[f]]>.97).all()])
    def cut(H): u,i=np.unique(np.concatenate([P0[f] for f in H]),return_inverse=True); n=np.r_[0,np.cumsum([len(P0[f]) for f in H])]; return u,[i[a:b].tolist() for a,b in zip(n,n[1:])]
    u,F=cut(H); p.skinbvh=BVHTree.FromPolygons(posed[u].tolist(),F); uv=corners(0,H); a,b=tile(uv[:,0],uv[:,1]); o,w=piece('LHead',posed[u],F,np.stack([a*2,b],-1),dict(captain=4300,scientist=3000,boy=3600)[who],W[u]); P.append(Part(o,w,G_['head']+lash,.0032,.009,1.9 if who=='captain' else 1.8,True,True))
    tick('head')
    # eyes: a front half each, and the pink behind it
    for k,e in enumerate(p.eye):
        for nm,c,cut_,sc,b,seg,rg in(('LEye',e,.50,(1,1,1),'ey'+'LR'[k],14,8),('LCorner',e+[-.0034,0,0],.52,(1.,1.24,.96),'head',14,4)): o=ball(nm,c,p.er,(1,0,0),blank('Light'),0,None,seg,rg,cut=cut_); unlid(o); v=points(o); v=e+(v-e)*sc if nm!='LEye' else v; r_=np.linalg.norm(v-c,axis=1)[:,None]; th=np.arccos(np.clip((v-c)[:,:1]/r_,-1,1)); d=(v-c)[:,1:]; d=d/(np.linalg.norm(d,axis=1,keepdims=True)+1e-9)*th*p.er; vi=np.empty(len(o.data.loops),np.int32); o.data.loops.foreach_get('vertex_index',vi); put_uv(o,d[vi]); move(o,lambda _,v=v:on(v)); P.append(Part(o,one(len(v),b),G_['eyes'][2*k:2*k+1] if nm=='LEye' else G_['eyes'][2*k+1:2*k+2],.0040,.012,3.0 if nm=='LEye' else .8,False,True))
    # teeth: two bent strips, and the tongue
    tt=[o for o in G_['teeth'] if o.name.startswith('Teeth')]
    for o_,b,sg in zip(tt,('head','jaw'),(1,-1)):
        v=points(o_); ys=np.linspace(v[:,1].min()+.0004,v[:,1].max()-.0004,11); C=[]
        for y in ys: d=v[np.abs(v[:,1]-y)<.0022]; C.append((d[:,0].max(),d[:,2].max(),d[:,2].min()))
        C=np.array(C); C[1:-1]=C[1:-1]*.5+.25*(C[2:]+C[:-2]); gum,tip=(C[:,1],C[:,2]) if sg>0 else (C[:,2],C[:,1]); X=np.stack([np.stack([C[:,0]-.0018,ys*1.02,gum+sg*.0045],-1),np.stack([C[:,0]+.0006,ys*1.02,gum],-1),np.stack([C[:,0]+.0006,ys,tip-sg*.0002],-1),np.stack([C[:,0]-.0055,ys*.92,tip+sg*.0003],-1)]); o=lattice('LTeeth',on(X.reshape(-1,3)).reshape(X.shape)); P.append(Part(o,one(44,b),G_['teeth'],.0025,.009,.9,False,True))
    # hair: a bumpy shell over the locks, and loose ringlets or tufts that break its outline
    if hair:
        s1=Skin(p,1); fs1=np.repeat(SETS,COUNT[0]); f1=(ss(-3,16,s1.z-I_(s1.aa,FULL))*scalp(s1)) if who=='captain' else ss(-1,9,s1.z-I_(s1.aa,BOYLINE))*(1-s1.sets(4,5,soft=1)); q=FACES[1].reshape(-1,4); hf=np.flatnonzero(np.isin(fs1,HEADSETS)&(f1[q]>.10).any(1)); u,i=np.unique(q[hf],return_inverse=True); F=i.reshape(-1,4); V,N=s1.v[u],s1.N[u]; C=points(next(o for o in hair if o.name.startswith(('Curls','Locks')))); C=C[::max(1,len(C)//60000)]; h=shellheight(V,N,C,.0055 if who=='captain' else .007); E=np.unique(np.sort(np.concatenate([F[:,[j,(j+1)%4]] for j in range(4)]),1),axis=0); dg=np.bincount(E.ravel(),minlength=len(u))
        def sm(x): y=np.zeros_like(x); np.add.at(y,E[:,0],x[E[:,1]]); np.add.at(y,E[:,1],x[E[:,0]]); return y/dg.reshape((-1,)+(1,)*(x.ndim-1))
        h=np.maximum(h,sm(h)*.8); h=h*.6+sm(h)*.4; n=N.copy()
        for _ in range(4): n=n*.5+sm(n)*.5
        n/=np.linalg.norm(n,axis=1,keepdims=True); edge=ss(.02,.45,f1[u]); lump=(np.maximum(noise3(V,115,5,2),-.5)*.0052 if who=='captain' else 0*h); X=V+n*((h*(.93 if who=='captain' else .90)+lump)*edge-.0016*(1-edge))[:,None]; uv=corners(1,hf); a,b=tile(uv[:,0],uv[:,1]); o,w=piece('LHair',on(X),F.tolist(),np.stack([a*2,b],-1),2600 if who=='captain' else 2200,one(len(X),'head')); P.append(Part(o,w,hair+[q for q in G_['head'] if q.name.startswith('Head')],.010,.034,1.15,False,True)); rg=np.random.default_rng(5)
        if who=='boy': # tufts; the captain's curls live in the shell itself, loose ones read as wires
            Rr,D,ln,bend,N_=s.locks; k=rg.permutation(np.flatnonzero(ln>.012))[:190]; g=np.linspace(0,1,5); c=Rr[k][:,None]+D[k][:,None]*(ln[k][:,None]*g)[...,None]*1.03+bend[k][:,None]*(ln[k][:,None]*.62*g**2)[...,None]+N_[k][:,None]*.0012; o=blades('LTufts',c,.0042*np.clip(1-g,0,1)**.7*np.ones((len(k),1)),N_[k],blank('Light'))
            b=attr(o,'B'); vi=np.empty(len(o.data.loops),np.int32); o.data.loops.foreach_get('vertex_index',vi); put_uv(o,b[vi][:,:2]); move(o,on); p.loose=Part(o,one(len(o.data.vertices),'head'),[],0,0,0,False,True)
    tick('hair')
    # hands
    H=np.flatnonzero(np.isin(SETS,(9,10)+tuple(range(64,104)))); V2=carry(p,p.V[2][:N0],WB,p.R,p.T); u,F=cut(H); o,w=piece('LHands',V2[u],F,corners(0,H),1900,follow(WB,True)[u]); P.append(Part(o,w,G_['hands'],.0025,.007,1.0,True))
    tick('hands')
    # clothes
    g=p.coat; o,w=piece('LCoat',g.V,g.F.tolist(),corners(1,g.fid),4000,follow(g.W)); P.append(Part(o,w,G_['coat'],.0115,.028,.74))
    if who=='captain': Q,_=collar(p,g,None,n=30,m=10); Q=lay(p,Q); o=lattice('LCollar',Q); P.append(Part(o,one(Q[...,0].size,'torso'),G_['collar'],.004,.010,.9))
    if who=='boy': Q,_=hoodroll(p,g,n=32,m=12); Q=lay(p,Q); o=lattice('LHood',Q); P.append(Part(o,one(Q[...,0].size,'torso'),G_['collar'],.006,.014,.9))
    if who!='scientist': o=tee(p,g,blank('Light'),n=28,m=4,**(dict(up=.020,fat=.0055) if who=='boy' else {})); Q=points(o).reshape(-1,28,3); bpy.data.objects.remove(o); o=lattice('LTee',Q[[0,2,3,4,6,8,10]],True); P.append(Part(o,one(7*28,'torso'),G_['tee'],.003,.009,.8))
    else:
        c=p.hood; o,w=piece('LScarf',c.V,c.F.tolist(),None,1700,follow(c.W,True)); seat(o,p.skinbvh); unwrap(o,80,.004); o.data.uv_layers[0].name='UV'; P.append(Part(o,w,G_['scarf'],.004,.011,.85,False,True)); nr,m=p.wrap.shape; Q=p.wrap.V.reshape(nr,m,3); ri=np.unique(np.r_[np.arange(0,nr,3),nr-1]); o=lattice('LWrap',Q[ri][:,::3],True); w=follow(p.wrap.W,True).reshape(nr,m,13)[ri][:,::3].reshape(-1,13); P.append(Part(o,w,G_['wrap'],.006,.015,.85,False,True))
    tick('clothes')
    # shoes
    for s_,q in((1,'L'),(-1,'R')):
        o=join(boot(p,s_,'boot' if who!='boy' else 'shoe',blank('Light'),blank('Light'),None,n=11,m=12,light=True)[0],'LShoe'); triangulate(o); unwrap(o,66,.004); o.data.uv_layers[0].name='UV'; P.append(Part(o,one(len(o.data.vertices),'root'),G_['shoes'],.006,.016,.42))
    return P
def pack(P):
    """Lays all flat maps on one square: size by real size and importance."""
    total=0; q=mesh('LPatch',[(0,0,0),(.022,0,0),(.022,.022,0),(0,.022,0)],[(0,1,2,3)],blank('Light')); put_uv(q,[(0,0),(1,0),(1,1),(0,1)]); ob=[x.o for x in P]+[q]; imp=[x.imp for x in P]+[1.]
    for o,k in zip(ob,imp):
        for l in[l for l in o.data.uv_layers if l.name!='UV']: o.data.uv_layers.remove(l)
        me=o.data; me.calc_loop_triangles(); t=np.empty(len(me.loop_triangles)*3,np.int32); me.loop_triangles.foreach_get('loops',t); t=t.reshape(-1,3); vi=np.empty(len(me.loops),np.int32); me.loops.foreach_get('vertex_index',vi); u=uvs(o); v=points(o)[vi]; A=np.linalg.norm(np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]),axis=1).sum(); d1,d2=u[t[:,1]]-u[t[:,0]],u[t[:,2]]-u[t[:,0]]; B=np.abs(d1[:,0]*d2[:,1]-d1[:,1]*d2[:,0]).sum(); put_uv(o,(u-u.min(0))*k*math.sqrt(A/max(B,1e-12))); total+=A*k*k
    bpy.ops.object.select_all(action='DESELECT')
    for o in ob: o.select_set(True)
    bpy.context.view_layer.objects.active=ob[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method='ADD',margin=.0016*math.sqrt(total/.62),shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT'); u=uvs(q); bpy.data.objects.remove(q); return u.min(0),u.max(0)
def fill(a,w):
    """Carries the edge colours outward, so the smaller copies of the picture never mix with nothing."""
    a=a*w[...,None]; L=[(a,w)]
    while L[-1][1].shape[0]>2: c,v=L[-1]; h=v.shape[0]//2; c=c.reshape(h,2,h,2,-1).sum((1,3)); v=v.reshape(h,2,h,2).sum((1,3)); k=np.minimum(v,1)/np.maximum(v,1e-9); L.append((c*k[...,None],np.minimum(v,1)))
    c=L[-1][0]/np.maximum(L[-1][1],1e-9)[...,None]
    for d,v in L[-2::-1]: c=d+(1-v)[...,None]*np.repeat(np.repeat(c,2,0),2,1)
    return c
def ground(x,size):
    """The dots of the picture that belong to one piece."""
    m=np.zeros((size,size),bool); o=x.o; u=uvs(o)*size-.5
    for f in o.data.polygons:
        q=u[list(f.loop_indices)]; a=np.maximum(np.floor(q.min(0)).astype(int)-1,0); b=np.minimum(np.ceil(q.max(0)).astype(int)+2,size)
        if (b<=a).any(): continue
        X,Y=np.meshgrid(np.arange(a[0],b[0]),np.arange(a[1],b[1])); k=np.ones(X.shape,bool); g=np.sign((q[1,0]-q[0,0])*(q[2,1]-q[0,1])-(q[1,1]-q[0,1])*(q[2,0]-q[0,0]))
        for i in range(len(q)): c,d=q[i],q[(i+1)%len(q)]; e=d-c; k&=((e[0]*(Y-c[1])-e[1]*(X-c[0]))*g>=-1.*np.hypot(*e))
        m[a[1]:b[1],a[0]:b[0]]|=k
    return m
def soften(a,s):
    r=int(np.ceil(s*2.5)); w=np.exp(-.5*(np.arange(-r,r+1)/s)**2); w/=w.sum()
    for ax in(0,1): a=sum(k*np.roll(a,i,ax) for i,k in zip(range(-r,r+1),w)).astype(np.float32)
    return a
def bake_all(P,G_,size):
    """Every light piece stands alone, three metres from the next, with the fine pieces it is taken from: one pass then paints them all."""
    S_=bpy.context.scene; S_.cycles.use_denoising=False; S_.render.bake.margin=0; S_.render.bake.use_clear=True; S_.render.bake.normal_space='TANGENT'; S_.world=bpy.data.worlds.new('w'); m=blank('Light'); n=m.node_tree.nodes; q=n.new('ShaderNodeTexImage'); n.active=q; got={}; low,cage,hi=[],[],[]; bpy.context.view_layer.update()
    for o in S_.objects: o.hide_render=True
    def twin(o): c=o.copy(); c.data=o.data.copy(); bpy.context.collection.objects.link(c); c.hide_render=False; return c
    for i,x in enumerate(P):
        off=Matrix.Translation((0,3.*i,0)); triangulate(x.o); g={}
        for o in x.hi: g.setdefault(tuple(np.round(np.array(o.matrix_world).ravel(),6)),[]).append(o)
        for v in g.values(): w=v[0].matrix_world.copy(); c=[twin(o) for o in v]; bpy.context.view_layer.update(); j=join(c,'Fine') if len(c)>1 else c[0]; j.matrix_world=off@w; hi.append(j)
        nv=np.empty(len(x.o.data.vertices)*3,np.float32); x.o.data.vertex_normals.foreach_get('vector',nv); nv=nv.reshape(-1,3); a=twin(x.o); k=twin(x.o); move(k,lambda v:v+nv*x.cage); a.matrix_world=k.matrix_world=off; low.append(a); cage.append(k)
    bpy.context.view_layer.update(); low,cage=join(low,'Low'),join(cage,'Cage'); body=join([twin(x.o) for x in P],'Body'); print('laid out',len(hi),'fine pieces',round(time.time()-T0,1),flush=True)
    for kind in('col','rough','normal','ao','body'):
        big=dict(col=2,rough=.5,ao=.5,body=.5).get(kind,1); px=int(size*big); im=bpy.data.images.new(kind,px,px,float_buffer=True,is_data=True,alpha=True); im.colorspace_settings.name='Non-Color'; q.image=im; S_.cycles.samples=dict(col=1,rough=1,normal=6,ao=32,body=48)[kind]; bpy.ops.object.select_all(action='DESELECT'); own=kind=='body'
        for o in hi+[low,cage]: o.hide_render=own
        body.hide_render=not own; t=body if own else low; [o.select_set(True) for o in([] if own else hi)]; t.select_set(True); bpy.context.view_layer.objects.active=t; k={} if own else dict(use_selected_to_active=True,use_cage=True,cage_object=cage.name,max_ray_distance=.045)
        bpy.ops.object.bake(type=dict(col='DIFFUSE',rough='ROUGHNESS',normal='NORMAL').get(kind,'AO'),**({'pass_filter':{'COLOR'}} if kind=='col' else {}),**k); a=np.empty(px*px*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(px,px,4); bpy.data.images.remove(im)
        if big>1: a[...,3]=a[...,3]>.5; a[...,:3]*=a[...,3:]; a=a.reshape(size,2,size,2,4).mean((1,3)); a[...,:3]/=np.maximum(a[...,3:],1e-6)
        hit=a[...,3]>.2 if kind!='normal' else keep; keep=hit if kind=='col' else keep; c=fill(a[...,:3],hit.astype(np.float32)); got[kind]=soften(np.repeat(np.repeat(c,2,0),2,1),1.) if big<1 else c; print('baked',kind,round(100*float(hit.mean()),1),'%',round(time.time()-T0,1),flush=True)
    a,b=got['ao'],got.pop('body'); got['ao']=np.minimum(a,b)*.55+a*b*.45; n.remove(q); [bpy.data.objects.remove(o) for o in hi+[low,cage,body]]; return got
def make(who):
    global T0; T0=time.time(); size=ATLAS[who]; p,G_=person(who); print('person',round(time.time()-T0,1),flush=True); P=light_parts(p,G_,who); lo,hi=pack(P); print('light',{x.o.name:sum(len(f.vertices)-2 for f in x.o.data.polygons) for x in P},round(time.time()-T0,1),flush=True); got=bake_all(P,G_,size); srgb=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.clip(c,1e-9,1)**(1/2.4)-.055); c=got['col'][...,:3]*(.32+.68*got['ao'][...,:1]); nr=got['normal'][...,:2].copy(); sm=1-got['rough'][...,:1]
    # strands and weave too fine for the screen would only glitter: they keep their shade and lose their edges
    for name,soft,keep,shine in(('LHair',2.2,.62,.28),('LCoat',.9,1.,None),('LHood',1.6,.9,None),('LCollar',1.1,1.,None),('LTee',1.1,1.,None),('LScarf',1.1,1.,None),('LWrap',1.1,1.,None)):
        for x in P:
            if x.o.name.split('.')[0]==name: g=ground(x,size); nr[g]=(.5+(soften(nr,soft)-.5)*keep)[g]; sm[g]=np.minimum(soften(sm,soft),shine or 1)[g]
    print('softened',round(time.time()-T0,1),flush=True)
    # one small square of plain hair for the loose ringlets
    if hasattr(p,'loose'): x0,y0=(lo*size).astype(int)-2; x1,y1=(hi*size).astype(int)+3; r=np.random.default_rng(2); st=np.repeat(r.uniform(.45,1.5,(y1-y0+1)//2+1),2)[:y1-y0]; base=np.array(lin('#16100d' if who=='captain' else '#26180f')); c[y0:y1,x0:x1]=base*(st[:,None]*np.linspace(.65,1.25,x1-x0)[None])[...,None]; nr[y0:y1,x0:x1]=.5; sm[y0:y1,x0:x1]=.52; o=p.loose.o; put_uv(o,lo+(hi-lo)*(.06+.88*uvs(o))); P.append(p.loose)
    def save(path,rgba): im=bpy.data.images.new('w',size,size,alpha=True); im.alpha_mode='CHANNEL_PACKED'; im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(np.clip(rgba,0,1).astype(np.float32).ravel()); im.filepath_raw=path; im.file_format='PNG'; im.save(); bpy.data.images.remove(im)
    name='crew_'+who; one=np.ones((size,size,1)); os.makedirs(OUT,exist_ok=True); save(OUT+name+'_c.png',np.dstack([srgb(c),one])); save(OUT+name+'_n.png',np.dstack([nr,sm,one]))
    # to the seat
    (sx,sy,sz),yaw=SEAT[who]; Rz=np.array(Matrix.Rotation(yaw,3,'Z')); to=lambda v:((v-p.T['hips'])*SIZE)@Rz.T+[sx,sy,sz+.07]
    for x in P: o=np.argsort(-x.W,1)[:,:4]; w=np.take_along_axis(x.W,o,1); w=np.where(w<.01,0,w); w/=w.sum(1,keepdims=True); [x.o.data.color_attributes.new(k,'FLOAT_COLOR','POINT') for k in 'KM' if k not in x.o.data.color_attributes]; setattr_(x.o,'K',w); setattr_(x.o,'M',o+(32 if x.skin else 0)); move(x.o,to)
    for o in[o for v in G_.values() for o in v]: bpy.data.objects.remove(o)
    o=join([x.o for x in P],name); triangulate(o); export(o,name); B=bonesof(p,to,Rz); json.dump(B,open(OUT+name+'.json','w'))
    m=blank('Light'); m.name=name; t=m.node_tree; bs=next(n for n in t.nodes if n.type=='BSDF_PRINCIPLED'); i=t.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(OUT+name+'_c.png'); t.links.new(i.outputs[0],bs.inputs['Base Color']); j=t.nodes.new('ShaderNodeTexImage'); j.image=bpy.data.images.load(OUT+name+'_n.png'); j.image.colorspace_settings.name='Non-Color'; sp=t.nodes.new('ShaderNodeSeparateColor'); t.links.new(j.outputs[0],sp.inputs[0]); cb=t.nodes.new('ShaderNodeCombineColor'); t.links.new(sp.outputs[0],cb.inputs[0]); t.links.new(sp.outputs[1],cb.inputs[1]); cb.inputs[2].default_value=1; nm=t.nodes.new('ShaderNodeNormalMap'); t.links.new(cb.outputs[0],nm.inputs['Color']); t.links.new(nm.outputs[0],bs.inputs['Normal']); inv=t.nodes.new('ShaderNodeMath'); inv.operation='SUBTRACT'; inv.inputs[0].default_value=1; t.links.new(sp.outputs[2],inv.inputs[1]); t.links.new(inv.outputs[0],bs.inputs['Roughness']); em=t.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value=(1,0,1,1); gm=t.nodes.new('ShaderNodeNewGeometry'); mx=t.nodes.new('ShaderNodeMixShader'); out=next(n for n in t.nodes if n.type=='OUTPUT_MATERIAL'); t.links.new(gm.outputs['Backfacing'],mx.inputs[0]); t.links.new(bs.outputs[0],mx.inputs[1]); t.links.new(em.outputs[0],mx.inputs[2]); t.links.new(mx.outputs[0],out.inputs[0]); shots(o,who,B); print('done',round(time.time()-T0,1),flush=True)
def bonesof(p,to,Rz):
    """Where each bone turns, which way it points (d) and what is its upper side (u), in the game's axes."""
    sw=lambda v:[round(float(v[0]),5),round(float(v[2]),5),round(float(v[1]),5)]; un=lambda v:v/np.linalg.norm(v); R,T,J=p.R,p.T,p.J; on=lambda v:(v-J['head'])@R['head'].T+T['head']; hx,hz=R['head']@[1.,0,0],R['head']@[0,0,1.]; out=[dict(n='root',p=[0,0,0],d=[1,0,0],u=[0,1,0])]; add=lambda n,x,d,u:out.append(dict(n=n,p=sw(to(x)),d=sw(Rz@un(d)),u=sw(Rz@un(u)))); add('torso',T['belly'],[1.,0,0],[0,0,1.]); add('head',T['head'],hx,hz)
    for q in 'RL':
        a,b,c=T['upper'+q],T['fore'+q],T['hand'+q]; n=np.cross(b-a,c-b); n=n if np.linalg.norm(n)>1e-4 else np.array([0,1.,0]); tip=T[f'f12{q}'] if f'f12{q}' in T else c+un(c-b)*.15; k=J['hand'+q]; f0=J['hand'+q]-J['fore'+q]; back=R['hand'+q]@np.cross(un(f0),[1.,0,0])*(1 if q=='L' else -1); add('up'+q,a,b-a,n); add('fo'+q,b,c-b,n); add('ha'+q,c,R['hand'+q]@un(f0),back)
    add('eyR',on(p.eye[1]),hx,hz); add('eyL',on(p.eye[0]),hx,hz); add('lids',on(p.eye.mean(0)),hx,hz); add('jaw',on(p.hinge),hx,hz); return dict(bones=out)
def shots(o,who,B):
    S_=bpy.context.scene; S_.cycles.use_denoising=True; S_.cycles.samples=32; o.hide_render=False; S_.render.resolution_x,S_.render.resolution_y=640,720; wd=S_.world; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.20,.23,.26,1); b={q['n']:np.array(q['p'])[[0,2,1]] for q in B['bones']}; h=b['eyR']*.5+b['eyL']*.5; c=points(o).mean(0)
    for d,e,sz in(((1.3,1.0,1.1),60,1.),((1.4,-1.5,.4),22,1.2),((-1.2,-.6,1.5),40,.8)): light(tuple(h+np.array(d)*1.3),tuple(h+[-.1,0,-.3]),e,(1,.97,.93),sz)
    cd=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cd); bpy.context.collection.objects.link(co); S_.camera=co; cd.clip_start=.01; os.makedirs(PRE,exist_ok=True)
    for i,(d,at,l,r) in enumerate((((1,-.12,.05),h+[-.05,0,-.07],70,1.5),((.75,.75,.06),h+[-.05,0,-.07],70,1.5),((1,-.55,.18),c+[0,0,.25],50,4.4),((.35,1,.15),c+[0,0,.25],50,4.4))): d=np.array(d); d/=np.linalg.norm(d); co.location=at+d*r; co.rotation_euler=look_at(tuple(co.location),tuple(at)); cd.lens=l; S_.render.filepath=f'{PREVIEW}/light_{who}{i}.png'; bpy.ops.render.render(write_still=True)
PREVIEW=os.environ.get('EMBERFIN_SHOTS',PRE)
if __name__=='__main__': run({k:(lambda k=k:make(k)) for k in SEAT})
