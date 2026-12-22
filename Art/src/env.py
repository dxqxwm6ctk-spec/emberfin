import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import noise as mn, Vector as Ve, Matrix
import random, json
ED=os.path.join(HERE,'..','out','env'); os.makedirs(ED,exist_ok=True)
C=bpy.context
def hexc(h): h=h.lstrip('#'); return tuple(((int(h[i:i+2],16)/255)/12.92 if int(h[i:i+2],16)/255<=.04045 else ((int(h[i:i+2],16)/255+.055)/1.055)**2.4) for i in(0,2,4))
# ---------- materials
def mat(name,c0,c1,c2=None,scale=4,rough=.75,moss=None,emis=None,es=0,bump=.35,sss=0,crack=None):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; N=nt.nodes; L=nt.links; b=N['Principled BSDF']; b.inputs['Roughness'].default_value=rough
    tc=N.new('ShaderNodeTexCoord'); n=N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=scale; n.inputs['Detail'].default_value=9; n.inputs['Roughness'].default_value=.62; L.new(tc.outputs['Object'],n.inputs['Vector'])
    r=N.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.36;e[0].color=(*hexc(c0),1);e[1].position=.62;e[1].color=(*hexc(c1),1)
    if c2: x=e.new(.72); x.color=(*hexc(c2),1)
    L.new(n.outputs[0],r.inputs[0]); out=r.outputs[0]
    g=N.new('ShaderNodeNewGeometry'); pr=N.new('ShaderNodeMapRange'); pr.inputs[1].default_value=.42;pr.inputs[2].default_value=.56;pr.inputs[3].default_value=.35;pr.inputs[4].default_value=1.5; L.new(g.outputs['Pointiness'],pr.inputs[0])
    mm=N.new('ShaderNodeVectorMath'); mm.operation='SCALE'; L.new(out,mm.inputs[0]); L.new(pr.outputs[0],mm.inputs['Scale']); out=mm.outputs[0]
    if moss:
        sx=N.new('ShaderNodeSeparateXYZ'); L.new(g.outputs['Normal'],sx.inputs[0]); n2=N.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value=3; n2.inputs['Detail'].default_value=8; L.new(tc.outputs['Object'],n2.inputs['Vector'])
        ad=N.new('ShaderNodeMath'); ad.operation='MULTIPLY_ADD'; ad.inputs[1].default_value=.55; L.new(sx.outputs[2],ad.inputs[0]); L.new(n2.outputs[0],ad.inputs[2]); mr=N.new('ShaderNodeMapRange'); mr.inputs[1].default_value=.62; mr.inputs[2].default_value=.86; L.new(ad.outputs[0],mr.inputs[0])
        r2=N.new('ShaderNodeValToRGB'); q=r2.color_ramp.elements; q[0].position=.4;q[0].color=(*hexc(moss[0]),1);q[1].position=.6;q[1].color=(*hexc(moss[1]),1); n3=N.new('ShaderNodeTexNoise'); n3.inputs['Scale'].default_value=2.2; L.new(tc.outputs['Object'],n3.inputs['Vector']); L.new(n3.outputs[0],r2.inputs[0])
        mx=N.new('ShaderNodeMix'); mx.data_type='RGBA'; L.new(mr.outputs[0],mx.inputs[0]); L.new(out,mx.inputs[6]); L.new(r2.outputs[0],mx.inputs[7]); out=mx.outputs[2]
    L.new(out,b.inputs['Base Color'])
    bn=N.new('ShaderNodeBump'); bn.inputs['Strength'].default_value=bump; bn.inputs['Distance'].default_value=.05; n4=N.new('ShaderNodeTexNoise'); n4.inputs['Scale'].default_value=scale*7; n4.inputs['Detail'].default_value=6; L.new(tc.outputs['Object'],n4.inputs['Vector']); L.new(n4.outputs[0],bn.inputs['Height']); L.new(bn.outputs[0],b.inputs['Normal'])
    if sss: b.inputs['Subsurface Weight'].default_value=sss; b.inputs['Subsurface Radius'].default_value=(.15,.08,.05)
    if emis:
        b.inputs['Emission Color'].default_value=(*hexc(emis),1); b.inputs['Emission Strength'].default_value=es
        if crack:
            v=N.new('ShaderNodeTexVoronoi'); v.feature='DISTANCE_TO_EDGE'; v.inputs['Scale'].default_value=crack; nn=N.new('ShaderNodeTexNoise'); nn.inputs['Scale'].default_value=3; L.new(tc.outputs['Object'],nn.inputs['Vector']); av=N.new('ShaderNodeVectorMath'); av.operation='MULTIPLY_ADD'; av.inputs[1].default_value=(.5,.5,.5); L.new(nn.outputs[1],av.inputs[0]); L.new(tc.outputs['Object'],av.inputs[2]); L.new(av.outputs[0],v.inputs['Vector'])
            mr=N.new('ShaderNodeMapRange'); mr.inputs[1].default_value=.05;mr.inputs[2].default_value=.0;mr.inputs[3].default_value=0;mr.inputs[4].default_value=es; L.new(v.outputs[0],mr.inputs[0]); L.new(mr.outputs[0],b.inputs['Emission Strength'])
        elif es<0: # tip gradient by uv
            u=N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'],u.inputs[0]); p=N.new('ShaderNodeMath'); p.operation='POWER'; p.inputs[1].default_value=3; L.new(u.outputs[1],p.inputs[0]); q=N.new('ShaderNodeMath'); q.operation='MULTIPLY'; q.inputs[1].default_value=-es; L.new(p.outputs[0],q.inputs[0]); L.new(q.outputs[0],b.inputs['Emission Strength'])
    return m
def tipmat(name,c0,c1,rough=.5,emis=None,es=0,sss=.25):
    """root->tip gradient using UV.y"""
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; N=nt.nodes; L=nt.links; b=N['Principled BSDF']; b.inputs['Roughness'].default_value=rough
    tc=N.new('ShaderNodeTexCoord'); u=N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'],u.inputs[0]); r=N.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.1;e[0].color=(*hexc(c0),1); e[1].position=.95; e[1].color=(*hexc(c1),1); L.new(u.outputs[1],r.inputs[0]); L.new(r.outputs[0],b.inputs['Base Color'])
    n=N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=45; L.new(tc.outputs['Object'],n.inputs['Vector']); bn=N.new('ShaderNodeBump'); bn.inputs['Strength'].default_value=.5; bn.inputs['Distance'].default_value=.02; L.new(n.outputs[0],bn.inputs['Height']); L.new(bn.outputs[0],b.inputs['Normal'])
    b.inputs['Subsurface Weight'].default_value=sss; b.inputs['Subsurface Radius'].default_value=(.12,.07,.05)
    if emis: b.inputs['Emission Color'].default_value=(*hexc(emis),1); p=N.new('ShaderNodeMath'); p.operation='POWER'; p.inputs[1].default_value=4; L.new(u.outputs[1],p.inputs[0]); q=N.new('ShaderNodeMath'); q.operation='MULTIPLY'; q.inputs[1].default_value=es; L.new(p.outputs[0],q.inputs[0]); L.new(q.outputs[0],b.inputs['Emission Strength'])
    return m
# ---------- geometry
def mesh(name,v,f,m,uv=None,loc=(0,0,0)):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(x) for x in v],[],[tuple(x) for x in f]); 
    if uv is not None:
        l=me.uv_layers.new(); idx=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',idx); l.data.foreach_set('uv',np.asarray(uv,np.float32)[idx].ravel())
    me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.materials.append(m); o=bpy.data.objects.new(name,me); C.collection.objects.link(o); o.location=loc; return o
def tube(pts,rad,seg=8,t0=0,t1=1,cap=True):
    P=np.asarray(pts,float); n=len(P); R=np.asarray(rad,float)*np.ones(n); T=np.gradient(P,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True)+1e-9
    up=np.array([.13,1,.07]); A=np.cross(T,up); A/=np.linalg.norm(A,axis=1,keepdims=True)+1e-9; B=np.cross(T,A); a=np.linspace(0,2*np.pi,seg,endpoint=False)
    V=(P[:,None]+R[:,None,None]*(np.cos(a)[None,:,None]*A[:,None]+np.sin(a)[None,:,None]*B[:,None])).reshape(-1,3); uv=np.stack([np.tile(a/6.283,n),np.repeat(np.linspace(t0,t1,n),seg)],-1)
    F=[(i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j) for i in range(n-1) for j in range(seg)]
    if cap: V=np.vstack([V,P[-1]+T[-1]*R[-1]*.8]); uv=np.vstack([uv,[0,t1]]); k=len(V)-1; F+=[((n-1)*seg+j,(n-1)*seg+(j+1)%seg,k) for j in range(seg)]
    return V,F,uv
def join(parts):
    V=[];F=[];U=[];k=0
    for v,f,u in parts: V.append(v);U.append(u);F+=[tuple(i+k for i in q) for q in f];k+=len(v)
    return np.vstack(V),F,np.vstack(U)
def rock(m,seed=0,size=(1.6,1.,1.2),sub=6,rug=.5,strata=0,loc=(0,0,0)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=1,location=loc); o=C.object; me=o.data; n=len(me.vertices); co=np.empty(n*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); off=Ve((seed*7.3,seed*3.1,seed*5.7)); out=[]
    for p in co:
        q=Ve(p); a=mn.hetero_terrain(q*1.1+off,1.0,2.1,5,.6)*.22; r=mn.ridged_multi_fractal(q*1.7+off,1.0,2.2,5,1.0,2.0)*.13; cel=mn.voronoi(q*1.9+off)[0][0]
        s=1+rug*(a+r-.25-cel*.35); 
        if strata: s+=.05*strata*math.sin(q.z*18+mn.noise(q*2+off)*4)
        out.append((p[0]*s*size[0],p[1]*s*size[1],p[2]*s*size[2]))
    me.vertices.foreach_set('co',np.array(out).ravel()); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.materials.append(m); me.update(); return o
