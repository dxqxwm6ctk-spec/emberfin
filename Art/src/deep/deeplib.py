"""Shared Blender toolkit for The Deep. Every asset is one script run that leaves:
  Art/deep/<group>/<name>.blend       editable source
  Art/preview/deep/<name>.png         look-dev render
  Assets/Lumivore/Art/Deep/<name>.bytes + _c.png (colour, A glow) + _n.png (tangent normal XY, B gloss)
Axes while modelling: +x nose, +y lateral, +z up.
Point attributes read by the game's shader:
  K  lower jaw, paired-fin flap, flutter, stiff
  M  arm distance 0..1, arm angle 0..1, arm kind (0 body, .5 arm, 1 feeding tentacle), web
  B  along, around, part, spare   (materials only)"""
import bpy, bmesh, numpy as np, os, math, sys
from mathutils import Vector
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.abspath(HERE+'/../../..')
SRC=ROOT+'/Art/deep/'; PRE=ROOT+'/Art/preview/deep/'; OUT=ROOT+'/Assets/Lumivore/Art/Deep/'
TAU=2*np.pi
def ss(a,b,x): x=np.clip((np.asarray(x,float)-a)/(b-a),0,1); return x*x*(3-2*x)
def curve(p):
    """Monotone cubic through (x,y) points."""
    p=np.array(p,float); x,y=p[:,0],p[:,1]; h=np.diff(x); d=np.diff(y)/h; m=np.zeros(len(x)); m[0],m[-1]=d[0],d[-1]
    for i in range(1,len(x)-1):
        if d[i-1]*d[i]>0: w1,w2=2*h[i]+h[i-1],h[i]+2*h[i-1]; m[i]=(w1+w2)/(w1/d[i-1]+w2/d[i])
    def f(q):
        q=np.clip(np.asarray(q,float),x[0],x[-1]); i=np.clip(np.searchsorted(x,q,side='right')-1,0,len(h)-1); t=(q-x[i])/h[i]
        return y[i]*(2*t**3-3*t**2+1)+h[i]*m[i]*(t**3-2*t**2+t)+y[i+1]*(-2*t**3+3*t**2)+h[i]*m[i+1]*(t**3-t**2)
    return f
def noise3(p,scale=1,seed=0,oct=4):
    """Value noise on points (n,3), about -1..1."""
    p=np.asarray(p,float)*scale; out=np.zeros(p.shape[:-1]); a=1.;tot=0
    def hsh(i): 
        n=(i[...,0]*73856093)^(i[...,1]*19349663)^(i[...,2]*83492791)^(seed*2654435); n=(n^(n>>13))*1274126177; return ((n^(n>>16))&0xffff)/32767.5-1
    for o in range(oct):
        q=p*2**o+o*17.3; i=np.floor(q).astype(np.int64); f=q-i; f=f*f*f*(f*(f*6-15)+10); v=0
        for c in range(8):
            d=np.array([c&1,c>>1&1,c>>2&1]); w=np.prod(np.where(d,f,1-f),-1); v=v+w*hsh(i+d)
        out+=a*v; tot+=a; a*=.5
    return out/tot

# ---------------------------------------------------------------- scene
def reset(samples=64,rx=1400,ry=800):
    bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.render.engine='CYCLES'; p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='OPTIX'; p.get_devices()
    for d in p.devices: d.use=d.type=='OPTIX'
    s.cycles.device='GPU'; s.cycles.samples=samples; s.cycles.use_denoising=True; s.render.resolution_x=rx; s.render.resolution_y=ry; s.render.image_settings.file_format='PNG'; s.view_settings.view_transform='AgX'
    try: s.view_settings.look='AgX - Medium High Contrast'
    except Exception: pass
    return s

# ---------------------------------------------------------------- geometry
def mesh(name,V,F,mat=None,K=None,M=None,B=None,smooth=True):
    V=np.asarray(V,float).reshape(-1,3); me=bpy.data.meshes.new(name); me.from_pydata(V.tolist(),[],[list(map(int,f)) for f in F]); n=len(V)
    for nm,a in(('K',K),('M',M),('B',B)):
        c=np.zeros((n,4),np.float32)
        if a is not None: a=np.asarray(a,float).reshape(n,-1); c[:,:a.shape[1]]=a
        me.color_attributes.new(nm,'FLOAT_COLOR','POINT').data.foreach_set('color',c.ravel())
    me.polygons.foreach_set('use_smooth',[smooth]*len(me.polygons)); o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o)
    if mat: me.materials.append(mat)
    return o
