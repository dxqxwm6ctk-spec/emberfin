"""The Deep's place: terrain with its collision field, the wreck, the whale fall and what grows there.
Blender space: x east, y north, z up. One unit is about 5 m of depth: depth = 200 - 5z."""
import sys,os,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *
from mathutils import Matrix, Euler
from mathutils.bvhtree import BVHTree
import iron
LO=np.array([-110,-110,-172]); N=(220,220,190)           # field cells of one unit
WRECK=dict(p=(34,-34,-156.5),yaw=28,roll=17,pitch=-4); FALL=dict(p=(-46,-40,-157),yaw=-35)
TUNNEL=[(-24,18,-66,8.5),(-26,38,-70,6.5),(-20,56,-74,8),(0,68,-76,17),(24,64,-70,9),(40,50,-60,6.5),(46,26,-54,8)]; SHAFT=[(0,68,-70,9),(-6,72,-48,6.5),(-10,66,-26,6),(-8,60,-8,7)]
CRACK=[((-8,-17,-152,7),(-8,9,-152,7)),((-8,-15,-159,5.4),(-8,7,-159,5.4)),((-8,-12,-165,4.8),(-8,4,-165,4.8)),((-8,-11,-174,4.6),(-8,3,-174,4.6))]
GARDEN=[(-48,6,-114,4.6),(-47,22,-114,3.5),(-50,36,-110,4.4),(-50,57,-106,15)]     # a hidden chamber in the cliff; the flower at its door stands at y=20
VENTS=[(66,8),(74,16),(60,20),(70,-2),(80,4)]
def place(o,c): o.matrix_world=Matrix.Translation(c['p'])@Euler([math.radians(c.get(k,0)) for k in('roll','pitch','yaw')]).to_matrix().to_4x4()
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def smax(a,b,k): return -smin(-a,-b,k)
def seg(P,a,b): a,b=np.array(a,float),np.array(b,float); d=b[:3]-a[:3]; h=np.clip(((P-a[:3])@d)/(d@d),0,1); return np.linalg.norm(P-a[:3]-h[...,None]*d,axis=-1)-(a[3]+(b[3]-a[3])*h)
def floor(x,y): q=np.stack([x,y,0*x],-1); return -157+4.5*noise3(q,.022,3,3)+1.1*noise3(q,.09,4,2)+14*ss(70,108,np.hypot(x+0,y+8))**1.5
def field(P):
    x,y,z=P[...,0],P[...,1],P[...,2]; w=noise3(P*[1,1,.55],.020,11,2); terr=(z/11+noise3(P,.03,17,2)*.8); step=(terr-np.floor(terr)); led=ss(.55,.95,step)*3.4
    wall=30+13*w*1.4+9*np.sin(x*.045+1)-led+6*ss(-110,-160,z)*-1.6-.05*(z+80); top=-16+4*noise3(np.stack([x,y,0*x],-1),.035,23,3)-.10*np.maximum(0,50-y)
    cliff=np.maximum((wall-y)*.86,(z-top)*.92); d=smin(cliff,(z-floor(x,y))*.93,7)
    # freestanding spires, one pair joined by an arch
    for cx,cy,h,r in((-62,-6,-62,11),(-38,-14,-96,8),(56,-66,-88,12),(4,-72,-118,9),(-84,40,-34,15),(88,46,-44,14),(-70,-74,-104,13)):
        rr=r*(.55+.75*ss(h,-165,z))+2.2*noise3(P,.06,29+int(cx),2); d=smin(d,np.maximum((np.hypot(x-cx,y-cy)-rr)*.85,z-h),5)
    d=smin(d,seg(P,(-62,-6,-84,4.5),(-50,-9,-79,3.6)),4); d=smin(d,seg(P,(-50,-9,-79,3.6),(-38,-14,-97,4.5)),4)
    cave=1e3+0*x
    for c in(TUNNEL,SHAFT,GARDEN):
        for a,b in zip(c,c[1:]): cave=smin(cave,seg(P,a,b),5)
    for a,b in CRACK: cave=smin(cave,seg(P,a,b),4)
    return smax(d,-cave,3)
def rough(P,d):
    a=1-np.abs(noise3(P*[1,1,1.5],.075,41,4)); b=noise3(P,.22,43,3); return d-(a-.62)*6.5-b*.95
def terrain(): carve(dict(name='terrain',tag='',lo=(-110,-110,-172),n=(220,220,190),field=field,rough=rough,tris=117000,solids=[(WRECK,hull),(FALL,bones),(iron.SHIP,iron.iron),(dict(p=(17,-64,-138)),lambda Q:iron.links(Q+np.array([17,-64,-138.])))],grow=scatter,views=(((-30,-190,20),(0,10,-95)),((-22,-16,-60),(-24,40,-70)),((-8,-40,-128),(-8,0,-166)))))
def hull(Q):
    x,y,z=Q[...,0],Q[...,1],Q[...,2]; u=np.clip(x/23,-1,1); half=6.3*(1-np.abs(u)**2.6*np.where(u>0,1,.55)); keel=.3+3*np.abs(u)**4; h=np.clip((z-keel)/8.,0,1); w=half*np.sqrt(np.clip(h,0,1))+.2; shell=np.maximum(np.abs(np.abs(y)-w)-.55,np.maximum(np.maximum(keel-.6-z,z-(9.0+2.2*u*u)),np.abs(x)-23)); hole=np.minimum(np.linalg.norm(Q-[5,-5.5,4.5],axis=-1)-3.6,np.linalg.norm(Q-[-9,5.5,5],axis=-1)-3.2); shell=np.maximum(shell,-hole); keelb=np.maximum(np.maximum(np.abs(y)-.7,np.abs(x)-22),np.abs(z-keel)-.6); mast=np.hypot(x-2,y)-.5; mast=np.maximum(mast,z-24); return np.minimum(np.minimum(shell,keelb),np.maximum(mast,-z))*.8