def branch(m,seed=0,h=1.,r=.06,levels=4,spread=.55,flat=1.,kids=(2,3),loc=(0,0,0),stems=4):
    R=random.Random(seed); parts=[]
    def go(p,d,L,r,l):
        pts=[p]; q=Ve(p); dd=Ve(d)
        for _ in range(5): dd=(dd+Ve((R.gauss(0,.10),R.gauss(0,.10)*flat,.06))).normalized(); q=q+dd*L/5; pts.append(tuple(q))
        t=1-l/levels; parts.append(tube(pts,np.linspace(r,r*.72,6),7,t*.98,min(1,t+1/levels)))
        if l>1:
            for _ in range(R.randint(*kids)): nd=(dd+Ve((R.gauss(0,spread),R.gauss(0,spread)*flat,R.uniform(0,.3)))).normalized(); go(tuple(q),nd,L*R.uniform(.66,.92),r*.70,l-1)
    for _ in range(stems): go((R.gauss(0,.05),R.gauss(0,.05),0),Ve((R.gauss(0,.6),R.gauss(0,.6)*flat,1)).normalized(),h*.33,r,levels)
    v,f,u=join(parts); return mesh('branch',v,f,m,u,loc)
def fan(m,seed=0,h=1.,loc=(0,0,0)):
    R=random.Random(seed); parts=[]
    def go(p,a,L,r,l):
        q=np.array(p); pts=[q.copy()]
        for _ in range(4): a+=R.gauss(0,.07); q=q+np.array([math.sin(a),R.gauss(0,.05),math.cos(a)])*L/4; pts.append(q.copy())
        t=1-l/8; parts.append(tube(pts,np.linspace(r,r*.8,5),5,t,min(1,t+.125)))
        if l>1:
            for s in(-1,1):
                if R.random()<.93: go(pts[-1],a+s*R.uniform(.16,.42),L*R.uniform(.80,.95),r*.74,l-1)
    go((0,0,0),0,h*.17,.045*h,8); v,f,u=join(parts); return mesh('fan',v,f,m,u,loc)
def brain(m,seed=0,s=.5,loc=(0,0,0)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=7,radius=1,location=loc); o=C.object; me=o.data; n=len(me.vertices); co=np.empty(n*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); uv=[]; out=[]; off=Ve((seed*3.7,1,2))
    for p in co:
        q=Ve(p); w=mn.noise(q*2.6+off)*7+mn.noise(q*5+off)*2.5; g=abs(math.sin(w*2.2)); b=1+.10*mn.noise(q*1.2+off); k=b*(1-.07*(1-g)**2); out.append((p[0]*s*k,p[1]*s*k,p[2]*s*.78*k)); uv.append((0,g))
    me.vertices.foreach_set('co',np.array(out).ravel()); l=me.uv_layers.active or me.uv_layers.new(); idx=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',idx); l.data.foreach_set('uv',np.array(uv,np.float32)[idx].ravel()); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.materials.append(m); return o
def table(m,seed=0,s=.8,loc=(0,0,0),n=3):
    R=random.Random(seed); parts=[]
    for k in range(n):
        z=.18+k*.24*s+R.uniform(0,.05); rr=s*R.uniform(.55,1)*(1-.12*k); cx=R.gauss(0,.14)*s; cy=R.gauss(0,.1); a=np.linspace(0,2*np.pi,80,endpoint=False); ph=R.random()*9
        prof=[(.06,-z),(.05,-.05),(.35,.0),(.75,.05),(.97,.10),(1.0,.12),(.96,.135),(.6,.09),(0.02,.06)]; V=[];uv=[]
        for (pr,pz) in prof:
            w=1+pr*(.10*np.sin(a*3+ph)+.06*np.sin(a*7+ph*2)+.035*np.sin(a*19)); V.append(np.stack([cx+rr*pr*w*np.cos(a),cy+rr*pr*w*np.sin(a)*.8,z+pz*s+.03*np.sin(a*2+ph)*pr],-1)); uv.append(np.stack([a*0,a*0+min(1,pr**2)],-1))
        n_=len(a); F=[(i*n_+j,i*n_+(j+1)%n_,(i+1)*n_+(j+1)%n_,(i+1)*n_+j) for i in range(len(prof)-1) for j in range(n_)]; parts.append((np.vstack(V),F,np.vstack(uv)))
    v,f,u=join(parts); return mesh('table',v,f,m,u,loc)
def tubes(m,seed=0,s=.7,n=9,loc=(0,0,0)):
    R=random.Random(seed); parts=[]
    for k in range(n):
        h=s*R.uniform(.45,1.1); r=s*R.uniform(.075,.13); a=R.random()*6.28; d=R.random()**.5*.22*s; g=np.linspace(0,1,10); b=np.array([math.cos(a)*d,math.sin(a)*d*.7,0]); le=np.array([math.cos(a)*.35,math.sin(a)*.2,1])
        pts=[b+le*h*x+np.array([R.gauss(0,.006),0,0]) for x in g]; rad=list(r*(.65+.45*g+.07*np.sin(g*22))); top=pts[-1]; pts+=[top+[0,0,.01],top-[0,0,.03],top-[0,0,.35*h]]; rad+=[r*.98,r*.78,r*.6]
        v,f,u=tube(pts,rad,16,0,1,False); u[:,1]=np.repeat(np.r_[g,1,.3,0],16); parts.append((v,f,u))
    v,f,u=join(parts); return mesh('tubes',v,f,m,u,loc)
def anem(m,seed=0,s=.4,n=130,loc=(0,0,0)):
    R=random.Random(seed); parts=[]
    for k in range(n):
        a=k*2.399; q=(k/n)**.5; b=np.array([math.cos(a)*q*s*.45,math.sin(a)*q*s*.45,.1*s*(1-q)]); d=np.array([math.cos(a)*q*1.0,math.sin(a)*q*1.0,1.05-.5*q]); L=s*R.uniform(.55,.85); g=np.linspace(0,1,8); w=R.uniform(-1,1); pts=[b+d*L*x+np.array([math.sin(x*5+w*3)*.05*s,0,0]) for x in g]; r=.022*s*np.array([1,1,.95,.9,.85,.95,1.45,1.2]); parts.append(tube(pts,r,6))
    v,f,u=join(parts); return mesh('anem',v,f,m,u,loc)
def blades(m,seed=0,h=1.,n=40,w=.03,spread=.35,loc=(0,0,0)):
    R=random.Random(seed); V=[];F=[];U=[]
    for k in range(n):
        x,y=R.gauss(0,spread),R.gauss(0,spread*.5); L=h*R.uniform(.5,1); le=R.gauss(0,.22)+x*.4; cu=R.gauss(0,.25); an=R.uniform(-.9,.9); i0=len(V)
        for i in range(12):
            g=i/11; ww=w*(1-g**3)*(.6+.6*math.sin(math.pi*min(1,g+.2))); cx=x+le*g*L+cu*math.sin(g*3)*L*.35; z=L*g*(1-.1*abs(le)); V+= [(cx-ww*math.cos(an),y-ww*math.sin(an),z),(cx+ww*math.cos(an),y+ww*math.sin(an),z)]; U+=[(0,g),(1,g)]
            if i: a=i0+2*i; F.append((a-2,a-1,a+1,a))
    return mesh('blades',V,F,m,U,loc)
def kelp(ms,ml,mb,seed=0,h=6.,loc=(0,0,0)):
    R=random.Random(seed); g=np.linspace(0,1,60); ph=R.random()*6; px=.16*np.sin(g*7+ph)+.10*np.sin(g*15+ph); pts=np.stack([px,.05*np.sin(g*9),g*h],-1); v,f,u=tube(pts,.026*(1-.6*g),7); mesh('stem',v,f,ms,u,loc); V=[];F=[];U=[]; k=0; z=.25
    while z<h*.985:
        s=1 if k%2 else -1; i=z/h; b=np.array([np.interp(i,g,px),0,z]); L=R.uniform(.55,.9)*(1-.35*i); W=R.uniform(.045,.07); an=R.uniform(.35,.95); tw=R.uniform(-.8,.8); i0=len(V); n=16
        for q in range(n):
            t=q/(n-1); a=an-1.1*t*R.uniform(.9,1.1)*.8; c=b+np.array([s*L*t*math.cos(an*.6-.5*t),tw*.12*t,L*(math.sin(an)*t-.42*t*t)]); ww=W*math.sin(math.pi*min(1,t*.93+.06))**.7; rf=.022*math.sin(t*24+k)
            nx,nz=-math.sin(an-.9*t)*s,math.cos(an-.9*t)
            for e in(-1,0,1): V.append((c[0]+nx*ww*e,c[1]+rf*e+(-.03 if e==0 else 0),c[2]+nz*ww*e)); U.append((e*.5+.5,.15+.8*t))
            if q:
                a_=i0+3*q
                for e in(0,1): F.append((a_-3+e,a_-2+e,a_+1+e,a_+e))
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10,ring_count=8,radius=.042,location=(loc[0]+b[0]+s*.05,loc[1],loc[2]+z+.02)); C.object.scale=(1,1,1.4); C.object.data.materials.append(mb); bpy.ops.object.shade_smooth(); k+=1; z+=R.uniform(.12,.19)
    mesh('leaf',V,F,ml,U,loc)
def scatter(host,makers,n,seed,minz=.35,smin=.6,smax=1.2,front=True):
    R=random.Random(seed); me=host.data; mw=host.matrix_world.copy(); mw=Matrix.Translation(host.location); ps=[p for p in me.polygons if p.normal.z>minz and (not front or p.normal.y<.55)]; used=[]; k=0; lib=[f() for f in makers]
    for o in lib: o.location=(0,500,0)
    for _ in range(n*30):
        if k>=n: break
        p=R.choice(ps); c=mw@p.center; s=R.uniform(smin,smax)
        if any((c-u).length<.26*(s+q) for u,q in used): continue
        used.append((c,s)); src=lib[k%len(lib)] if k<len(lib)*2 else R.choice(lib); o=src.copy(); C.collection.objects.link(o); o.location=c-p.normal*.04; up=(p.normal*.6+Ve((0,-.15,.8))).normalized(); o.rotation_mode='QUATERNION'; o.rotation_quaternion=up.to_track_quat('Z','Y'); o.scale=(s*R.choice((-1,1)),s,s); k+=1