def grid(name,P,mat=None,K=None,M=None,B=None,close=False,caps=False):
    """P (rows, cols, 3). close wraps the columns; caps fill the end rings."""
    a,b=P.shape[:2]; i=np.arange(a*b).reshape(a,b); j=np.concatenate([i,i[:,:1]],1) if close else i
    F=np.stack([j[:-1,:-1],j[:-1,1:],j[1:,1:],j[1:,:-1]],-1).reshape(-1,4).tolist()
    if caps: F+=[list(i[0][::-1]),list(i[-1])]
    w=lambda x:None if x is None else np.broadcast_to(np.asarray(x,float),(a,b,np.shape(x)[-1])).reshape(a*b,-1)
    return mesh(name,P.reshape(-1,3),F,mat,w(K),w(M),w(B))
def frames(C):
    """Rotation-minimising frames along a polyline."""
    C=np.asarray(C,float); T=np.gradient(C,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True)+1e-9; n=np.cross(T[0],[0,0,1.]); n=n if np.linalg.norm(n)>.1 else np.cross(T[0],[0,1.,0]); n/=np.linalg.norm(n); N=[n]
    for t in T[1:]: n=N[-1]-t*np.dot(N[-1],t); N.append(n/np.linalg.norm(n))
    N=np.array(N); return T,N,np.cross(T,N)
def tube(name,C,r,sides=8,mat=None,K=None,M=None,part=0,flat=1.,caps=True):
    C=np.asarray(C,float); n=len(C); r=np.broadcast_to(np.asarray(r,float),n); T,N,Bn=frames(C); a=np.arange(sides)/sides*TAU
    P=C[:,None]+r[:,None,None]*(np.cos(a)[None,:,None]*N[:,None]*flat+np.sin(a)[None,:,None]*Bn[:,None]); g=np.linspace(0,1,n)
    ex=lambda q:None if q is None else np.repeat(np.asarray(q,float).reshape(n,1,-1),sides,1)
    B=np.zeros((n,sides,4)); B[...,0]=g[:,None]; B[...,1]=a/TAU; B[...,2]=part; return grid(name,P,mat,ex(K),ex(M),B,True,caps)
def loft(name,t,x,top,bot,wid,mid,sides=28,pw=1.,mat=None,K=None,part=0):
    """Body of rings: top and bottom heights, half width, centre line. pw<1 squares the section."""
    a=np.arange(sides)/sides*TAU; pw=np.broadcast_to(pw,len(t))[:,None]; c,s=np.cos(a)[None],np.sin(a)[None]; y=np.sign(c)*np.abs(c)**pw*np.asarray(wid)[:,None]; q=np.sign(s)*np.abs(s)**pw; z=np.asarray(mid)[:,None]+np.where(q>0,q*np.asarray(top)[:,None],q*np.asarray(bot)[:,None])
    P=np.stack([np.broadcast_to(np.asarray(x)[:,None],y.shape),y,z],-1); B=np.zeros(P.shape[:2]+(4,)); B[...,0]=np.asarray(t)[:,None]; B[...,1]=s*.5+.5; B[...,2]=part; return grid(name,P,mat,K,None,B,True,True)
def ball(name,c,r,axis=(0,1,0),mat=None,part=0,K=None,seg=24,rings=14,cut=1.,squash=1.,M=None):
    """Sphere around an axis; B.x is the polar angle 0..1, which eye materials read."""
    ax=np.array(axis,float); ax/=np.linalg.norm(ax); u=np.cross(ax,[0,0,1.]); u=u if np.linalg.norm(u)>.1 else np.array([1.,0,0]); u/=np.linalg.norm(u); v=np.cross(ax,u); th=np.linspace(.02,np.pi*cut-.02,rings); a=np.arange(seg)/seg*TAU
    P=np.array(c)+r*(np.cos(th)[:,None,None]*ax*squash+np.sin(th)[:,None,None]*(np.cos(a)[None,:,None]*u+np.sin(a)[None,:,None]*v)); B=np.zeros(P.shape[:2]+(4,)); B[...,0]=(th/np.pi)[:,None]; B[...,1]=a/TAU; B[...,2]=part
    e=lambda q:None if q is None else np.broadcast_to(np.array(list(q)+[0]*(4-len(q)),float),P.shape[:2]+(4,)); return grid(name,P[::-1],mat,e(K),e(M),B[::-1],True,True)