def bones(Q): return np.minimum(np.linalg.norm((Q-[11.5,0,1.2])/[4.5,2.2,1.8],axis=-1)*1.6-1.6,np.maximum(np.hypot(Q[...,1],Q[...,2]-2.6)-.6,np.abs(Q[...,0]+2)-12))
def carve(pl):
    import openvdb as vdb
    global LO,N
    LO=np.array(pl['lo'],float); N=tuple(pl['n']); field,rough=pl['field'],pl['rough']
    ax=[LO[i]+np.arange(N[i])+.5 for i in range(3)]; D=np.empty(N,np.float32)
    for i in range(0,N[0],20):
        P=np.stack(np.meshgrid(ax[0][i:i+20],ax[1],ax[2],indexing='ij'),-1); d=field(P); m=np.abs(d)<9; d[m]=rough(P[m],d[m]); D[i:i+20]=d
    g=vdb.FloatGrid(); g.background=30.; g.copyFromArray(D); pts,tri,quad=g.convertToPolygons(0.,.0); V=pts+LO+.5; F=np.concatenate([np.concatenate([quad[:,[0,1,2]],quad[:,[0,2,3]]]),tri]) if len(tri) else np.concatenate([quad[:,[0,1,2]],quad[:,[0,2,3]]])
    inside=(np.abs(V[:,0])<-LO[0]-2)&(np.abs(V[:,1])<-LO[1]-2)&(V[:,2]>LO[2]+2)&(V[:,2]<LO[2]+N[2]-2); F=F[inside[F].all(1)]; used=np.unique(F); mp=-np.ones(len(V),int); mp[used]=np.arange(len(used)); V=V[used]; F=mp[F]; print('raw',len(V),len(F),flush=True)
    o=mesh('Terrain',V,F); 
    n=np.empty(len(V)*3,np.float32); o.data.vertex_normals.foreach_get('vector',n); n=n.reshape(-1,3); s0=samp(D,V+n*1.5); s1=samp(D,V-n*1.5)
    if np.mean(s0)<np.mean(s1): o.data.flip_normals()
    m=o.modifiers.new('Relax','SMOOTH'); m.factor=.35; m.iterations=1; m=o.modifiers.new('Reduce','DECIMATE'); m.ratio=min(1,pl['tris']/(2*len(F)) if len(F[0])==4 else pl['tris']/len(F)); apply(o); V=points(o); n=np.empty(len(V)*3,np.float32); o.data.vertex_normals.foreach_get('vector',n); n=n.reshape(-1,3)
    ao=np.ones(len(V)); 
    for r,w in((1.2,.30),(3,.30),(7,.25),(14,.15)): ao-=w*(1-np.clip(samp(D,V+n*r)/(r*.8),0,1))
    K=np.stack([np.clip(ao*1.15,0.05,1),.5+.5*noise3(V,.05,61,3),.5+.5*noise3(V,.16,67,3),1-pl['pale'](V) if 'pale' in pl else 1+0*ao],-1); setattr_(o,'K',K)
    # the wreck and the bones join the collision field as simple volumes
    def solid(cfg,parts):
        M=np.array((Matrix.Translation(cfg['p'])@Euler([math.radians(cfg.get(k,0)) for k in('roll','pitch','yaw')]).to_matrix().to_4x4()).inverted()); c=np.array(cfg['p']); lo=np.maximum((c-34-LO).astype(int),0); hi=np.minimum((c+34-LO).astype(int),N); sl=tuple(slice(a,b) for a,b in zip(lo,hi)); P=np.stack(np.meshgrid(*[ax[k][sl[k]] for k in range(3)],indexing='ij'),-1); Q=P@M[:3,:3].T+M[:3,3]; D[sl]=np.minimum(D[sl],parts(Q))
    for cfg,parts in pl['solids']: solid(cfg,parts)
    q=np.clip(np.round(D*4),-127,127).astype(np.int8); os.makedirs(OUT,exist_ok=True)
    with open(OUT+'field'+pl['tag']+'.bytes','wb') as f: np.array([N[0],N[2],N[1]],np.int32).tofile(f); np.array([LO[0],LO[2],LO[1]],np.float32).tofile(f); q.transpose(1,2,0).tofile(f)      # game order: z, y, x
    np.save(SRC+'field'+pl['tag']+'.npy',D.astype(np.float16)); export(o,pl['name']); m=Mat('Rock'); m.col=m.mix('#1c262c','#5a6468',m.noise(.5,8)); m.bump=m.noise(1.2,8); m.depth=.4; o.data.materials.append(m.done()); os.makedirs(SRC+'place',exist_ok=True)
    s=bpy.context.scene; w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.05,.14,.2,1); l=bpy.data.lights.new('s','SUN'); l.energy=2.4; l.angle=.3; lo=bpy.data.objects.new('s',l); lo.rotation_euler=(.6,.35,0); bpy.context.collection.objects.link(lo); cd=bpy.data.cameras.new('c'); cd.lens=24; cd.clip_end=2e3; co=bpy.data.objects.new('c',cd); bpy.context.collection.objects.link(co); s.camera=co
    for p,e in pl.get('lamps',()): l=bpy.data.lights.new('p','POINT'); l.energy=e; l.shadow_soft_size=3; lo=bpy.data.objects.new('p',l); lo.location=p; bpy.context.collection.objects.link(lo)
    for i,(p,t) in enumerate(pl['views']): co.location=p; co.rotation_euler=look_at(p,t); s.render.filepath=f"{PRE}{pl['name']}_{i}.png"; bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=SRC+f"place/{pl['name']}.blend",compress=True); pl['grow'](V,n,ao,D)
def samp(D,P):
    q=P-LO-.5; i=np.floor(q).astype(int); f=q-i; o=0
    for c in range(8): d=np.array([c&1,c>>1&1,c>>2&1]); j=np.clip(i+d,0,np.array(N)-1); o=o+np.prod(np.where(d,f,1-f),-1)*D[j[:,0],j[:,1],j[:,2]]
    return o