# ---------- palette
def M():
    g={}
    g['rock']=mat('rock','#3a4650','#7b8a90','#a9b0ab',3,.85,moss=('#a14f7c','#3f8f86'))
    g['rockw']=mat('rockw','#6b6358','#b3a68e','#d9ccb0',3,.85,moss=('#c76f8e','#d8a24e'))
    g['rockk']=mat('rockk','#2f3a30','#66705a','#8f9478',3,.85,moss=('#4f7a2c','#9aa83c'))
    g['basalt']=mat('basalt','#141a24','#36455a','#54687f',4,.6,moss=('#1f5a6b','#2d3f78'))
    g['lava']=mat('lava','#120d10','#3b2c2e','#5a4644',4,.7,emis='#ff4a0c',es=5,crack=1.6)
    g['pink']=tipmat('pink','#8e1f4f','#ff9fb8'); g['orange']=tipmat('orange','#a8330c','#ffc06a'); g['violet']=tipmat('violet','#3f1a78','#d08bff'); g['teal']=tipmat('teal','#0b5560','#7ff2dc'); g['yellow']=tipmat('yellow','#9a6a08','#fff08a'); g['cream']=tipmat('cream','#8a6b52','#ffeed2'); g['red']=tipmat('red','#5c0b18','#ff5a4a')
    g['weed']=tipmat('weed','#1d4a22','#a8d84e',.5); g['kelpS']=tipmat('kelpS','#4a4a12','#9aa032'); g['kelpL']=tipmat('kelpL','#4f5a12','#c9b83c',.4); g['bulb']=mat('bulb','#8a8a22','#d6cf62',None,6,.3)
    g['gcyan']=tipmat('gcyan','#0a2f3f','#8ffff0',.4,'#1fe6d0',3.2); g['gvio']=tipmat('gvio','#1c1040','#d9a0ff',.4,'#9a3dff',3.2); g['bone']=mat('bone','#8f8a78','#d8d2bc','#ece7d6',5,.7,bump=.3,moss=('#2d5a62','#456a60')); g['marble']=mat('marble','#7f8a86','#c3c9bf','#e2e2d4',2.5,.7,moss=('#3f7a5a','#8a9a4a')); g['gold']=tipmat('gold','#7a3a08','#ffd98a',.4,'#ff9a2a',2.5)
    # ice, drowned city, dusk gardens, crystal hollow
    g['ice']=mat('ice','#3f8fc4','#a9dcf2','#eefaff',1.6,.16,moss=('#e8f6ff','#ffffff'),bump=.18,sss=.35); g['icespire']=mat('icespire','#58a9dc','#b8e6fa','#f4fdff',2.2,.08,bump=.08,sss=.5)
    g['frost']=tipmat('frost','#3a6fae','#dff4ff',.35); g['mint']=tipmat('mint','#1d6f7a','#c8fff0',.4)
    g['stone']=mat('stone','#5b6a68','#a7b2a4','#cfd4c0',2.6,.8,moss=('#2f7a6a','#7f9a4a'),bump=.45); g['clay']=mat('clay','#7a3a22','#c4724a','#e0a27a',3,.75,moss=('#3f7a6a','#8a9a5a')); g['bronze']=mat('bronze','#1f5a52','#4fa08c','#c08a4a',3.5,.45,bump=.25)
    g['rose']=mat('rose','#5a2f4a','#a8646e','#e0a08a',3,.85,moss=('#c74f6e','#e8944e')); g['magenta']=tipmat('magenta','#6a0f4a','#ff8ad0'); g['amber']=tipmat('amber','#9a3a08','#ffd27a')
    g['geode']=mat('geode','#1a1430','#3d3060','#5a4a86',3,.7,moss=('#2a4a86','#5a2f7a')); g['cviolet']=mat('cviolet','#6a2fd0','#b98aff','#efe0ff',1.4,.1,emis='#8a3dff',es=.9,bump=.03,sss=.3); g['ccyan']=mat('ccyan','#1a8ac0','#7fe6ff','#e6ffff',1.4,.1,emis='#1fb0ff',es=.8,bump=.03,sss=.3); g['cpink']=mat('cpink','#c02f8a','#ff9ad8','#ffe6f6',1.4,.1,emis='#ff3d9a',es=.7,bump=.03,sss=.3)
    # dawn shallows: pale rock and shell
    g['pale']=mat('pale','#a8876a','#ecd3b0','#fff3dc',2.6,.8,moss=('#e8927c','#e9bd5c'),bump=.4); g['nacre']=mat('nacre','#e6a9b4','#fbe6da','#dff3ee',1.3,.12,bump=.03,sss=.4); g['pearl']=mat('pearl','#ffe9dc','#fffaf2','#eaf7ff',1.2,.05,emis='#ffe2c0',es=.35,bump=0,sss=.4)
    g['shell']=bandmat('shell','#b0613c','#ffe3bd','#e8a071',9); g['shellp']=bandmat('shellp','#a84f6a','#ffe0d6','#f0a0a4',7); g['naut']=bandmat('naut','#9c3f22','#fff0d8','#f6d9b4',26,.5)
    g['gilt']=tipmat('gilt','#b06a1c','#ffe9a6',.35); g['blush']=tipmat('blush','#c4503c','#ffd2bc',.45); g['aqua']=tipmat('aqua','#1c7f8c','#b6fff0',.4); g['mantle']=tipmat('mantle','#1b5f9c','#6ff0e0',.25,'#38d8d0',.7)
    return g
def bandmat(name,c0,c1,c2,k,edge=.3):
    """growth bands along UV.y, broken up with noise"""
    m=tipmat(name,c0,c1,.28,sss=.2); nt=m.node_tree; N=nt.nodes; L=nt.links; tc=N.new('ShaderNodeTexCoord'); u=N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'],u.inputs[0]); n=N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=2.2; L.new(tc.outputs['Object'],n.inputs['Vector'])
    a=N.new('ShaderNodeMath'); a.operation='MULTIPLY_ADD'; a.inputs[1].default_value=6.283*k; L.new(u.outputs[1],a.inputs[0]); w=N.new('ShaderNodeMath'); w.operation='MULTIPLY'; w.inputs[1].default_value=5; L.new(n.outputs[0],w.inputs[0]); L.new(w.outputs[0],a.inputs[2]); q=N.new('ShaderNodeMath'); q.operation='SINE'; L.new(a.outputs[0],q.inputs[0])
    r=N.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=edge-.12; e[0].color=(*hexc(c1),1); e[1].position=.95; e[1].color=(*hexc(c0),1); x=e.new(edge+.22); x.color=(*hexc(c2),1); L.new(q.outputs[0],r.inputs[0]); L.new(r.outputs[0],N['Principled BSDF'].inputs['Base Color']); return m
def valve(m,inner,s=1.,ribs=9,dome=.42,flip=1,loc=(0,0,0),seed=0):
    """one ribbed half shell, hinge at the origin, lip toward +z, bulging toward the camera"""
    nt_,nv=260,70; t=np.linspace(-1.32,1.32,nt_); V=[];U=[]
    for i in range(nv):
        v=.02+.98*i/(nv-1); rib=np.abs(np.cos(t*ribs*.5*math.pi/1.32))**.8; r=s*v*(1+.10*v**3*(rib-.4))*(1-.10*np.abs(t/1.32)**3); V.append(np.stack([r*np.sin(t)*1.08,-flip*s*(dome*math.sin(math.pi*min(1,v*.86+.03))*np.cos(t*.95)**.6+.075*v*rib+.006*math.sin(v*70)),r*np.cos(t)],-1)); U.append(np.stack([t*0,t*0+v],-1))
    F=[(i*nt_+j,i*nt_+j+1,(i+1)*nt_+j+1,(i+1)*nt_+j)[::flip] for i in range(nv-1) for j in range(nt_-1)]; o=mesh('valve',np.vstack(V),F,m,np.vstack(U),loc); o.data.materials.append(inner); d=o.modifiers.new('s','SOLIDIFY'); d.thickness=.035*s; d.offset=-1; d.material_offset=1; return o
def clamshell(g,s=1.,x=0,y=0,z=0,rot=0,open_=.62,mat_='shell'):
    lo=valve(g[mat_],g['nacre'],s,7,.42,1,(x,y,z)); lo.rotation_euler=(math.radians(68),0,rot); up=valve(g[mat_],g['nacre'],s,7,.42,-1,(x,y,z)); up.rotation_euler=(math.radians(68)-open_*1.75,0,rot)
    t=np.linspace(-1.15,1.15,300); V=[];U=[]  # ruffled mantle just inside the lower lip
    for i in range(14): v=i/13; r=s*(.52+.40*v); V.append(np.stack([r*np.sin(t)*1.05,s*(.02-.10*v+.055*v*np.sin(t*21)+.03*v*np.sin(t*43+1)),r*np.cos(t)],-1)); U.append(np.stack([t*0,t*0+v],-1))
    n=300; F=[(i*n+j,i*n+j+1,(i+1)*n+j+1,(i+1)*n+j) for i in range(13) for j in range(n-1)]; o=mesh('mantle',np.vstack(V),F,g['mantle'],np.vstack(U),(x,y,z)); o.rotation_euler=(math.radians(68),0,rot)
    c=np.array([math.sin(rot)*.46*s,-math.cos(rot)*.46*s]); bpy.ops.mesh.primitive_uv_sphere_add(segments=48,ring_count=32,radius=.155*s,location=(x+c[0],y+c[1],z+.22*s)); C.object.data.materials.append(g['pearl']); bpy.ops.object.shade_smooth()