def sheet(name,base,tip,mat=None,nv=8,thick=.006,flutter=1.,flap=0.,rays=0,part=2,curl=None,M=None):
    """Fin between two polylines, with real thickness and ray relief."""
    base,tip=np.asarray(base,float),np.asarray(tip,float); n=len(base); g=np.linspace(0,1,nv); P=base[None]*(1-g[:,None,None])+tip[None]*g[:,None,None]
    if curl is not None: P=P+np.asarray(curl,float)*(np.sin(g*np.pi*.5)**2*g)[:,None,None]
    d1=np.gradient(P,axis=1); d0=np.gradient(P,axis=0); N=np.cross(d1,d0); N/=np.linalg.norm(N,axis=-1,keepdims=True)+1e-9; u=np.linspace(0,1,n); th=thick*(1-.85*g[:,None])*np.ones((nv,n))*np.sin(np.pi*np.clip(u*.96+.02,0,1))**.35
    if rays: th=th*(1+.6*np.cos(u*rays*TAU))
    A,Bk=P+N*th[...,None],P-N*th[...,None]; V=np.concatenate([A.reshape(-1,3),Bk.reshape(-1,3)]); i=np.arange(nv*n).reshape(nv,n); j=i+nv*n; F=np.stack([i[:-1,:-1],i[:-1,1:],i[1:,1:],i[1:,:-1]],-1).reshape(-1,4).tolist()+np.stack([j[:-1,:-1],j[1:,:-1],j[1:,1:],j[:-1,1:]],-1).reshape(-1,4).tolist()
    e=np.concatenate([i[0,:],i[1:,-1],i[-1,-2::-1],i[-2:0:-1,0]]); F+=[[e[k],e[(k+1)%len(e)]][::-1]+[e[(k+1)%len(e)]+nv*n,e[k]+nv*n][::-1] for k in range(len(e))]
    K=np.zeros((nv,n,4)); K[...,1]=flap*g[:,None]; K[...,2]=(g[:,None]**1.4)*flutter; B=np.zeros((nv,n,4)); B[...,0]=u; B[...,1]=g[:,None]; B[...,2]=part; d=lambda q:np.concatenate([q.reshape(-1,4)]*2)
    return mesh(name,V,F,mat,d(K),None if M is None else d(np.broadcast_to(np.asarray(M,float),(nv,n,4)).copy()),d(B))
def smooth(o,levels=1):
    m=o.modifiers.new('Smooth','SUBSURF'); m.levels=m.render_levels=levels; apply(o); return o