def scatter(V,n,ao,D):
    """Life keeps to the places it would choose: pens on open mud, fans on walls that face the current, worms at the vents."""
    rng=np.random.default_rng(8); out=[]; clear=samp(D,V+n*3.); wp=np.array(WRECK['p']); fp=np.array(FALL['p']); far=(np.linalg.norm(V[:,:2]-wp[:2],axis=1)>15)&(np.linalg.norm(V[:,:2]-fp[:2],axis=1)>9); vent=np.min([np.hypot(V[:,0]-a,V[:,1]-b) for a,b in VENTS],0); incave=(V[:,1]>38)&(V[:,2]<-20)&(clear<14); taken=[]
    def put(name,mask,count,gap,s,lean=.3,lift=0):
        idx=np.flatnonzero(mask&(clear>1.6)); rng.shuffle(idx); k=0
        for i in idx:
            if k>=count: break
            p=V[i]
            if any(np.sum((p-q)**2)<(max(gap,g))**2 for q,g in taken): continue
            taken.append((p,gap*.55)); k+=1; up=n[i]*lean+np.array([0,0,1])*(1-lean); up/=np.linalg.norm(up); c=rng.uniform(*s); out.append(dict(n=name,p=[round(float(x),2) for x in(p-up*.12*c)[[0,2,1]]],u=[round(float(x),3) for x in up[[0,2,1]]],r=round(float(rng.uniform(0,360)),1),s=round(float(c),2)))
        print(name,k,flush=True)
    for a,b in VENTS: z=float(V[np.argmin(np.hypot(V[:,0]-a,V[:,1]-b)+(V[:,2]>-130)*99),2]); out.append(dict(n='chimney',p=[a,round(z-.6,2),b],u=[0,1,0],r=float(rng.uniform(0,360)),s=round(float(rng.uniform(1.0,1.7)),2)))
    flat=n[:,2]>.80; wallm=np.abs(n[:,2])<.5; deep=V[:,2]<-120; mid=(V[:,2]<-30)&(V[:,2]>-130)
    gd=np.linalg.norm(V-np.array([-50,57,-106]),axis=1)<21; gf=gd&(n[:,2]>.55); j=np.argmin(np.hypot(V[:,0]+50,V[:,1]-61)+(~(gf&(V[:,2]<-112)))*99); out.append(dict(n='flower_basket',p=[round(float(V[j,0]),2),round(float(V[j,2])-.3,2),round(float(V[j,1]),2)],u=[0,1,0],r=20.,s=1.5)); taken.append((V[j],2.6))
    put('anemone',gd&(n[:,2]>.1),34,1.9,(.8,1.9),.8); put('glass_sponge',gf,20,2.6,(1.,2.4),.3); put('seapen',gf,18,2.4,(.9,1.9),.2); put('bamboo_coral',gf,9,3.6,(1.,1.9),.4); put('coral_fan',gd&(np.abs(n[:,2])<.6),34,2.8,(1.2,3.),.85); put('anemone',gd&(n[:,2]<-.5),22,3,(.6,1.2),1.)
    put('tubeworms',(vent>2.6)&(vent<13)&flat,34,2.2,(.8,1.7),.5); put('seapen',flat&deep&far&(vent>12),80,4.5,(.8,2.0),.15); put('glass_sponge',flat&(V[:,2]<-40)&far&(vent>12)&~incave,64,5,(.8,2.1),.3); put('bamboo_coral',(n[:,2]>.35)&(V[:,2]<-20)&far&~incave,80,5,(.9,2.3),.45); put('coral_fan',wallm&(V[:,2]<-8)&(V[:,2]>-150)&(ao>.45),150,4,(1.,2.7),.85); put('anemone',(n[:,2]>.2)&(V[:,2]<-10)&(vent>8),110,3.2,(.6,1.5),.8); put('coral_fan',(n[:,2]>.3)&(V[:,2]>-30),40,5,(.9,1.8),.5); put('anemone',incave&(n[:,2]>.3),30,2.4,(.6,1.3),.8); put('glass_sponge',incave&(n[:,2]>.6),14,4,(.7,1.3),.3)
    out+=json.load(open(SRC+'place/iron_life.json'))      # what grows on the iron ship was placed with her
    json.dump(dict(items=out),open(OUT+'layout.json','w'))

# ------------------------------------------------------------------ props with baked skins
def sway(o,amount=1.):
    v=points(o); z=np.clip((v[:,2]-v[:,2].min())/max(np.ptp(v[:,2]),1e-3),0,1); K=attr(o,'K').copy(); K[:,2]=z**1.6*amount; setattr_(o,'K',K); return o
def prop(ob,name,tex=512,amount=1.,views=None): o=join(ob,name) if len(ob)>1 else ob[0]; sway(o,amount); finish([o],name,'props',tex,(0,0),views or ((-.5,-1,.25),(.8,-.8,.35)))
def seapen():
    m=Mat('Pen'); m.col=m.mix('#7a1c3a','#ff9a7a',m.z.step(.1,2.6)); m.rough=.35; m.bump=m.noise(20,3); m.depth=.01; tip=m.z.step(.5,2.4); m.glow=m.noise(8,2).step(.52,.64)*tip*.55; k=m.done(); g=np.linspace(0,1,30); C=np.stack([.18*np.sin(g*2.2),.05*np.sin(g*4),2.8*g-.2],-1); ob=[tube('Stalk',C,.075*np.interp(g,[0,.15,.3,1],[1.4,1.1,.8,.25]),9,k)]
    for i in range(24):
        q=.30+.68*i/23; p=np.array([np.interp(q,g,C[:,j]) for j in range(3)]); L=.62*np.sin(np.pi*(.18+.80*(i/23)))**.8
        for s in(1,-1): u=np.linspace(0,1,4); base=p+np.stack([0*u,0*u+s*.02,(u-.5)*.075],-1); tip_=p+np.stack([.16*L+0*u,s*L*(1-.25*(u-.5)**2),.42*L+(u-.5)*.16],-1); ob.append(sheet('Leaf',base,tip_,k,3,.010,0,0,0))
    prop(ob,'seapen')