def nautilus(g,s=1.,loc=(0,0,0),rot=0,mat_='naut'):
    a=np.linspace(0,2*math.pi*2.6,420); k=.185; R=s*np.exp(k*(a-a[-1])); c=np.stack([R*np.cos(a+2.2),0*a,R*np.sin(a+2.2)],-1); v,f,u=tube(c,R*.565,56,0,1,False); o=mesh('naut',v,f,g[mat_],u,loc); o.scale=(1,.82,1); o.rotation_euler=(0,0,rot); i=len(a)-1; e=c[-1]
    v2,f2,u2=tube(np.array([c[-1],c[-4]*.6+c[-1]*.4,c[-14]]),R[-1]*np.array([.555,.48,.06]),56,0,1,False); q=mesh('in',v2,[x[::-1] for x in f2],g['nacre'],u2,loc); q.scale=(1,.82,1); q.rotation_euler=(0,0,rot); return o
def oneof(build):
    old=set(C.scene.objects); build(); new=[o for o in C.scene.objects if o not in old]; bpy.ops.object.select_all(action='DESELECT'); C.view_layer.update()
    for o in new: o.select_set(True)
    C.view_layer.objects.active=new[0]; bpy.ops.object.convert(target='MESH'); bpy.ops.object.join(); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); return C.object
def dawnkit(g,seed): return [lambda:fan(g['gilt'],seed,.62),lambda:anem(g['blush'],seed,.38),lambda:oneof(lambda:clamshell(g,.30,mat_='shellp')),lambda:branch(g['cream'],seed,.55,.045),lambda:tubes(g['aqua'],seed,.42),lambda:oneof(lambda:nautilus(g,.17,(0,0,.17))),lambda:table(g['gilt'],seed,.36)]
def dawn_clam(g): r=rock(g['pale'],4,(2.3,1.1,.45),6,.7,loc=(0,0,-.12)); clamshell(g,1.5,0,.35,.42,.12); clamshell(g,.62,1.75,-.25,.22,-.5,.5,'shellp'); scatter(r,dawnkit(g,3),16,6)
def dawn_naut(g): r=rock(g['pale'],12,(2.6,1.1,.5),6,.75,loc=(.1,0,-.12)); nautilus(g,1.75,(-.15,.25,1.72),.12); nautilus(g,.62,(2.0,-.3,.72),-.5,'shellp'); scatter(r,dawnkit(g,5),18,4)
def dawn_reef(seed,sz):
    def f(g): o=rock(g['pale'],seed,sz,6,.75); p=rock(g['pale'],seed+9,(sz[0]*.6,sz[1]*.7,sz[2]*.5),6,.7,loc=(sz[0]*.85,-.2,-.1)); scatter(o,dawnkit(g,seed),int(17*sz[0]),seed); scatter(p,dawnkit(g,seed+2),int(8*sz[0]),seed+1)
    return f
def dawn_arch(g):
    archf('pale',A('cream','gilt','aqua','gilt','blush'))(g); clamshell(g,.75,-2.35,-.75,.05,.35,.6,'shellp'); nautilus(g,.62,(2.45,-.75,.6),.35); lib=dawnkit(g,7); lib=[lib[i]() for i in (0,1,3,4,6,1)]
    for o in lib: o.location=(0,500,0)
    R=random.Random(9)
    for k in range(26):
        t=math.pi*(.10+.80*(k+.5)/26); src=lib[k%len(lib)]; o=src.copy(); C.collection.objects.link(o); rr=.80+R.uniform(-.06,.04); o.location=(-math.cos(t)*(2.3+rr),R.uniform(-.45,.15),math.sin(t)*(2.5+rr)-.05); s_=R.uniform(.7,1.35); o.scale=(s_,s_,s_); o.rotation_euler=(R.uniform(-.1,.25),(t-math.pi/2)*.75,R.uniform(-.4,.4))
# ---------- after dark: one landmark for each night sea
def lathe(m,prof,n=96,k=80,loc=(0,0,0),rot=(0,0,0),wob=0,uv0=0,uv1=1):
    a=np.linspace(0,2*np.pi,n,endpoint=False); P=np.array(prof,float); q=np.linspace(0,len(P)-1,k); r=np.interp(q,range(len(P)),P[:,0]); z=np.interp(q,range(len(P)),P[:,1]); w=1+wob*(np.sin(a*3+1)+.6*np.sin(a*5))
    V=np.vstack([np.stack([r[i]*w*np.cos(a),r[i]*w*np.sin(a),a*0+z[i]+wob*.5*r[i]*np.sin(a*2)],-1) for i in range(k)]); U=np.vstack([np.stack([a/6.283,a*0+uv0+(uv1-uv0)*i/(k-1)],-1) for i in range(k)]); F=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(k-1) for j in range(n)]; o=mesh('lathe',V,F,m,U,loc); o.rotation_euler=rot; return o
def ball(m,r,loc,sc=(1,1,1)): bpy.ops.mesh.primitive_uv_sphere_add(segments=40,ring_count=24,radius=r,location=loc); o=C.object; o.scale=sc; o.data.materials.append(m); bpy.ops.object.shade_smooth(); return o
def glow(n,c0,c1,e,es): return mat(n,c0,c1,None,5,.35,emis=e,es=es,bump=.1,sss=.3)
def n_table(g):
    r=rock(g['rock'],8,(2.4,1.,.55),6,.75,loc=(0,0,-.12)); table(g['gvio'],4,2.1,(-.35,.2,.1),4); table(g['gcyan'],9,1.15,(1.75,-.2,.05),3); table(g['gcyan'],13,.8,(-2.0,-.35,.0),2); scatter(r,[lambda:anem(g['gcyan'],3,.36,90),lambda:branch(g['violet'],5,.55,.045),lambda:tubes(g['gvio'],6,.42),lambda:fan(g['teal'],4,.6)],16,4)
def n_lamp(g):
    R=random.Random(6); r=rock(g['rockk'],4,(2.1,1.,.45),6,.8,loc=(0,0,-.12)); lm=glow('lamp','#b8d84a','#f4ffc0','#c8ff5a',2.6)
    for k in range(9):
        x=-1.7+k*.43+R.uniform(-.08,.08); h=(1.6+2.6*math.sin(math.pi*(k+.9)/9.8))*R.uniform(.85,1.1); b=R.uniform(-.7,.7); t=np.linspace(0,1,40); pts=np.stack([x+b*t**2+.10*np.sin(t*9+k),.2*math.sin(k*2)+0*t,h*(t-.16*np.clip(t-.7,0,1)**2*8)],-1); v,f,u=tube(pts,.055*(1-.5*t)+.012,9); mesh('st',v,f,g['kelpS'],u); e=pts[-1]; s=R.uniform(.15,.27)
        ball(lm,s,(e[0],e[1],e[2]-s*.6),(1,1,1.25))
        for j in range(5): a=j*1.257; tt=np.linspace(0,1,10); q=np.stack([e[0]+s*1.12*np.sin(tt*2.5)*math.cos(a),e[1]+s*1.12*np.sin(tt*2.5)*math.sin(a),e[2]+s*.75-s*2.5*tt**1.2],-1); v,f,u=tube(q,.022*(1-.6*tt),6); mesh('cup',v,f,g['kelpL'],u)
    scatter(r,[lambda:blades(g['weed'],3,.9,44,.022,.2),lambda:blades(g['kelpL'],5,.6,20,.05,.18),lambda:anem(g['yellow'],3,.34)],15,5)
def n_cap(g):
    R=random.Random(3); r=rock(g['rose'],9,(2.4,1.,.5),6,.75,loc=(0,0,-.12)); under=glow('gill','#c04ad0','#ffc0ff','#d05aff',1.1)
    for x,y,h,s,t in((-.5,.25,2.9,1.45,.06),(1.25,.0,1.9,1.0,-.10),(-1.95,-.15,1.35,.75,.14),(2.35,-.3,.95,.5,-.2),(.35,-.5,.9,.5,.1)):
        lathe(g['cream'],[(s*.30,0),(s*.17,h*.25),(s*.13,h*.6),(s*.2,h*.95)],64,40,(x,y,0),(0,t,0)); ax=x+math.sin(t)*h; lathe(g['magenta'],[(s*.97,-.17*s),(s*1.01,-.13*s)]+[(s*1.02*math.cos(q*.0785),-.08*s+.52*s*math.sin(q*.0785)**.9) for q in range(20)]+[(.001,.44*s)],150,90,(ax,y,h),(.06,t,0),.028); lathe(under,[(s*.99,-.16*s),(s*.6,-.02*s),(s*.16,-.05*s)],150,30,(ax,y,h),(.06,t,0),.028)
        for k in range(15): a=k*2.399; q=R.uniform(.3,.85); ball(g['cream'],s*R.uniform(.035,.07),(ax+s*q*math.cos(a),y+s*q*math.sin(a),h+s*.43*(1-q**2.2)),(1,1,.5))
    scatter(r,[lambda:anem(g['gvio'],2,.36,90),lambda:tubes(g['amber'],2,.4),lambda:fan(g['magenta'],4,.6),lambda:brain(g['pink'],2,.2)],15,5)
