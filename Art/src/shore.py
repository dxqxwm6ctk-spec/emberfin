"""The shore above the waterline: a palm bay with wet sand, rocks and hills, backlit by a low sun, plus a far mountain range.
  blender -b -P Art/src/shore.py [-- quick]
Sunlight and skylight are rendered apart (shore_sun, shore_sky) so the game can light one bay as noon, dusk or moonlight.
shore_far packs the mountains: R sunlight, G skylight. Every strip repeats sideways without a seam."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import noise as mn, Vector as Ve, Matrix
import random
QUICK='quick' in sys.argv; W=36.; IH=6.75; TILT=math.radians(10); tau=2*math.pi; rng=random.Random(12); TEX=os.path.join(HERE,'..','..','Assets','Lumivore','Art','Tex'); PRE=os.path.join(HERE,'..','preview'); os.makedirs(PRE,exist_ok=True)
s=reset(48 if QUICK else 220,2048 if QUICK else 4096,384 if QUICK else 768,True); s.view_settings.view_transform='Standard'; s.view_settings.look='None'; s.cycles.max_bounces=6; s.cycles.transparent_max_bounces=8
def pn(x,y,f,seed=0): a=tau*x/W; r=W/tau*f; return mn.noise(Ve((math.cos(a)*r+seed,math.sin(a)*r,y*f)))   # noise that closes on itself every W
def fbm(x,y,f,seed=0,o=5): return sum(pn(x,y,f*2**i,seed+i*7)*.5**i for i in range(o))
def ridge(x,y,f,seed=0,o=6): return sum((1-abs(pn(x,y,f*2**i,seed+i*5))*2)*.5**i for i in range(o))/2
def st(a,b,x): x=min(1,max(0,(x-a)/(b-a))); return x*x*(3-2*x)
def nodes(n): m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; return m,t.nodes,t.links,t.nodes['Principled BSDF']
def noisy(n,c0,c1,scale,rough=.8,bump=.3,trans=0,bs=None):
    m,N,L,b=nodes(n); tc=N.new('ShaderNodeTexCoord'); t=N.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value=scale; t.inputs['Detail'].default_value=8; L.new(tc.outputs['Object'],t.inputs['Vector']); r=N.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.36; e[1].position=.66; e[0].color=(*c0,1); e[1].color=(*c1,1); L.new(t.outputs[0],r.inputs[0]); L.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough
    if bump: u=N.new('ShaderNodeBump'); u.inputs['Strength'].default_value=bump; u.inputs['Distance'].default_value=.05; q=N.new('ShaderNodeTexNoise'); q.inputs['Scale'].default_value=bs or scale*4; q.inputs['Detail'].default_value=8; L.new(tc.outputs['Object'],q.inputs['Vector']); L.new(q.outputs[0],u.inputs['Height']); L.new(u.outputs[0],b.inputs['Normal'])
    if trans: d=N.new('ShaderNodeBsdfTranslucent'); d.inputs[0].default_value=(c1[0]*2.2,c1[1]*2.0,c1[2]*1.2,1); mx=N.new('ShaderNodeMixShader'); mx.inputs[0].default_value=trans; L.new(b.outputs[0],mx.inputs[1]); L.new(d.outputs[0],mx.inputs[2]); L.new(mx.outputs[0],N['Material Output'].inputs[0])
    return m
ROCK=noisy('rock',(.045,.042,.04),(.20,.17,.14),1.6,.7,.8,bs=5); BARK=noisy('bark',(.07,.045,.03),(.24,.17,.11),7,.85,.6); PALM=noisy('palm',(.025,.075,.015),(.08,.19,.03),3,.38,0,.42); BUSH=noisy('bush',(.015,.05,.012),(.06,.14,.025),2,.5,0,.35); DRY=noisy('dry',(.12,.11,.04),(.30,.27,.10),4,.7,0,.4); NUT=noisy('nut',(.08,.05,.02),(.2,.12,.04),5)
def ground_mat():
    m,N,L,b=nodes('ground'); at=N.new('ShaderNodeAttribute'); at.attribute_name='Col'; g=N.new('ShaderNodeNewGeometry'); L.new(at.outputs['Color'],b.inputs['Base Color']); r=N.new('ShaderNodeMapRange'); r.inputs[3].default_value=.9; r.inputs[4].default_value=.16; L.new(at.outputs['Alpha'],r.inputs[0]); L.new(r.outputs[0],b.inputs['Roughness'])
    q=N.new('ShaderNodeTexNoise'); q.inputs['Scale'].default_value=9; q.inputs['Detail'].default_value=9; L.new(g.outputs['Position'],q.inputs['Vector']); u=N.new('ShaderNodeBump'); u.inputs['Strength'].default_value=.45; u.inputs['Distance'].default_value=.06; L.new(q.outputs[0],u.inputs['Height']); L.new(u.outputs[0],b.inputs['Normal']); return m
# ---------- land
def edge(x): return 2.0+1.5*fbm(x,0,.16,3,3)
def head(x): return st(-.05,.55,.5*math.cos(tau*(x+10)/W)+.35*math.cos(tau*2*(x-12)/W)+.25*pn(x,0,.3,33))   # wooded headlands with open sky between them
def land(x,y):
    d=y-edge(x); z=.42*st(0,3.2,d)+.05*d if d>0 else d*.16
    return z+st(1.5,4,d)*.16*fbm(x,y,.5,20)+st(4.5,9,d)*(.12+1.15*head(x)*(1+.5*fbm(x,y,.2,40,3)))-st(9,12,d)*2.5+.02*fbm(x,y,2.2,60,2)*st(.5,2,d)
def ground():
    nx,ny=900,170; V=[];F=[];C=[]
    for j in range(ny):
        y=-.5+15*(j/(ny-1))**1.4
        for i in range(nx+1):
            x=-W*.75+W*1.5*i/nx; z=land(x,y); V.append((x,y,z)); wet=st(.16,.02,z); green=st(.0,.35,fbm(x,y,.6,80,4)+st(3.2,6.5,y-edge(x))*1.1-.55); n=.5+.5*fbm(x,y,1.3,90,3)
            c=[a*(1-n)+b*n for a,b in zip((.50,.35,.20),(.74,.57,.36))]; c=[v*(1-.58*wet) for v in c]; gr=[a*(1-n)+b*n for a,b in zip((.035,.07,.018),(.12,.17,.045))]; C.append([a*(1-green)+b*green for a,b in zip(c,gr)]+[wet])
    for j in range(ny-1):
        for i in range(nx): a=j*(nx+1)+i; F.append((a,a+1,a+nx+2,a+nx+1))
    me=bpy.data.meshes.new('ground'); me.from_pydata(V,[],F); me.polygons.foreach_set('use_smooth',[True]*len(F)); k=me.color_attributes.new('Col','FLOAT_COLOR','POINT'); k.data.foreach_set('color',np.array(C,np.float32).ravel()); me.materials.append(ground_mat()); s.collection.objects.link(bpy.data.objects.new('ground',me))
def data(n,V,F,m,smooth=True): me=bpy.data.meshes.new(n); me.from_pydata([tuple(v) for v in V],[],F); me.polygons.foreach_set('use_smooth',[smooth]*len(F)); me.materials.append(m); return me
def put(me,x,y,z,scale=1,rz=0,near=6):
    sc=scale if isinstance(scale,tuple) else (scale,)*3
    for k in(-1,0,1):
        if abs(x+k*W)<W/2+near: o=bpy.data.objects.new(me.name,me); o.location=(x+k*W,y,z); o.scale=sc; o.rotation_euler.z=rz; s.collection.objects.link(o)
# ---------- plants
def frond(top,az,L,up,droop,V,F,roll):
    d=Ve((math.cos(az),math.sin(az),0)); sd=Ve((-d.y,d.x,0)); m=34; P=lambda k:top+d*L*(k-.12*k*k)+Ve((0,0,L*(up*k-droop*k**2.1)))
    for i in range(m-1):  # rib
        a,b=P(i/(m-1)),P((i+1)/(m-1)); w=.016*(1-i/m)+.003; q=len(V); V+=[a+sd*w,a-sd*w,b-sd*w,b+sd*w]; F.append((q,q+1,q+2,q+3))
    for i in range(3,m):
        k=i/(m-1); p=P(k); t=(P(min(1,k+.02))-P(k-.02)).normalized(); l=L*.30*math.sin(math.pi*(k*.86+.12))**.6
        for g in(1,-1):
            h=rng.uniform(.8,1.1)*l; o=(sd*g*.82+t*.62+Ve((0,0,-.42+roll*g*.35))).normalized(); mid=p+o*h*.55; tip=p+o*h+Ve((0,0,-h*rng.uniform(.4,.75))); w=t*L*.0085; q=len(V); V+=[p-w,p+w,mid+w*1.1,mid-w*1.1,tip]; F+= [(q,q+1,q+2,q+3),(q+3,q+2,q+4)]
def palm(h,lean,seed):
    rng.seed(seed); V=[];F=[]; n=46; c=lambda k:Ve((lean*(k**1.9),lean*.2*k*k,h*k*(1-.03*abs(lean)*k)))
    for i in range(n+1):
        k=i/n; r=h*.021*(1.55-.95*k+.9*math.exp(-k*16))*(1.10 if i%2 else 1)
        for j in range(10): a=tau*j/10; V.append(c(k)+Ve((r*math.cos(a),r*math.sin(a),0)))
    for i in range(n):
        for j in range(10): a=i*10+j; b=i*10+(j+1)%10; F.append((a,b,b+10,a+10))
    trunk=data('trunk',V,F,BARK); V=[];F=[]; top=c(1); N=17
    for q in range(N): u=q/N; frond(top,q*2.39996+rng.uniform(-.2,.2),h*rng.uniform(.40,.50)*(1-.12*u),.95-1.05*u+rng.uniform(-.1,.1),.62+.45*u,V,F,rng.uniform(-1,1))
    crown=data('crown',V,F,PALM,False); V=[];F=[]
    for q in range(3): frond(top,rng.uniform(0,tau),h*.3,-.7,.75,V,F,0)
    dead=data('dead',V,F,DRY,False); return trunk,crown,dead,top
def clump(n,r,seed,flat=.7):
    rng.seed(seed); V=[];F=[]
    for _ in range(n):
        a=rng.uniform(0,tau); u=rng.uniform(0,1); q=rng.uniform(.55,1)**.5*(1+.28*mn.noise(Ve((math.cos(a)*1.7+seed,math.sin(a)*1.7,u*2)))); p=Ve((math.cos(a)*math.sqrt(1-u*u),math.sin(a)*math.sqrt(1-u*u),u*flat))*r*q; o=(p/r+Ve((rng.uniform(-.6,.6),rng.uniform(-.6,.6),rng.uniform(-.1,.7)))).normalized(); w=o.cross(Ve((rng.uniform(-1,1),rng.uniform(-1,1),1))).normalized(); l=r*rng.uniform(.10,.19); k=len(V); V+=[p,p+o*l*.5+w*l*.2,p+o*l,p+o*l*.5-w*l*.2]; F.append((k,k+1,k+2,k+3))
    return data('clump',V,F,BUSH,False)
def tuft(seed):
    rng.seed(seed); V=[];F=[]
    for _ in range(70): a=rng.uniform(0,tau); d=Ve((math.cos(a),math.sin(a),0)); b=d*rng.uniform(0,.07); h=rng.uniform(.18,.42); w=Ve((-d.y,d.x,0))*.006; k=len(V); V+=[b-w,b+w,b+d*h*.25+Ve((0,0,h*.7))+w*.7,b+d*h*.25+Ve((0,0,h*.7))-w*.7,b+d*h*.62+Ve((0,0,h*.88))]; F+=[(k,k+1,k+2,k+3),(k+3,k+2,k+4)]
    return data('tuft',V,F,DRY,False)
def rockmesh(seed):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=6,radius=1); o=bpy.context.object; me=o.data; sd=Ve((seed*9.1,seed*3.7,0))
    for v in me.vertices: n=v.co.copy(); v.co=n*(1+.42*mn.noise(n*1.1+sd)-.20*abs(mn.noise(n*2.3+sd))*2+.09*mn.noise(n*6+sd)+.03*mn.noise(n*15+sd)); v.co.z=v.co.z*.72+.05*math.sin(v.co.z*13+n.x*2)
    me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.materials.append(ROCK); bpy.data.objects.remove(o); return me
ground(); kinds=[palm(h,l,i) for i,(h,l) in enumerate(((4.3,1.5),(3.7,-1.1),(3.2,.7),(4.0,-1.9),(2.7,.35)))]
nut=data('nut',*(lambda b:(b[0],b[1]))(([Ve((math.sin(t)*math.cos(p),math.sin(t)*math.sin(p),math.cos(t)*1.15))*.055*1.2 for t in np.linspace(0,math.pi,8) for p in np.linspace(0,tau,11)[:-1]],[(i*10+j,i*10+(j+1)%10,(i+1)*10+(j+1)%10,(i+1)*10+j) for i in range(7) for j in range(10)])),NUT)
rng.seed(5)
for x,kd,sc,back in((-15.2,0,1,3.2),(-14.1,1,.9,3.9),(-12.9,4,.95,3.0),(-9.6,2,.9,6.4),(-5.4,2,1.05,4.6),(-4.3,4,.9,5.4),(1.2,3,1.0,3.3),(2.4,0,.93,3.6),(3.5,1,.82,3.4),(4.9,4,.85,5.2),(9.8,2,.8,7),(12.3,1,1,3.6),(13.0,4,1,4.6),(16.6,2,.95,5.2)):
    y=edge(x)+back; z=land(x,y)-.06; rz=rng.uniform(-.35,.35); T=kinds[kd]
    for me in T[:3]: put(me,x,y,z,sc,rz)
    top=Matrix.Rotation(rz,3,'Z')@(T[3]*sc)
    for q in range(5): a=q*1.3; put(nut,x+top.x+.10*math.cos(a),y+top.y+.10*math.sin(a),z+top.z-.10-.03*(q%2),sc)
cl=[clump(1500,1,i,f) for i,f in enumerate((.7,.85,.6,1.0))]; tf=[tuft(i) for i in range(4)]; rk=[rockmesh(i) for i in range(5)]; rng.seed(9)
for _ in range(330):
    x=rng.uniform(-W/2,W/2); d=rng.uniform(5.0,9.6)
    if rng.random()>.10+head(x): continue
    y=edge(x)+d; q=rng.uniform(.3,.62)*(.75+.7*head(x)); put(rng.choice(cl),x,y,land(x,y)-.12,(q*1.15,q,q*rng.uniform(.75,1.2)),rng.uniform(0,tau))
for _ in range(46): x=rng.gauss(rng.choice((-14,-5,2.6,12.6)),1.6); y=edge(x)+rng.uniform(3.2,5.4); q=rng.uniform(.22,.48); put(rng.choice(cl),x,y,land(x,y)-.04,q,rng.uniform(0,tau))
for _ in range(150): x=rng.uniform(-W/2,W/2); y=edge(x)+rng.uniform(2.6,6.5); put(rng.choice(tf),x,y,land(x,y)-.02,rng.uniform(.7,1.4),rng.uniform(0,tau))
for cx,n,big in((-8.3,7,.95),(7.2,9,1.15),(16.9,5,.7),(-1.6,3,.45)):
    for i in range(n): q=big*(1 if i==0 else rng.uniform(.18,.6)); x=cx+(0 if i==0 else rng.uniform(-1.9,1.9)*big); y=edge(x)+rng.uniform(-.5,.7)-(.0 if i else .1); put(rng.choice(rk),x,y,max(land(x,y),-.05)-.12*q,(q*rng.uniform(1,1.4),q,q*rng.uniform(.7,1.05)),rng.uniform(0,tau))
bpy.ops.mesh.primitive_plane_add(size=1,location=(0,-10,0)); sea=bpy.context.object; sea.scale=(W*2,40,1); sea.is_holdout=True
# ---------- light: a low sun behind the bay, then the open sky alone
sun=light('SUN',(0,0,9),(0,0,0),7.5,(1,1,1)); sun.data.angle=math.radians(1.6); sun.rotation_euler=Ve((.62,.60,.50)).to_track_quat('Z','Y').to_euler()
def shoot(name,key,rx=None):
    sun.hide_render=not key; bg=s.world.node_tree.nodes['Background']; bg.inputs[1].default_value=0 if key else 1.0; render(os.path.join(PRE if QUICK else TEX,name+'.png'))
world((1,1,1),1); v0=-.12; mid=v0+IH/2; ca,sa=math.cos(TILT),math.sin(TILT); up=Ve((0,sa,ca)); fw=Ve((0,ca,-sa)); cam(tuple(up*mid-fw*30),(math.pi/2-TILT,0,0),ortho=W); shoot('shore_sun',True); shoot('shore_sky',False)
# ---------- far range
for o in list(s.collection.objects):
    if o.type=='MESH': bpy.data.objects.remove(o)
def range_(y0,h,f,seed,c):
    nx,ny=700,90; V=[];F=[]
    for j in range(ny):
        k=j/(ny-1); y=y0+k*9
        for i in range(nx+1): x=-W*.75+W*1.5*i/nx; V.append((x,y,h*math.sin(k*math.pi*.5)**1.3*(.10+.95*max(0,ridge(x,y,f,seed)*.5+.42)**1.6)*(.30+.70*st(-.35,.35,fbm(x,0,.055,seed+3,2)))))
    for j in range(ny-1):
        for i in range(nx): a=j*(nx+1)+i; F.append((a,a+1,a+nx+2,a+nx+1))
    s.collection.objects.link(bpy.data.objects.new('range',data('range',V,F,c,True)))
range_(20,3.4,.10,5,noisy('hill',(.30,.30,.30),(.62,.62,.62),1.2,.95,.7,bs=3)); s.render.resolution_x=1024 if QUICK else 2048; s.render.resolution_y=s.render.resolution_x//8; c=s.camera; c.rotation_euler=(math.pi/2,0,0); c.location=(0,-20,W/16)
for k in(1,0): sun.hide_render=not k; s.world.node_tree.nodes['Background'].inputs[1].default_value=0 if k else 1; render(os.path.join(PRE,f'far{k}.png'))
def px(p): i=bpy.data.images.load(os.path.abspath(p),check_existing=False); i.colorspace_settings.name='Non-Color'; a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); return a.reshape(-1,4),i.size[:]
a,sz=px(os.path.join(PRE,'far1.png')); b,_=px(os.path.join(PRE,'far0.png')); r=np.stack([a[:,1],b[:,1],np.zeros(len(a)),a[:,3]],-1); im=bpy.data.images.new('far',*sz,alpha=True); im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(r.astype(np.float32).ravel()); im.filepath_raw=os.path.abspath(os.path.join(PRE if QUICK else TEX,'shore_far.png')); im.file_format='PNG'; im.save()