def glass_sponge():
    m=Mat('Glass'); m.col=m.mix('#7fb4c0','#f2fbff',m.noise(5)*.6+m.z*.25); m.rough=.18; m.glow=m.z.step(.2,2.4)*.10; k=m.done(); ob=[]; H=2.3; R=lambda q:np.interp(q,[0,.12,.55,.9,1],[.13,.24,.42,.40,.46]); bend=lambda q:np.stack([.22*q**2,0*q],-1)
    for i in range(16):
        for s in(1,-1): g=np.linspace(0,1,13); a=i/16*TAU+s*g*2.2; r=R(g); ob.append(tube('Fibre',np.stack([r*np.cos(a)+.22*g**2,r*np.sin(a),H*g],-1),.019,3,k,caps=False))
    for q in np.linspace(.04,1,11): a=np.linspace(0,TAU,19); ob.append(tube('Hoop',np.stack([R(q)*np.cos(a)+.22*q*q,R(q)*np.sin(a),H*q+0*a],-1),.019 if q<1 else .036,3,k,caps=False))
    g=np.linspace(0,1,12); ob.append(loft('Inner',g,0*g,0*g+.1,0*g+.1,0*g+.1,0*g,6,1,k)) if False else None
    prop([o for o in ob if o],'glass_sponge',512,.25)
def tubeworms():
    t=Mat('Tube'); t.col=t.mix('#8a8474','#efe8d8',t.noise(6)*.7+((t.u*26).sin()*.5+.5)*.3); t.rough=.5; t.bump=(t.u*60).sin(); t.depth=.01; t=t.done(); p=Mat('Plume'); p.col=p.mix('#5e0410','#ff3a34',p.u); p.rough=.25; p.glow=p.u.step(.5,1.)*.14; p=p.done(); rng=np.random.default_rng(5); ob=[]
    for i in range(15):
        a=i*2.4; r=.09*np.sqrt(i)*1.35; h=rng.uniform(.7,1.9)*(1-.12*r); g=np.linspace(0,1,7); d=np.array([np.cos(a),np.sin(a)]); C=np.stack([d[0]*(r+.28*r*g**2*2)+.04*np.sin(g*5+i),d[1]*(r+.28*r*g**2*2)+.04*np.cos(g*4+i),h*g-.1],-1); ob.append(tube('Tube',C,.054+.014*g,6,t)); e=C[-1]
        for j in range(6): w=j/6*TAU; q=np.linspace(0,1,5)[:,None]; D=np.array([np.cos(w)*.10,np.sin(w)*.10,.30]); ob.append(tube('Plume',e+D*q+np.array([np.cos(w),np.sin(w),0])*.05*np.sin(q*np.pi),.026*np.sin(np.pi*np.clip(q[:,0]*.8+.15,0,1))*1.4,4,p,flat=.5))
    prop(ob,'tubeworms',512,.5)