def n_wreck(g):
    R=random.Random(4); wood=mat('wood','#2a1c14','#6e4c32','#8f6a48',5,.85,moss=('#2f6a5c','#7a8a4a'),bump=.6); L=3.6
    def prof(u,w):
        beam=1.05*(1-abs(u)**2.6)**.7+.02; keel=.0+.75*max(0,abs(u)-.55)**1.5; top=1.65+.75*u*u+(.35 if u<-.62 else 0); return np.array([u*L+(.35*w if u>0 else -.12*w)*abs(u)**3,-beam*math.sin(w*math.pi/2)**.75,keel+(top-keel)*(1-math.cos(w*math.pi/2))])
    def side(p,sd): return (p[0],p[1]*sd,p[2])
    parts=[]
    for sd in(1,-1):
        for k in range(13):
            w0=.10+k*.069; w1=w0+.062; a,b=-.985,.985
            if sd==1 and 5<=k<=9: b=-.02+.09*R.random() if k%2 else .06
            segs=[(a,b)]+([(.52+.1*R.random(),.985)] if sd==1 and 5<=k<=9 else [])
            for a,b in segs:
                us=np.linspace(a,b,60); V=[];n=len(us)
                for u in us: p0,p1=prof(u,w0),prof(u,w1); V+=[side(p0*[1,1.03,1],sd),side(p1*[1,1.03,1],sd),side(p1*[1,.95,1],sd),side(p0*[1,.95,1],sd)]
                F=[(4*i+j,4*i+(j+1)%4,4*i+4+(j+1)%4,4*i+4+j) for i in range(n-1) for j in range(4)]+[(0,1,2,3),(4*n-1,4*n-2,4*n-3,4*n-4)]; parts.append((np.array(V),F,np.array([(0,.5)]*len(V))))
        for k in range(17): u=-.9+k*.1125; v,f,q=tube([np.array(side(prof(u,w)*[1,.93,1],sd))+[0,0,.02] for w in np.linspace(.03,1.05,16)],.055,8); parts.append((v,f,q))
        v,f,q=tube([np.array(side(prof(u,1.0),sd))+[0,0,.03] for u in np.linspace(-.985,.985,50)],.075,8); parts.append((v,f,q))
    v,f,q=tube([prof(u,.02) for u in np.linspace(-.99,.99,60)],.11,8); parts.append((v,f,q)); e=prof(.985,1.0); v,f,q=tube([e+[-.25,0,-.15],e+[1.35,0,.62]],[.10,.05],10); parts.append((v,f,q))
    m1=np.array([[-.6,0,.3],[-.45,0,2.2],[-.22,.05,4.3]]); v,f,q=tube(m1,[.15,.13,.10],14); parts.append((v,f,q)); v,f,q=tube([[-1.7,-.12,3.35],[-.35,-.12,3.6],[.85,-.12,3.62]],[.05,.075,.05],10); parts.append((v,f,q)); v,f,q=tube([[1.35,0,.3],[1.5,0,1.9],[1.55,0,2.55]],[.13,.12,.10],14); parts.append((v,f,q))
    for a_,b_ in(((-.3,0,4.1),(3.3,0,2.4)),((-.3,0,4.1),(-3.2,.3,2.3)),((-.3,0,4.1),(-3.2,-.5,2.2))): t=np.linspace(0,1,24)[:,None]; w=np.array(a_)*(1-t)+np.array(b_)*t; w[:,2]-=.38*np.sin(np.pi*t[:,0]); v,f,q=tube(w,.018,6); parts.append((v,f,q))
    v,f,q=join(parts); o=mesh('ship',v,f,wood,q); o.rotation_euler=(math.radians(-13),math.radians(-5),math.radians(9)); lm=glow('oil','#ffb04a','#ffe8b0','#ffa83a',4.)
    for x,z in((-2.75,2.35),(-1.2,2.95),(.55,3.05)): ball(lm,.12,(x,-.45,z)); lathe(g['bronze'],[(.03,.20),(.13,.15),(.16,.11)],24,10,(x,-.45,z)); lathe(g['bronze'],[(.15,-.15),(.12,-.11)],24,6,(x,-.45,z))
    r=rock(g['stone'],7,(4.2,1.3,.42),6,.8,loc=(0,-.1,-.12)); scatter(r,[lambda:blades(g['weed'],2,.8,40,.022,.2),lambda:fan(g['violet'],3,.7),lambda:tubes(g['teal'],3,.42),lambda:anem(g['gold'],3,.34,80),lambda:branch(g['orange'],4,.5,.045)],22,7)
def n_berg(g):
    au=mat('aur','#1f9f8a','#7dffd8','#e8fff8',1.5,.08,emis='#2affb8',es=.8,bump=.05,sss=.4); r=rock(g['ice'],7,(2.7,1.1,.6),6,.8,loc=(0,0,-.1)); shards([g['icespire'],au,g['icespire']],5,3.9,10,.50,1.25,(-.3,.1,0),7); shards([au,g['icespire']],9,2.1,8,.30,1.0,(1.75,-.1,0)); shards([g['icespire'],au],14,1.6,7,.26,1.0,(-2.0,-.1,0)); scatter(r,[lambda:anem(g['mint'],3,.36),lambda:tubes(g['mint'],3,.42),lambda:fan(g['frost'],3,.6),lambda:one([au],2,h=.5,n=6,r=.07)],15,4)
def n_tusk(g):
    r=rock(g['basalt'],11,(3.1,1.2,.5),6,.85,loc=(0,0,-.12)); t=np.linspace(0,1,70)
    for x,h,l,rr,y in((-2.4,3.9,2.3,.40,.0),(2.4,3.7,-2.2,.38,.1),(-1.55,2.1,1.0,.24,-.4),(1.6,1.9,-.9,.22,-.4),(-3.0,1.4,.2,.18,-.3),(3.0,1.6,-.3,.18,-.3)):
        pts=np.stack([x-.55*np.sign(l)*np.sin(np.pi*t)*abs(l)*.4+l*t**2.2,y+0*t,h*np.sin(t*1.5)/math.sin(1.5)],-1); v,f,u=tube(pts,rr*(1-t**1.6)+.015,40); v=np.array([p*[1,1,1]+np.array(mn.noise_vector(Ve(p*2.4)))*.05*rr for p in v]); mesh('tusk',v,f,g['bone'],u)
        for k in range(3): i=int(6+k*9); lathe(g['bone'],[(rr*1.02,-.03),(rr*1.12,0),(rr*1.02,.03)],40,8,tuple(pts[i]),(0,math.atan2(pts[i+1][0]-pts[i][0],pts[i+1][2]-pts[i][2]),0))
    scatter(r,[lambda:anem(g['gcyan'],3,.44,90),lambda:tubes(g['gcyan'],5,.45),lambda:branch(g['gvio'],3,.7,.034,4,.6),lambda:brain(g['bone'],3,.2)],20,6)
def n_geode(g):
    ro=rock(g['geode'],6,(1.9,1.5,1.75),6,.30,loc=(0,.4,1.45)); bpy.ops.mesh.primitive_uv_sphere_add(segments=96,ring_count=64,radius=1,location=(.1,-.95,1.55)); cu=C.object; cu.scale=(1.38,1.35,1.22); b=ro.modifiers.new('b','BOOLEAN'); b.operation='DIFFERENCE'; b.object=cu; C.view_layer.objects.active=ro; C.view_layer.update(); bpy.ops.object.modifier_apply(modifier='b'); bpy.data.objects.remove(cu); R=random.Random(5); ms=[g['cpink'],g['cviolet'],g['cpink'],g['ccyan']]
    lib=[one([ms[i]],i+2,h=R.uniform(.55,.85),n=6,r=.10,spread=.45) for i in range(4)]
    for o in lib: o.location=(0,500,0)
    for k in range(74):
        z=1-2*(k+.5)/74; a=k*2.399; d=Ve((math.sqrt(1-z*z)*math.cos(a),math.sqrt(1-z*z)*math.sin(a),z))
        if d.y<.02: continue
        o=lib[k%4].copy(); C.collection.objects.link(o); o.location=(.1+d.x*1.34,-.95+d.y*1.30,1.55+d.z*1.18); o.rotation_mode='QUATERNION'; o.rotation_quaternion=(-d+Ve((0,-.5,0))).normalized().to_track_quat('Z','Y'); s=R.uniform(.55,1.15); o.scale=(s,s,s)
    r=rock(g['geode'],3,(2.7,1.1,.45),6,.85,loc=(0,0,-.1)); shards(ms,8,1.3,7,.17,.9,(2.05,-.35,0)); shards(ms[1:],12,.95,6,.14,.9,(-2.05,-.4,0)); scatter(r,[lambda:anem(g['gvio'],3,.34,80),lambda:one([g['cpink']],1,h=.45,n=6,r=.06)],14,5)
def n_steps(g):
    R=random.Random(8); ms=[g['basalt'],g['basalt'],g['lava']]; s=.36; parts={}
    for i in range(-9,10):
        for j in range(-2,3):
            x=i*s*1.52; y=j*s*1.75+(s*.875 if i%2 else 0); h=.35+2.9*math.exp(-((x+.9)/1.15)**2)+1.7*math.exp(-((x-1.75)/.8)**2)+.45*mn.noise(Ve((x*1.7,y*1.7,3)))+R.uniform(-.22,.22)+j*.12
            if h<.12: continue
            a=np.arange(6)*math.pi/3; rr=s*.97; V=[(x+rr*math.cos(t),y+rr*math.sin(t),z) for z in(-.3,h) for t in a]+[(x,y,h+R.uniform(-.03,.05))]; F=[(q,(q+1)%6,6+(q+1)%6,6+q) for q in range(6)]+[(6+q,6+(q+1)%6,12) for q in range(6)]; o=mesh('col',V,F,ms[2] if (i*7+j*3)%5==0 else ms[0]); o.data.polygons.foreach_set('use_smooth',[False]*12); bv=o.modifiers.new('b','BEVEL'); bv.width=.03; bv.segments=2
    r=rock(g['basalt'],3,(3.4,1.3,.4),6,.85,loc=(0,-.25,-.1)); scatter(r,[lambda:tubes(g['red'],3,.5,16),lambda:anem(g['gold'],3,.34,80),lambda:branch(g['amber'],3,.5,.04)],18,6)
def star(m,s,loc,rot,seed=0):
    R=random.Random(seed); parts=[]; dots=[]
    for k in range(5):
        a=k*1.2566+.3; t=np.linspace(0,1,24); c=R.uniform(-.35,.35); pts=np.stack([s*t*np.cos(a+c*t*t),s*t*np.sin(a+c*t*t),.05*s*np.sin(t*3)],-1); v,f,u=tube(pts,s*(.24*(1-t)**.8+.045),20,0,1); v[:,2]*=.62; parts.append((v,f,u)); dots+=[(pts[i],.24*(1-t[i])**.8+.045) for i in range(1,23,3)]
    v,f,u=join(parts); o=mesh('star',v,f,m,u,loc); o.rotation_euler=rot; return o,dots