def apply(o):
    bpy.context.view_layer.objects.active=o
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
def points(o): v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); return v.reshape(-1,3).astype(float)
def move(o,f): v=f(points(o)); o.data.vertices.foreach_set('co',np.asarray(v,np.float32).ravel()); o.data.update(); return o
def attr(o,n): a=o.data.color_attributes[n]; c=np.empty(len(a.data)*4,np.float32); a.data.foreach_get('color',c); return c.reshape(-1,4)
def setattr_(o,n,c): o.data.color_attributes[n].data.foreach_set('color',np.asarray(c,np.float32).ravel())
def join(objs,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.join(); o=bpy.context.object; o.name=o.data.name=name; return o

# ---------------------------------------------------------------- materials: write shading as plain arithmetic
class S:
    def __init__(s,t,k): s.t=t;s.k=k
    def _m(s,op,o=None,r=False,c=None):
        n=s.t.nodes.new('ShaderNodeMath'); n.operation=op; a,b=(o,s) if r else (s,o)
        for i,x in enumerate((a,b,c)):
            if x is None: continue
            if isinstance(x,S): s.t.links.new(x.k,n.inputs[i])
            else: n.inputs[i].default_value=float(x)
        return S(s.t,n.outputs[0])
    def __add__(s,o): return s._m('ADD',o)
    __radd__=__add__
    def __mul__(s,o): return s._m('MULTIPLY',o)
    __rmul__=__mul__
    def __sub__(s,o): return s._m('SUBTRACT',o)
    def __rsub__(s,o): return s._m('SUBTRACT',o,True)
    def __truediv__(s,o): return s._m('DIVIDE',o)
    def __pow__(s,o): return s._m('POWER',o)
    def max(s,o): return s._m('MAXIMUM',o)
    def min(s,o): return s._m('MINIMUM',o)
    def sin(s): return s._m('SINE')
    def frac(s): return s._m('FRACT')
    def abs(s): return s._m('ABSOLUTE')
    def step(s,a,b):
        n=s.t.nodes.new('ShaderNodeMapRange'); n.interpolation_type='SMOOTHSTEP'; s.t.links.new(s.k,n.inputs[0])
        if a>b: n.inputs[1].default_value=b;n.inputs[2].default_value=a;n.inputs[3].default_value=1;n.inputs[4].default_value=0
        else: n.inputs[1].default_value=a;n.inputs[2].default_value=b
        return S(s.t,n.outputs[0])
def lin(h): h=h.lstrip('#'); c=[int(h[i:i+2],16)/255 for i in(0,2,4)]; return tuple(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in c)
class Mat:
    """m=Mat('skin'); m.col=m.mix('#401010','#c06050',m.noise(4)); m.bump=...; m.done()"""
    def __init__(s,name):
        s.m=bpy.data.materials.new(name); s.m.use_nodes=True; s.t=s.m.node_tree; s.p=next(n for n in s.t.nodes if n.type=='BSDF_PRINCIPLED'); c=s.t.nodes.new('ShaderNodeTexCoord'); s.obj=c.outputs['Object']; sp=s.t.nodes.new('ShaderNodeSeparateXYZ'); s.t.links.new(s.obj,sp.inputs[0]); s.x,s.y,s.z=[S(s.t,o) for o in sp.outputs]
        a=s.t.nodes.new('ShaderNodeAttribute'); a.attribute_name='B'; q=s.t.nodes.new('ShaderNodeSeparateColor'); s.t.links.new(a.outputs['Color'],q.inputs[0]); s.u,s.v,s.part=[S(s.t,o) for o in q.outputs[:3]]; s.col=None;s.rough=.5;s.bump=None;s.depth=.02;s.glow=None;s.sss=.1
    def vec(s,x,y,z):
        n=s.t.nodes.new('ShaderNodeCombineXYZ')
        for i,q in enumerate((x,y,z)):
            if isinstance(q,S): s.t.links.new(q.k,n.inputs[i])
            else: n.inputs[i].default_value=q
        return n.outputs[0]
    def noise(s,scale,detail=4,rough=.55,vec=None,warp=0): n=s.t.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=scale;n.inputs['Detail'].default_value=detail;n.inputs['Roughness'].default_value=rough;n.inputs['Distortion'].default_value=warp; s.t.links.new(vec or s.obj,n.inputs['Vector']); return S(s.t,n.outputs[0])
    def cells(s,scale,feature='F1',vec=None,rand=1): n=s.t.nodes.new('ShaderNodeTexVoronoi'); n.feature=feature;n.inputs['Scale'].default_value=scale;n.inputs['Randomness'].default_value=rand; s.t.links.new(vec or s.obj,n.inputs['Vector']); return S(s.t,n.outputs['Distance'])
    def mix(s,a,b,f):
        n=s.t.nodes.new('ShaderNodeMix'); n.data_type='RGBA'; n.clamp_factor=True
        for i,q in((6,a),(7,b)):
            if isinstance(q,S): s.t.links.new(q.k,n.inputs[i])
            else: n.inputs[i].default_value=(*lin(q),1)
        if isinstance(f,S): s.t.links.new(f.k,n.inputs[0])
        else: n.inputs[0].default_value=f
        return S(s.t,n.outputs[2])
    def done(s):
        p=s.p; L=s.t.links
        if isinstance(s.col,S): L.new(s.col.k,p.inputs['Base Color'])
        else: p.inputs['Base Color'].default_value=(*lin(s.col),1)
        if isinstance(s.rough,S): L.new(s.rough.k,p.inputs['Roughness'])
        else: p.inputs['Roughness'].default_value=s.rough
        if s.bump: b=s.t.nodes.new('ShaderNodeBump'); b.inputs['Distance'].default_value=s.depth; b.inputs['Strength'].default_value=1; L.new(s.bump.k,b.inputs['Height']); L.new(b.outputs[0],p.inputs['Normal'])
        if s.glow is not None:
            if isinstance(s.glow,S): L.new(s.glow.k,p.inputs['Emission Strength'])
            else: p.inputs['Emission Strength'].default_value=s.glow
            L.new(s.col.k,p.inputs['Emission Color']) if isinstance(s.col,S) else setattr(p.inputs['Emission Color'],'default_value',(*lin(s.col),1))
        return s.m
def eye(name,iris0,iris1,pupil=.17,iris=.34,white='#0a0c10',glow=.0,slit=False):
    m=Mat(name); a=m.u; fib=m.noise(9,3,vec=m.vec(m.v*14,a*2,0)); c=m.mix(iris1,iris0,a.step(pupil,iris)*.8+(fib-.5)*.7); c=m.mix(c,'#020204',a.step(pupil+.012,pupil-.008)); m.col=m.mix(c,white,a.step(iris-.01,iris+.02)); m.rough=.06; m.glow=(a.step(pupil,pupil+.03)*a.step(iris,iris-.05))*glow; return m.done()

# ---------------------------------------------------------------- bake, save, export, photograph
def look_at(loc,to): return (Vector(to)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
def light(loc,to,e,c,size): l=bpy.data.lights.new('l','AREA'); l.energy=e;l.color=c;l.size=size; o=bpy.data.objects.new('l',l); o.location=loc;o.rotation_euler=look_at(loc,to); bpy.context.collection.objects.link(o)
def bake(o,name,size=1024,samples=24,hi=None):
    s=bpy.context.scene; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; s.render.bake.margin=8; s.render.bake.use_selected_to_active=False; got={}
    s.cycles.use_denoising=False
    for kind in('col','rough','normal','emit','ao'):
        im=bpy.data.images.new(name+'_'+kind,size,size,float_buffer=True,is_data=True); im.colorspace_settings.name='Non-Color'
        for m in o.data.materials:
            n=m.node_tree.nodes.get('BakeTo') or m.node_tree.nodes.new('ShaderNodeTexImage'); n.name='BakeTo'; n.image=im; m.node_tree.nodes.active=n; n.select=True
        s.cycles.samples=64 if kind=='ao' else 4 if kind!='normal' else 8
        if kind=='col': bpy.ops.object.bake(type='DIFFUSE',pass_filter={'COLOR'})
        elif kind=='normal' and hi: hi.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.bake(type='NORMAL',use_selected_to_active=True,cage_extrusion=.06,max_ray_distance=.14); hi.select_set(False)
        else: bpy.ops.object.bake(type=dict(rough='ROUGHNESS',normal='NORMAL',emit='EMIT',ao='AO')[kind])
        a=np.empty(size*size*4,np.float32); im.pixels.foreach_get(a); got[kind]=a.reshape(size,size,4)[...,:3].copy(); bpy.data.images.remove(im)
    for m in o.data.materials: m.node_tree.nodes.remove(m.node_tree.nodes['BakeTo'])
    s.cycles.use_denoising=True
    # emission is colour*strength; keep only the strength
    c=got['col']; strength=np.clip(got['emit'].max(-1)/np.maximum(c.max(-1),.02),0,1); shade=got['ao'][...,:1]; c=c*(.35+.65*shade)
    srgb=np.where(c<=.0031308,c*12.92,1.055*np.clip(c,0,1)**(1/2.4)-.055); os.makedirs(OUT,exist_ok=True)
    def put(path,rgba): im=bpy.data.images.new('w',size,size,alpha=True); im.alpha_mode='CHANNEL_PACKED'; im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(np.clip(rgba,0,1).astype(np.float32).ravel()); im.filepath_raw=path; im.file_format='PNG'; im.save(); bpy.data.images.remove(im)
    put(OUT+name+'_c.png',np.dstack([srgb,strength])); put(OUT+name+'_n.png',np.dstack([got['normal'][...,:2],1-got['rough'][...,:1],np.ones((size,size,1))]))
def unwrap(o,angle=62,margin=.004):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UV'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(angle),island_margin=margin,area_weight=.4,correct_aspect=True,scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
def triangulate(o): m=o.modifiers.new('Tri','TRIANGULATE'); m.keep_custom_normals=True if hasattr(m,'keep_custom_normals') else False; apply(o)
def export(o,name,hinge=(0,0),origin=(0,0,0)):
    """int nV,nF; float2 hinge; V N UV K T M; faces. Swaps to the game's y-up space."""
    me=o.data; me.calc_loop_triangles(); nl=len(me.loops); uvs=bool(me.uv_layers)
    if uvs: me.calc_tangents(uvmap=me.uv_layers[0].name)
    vi=np.empty(nl,np.int32); me.loops.foreach_get('vertex_index',vi); N=np.empty(nl*3,np.float32); me.corner_normals.foreach_get('vector',N); N=N.reshape(-1,3); T=np.zeros((nl,4),np.float32); UV=np.zeros((nl,2),np.float32)
    if uvs: t=np.empty(nl*3,np.float32); me.loops.foreach_get('tangent',t); b=np.empty(nl,np.float32); me.loops.foreach_get('bitangent_sign',b); T[:,:3]=t.reshape(-1,3); T[:,3]=b; u=np.empty(nl*2,np.float32); me.uv_layers[0].data.foreach_get('uv',u); UV=u.reshape(-1,2)
    co=(points(o)-np.array(origin)).astype(np.float32); key=np.concatenate([vi[:,None].astype(np.float32),np.round(N*50),np.round(UV*8192),np.round(T*8)],1); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.ravel()
    v=vi[first]; tri=np.empty(len(me.loop_triangles)*3,np.int32); me.loop_triangles.foreach_get('loops',tri); F=inv[tri].reshape(-1,3); sw=[0,2,1]; t=T[first].copy(); t[:,:3]=t[:,sw]; t[:,3]*=-1
    os.makedirs(OUT,exist_ok=True)
    with open(OUT+name+'.bytes','wb') as f:
        np.array([len(v),len(F)],np.int32).tofile(f); np.array(hinge,np.float32).tofile(f)
        for a in(co[v][:,sw],N[first][:,sw],UV[first],attr(o,'K')[v],t,attr(o,'M')[v]): np.ascontiguousarray(a,dtype=np.float32).tofile(f)
        F[:,::-1].astype(np.int32).tofile(f)
    print(f'EXPORT {name}: {len(v)} verts, {len(F)} tris',flush=True)
def photo(o,name,views=((-.5,-1,.25),(.75,-.7,.1)),glow=3.,lens=70):
    """Two views, lit like the game: dark water, one key, one cool rim."""
    s=bpy.context.scene; b=np.array([o.matrix_world@Vector(c) for c in o.bound_box]); c=b.mean(0); r=np.linalg.norm(b.max(0)-b.min(0))*.5; w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.012,.03,.05,1); L=lambda d,e,k,z:light(tuple(c+np.array(d)*r*2.4),tuple(c),e*r*r,k,z*r)
    L((-.6,-1.2,1.3),110,(1,.93,.82),1.2); L((.4,1.3,.9),130,(.25,.75,1),1.5); L((.9,-.6,-1),14,(.3,.5,.9),2); cd=bpy.data.cameras.new('c'); cd.lens=lens; cd.clip_end=1e4; co=bpy.data.objects.new('c',cd); bpy.context.collection.objects.link(co); s.camera=co; os.makedirs(PRE,exist_ok=True); fs=[]
    for i,v in enumerate(views): v=np.array(v,float); v/=np.linalg.norm(v); rt=np.cross(v,[0,0,1.]); rt/=np.linalg.norm(rt); up=np.cross(rt,v); q=b-c; p=c+v*(max(np.abs(q@rt).max(),np.abs(q@up).max()*1.75)*lens/18*1.12+np.abs(q@v).max()*.6); co.location=p; co.rotation_euler=look_at(p,c); s.render.filepath=f'{PRE}{name}_{i}.png'; bpy.ops.render.render(write_still=True)
def finish(objs,name,group,tex=1024,hinge=(0,0),views=None,angle=62,hi=None):
    o=join(objs,name) if len(objs)>1 else objs[0]; o.name=name; triangulate(o); unwrap(o,angle); bake(o,name,tex,hi=hi); (bpy.data.objects.remove(hi) if hi else None); export(o,name,hinge); os.makedirs(SRC+group,exist_ok=True); photo(o,name,**({'views':views} if views else {})); bpy.context.preferences.filepaths.save_version=0; bpy.ops.wm.save_as_mainfile(filepath=f'{SRC}{group}/{name}.blend',compress=True)
def run(table):
    """blender -b --factory-startup -P file.py -- name name ..."""
    names=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else list(table)
    for n in names: reset(48); table[n]()