def branch(ob,p,d,L,r,depth,rng,mat,flat,split=2,up=.25,K=6):
    g=np.linspace(0,1,K); w=rng.normal(0,.16,3)*[1,flat,1]; d=d/np.linalg.norm(d); C=p+d*L*g[:,None]+w*L*(g*(1-g))[:,None]*1.6; ob.append(tube('Branch',C,r*(1-.35*g),max(3,depth+1),mat,caps=depth==0))
    if depth==0: return
    for i in range(split+(rng.random()<.35)): a=rng.uniform(.30,.75)*(1 if i%2 else -1); e=d.copy(); e=np.array([e[0]*np.cos(a)-e[2]*np.sin(a),e[1]+rng.normal(0,.25)*flat,e[0]*np.sin(a)+e[2]*np.cos(a)]); e[2]+=up; branch(ob,C[-1] if i<2 else C[K//2],e,L*rng.uniform(.68,.88),r*.66,depth-1,rng,mat,flat,split,up)
def coral_fan():
    m=Mat('Fan'); m.col=m.mix(m.mix('#5a0f3a','#d8406a',m.z.step(.1,1.7)),'#ffc0a8',m.cells(30).step(.3,.1)*.7); m.rough=.5; m.bump=m.cells(34); m.depth=.012; m.glow=m.cells(9).step(.20,.08)*.45; k=m.done(); rng=np.random.default_rng(3); ob=[]
    for x in(-.35,0,.38): branch(ob,np.array([x*.25,0,-.12]),np.array([x,0,1.]),.46,.062,5,rng,k,.12)
    prop(ob,'coral_fan',512,.55)
def bamboo_coral():
    m=Mat('Bamboo'); b=((m.u*3.2+.1).frac()).step(.80,.86); m.col=m.mix(m.mix('#c8d4c8','#fff6e4',m.noise(6)),'#3a2a20',b); m.rough=.45; m.bump=m.noise(24,3); m.depth=.008; m.glow=(1-b)*m.z.step(1.,3.)*.30; k=m.done(); rng=np.random.default_rng(9); ob=[]; branch(ob,np.array([0,0,-.15]),np.array([.1,0,1.]),.85,.070,5,rng,k,.9,2,.45); prop(ob,'bamboo_coral',512,.45)
def anemone():
    m=Mat('Column'); m.col=m.mix('#5e2230','#e89a78',m.noise(4)*.6+m.z*.5); m.rough=.35; m.bump=m.noise(12); m.depth=.02; k=m.done(); t=Mat('Tent'); t.col=t.mix('#ff8a6a','#fff0d8',t.u); t.rough=.25; t.glow=t.u.step(.72,1.)*.5; t=t.done(); g=np.linspace(0,1,14); a=np.arange(22)/22*TAU; r=np.interp(g,[0,.1,.5,.85,1],[.34,.25,.19,.30,.40]); ob=[grid('Column',np.stack([r[:,None]*np.cos(a),r[:,None]*np.sin(a),np.broadcast_to((.85*g-.08)[:,None],(14,22))],-1),k,None,None,None,True,True)]
    for ring,(n,r0,L,o) in enumerate(((26,.38,.62,.85),(20,.28,.52,.45),(12,.16,.36,.2))):
        for i in range(n): w=(i+.5*ring)/n*TAU; q=np.linspace(0,1,10)[:,None]; d=np.array([np.cos(w),np.sin(w),0]); ob.append(tube('Tentacle',d*r0+[0,0,.75]+d*L*o*np.sin(q*1.7)+np.array([0,0,1])*L*(q*(1.15-o*.5)-q**2*.25*o),.032*(1-.75*q[:,0]),5,t))
    prop(ob,'anemone',512,.9)
def gate_petal():
    """One petal of the flower that closes the garden: ten of them, rooted in a ring, meet in the middle."""
    m=Mat('Petal'); q=m.z.step(.2,4.); m.col=m.mix(m.mix('#3a0f2c','#b8325a',q),'#ffb888',m.cells(7).step(.34,.12)*.55+q*.25); m.rough=.3; m.bump=m.cells(9)*.6+m.noise(16,3)*.3; m.depth=.03; m.glow=m.cells(7).step(.22,.06)*.8*q+m.z.step(3.7,4.4)*.35; k=m.done(); g=np.linspace(0,1,22); a=np.arange(16)/16*TAU; w=np.interp(g,[0,.12,.4,.7,.9,1],[.55,.72,1.22,.98,.42,.06]); t=np.interp(g,[0,.2,.7,1],[.42,.34,.17,.04]); ob=[grid('Petal',np.stack([.55*np.sin(g*np.pi*.9)[:,None]+t[:,None]*np.cos(a)-.22*w[:,None]*np.sin(a)**2,w[:,None]*np.sin(a)*(1+.05*np.sin(g*40))[:,None],np.broadcast_to((4.4*g)[:,None],(22,16))],-1),k,None,None,None,True,True)]
    f=Mat('Fringe'); f.col=f.mix('#ff7a5a','#fff0d0',f.u); f.rough=.25; f.glow=f.u.step(.5,1.)*.6; f=f.done()
    for i in range(18):
        u=.30+.68*(i//2)/8; s=1 if i%2 else -1; W=np.interp(u,g,w); p=np.array([.55*np.sin(u*np.pi*.9)-.18*W,s*W*.95,4.4*u]); h=np.linspace(0,1,6)[:,None]; ob.append(tube('Fringe',p+np.array([.10,s*.42,.22])*h+np.array([.22,0,.05])*np.sin(h*2.4),.045*(1-.7*h[:,0]),5,f))
    prop(ob,'gate_petal',512,.35,((1,-1,.3),(-.8,-1,.2)))
def chimney():
    m=Mat('Smoker'); n=m.noise(1.4,6,.62); c=m.mix('#14100e','#5a4030',n.step(.35,.65)); c=m.mix(c,'#c89a3a',m.noise(3).step(.60,.72)*.6); hot=m.noise(2.4,4,warp=1.).step(.62,.72)*m.z.step(2.,5.4); m.col=m.mix(c,'#ff6a1e',hot); m.glow=hot*.75; m.rough=.75; m.bump=n*.7+m.noise(6,5)*.4; m.depth=.16; k=m.done(); rng=np.random.default_rng(2); ob=[]
    for i,(x,y,h,r) in enumerate(((0,0,6.2,.95),(1.15,.3,4.1,.66),(-.9,.7,3.2,.60),(.3,-1.1,2.4,.55),(-.7,-.7,1.7,.5))):
        g=np.linspace(0,1,40); C=np.stack([x*(1-.35*g)+.22*np.sin(g*4+i),y*(1-.35*g)+.20*np.sin(g*3.3+i*2),h*g-.5],-1); rr=r*np.interp(g,[0,.12,.6,.93,1],[1.7,1.15,.78,.58,.42]); o=tube('Stack',C,rr,20,k); move(o,lambda v:v+np.stack([noise3(v,1.3,5+i),noise3(v,1.3,6+i),.5*noise3(v,1.3,7+i)],-1)*.34); ob.append(o)
        for j in range(5): q=rng.uniform(.2,.9); w=rng.uniform(0,TAU); p=np.array([np.interp(q,g,C[:,z]) for z in range(3)]); f=np.linspace(0,1,8); rad=np.interp(q,g,rr)*1.7; ob.append(tube('Shelf',p+np.stack([np.cos(w)*rad*f,np.sin(w)*rad*f,-.12*f],-1),.26*np.sin(np.pi*np.clip(f*.8+.1,0,1))+.02,9,k,flat=1.5))
    o=join(ob,'chimney'); finish([o],'chimney','props',1024)
def whale_fall():
    m=Mat('Bone'); n=m.noise(1.6,6,.6); c=m.mix('#8a8064','#e4dcc0',n.step(.3,.62)); c=m.mix(c,'#4a3c2a',m.noise(3.5,5,warp=.6).step(.56,.7)*.7); c=m.mix(c,'#b8443a',m.noise(5).step(.64,.72)*.5); m.col=c; m.rough=.6; m.bump=n*.6+m.cells(7)*.25; m.depth=.09; k=m.done(); ob=[]
    t=np.linspace(0,1,30); o=loft('Skull',t,16.2-8.6*t,np.interp(t,[0,.45,.7,.86,1],[.14,.30,.75,1.9,1.0]),np.interp(t,[0,.5,.85,1],[.12,.3,.8,.5]),np.interp(t,[0,.5,.75,.9,1],[.22,.95,1.8,2.0,.8]),1.2+0*t,26,.9,k); move(o,lambda v:np.stack([v[:,0],v[:,1],v[:,2]-1.1*np.exp(-((v[:,0]-10.2)/2.1)**2)*np.exp(-(v[:,1]/1.15)**2)*(v[:,2]>1.2)],-1)+np.stack([noise3(v,.8,i) for i in range(3)],-1)*.16); ob.append(smooth(o))
    for s in(1,-1): g=np.linspace(0,1,30); ob.append(tube('JawBone',np.stack([15.6-7.6*g,s*(.12+1.75*ss(.45,1.,g)+.10*g),.35+.35*g+.6*ss(.8,1.,g)],-1),.17+.17*g,10,k))
    for i in range(12):
        for s in(1,-1): ob.append(ball('Tooth',(15.2-.34*i,s*(.17+.0*i),.62),.055,(0,0,1),k,4,None,7,6,squash=2.4))
    for i in range(34):
        q=i/33; x=6.6-22.5*q; r=.46*np.interp(q,[0,.3,.6,1],[.9,1.25,1.05,.26]); z=2.5*np.interp(q,[0,.3,.7,1],[.75,1.,.62,.08])+.10*math.sin(i*2.1); y=.25*math.sin(i*.35); g=np.linspace(-.5,.5,9); ob.append(tube('Vertebra',np.stack([x+g*r*1.15,0*g+y,0*g+z],-1),r*(.78+.8*g**2),12,k))
        if q<.8:
            f=np.linspace(0,1,6); ob.append(tube('Spine',np.stack([x-.28*f,0*f+y,z+r*.6+r*2.5*f*(1-.3*q)],-1),r*.34*(1-.45*f),7,k,flat=.4)); 
            for s in(1,-1): ob.append(tube('Process',np.stack([x-.1*f,y+s*(r*.6+r*1.9*f),z-.12*f],-1),r*.24*(1-.5*f),6,k,flat=.6))
    for i in range(11):
        x=5.3-1.12*i; R=2.7*np.interp(i,[0,4,10],[.72,1.12,.66]); 
        for s in(1,-1):
            if (i,s) in((6,1),(3,-1)): g=np.linspace(0,1,18); ob.append(tube('FallenRib',np.stack([x-1+2.6*g,s*(3.3+.5*np.sin(g*3)),.15+.25*np.sin(g*3.1)],-1),.13*np.sin(np.pi*np.clip(g*.8+.1,0,1)),7,k)); continue
            a=np.linspace(.12,2.35+.12*math.sin(i*3),24); ob.append(tube('Rib',np.stack([x-.55*(a/2.4)**2-.1,s*np.sin(a)*R*.98,2.35+np.cos(a)*R*.95-R*.75],-1),np.interp(np.linspace(0,1,24),[0,.2,.8,1],[.17,.15,.13,.05]),8,k,flat=1.3))
    finish(ob,'whale_fall','props',2048,views=((.35,-1,.35),(1,-.55,.18)))

# ------------------------------------------------------------------ the wreck: real planks on real frames
def wreck():
    rng=np.random.default_rng(12); ob=[]; uvs=[]; L=23.
    def half(u): return 6.2*(1-np.abs(u)**2.7*np.where(u>0,1.,.52))
    def keel(u): return .2+3.4*np.maximum(np.abs(u)-.25,0)**2*np.where(u>0,1.6,.9)
    def rail(u): return 8.6+2.6*np.abs(u)**2.2*np.where(u>0,.8,1.5)
    def hull(u,v): u=np.asarray(u,float); v=np.asarray(v,float); w=half(u)*np.sin(np.clip(v,0,1)**.62*np.pi*.5)**.85*(1-.10*np.maximum(v-.75,0)*4); return np.stack([u*L+np.where(u>.8,(u-.8)*6*v,0),w+.12,keel(u)+(rail(u)-keel(u))*v],-1)
    def beam(name,C,w,h,upv=None,rot=0.):
        """Box swept along a line. UV: u along the grain."""
        C=np.asarray(C,float); n=len(C); T,N0,B0=frames(C)
        if upv is not None: U=np.broadcast_to(np.asarray(upv,float),C.shape); U=U-T*np.sum(U*T,1,keepdims=True); U/=np.linalg.norm(U,axis=1,keepdims=True)+1e-9; S_=np.cross(T,U)
        else: U,S_=N0,B0
        w=np.broadcast_to(w,n)[:,None]*.5; h=np.broadcast_to(h,n)[:,None]*.5; P=np.stack([C+S_*w+U*h,C-S_*w+U*h,C-S_*w-U*h,C+S_*w-U*h],1); P=P+rng.normal(0,.018,P.shape); o=grid(name,P,None,None,None,None,True,True); s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(C,axis=0),axis=1))]/3.2+rng.random(); v0=rng.random(); W=float(w.max()*2),float(h.max()*2); vv=np.cumsum([0,W[0],W[1],W[0],W[1]])/2.4+v0; me=o.data; lay=me.uv_layers.new(name='UV')
        for p in me.polygons:
            for k,li in enumerate(p.loop_indices): vi=me.loops[li].vertex_index; r,c=divmod(vi,4); cs=[me.loops[q].vertex_index%4 for q in p.loop_indices]; c=4 if(c==0 and 3 in cs and len(set(cs))==2) else c; lay.data[li].uv=(s[r],vv[c]) if len(set(cs))==2 else (s[r]+.1*(c%2),v0+.1*(c//2))
        for e in me.polygons: e.use_smooth=False
        ob.append(o); return o
    hole=[(.22,-1,.48,.19,.30),(-.40,1,.55,.16,.26),(-.05,-1,.86,.13,.16),(.62,1,.70,.12,.22)]       # u, side, v, radius u, radius v
    def gone(u,s,v): return any(s==b and ((u-a)/r)**2+((v-c)/q)**2<1+.25*math.sin(u*60+v*40) for a,b,c,r,q in hole)
    ns=15
    for s in(1,-1):
        for i in range(ns):
            v0,v1=i/ns,(i+1)/ns; v=(v0+v1)/2; e=np.unique(np.r_[-.985,np.sort(rng.uniform(-.9,.9,5)),.985])
            for a,b in zip(e,e[1:]):
                u=np.linspace(a+.002,b-.002,max(3,int((b-a)*24))); ok=np.array([not gone(q,s,v) for q in u]); 
                if rng.random()<.07 and v>.35: continue
                j=0
                while j<len(u):
                    if not ok[j]: j+=1; continue
                    k=j
                    while k+1<len(u) and ok[k+1]: k+=1
                    if k-j>=1:
                        q=u[j:k+1]; C=hull(q,v+0*q)*[1,s,1]; A=hull(q,v1+0*q)*[1,s,1]; Bt=hull(q,v0+0*q)*[1,s,1]; up=A-Bt; wd=np.linalg.norm(up,axis=1); C=C+rng.normal(0,.03,3); 
                        if rng.random()<.12: C=C+np.linspace(0,1,len(q))[:,None]*np.array([0,s*rng.uniform(.2,.9),-rng.uniform(0,.3)])
                        beam('Plank',C,.20,wd*.97,up/wd[:,None])
                    j=k+1
        for u in np.linspace(-.93,.93,27): v=np.linspace(0,1.0+.05*rng.random(),14); C=hull(u+0*v,np.minimum(v,1))*[1,s,1]; C[:,1]-=s*.30; C[-1,2]+=.4; beam('Frame',C,.34,.36,(1,0,0))
        u=np.linspace(-.97,.93,30); beam('Rail',hull(u,1+0*u)*[1,s,1]+[0,0,.18],.42,.26,(0,0,1)); beam('Wale',hull(u,.66+0*u)*[1,s,1]+[0,s*.14,0],.22,.34,(0,0,1))
    u=np.linspace(-.99,.97,34); beam('Keel',np.stack([u*L,0*u,keel(u)-.25],-1),.7,.8,(0,0,1)); g=np.linspace(0,1,14); beam('Stem',np.stack([L*.965+2.4*g**1.4,0*g,keel(.965)+(11.6-keel(.965))*g],-1),.6,.8,(1,0,0)); beam('Bowsprit',np.stack([L*.93+9.5*g,0*g,9.6+3.4*g],-1),.55*(1-.4*g),.55*(1-.4*g))
    for y in np.linspace(-3.4,3.4,9): beam('Transom',[[-L*.985,y,4.2+.12*abs(y)**1.4],[-L*1.03,y,8],[-L*1.07,y,12.6-.05*y*y]],.72,.18,(1,0,0))
    dz=lambda u:6.6+1.4*np.abs(u)**2
    for u in np.linspace(-.9,.88,22): w=float(half(u))*.93; y=np.linspace(-w,w,7); beam('DeckBeam',np.stack([u*L+0*y,y,dz(u)-.25-.02*y*y],-1),.32,.36,(0,0,1))
    for y in np.arange(-5.6,5.7,.62):
        e=np.unique(np.r_[-.92,np.sort(rng.uniform(-.85,.85,4)),.90])
        for a,b in zip(e,e[1:]):
            um=(a+b)/2; lim=half(np.linspace(a,b,5)).min()*.95
            if abs(y)>lim or rng.random()<.24 or(abs(um-.12)<.16 and abs(y)<2.4): continue
            q=np.linspace(a+.004,b-.004,max(3,int((b-a)*14))); z=dz(q)-.02*y*y; tilt=rng.uniform(-.8,.1)*(rng.random()<.2); beam('Deck',np.stack([q*L,y+0*q,z+.05+tilt*np.linspace(0,1,len(q))],-1),.57,.12,(0,0,1))
    for u in np.linspace(-.96,-.52,9): w=float(half(u))*.92; y=np.linspace(-w,w,6); beam('Quarterdeck',np.stack([u*L+0*y,y,11.2+1.2*abs(u)-.02*y*y],-1),1.0,.13,(0,0,1)) if rng.random()>.18 else 0
    for s in(1,-1):
        for u in np.linspace(-.95,-.5,8): a=hull(u,1.)*[1,s,1]; beam('Post',[a,a+[0,-s*.15,2.4]],.22,.22,(1,0,0))
        u=np.linspace(-.97,-.5,9); beam('QuarterRail',hull(u,1+0*u)*[1,s,1]+[0,-s*.15,2.5],.26,.2,(0,0,1))
    def spar(name,a,b,r0,r1,n=14,sides=12): g=np.linspace(0,1,n); a,b=np.array(a,float),np.array(b,float); o=tube(name,a+(b-a)*g[:,None],r0+(r1-r0)*g,sides); me=o.data; lay=me.uv_layers.new(name='UV'); Ln=np.linalg.norm(b-a)/3.2; [setattr(lay.data[li],'uv',((me.loops[li].vertex_index//sides)/(n-1)*Ln,(me.loops[li].vertex_index%sides)/sides*.8)) for p in me.polygons for li in p.loop_indices]; ob.append(o); return o
    spar('MainMast',(2,0,1),(1.0,0,27),.62,.34); spar('ForeStump',(13.5,0,1.5),(13.9,.2,13.6),.52,.44); spar('ForeFallen',(14.2,.6,12.6),(6.5,13.5,1.2),.44,.20); spar('Mizzen',(-13,0,5),(-14.6,0,22),.44,.24); spar('MainYard',(1.8,-8.6,19.2),(1.6,7.2,17.4),.24,.20); spar('TopYard',(1.4,-5,24),(1.2,4.6,24.8),.17,.14); spar('MizzenYard',(-14.2,-4.8,16.8),(-13.6,4.4,18.6),.17,.14); g=np.linspace(0,TAU,13); 
    for a in range(12): w=a/12*TAU; beam('Top',[[1.55+1.7*math.cos(w),1.7*math.sin(w),17.0],[1.55+1.7*math.cos(w+.5),1.7*math.sin(w+.5),17.0]],.9,.14,(0,0,1))
    rope=[]
    def line(a,b,sag,r=.055,n=18): q=np.linspace(0,1,n)[:,None]; a,b=np.array(a,float),np.array(b,float); rope.append(tube('Rope',a*(1-q)+b*q-np.array([0,0,1])*sag*4*q*(1-q),r,5,caps=False))
    for s in(1,-1):
        for k in range(5): line((1.2,s*.3,21.5),(5-1.5*k,s*float(half((5-1.5*k)/L)),9),.25+.1*k); line((-14.2,s*.2,18.5),(-11.5-1.2*k,s*float(half((-11.5-1.2*k)/L)),12.2),.2)
        for k in range(9): q=k/9; a=np.array([1.2,s*.3,21.5])*(1-q)+np.array([5,s*6,9])*q; b=np.array([1.2,s*.3,21.5])*(1-q)+np.array([-1,s*6,9])*q; line(a,b,.05,.035,5)
    line((1,0,25.5),(L*.93+9.2,0,12.9),2.2); line((1,0,26),(-14.4,0,21),1.6); line((1.7,-8.2,19.2),(1.9,-7.4,8.5),-.0); line((1.6,6.8,17.5),(4,9.5,3),.6)
    irn=[]
    for s in(1,-1):
        for k,x in enumerate((-8,-3.4,1.4,6.2,10.6)):
            y=s*(float(half(x/L))*.92-1.2); t=np.linspace(0,1,16); r=np.interp(t,[0,.05,.1,.35,.4,.9,.94,1],[.10,.22,.42,.36,.33,.24,.30,.29]); z=7.75+.4*(x/L)**2; tl=(rng.uniform(-.4,.4)); irn.append(tube('Cannon',np.stack([x+tl*3.4*t,y+s*3.2*t-s*.6,z+.08*np.sin(t)],-1),r,14)); beam('Carriage',[[x,y-s*.7,z-.45],[x+tl*2,y+s*1.2,z-.45]],.95,.4,(0,0,1))
    A=np.array([19.5,7.8,1.6]); g=np.linspace(0,1,9); irn.append(tube('AnchorShank',A+np.array([0,1,.5])*(g[:,None]*4.6-1),.20,8)); w=np.linspace(-1.15,1.15,17); irn.append(tube('AnchorArms',A+np.array([0,-1,-.5])*1.0*(np.cos(w)*1.9-.9)[:,None]+np.array([1,0,0])*(np.sin(w)*2.1)[:,None],.20*np.cos(w*.8),8)); w=np.linspace(0,TAU,15); irn.append(tube('AnchorRing',A+np.array([0,1,.5])*4.1+np.stack([.55*np.cos(w),0*w,.55*np.sin(w)],-1),.08,6)); line(A+[0,4.6,2.1],(17.5,3,9.2),1.2,.09)
    irn.append(tube('Bell',[[17.6,0,9.7],[17.6,0,9.5],[17.6,0,9.1],[17.6,0,8.75],[17.6,0,8.65]],[.10,.26,.33,.44,.50],16))
    wood=join(ob,'wreck'); o2=join(rope+irn,'wreck_iron')
    place(wood,WRECK); place(o2,WRECK)
    for o in(wood,o2):
        triangulate(o); bpy.context.view_layer.update(); V=points(o); n=np.empty(len(V)*3,np.float32); o.data.vertex_normals.foreach_get('vector',n); n=n.reshape(-1,3); o['V']=0
    allv=[];allf=[];off=0
    for o in(wood,o2): V=points(o); o.data.calc_loop_triangles(); f=np.empty(len(o.data.loop_triangles)*3,np.int32); o.data.loop_triangles.foreach_get('vertices',f); allv.append(V); allf.append(f.reshape(-1,3)+off); off+=len(V)
    bvh=BVHTree.FromPolygons(np.concatenate(allv).tolist(),np.concatenate(allf).tolist()); dirs=rng.normal(size=(20,3)); dirs/=np.linalg.norm(dirs,axis=1,keepdims=True)
    for o in(wood,o2):
        V=points(o); n=np.empty(len(V)*3,np.float32); o.data.vertex_normals.foreach_get('vector',n); n=n.reshape(-1,3); ao=np.zeros(len(V))
        for i in range(len(V)):
            c=0
            for d in dirs: q=d if d@n[i]>0 else -d; c+=bvh.ray_cast(Vector(V[i]+n[i]*.06),Vector(q),7.)[0] is None
            ao[i]=c/len(dirs)
        zz=V[:,2]; K=np.stack([.18+.82*ao,.5+.5*noise3(V,.25,71,3),np.clip(1-zz/9,0,1),1+0*ao],-1); setattr_(o,'K',K); export(o,o.name)
    w=Mat('OldWood'); w.col=w.mix('#2a211a','#8a7258',w.noise(1.4,6,vec=w.vec(w.x*.3,w.y*3,w.z*3))); w.bump=w.noise(3,6,vec=w.vec(w.x*.3,w.y*4,w.z*4)); w.depth=.08; w.rough=.7; wood.data.materials.append(w.done()); ir=Mat('Iron'); ir.col=ir.mix('#20201e','#7a4226',ir.noise(2,6).step(.4,.65)); ir.rough=.7; ir.bump=ir.noise(6); o2.data.materials.append(ir.done()); os.makedirs(SRC+'place',exist_ok=True)
    photo(wood,'wreck',((-.55,-1,.40),(.8,-.9,.22))); bpy.ops.wm.save_as_mainfile(filepath=SRC+'place/wreck.blend',compress=True)
if __name__=='__main__': run(dict(gate_petal=gate_petal,terrain=terrain,wreck=wreck,whale_fall=whale_fall,seapen=seapen,glass_sponge=glass_sponge,tubeworms=tubeworms,coral_fan=coral_fan,bamboo_coral=bamboo_coral,anemone=anemone,chimney=chimney))