def n_star(g):
    r=rock(g['pale'],6,(2.5,1.1,.9),6,.7,loc=(0,0,.05)); lm=glow('stl','#ffd98a','#fff6d8','#ffd070',2.2); C.view_layer.update()
    for x,y,z,s,rx,ry,m,sd in((-.35,-.55,1.75,1.25,1.15,.12,'blush',2),(1.85,-.75,.75,.72,1.0,-.35,'gilt',5),(-2.05,-.75,.6,.6,1.05,.4,'magenta',7)):
        o,d=star(g[m],s,(x,y,z),(rx,ry,0),sd); C.view_layer.update()
        for p,w in d: q=o.matrix_world@Ve((p[0],p[1],p[2]+s*w*.6)); ball(lm,s*.042,tuple(q))
    rock(g['pale'],15,(1.15,.7,1.5),6,.6,loc=(-.35,.45,1.0)); scatter(r,dawnkit(g,4),20,5)
def shards(ms,seed=0,h=1.,n=9,r=.12,spread=.5,loc=(0,0,0),sides=6):
    R=random.Random(seed)
    for k in range(n):
        q=k/max(1,n-1); L=h*(1-.62*q)*R.uniform(.8,1.1); rr=r*(1-.45*q)*R.uniform(.8,1.2); a=k*2.399; d=spread*q**.7*.55; lean=Ve((math.cos(a)*spread*q*1.1,math.sin(a)*spread*q*.7,1)).normalized(); V=[]; ph=R.random()*6
        for z,w in((-.15,.8),(.0,.92),(.55,1.08),(.80,.98)): V+=[(rr*w*math.cos(ph+j*6.283/sides),rr*w*math.sin(ph+j*6.283/sides),z*L+(.05*L*R.uniform(-1,1) if z>.7 else 0)) for j in range(sides)]
        V.append((rr*.15,0,L)); F=[(i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j) for i in range(3) for j in range(sides)]+[(3*sides+j,3*sides+(j+1)%sides,4*sides) for j in range(sides)]
        o=mesh('shard',V,F,ms[k%len(ms)],None,(loc[0]+math.cos(a)*d,loc[1]+math.sin(a)*d*.7,loc[2])); o.data.polygons.foreach_set('use_smooth',[False]*len(o.data.polygons)); o.rotation_mode='QUATERNION'; o.rotation_quaternion=lean.to_track_quat('Z','Y'); bv=o.modifiers.new('b','BEVEL'); bv.width=rr*.10; bv.segments=2
def one(ms,seed,**k):
    # joined shard cluster, so scatter() can copy it as a single object
    old=set(C.scene.objects); shards(ms,seed,**k); new=[o for o in C.scene.objects if o not in old]; bpy.ops.object.select_all(action='DESELECT'); C.view_layer.update()
    for o in new: o.select_set(True)
    C.view_layer.objects.active=new[0]; bpy.ops.object.convert(target='MESH'); bpy.ops.object.join(); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); return C.object
def icef(seed,sz):
    def f(g): o=rock(g['ice'],seed,sz,6,.8,1); scatter(o,[lambda:one([g['icespire']],seed,h=.8,n=7,r=.10),lambda:tubes(g['mint'],seed,.4),lambda:fan(g['frost'],seed,.6),lambda:one([g['icespire']],seed+4,h=.5,n=5,r=.08),lambda:anem(g['frost'],seed,.32)],int(11*sz[0]),seed)
    return f
def spires(g):
    r=rock(g['ice'],5,(2.3,1.,.5),6,.8,loc=(0,0,-.1)); shards([g['icespire']],3,3.4,8,.46,1.0,(-.1,0,0)); shards([g['icespire']],8,1.9,7,.30,.9,(1.5,-.1,0)); shards([g['icespire']],12,1.5,6,.26,.9,(-1.6,-.1,0)); scatter(r,[lambda:anem(g['frost'],3,.34),lambda:tubes(g['mint'],3,.4)],10,4)
def crystals(seed,big,sz=(1.9,1.,.5)):
    def f(g):
        ms=[g['cviolet'],g['ccyan'],g['cviolet'],g['cpink']]; r=rock(g['geode'],seed,sz,6,.85,loc=(0,0,-.05)); shards(ms,seed,big,9,.30*big/2.4,1.0,(0,0,.1)); shards(ms[1:],seed+3,big*.55,7,.2*big/2.4,.9,(sz[0]*.62,-.1,0)); shards(ms[2:],seed+6,big*.45,6,.18*big/2.4,.9,(-sz[0]*.62,-.1,0)); scatter(r,[lambda:one([g['ccyan']],seed,h=.45,n=6,r=.06),lambda:anem(g['gvio'],seed,.32,80),lambda:one([g['cpink']],seed+1,h=.4,n=5,r=.06)],int(8*sz[0]),seed)
    return f
def block(m,x,y,z,sx,sy,sz_,seed=0,rot=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z)); o=C.object; o.scale=(sx,sy,sz_); bpy.ops.object.transform_apply(location=False,scale=True); mo=o.modifiers.new('s','SUBSURF'); mo.subdivision_type='SIMPLE'; mo.levels=mo.render_levels=5; t=bpy.data.textures.new('t','CLOUDS'); t.noise_scale=.4; d=o.modifiers.new('d','DISPLACE'); d.texture=t; d.strength=.10; d.texture_coords='GLOBAL'; o.rotation_euler=(0,rot,0); o.data.materials.append(m); return o
def cityarch(g):
    # a gate of cut stone: two piers and a ring of wedge blocks
    R=random.Random(2)
    for sx in(-1,1):
        for i in range(6): block(g['stone'],sx*1.75+R.uniform(-.03,.03),0,.28+i*.52,1.0+(.14 if i in(0,5) else 0),.95,.49,i)
    for i in range(11):
        a=math.pi*(i+.5)/11; o=block(g['stone'],-math.cos(a)*1.72,0,3.15+math.sin(a)*1.72,.52,.95,.86,i); o.rotation_euler=(0,-(a-math.pi/2)*-1,0)
    for x in(-.62,0,.62): block(g['stone'],x,0,5.42,.6,.9,.42)
    block(g['stone'],-.3,0,5.82,.42,.7,.4)
    block(g['stone'],3.1,-.2,.2,.9,.7,.5,3,.25); block(g['stone'],-3.0,-.3,.15,.7,.6,.45,3,-.2)
    r=rock(g['stone'],5,(3.7,1.2,.35),6,.8,loc=(0,0,-.15)); scatter(r,[lambda:blades(g['weed'],2,.7,36,.022,.18),lambda:fan(g['violet'],2,.7),lambda:tubes(g['teal'],3,.4),lambda:branch(g['orange'],2,.45,.04)],18,8)
def jar(g,m,x,y,s,tilt=0,seed=0):
    p=[(.0,.0),(.16,.0),(.20,.05),(.34,.35),(.42,.62),(.40,.85),(.26,1.06),(.15,1.16),(.14,1.32),(.21,1.38),(.21,1.43),(.13,1.42),(.11,1.2)]; a=np.linspace(0,2*np.pi,64,endpoint=False); q=np.interp(np.linspace(0,12,60),range(13),[k[0] for k in p]); z=np.interp(np.linspace(0,12,60),range(13),[k[1] for k in p]); V=np.vstack([np.stack([q[i]*np.cos(a),q[i]*np.sin(a),a*0+z[i]],-1) for i in range(60)])*s; F=[(i*64+j,i*64+(j+1)%64,(i+1)*64+(j+1)%64,(i+1)*64+j) for i in range(59) for j in range(64)]; o=mesh('jar',V,F,m,None,(x,y,.08)); o.rotation_euler=(0,tilt,seed)
    for sd in(-1,1): t=np.linspace(0,1,14); pts=np.stack([sd*(.15+.27*np.sin(np.pi*t)**.8),0*t,1.30-.42*t],-1)*s; v,f,u=tube(pts,.032*s,8); h=mesh('h',v,f,m,u,(x,y,.08)); h.rotation_euler=(0,tilt,seed)
def jars(g):
    r=rock(g['stone'],9,(2.0,1.,.35),6,.8,loc=(0,0,-.12)); jar(g,g['clay'],-.75,0,1.15); jar(g,g['clay'],.25,.25,1.45,.06,.4); jar(g,g['clay'],.95,-.35,.95,1.35,.2); jar(g,g['bronze'],-1.5,-.2,.75,-.12); scatter(r,[lambda:blades(g['weed'],2,.5,30,.02,.15),lambda:anem(g['cream'],2,.3),lambda:tubes(g['teal'],3,.35)],11,3)
def tower(g):
    R=random.Random(6)
    for i in range(9):
        for k in range(3):
            if (i,k) in((3,1),(6,1),(8,2),(8,1),(7,2)): continue
            block(g['stone'],-.85+k*.85+R.uniform(-.02,.02),0,.3+i*.5,.82,1.1,.47,i)
    block(g['stone'],1.9,-.2,.25,.9,.8,.5,2,.18); block(g['stone'],2.5,.2,.2,.6,.7,.45,2,-.3); block(g['stone'],1.75,-.1,.72,.6,.6,.4,2,.4)
    r=rock(g['stone'],6,(2.9,1.2,.35),6,.8,loc=(.4,0,-.15)); scatter(r,[lambda:blades(g['weed'],2,.7,36,.022,.18),lambda:branch(g['violet'],2,.5,.04),lambda:tubes(g['yellow'],3,.4)],14,9)
def bigfan(g):
    r=rock(g['rose'],7,(1.7,.9,.4),6,.7,loc=(0,0,-.1)); fan(g['magenta'],4,3.1,(-.3,.1,.1)); fan(g['amber'],11,2.3,(.75,-.1,.1)); fan(g['magenta'],15,1.7,(-1.1,-.15,.1)); scatter(r,[lambda:anem(g['amber'],2,.34),lambda:tubes(g['cream'],2,.4),lambda:brain(g['pink'],2,.2)],10,5)
def go(name,build,px=900,pitch=7,lens='sun',spl=72):
    s=reset(spl,512,512,True); world((.10,.17,.24),.8); g=M(); build(g); C.view_layer.update()
    light('SUN',(0,0,5),(math.radians(24),math.radians(-20),0),4.2,(1,.97,.9)); light('SUN',(0,0,5),(math.radians(-50),math.radians(35),0),2.2,(.45,.85,1)); light('SUN',(0,0,5),(math.radians(80),0,math.radians(30)),.55,(.7,.85,1))
    c=cam((0,0,0),(math.radians(90-pitch),0,0),1); f=c.matrix_world.to_quaternion() if False else c.rotation_euler.to_quaternion(); rx=f@Ve((1,0,0)); uy=f@Ve((0,1,0)); bk=f@Ve((0,0,1)); a=[];b=[]
    for o in s.objects:
        if o.type!='MESH' or o.location.y>400: continue
        mw=o.matrix_world; n=len(o.data.vertices); co=np.empty(n*3); o.data.vertices.foreach_get('co',co); co=co.reshape(-1,3)@np.array(mw.to_3x3()).T+np.array(mw.translation); 
        a+= [co@np.array(rx)]; b+=[co@np.array(uy)]
    a=np.concatenate(a);b=np.concatenate(b); z0=max(b.min(),-.25); w=a.max()-a.min(); h=b.max()-z0; pad=1.03; w*=pad;h*=pad; m=max(w,h); s.render.resolution_x=int(px*w/m)//4*4; s.render.resolution_y=int(px*h/m)//4*4; c.data.ortho_scale=m; c.location=rx*((a.max()+a.min())/2)+uy*((b.max()+z0)/2)+bk*60; c.data.clip_end=400
    render(f'{ED}/{name}.png'); json.dump(dict(w=round(w,3),h=round(h,3)),open(f'{ED}/{name}.json','w')); print('DONE',name,round(w,2),round(h,2),flush=True)
# ---------- recipes
def reef(seed,rk,sz,cols,n):
    def f(g):
        o=rock(g[rk],seed,sz,6,.7); p=rock(g[rk],seed+11,(sz[0]*.6,sz[1]*.7,sz[2]*.5),6,.7,loc=(sz[0]*.85,-.2,-.1)); k=[lambda:branch(g[cols[0]],seed,.75,.05),lambda:fan(g[cols[1]],seed,.8),lambda:table(g[cols[2]],seed,.42),lambda:tubes(g[cols[3]],seed,.5),lambda:brain(g[cols[4]],seed,.26),lambda:anem(g[cols[5]],seed,.40),lambda:branch(g[cols[2]],seed+3,.45,.055,3,.8)]
        scatter(o,k,n,seed); scatter(p,k[::-1],n//2,seed+1)
    return f
def columns(g):
    R=random.Random(4)
    def colm(x,y,h,r=.34,tilt=0,broken=True,lie=False):
        a=np.linspace(0,2*np.pi,96,endpoint=False); fl=1-.05*np.abs(np.cos(a*10))**.5; V=[];z=np.linspace(0,h,26)
        for i,q in enumerate(z): jag=(np.array([mn.noise(Ve((math.cos(t)*2+x,math.sin(t)*2,1.3)))*.35 for t in a]) if (i>=24 and broken) else 0); rr=r*(1-.12*q/max(h,1)); V.append(np.stack([rr*fl*np.cos(a),rr*fl*np.sin(a),q+jag+a*0],-1))
        V.append(np.stack([a*0,a*0,a*0+h-.05],-1)); n=96; F=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(26) for j in range(n)]; o=mesh('col',np.vstack(V),F,g['marble'],loc=(x,y,0)); o.rotation_euler=(0,math.radians(90) if lie else tilt,.4 if lie else 0)
        if not lie:
            for (s,zz,hh) in((r*1.45,-.02,.16),(r*1.25,.14,.12)): bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=s,depth=hh,location=(x,y,zz+hh/2)); C.object.data.materials.append(g['marble'])
        return o
    def cap(x,y,z):
        for (s,zz,hh) in((.40,0,.12),(.52,.12,.14)): bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z+zz)); C.object.scale=(s*2,s*2,hh); C.object.data.materials.append(g['marble'])
    colm(-1.9,0,3.7,broken=False); cap(-1.9,0,3.75); colm(-.2,.2,3.7,broken=False); cap(-.2,.2,3.75); colm(1.5,0,2.1); colm(2.9,.3,1.1,tilt=.12)
    bpy.ops.mesh.primitive_cube_add(size=1,location=(-1.05,.1,4.2)); o=C.object; o.scale=(3.3,1,.45); C.view_layer.objects.active=o; bpy.ops.object.transform_apply(scale=True); mo=o.modifiers.new('s','SUBSURF'); mo.subdivision_type='SIMPLE'; mo.levels=mo.render_levels=6; o.data.materials.append(g['marble']); t=bpy.data.textures.new('t','CLOUDS'); t.noise_scale=.35; d=o.modifiers.new('d','DISPLACE'); d.texture=t; d.strength=.12
    colm(1.0,-1.0,1.9,lie=True).location=(.4,-1.,.3)
    r=rock(g['rockk'],5,(3.6,1.2,.45),6,.8,loc=(.3,0,-.15)); scatter(r,[lambda:blades(g['weed'],2,.7,36,.022,.18),lambda:branch(g['orange'],2,.5,.04),lambda:fan(g['violet'],2,.7),lambda:tubes(g['yellow'],3,.4)],16,8)
def ribs(g):
    for i in range(9):
        x=-2.6+i*.65; s=math.sin(math.pi*(i+1.2)/10.5)**.8*1.9
        for sd in(-1,1): t=np.linspace(0,1,24); an=-.25+t*2.35; pts=np.stack([x+(.55 if sd<0 else .25)*s*np.sin(t*2.6)-.35*t+.06*np.sin(i*7)*t,sd*s*.62*np.sin(an),.35+s*(.55-.55*np.cos(an+.35))*1.25],-1)[::-1]; v,f,u=tube(pts,.115*(.35+.9*np.sin(np.pi*np.linspace(.12,.9,24)))*min(1,s),10); mesh('rib',v,f,g['bone'],u)
    for i in range(20): bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3,radius=.17,location=(-3.3+i*.40,0,.45+2.05*math.sin(math.pi*min(1,(i+2)/21))**.8*.98)); o=C.object; o.scale=(1.25,1.0,1.25); o.data.materials.append(g['bone']); bpy.ops.object.shade_smooth()
    sk=rock(g['bone'],9,(1.25,.6,.55),6,.35,loc=(-4.4,0,.55)); r=rock(g['basalt'],7,(4.6,1.3,.4),6,.8,loc=(-.6,0,-.15)); scatter(r,[lambda:anem(g['gcyan'],2,.42,90),lambda:tubes(g['gvio'],3,.4),lambda:branch(g['gcyan'],5,.5,.03)],14,5)
def archf(rk,cols):
    def f(g):
        t=np.linspace(-.12,1.12,60)*np.pi; pts=np.stack([-2.3*np.cos(t),0*t,2.5*np.sin(t)],-1); v,fc,u=tube(pts,.72,90,cap=False); 
        # refine rings
        v,fc,u=tube(np.stack([np.interp(np.linspace(0,59,260),np.arange(60),pts[:,k]) for k in range(3)],-1),.72+.22*np.abs(np.cos(np.linspace(-.12,1.12,260)*np.pi)),130,cap=False); out=[]
        for i,p in enumerate(v): c=np.array([p[0]*.0,0,0]); q=Ve(p); d=mn.hetero_terrain(q*.75+Ve((3,1,7)),1,2.1,6,.6)*.20+mn.ridged_multi_fractal(q*1.1,1,2.2,5,1,2)*.12-mn.voronoi(q*1.2)[0][0]*.35; k=i//130; th=(np.linspace(-.12,1.12,260)*np.pi)[k]; ce=np.array([-2.3*math.cos(th),0,2.5*math.sin(th)]); out.append(ce+(p-ce)*(1+d*.75))
        o=mesh('arch',out,[x[::-1] for x in fc],g[rk]); o.data.update(); k=[lambda:branch(g[cols[0]],1,.6,.045),lambda:fan(g[cols[1]],2,.75),lambda:tubes(g[cols[2]],3,.45),lambda:table(g[cols[3]],4,.4),lambda:anem(g[cols[4]],4,.4)]; scatter(o,k,34,3,.45)
    return f
def vent(g):
    R=random.Random(3)
    for (x,h,r) in((0,2.9,.55),(.9,1.8,.42),(-.85,1.3,.4)):
        n=110; rings=120; a=np.linspace(0,2*np.pi,n,endpoint=False); V=[]
        for i in range(rings): z=i/(rings-1); rr=r*(1-.62*z**.7)*(1+.10*math.sin(z*30+x*9)); q=np.array([1+.42*mn.hetero_terrain(Ve((math.cos(t)*1.3+x*3,math.sin(t)*1.3,z*h*1.6)),1,2.1,5,.6)*.7 for t in a]); V.append(np.stack([x+rr*q*np.cos(a)+.12*math.sin(z*4+x),rr*q*np.sin(a),0*a+z*h],-1))
        F=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(rings-1) for j in range(n)]; mesh('v',np.vstack(V),F,g['lava']); bpy.ops.mesh.primitive_uv_sphere_add(radius=r*.33,location=(x+.12*math.sin(4+x),0,h-.05)); C.object.data.materials.append(mat('hot','#ff8a2a','#ffd060',emis='#ff6a10',es=7))
    rk=rock(g['lava'],3,(1.9,1,.5),6,.8,loc=(0,0,-.1)); scatter(rk,[lambda:tubes(g['red'],3,.55,16),lambda:anem(g['gold'],3,.3,70)],12,4)
def abyss(seed,sz):
    def f(g): o=rock(g['basalt'],seed,sz,6,.9); scatter(o,[lambda:anem(g['gcyan'],seed,.42,90),lambda:branch(g['gvio'],seed,.7,.032,4,.6),lambda:tubes(g['gcyan'],seed,.42),lambda:fan(g['gvio'],seed,.7)],int(15*sz[0]),seed)
    return f
def krock(seed,sz):
    def f(g): o=rock(g['rockk'],seed,sz,6,.75); scatter(o,[lambda:blades(g['weed'],seed,.8,40,.02,.16),lambda:branch(g['orange'],seed,.5,.04),lambda:tubes(g['yellow'],seed,.4),lambda:anem(g['cream'],seed,.36),lambda:blades(g['kelpL'],seed,.6,20,.05,.15)],int(14*sz[0]),seed)
    return f
def kelpf(seed):
    def f(g): kelp(g['kelpS'],g['kelpL'],g['bulb'],seed,6.); kelp(g['kelpS'],g['kelpL'],g['bulb'],seed+5,4.6,(.45,.3,0)); kelp(g['kelpS'],g['kelpL'],g['bulb'],seed+8,3.4,(-.4,-.2,0))
    return f
def seabed(kind):
    """tileable strip, width 12, seen at a low angle"""
    def f(g):
        W=12.; nx,ny=720,200; R=random.Random(5); sand=dict(reef=('#b89a6a','#ead9ae','#fff3d0'),kelp=('#4a4a2c','#8c875a','#b0a878'),abyss=('#121a2a','#2c3b58','#40547a'),vent=('#1a1214','#443234','#5c4442'),ice=('#6aa8d0','#cfeaf6','#ffffff'),city=('#5a6a5c','#a8ab8c','#cfcba4'),dusk=('#b8644a','#f0a878','#ffd8a8'),crystal=('#17122c','#35294f','#4d3c74'),dawn=('#d9a56c','#fbe0b0','#fff6de'))[kind]; m=mat('sand',*sand,3,.95,bump=.5,**(dict(emis='#ff4a0c',es=4,crack=.8) if kind=='vent' else {})); 
        xs=np.linspace(-W,2*W,nx*3//2); ys=np.linspace(-2.2,5,ny); V=[]; am=dict(reef=.35,kelp=.6,abyss=.8,vent=.9,ice=.55,city=.3,dusk=.4,crystal=.85,dawn=.35)[kind]
        for y in ys:
            for x in xs: a=2*math.pi*x/W; p=Ve((math.cos(a)*1.9,math.sin(a)*1.9,y*.55)); h=mn.fractal(p*.9,1,2,6)*am*(.35+.25*(y+2.2)); rip=.028*math.sin((y*7+2.2*mn.noise(p*1.4)*3)) if kind in('reef','kelp','city','dusk','ice','dawn') else .05*mn.ridged_multi_fractal(p*2.5,1,2,4,1,2); V.append((x,y,h+rip+max(0,y)*.16))
        n=len(xs); F=[(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i) for j in range(ny-1) for i in range(n-1)]; o=mesh('sand',V,F,m); V=np.array(V).reshape(ny,n,3)
        rk=dict(reef='rockw',kelp='rockk',abyss='basalt',vent='lava',ice='ice',city='stone',dusk='rose',crystal='geode',dawn='pale')[kind]; lib=[rock(g[rk],i,(.3,.25,.2),4,.8) for i in range(4)]; big=dict(reef=lambda:[branch(g['pink'],1,.6,.04),brain(g['cream'],2,.25),table(g['teal'],3,.35),anem(g['yellow'],3,.35),fan(g['violet'],5,.6),tubes(g['orange'],6,.4)],kelp=lambda:[blades(g['weed'],1,.8,45,.02,.2),blades(g['kelpL'],2,.6,20,.05,.2),tubes(g['yellow'],4,.35),anem(g['cream'],6,.3)],abyss=lambda:[anem(g['gcyan'],1,.4,90),branch(g['gvio'],3,.55,.03),tubes(g['gcyan'],5,.35)],vent=lambda:[tubes(g['red'],1,.5,18),anem(g['gold'],2,.3,70)],ice=lambda:[one([g['icespire']],1,h=.6,n=6,r=.09),anem(g['frost'],2,.3),tubes(g['mint'],3,.35),fan(g['frost'],4,.5)],city=lambda:[block(g['stone'],0,0,.1,.5,.4,.25),blades(g['weed'],1,.6,40,.02,.2),tubes(g['teal'],4,.35),anem(g['cream'],6,.3),branch(g['orange'],2,.45,.04)],dusk=lambda:[fan(g['magenta'],5,.7),branch(g['amber'],1,.6,.045),anem(g['magenta'],3,.35),table(g['cream'],3,.35),tubes(g['orange'],6,.4),brain(g['pink'],2,.22)],crystal=lambda:[one([g['cviolet']],1,h=.55,n=6,r=.07),one([g['ccyan']],2,h=.45,n=5,r=.06),anem(g['gvio'],3,.32,80),one([g['cpink']],4,h=.4,n=5,r=.06)],dawn=lambda:[f() for f in dawnkit(g,3)])[kind]()
        for q in list(C.scene.objects):
            if q is not o: q.location=(0,500,0)
        for k in range(230):
            x=R.uniform(0,W); y=R.uniform(-1.9,4.5); src=R.choice(lib) if k<150 else R.choice(big); s=R.uniform(.15,1.2)**1.4 if k<150 else R.uniform(.5,1.25); rz=R.random()*6; 
            for d in(-W,0,W):
                i=int(np.argmin(abs(xs-(x+d)))); j=int(np.argmin(abs(ys-y))); c=src.copy(); C.collection.objects.link(c); c.location=(x+d,y,V[j,i,2]-.02); c.scale=(s,s,s); c.rotation_euler=(0,0,rz)
    return f
def strip(kind):
    s=reset(72,2048,640,True); world((.10,.17,.24),.8); g=M(); seabed(kind)(g); light('SUN',(0,0,5),(math.radians(24),math.radians(-20),0),3.6,(1,.97,.9)); light('SUN',(0,0,5),(math.radians(-55),math.radians(30),0),1.8,(.45,.85,1)); c=cam((6,-40,40*math.tan(math.radians(14))+1.0),(math.radians(76),0,0),12); c.data.clip_end=300; render(f'{ED}/bed_{kind}.png'); json.dump(dict(w=12.,h=3.75),open(f'{ED}/bed_{kind}.json','w')); print('DONE bed',kind,flush=True)
A=lambda *c:c
REC=dict(
 n_table=(n_table,1100), n_lamp=(n_lamp,1200), n_cap=(n_cap,1100), n_wreck=(n_wreck,1400), n_berg=(n_berg,1200), n_tusk=(n_tusk,1200), n_geode=(n_geode,1200), n_steps=(n_steps,1100), n_star=(n_star,1100),
 ice_a=(icef(2,(1.7,1,1.2)),1000), ice_b=(icef(6,(2.3,1,.75)),1000), ice_spire=(spires,1000), ice_arch=(archf('ice',A('frost','frost','mint','frost','frost')),1100),
 city_arch=(cityarch,1200), city_tower=(tower,1100), city_jars=(jars,1000), dusk_a=(reef(3,'rose',(1.6,1.,1.2),A('amber','magenta','cream','orange','pink','magenta'),30),1100), dusk_b=(reef(9,'rose',(2.2,1.,.8),A('magenta','amber','orange','cream','pink','amber'),34),1100), dusk_fan=(bigfan,1100),
 crystal_a=(crystals(3,2.4),1100), crystal_b=(crystals(8,1.4,(2.3,1.,.6)),1000), crystal_arch=(lambda g:(archf('geode',A('gvio','gvio','gcyan','gvio','gcyan'))(g),shards([g['cviolet'],g['ccyan']],4,1.3,7,.18,.9,(-2.4,-.5,0)),shards([g['cpink'],g['ccyan']],9,1.0,7,.15,.9,(2.4,-.5,0))),1100),
 reef_a=(reef(1,'rock',(1.7,1.,1.15),A('pink','violet','teal','orange','cream','yellow'),30),1100), reef_b=(reef(4,'rockw',(1.3,.9,1.7),A('orange','pink','cream','violet','teal','red'),30),1100), reef_c=(reef(8,'rock',(2.3,1.,.8),A('yellow','red','pink','teal','orange','violet'),36),1100), reef_arch=(archf('rockw',A('pink','violet','orange','teal','yellow')),1200),
 dawn_arch=(dawn_arch,1200), dawn_clam=(dawn_clam,1100), dawn_naut=(dawn_naut,1100), dawn_a=(dawn_reef(5,(1.6,1.,1.25)),1100), dawn_b=(dawn_reef(14,(2.2,1.,.75)),1100), dawn_bush=(lambda g:(branch(g['blush'],7,1.05,.05,5),tubes(g['aqua'],4,.5,8,(.5,-.2,-.05)),anem(g['gilt'],3,.36,110,(-.45,-.2,0))),700),
 ruin=(columns,1200), krock_a=(krock(2,(1.5,1,1.3)),1000), krock_b=(krock(6,(2.1,1,.8)),1000), kelp_a=(kelpf(1),1500), kelp_b=(kelpf(21),1500),
 abyss_a=(abyss(3,(1.5,1,1.6)),1000), abyss_b=(abyss(7,(2.2,1,.8)),1000), ribs=(ribs,1300), vent=(vent,1100), lava_a=(lambda g:rock(g['lava'],6,(1.8,1,1.2),6,.9),900), lava_arch=(archf('lava',A('red','red','gold','red','gold')),1100),
 coral_branch=(lambda g:branch(g['pink'],7,1.1,.06,5),700), coral_fan=(lambda g:fan(g['violet'],9,1.3),700), coral_table=(lambda g:table(g['teal'],2,.8),700), sponge=(lambda g:tubes(g['orange'],7,.9,11),700), anemone=(lambda g:anem(g['yellow'],3,.6,190),600), grass=(lambda g:blades(g['weed'],4,1.3,70,.03,.35),700), glowpoly=(lambda g:(anem(g['gcyan'],3,.6,110),branch(g['gvio'],5,1.,.035,4,.6,loc=(.35,.2,0))),700))
a=sys.argv[sys.argv.index('--')+1:]
for k in a:
    if k.startswith('bed_'): strip(k[4:])
    else: go(k,REC[k][0],REC[k][1])
