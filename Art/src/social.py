# The social film "Follow the light", 21.5 s at 120 bpm, built from the game's own models.
# blender -b --factory-startup -P social.py -- SHOT ASPECT SAMPLES SCALE% [first last step]     ASPECT: v = 1080x1920, w = 1920x1080
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import Vector as Ve, Euler
AR=sys.argv[sys.argv.index('--')+1:]; SHOT,ASP,SPP,PCT=AR[0],AR[1],int(AR[2]),int(AR[3]); RNG=[int(x) for x in AR[4:7]]
R_=math.radians; OUT=os.path.join(HERE,'..','..','Build','social',f'{ASP}_{SHOT}'); os.makedirs(OUT,exist_ok=True); W_=ASP=='w'
s=reset(SPP,1920 if W_ else 1080,1080 if W_ else 1920); s.render.resolution_percentage=PCT; s.render.image_settings.file_format='JPEG'; s.render.image_settings.quality=96; s.render.use_persistent_data=True
s.cycles.max_bounces=5; s.cycles.transparent_max_bounces=24; s.cycles.caustics_reflective=False; s.cycles.caustics_refractive=False; s.cycles.sample_clamp_indirect=4
C=bpy.context; col=C.collection
sm=lambda a,b,x:(lambda k:k*k*(3-2*k))(min(max((x-a)/(b-a),0),1)); out=lambda a,b,x:1-(1-min(max((x-a)/(b-a),0),1))**3; inn=lambda a,b,x:min(max((x-a)/(b-a),0),1)**3; mix=lambda a,b,k:a+(b-a)*k
def lin(h): h=h.lstrip('#'); return tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in(0,2,4))
def aim(loc,to,e,c,z=1.5,kind='AREA'): o=light(kind,loc,(0,0,0),e,c,z); o.rotation_euler=(Ve(to)-Ve(loc)).to_track_quat('-Z','Y').to_euler(); return o
class Fog:
    def __init__(f,c,k): f.c=c; f.k=k
    def put(f,m,rev=1.):
        nt=m.node_tree; N=nt.nodes; L=nt.links; o=[n for n in N if n.type=='OUTPUT_MATERIAL'][0]; src=o.inputs[0].links[0].from_socket
        cd=N.new('ShaderNodeCameraData'); a=N.new('ShaderNodeMath'); a.operation='MULTIPLY'; a.inputs[1].default_value=-f.k; L.new(cd.outputs['View Distance'],a.inputs[0]); e=N.new('ShaderNodeMath'); e.operation='EXPONENT'; L.new(a.outputs[0],e.inputs[0])
        r=N.new('ShaderNodeValue'); r.outputs[0].default_value=rev; q=N.new('ShaderNodeMath'); q.operation='MULTIPLY'; L.new(e.outputs[0],q.inputs[0]); L.new(r.outputs[0],q.inputs[1])
        g=N.new('ShaderNodeEmission'); g.inputs[0].default_value=(*f.c,1); x=N.new('ShaderNodeMixShader'); L.new(q.outputs[0],x.inputs[0]); L.new(g.outputs[0],x.inputs[1]); L.new(src,x.inputs[2]); L.new(x.outputs[0],o.inputs[0]); return r.outputs[0],g
class Fish:
    def __init__(f,id,scale,fog=None,glow=2):
        f.id=id; f.o=fish(id,scale=scale,glow=glow); d=np.load(f'{FD}/{id}.npz'); f.V=d['V'].astype(np.float64); f.C=d['C']; f.h=d['h']; f.me=f.o.data; f.m=f.me.materials[0]; f.rev=fog.put(f.m)[0] if fog else None
        for v in(f.o,): v.visible_shadow=True
    def pose(f,loc,rot,jaw=0,ph=0,amp=.10,scale=None,roll=None):
        V=f.V.copy(); h=f.h
        if f.id=='angler': k=(V[:,0]>.60)&(V[:,2]>.42); V[k]=V[k].mean(0)
        for ch,q in((0,-1),(1,.35)):
            a=f.C[:,ch]*jaw*q*-1; x=V[:,0]-h[0]; z=V[:,2]-h[1]; ca,sa=np.cos(-a),np.sin(-a); V[:,0]=h[0]+x*ca-z*sa; V[:,2]=h[1]+x*sa+z*ca
        q=np.clip(.5-V[:,0],0,1.2); V[:,1]+=amp*np.sin(q*4.2-ph)*q**1.3; f.me.vertices.foreach_set('co',V.astype(np.float32).ravel()); f.me.update(); f.o.location=loc; f.o.rotation_euler=[R_(a) for a in rot]
        if scale: f.o.scale=(scale,)*3
def emis(name,c,e,grad=False,alpha=1):
    m=bpy.data.materials.new(name); m.use_nodes=True; N=m.node_tree.nodes; L=m.node_tree.links; N.remove(N['Principled BSDF']); o=N['Material Output']; g=N.new('ShaderNodeEmission'); g.inputs[0].default_value=(*c,1); g.inputs[1].default_value=e
    if not grad: L.new(g.outputs[0],o.inputs[0]); return m,g.inputs[1]
    tc=N.new('ShaderNodeTexCoord'); mp=N.new('ShaderNodeMapping'); mp.inputs[1].default_value=(-1,-1,0); mp.inputs[3].default_value=(2,2,1); L.new(tc.outputs['UV'],mp.inputs[0]); ln=N.new('ShaderNodeVectorMath'); ln.operation='LENGTH'; L.new(mp.outputs[0],ln.inputs[0])
    r=N.new('ShaderNodeMath'); r.operation='SUBTRACT'; r.inputs[0].default_value=1; r.use_clamp=True; L.new(ln.outputs['Value'],r.inputs[1]); p=N.new('ShaderNodeMath'); p.operation='POWER'; p.inputs[1].default_value=grad; L.new(r.outputs[0],p.inputs[0]); st=N.new('ShaderNodeMath'); st.operation='MULTIPLY'; st.inputs[1].default_value=e; L.new(p.outputs[0],st.inputs[0]); L.new(st.outputs[0],g.inputs[1])
    t=N.new('ShaderNodeBsdfTransparent'); ad=N.new('ShaderNodeAddShader'); L.new(g.outputs[0],ad.inputs[0]); L.new(t.outputs[0],ad.inputs[1]); L.new(ad.outputs[0],o.inputs[0]); return m,st.inputs[1]
def quad(m,w,h=None):
    h=h or w; me=bpy.data.meshes.new('q'); me.from_pydata([(-w/2,-h/2,0),(w/2,-h/2,0),(w/2,h/2,0),(-w/2,h/2,0)],[],[(0,1,2,3)]); u=me.uv_layers.new(); u.data.foreach_set('uv',[0,0,1,0,1,1,0,1]); me.materials.append(m); o=bpy.data.objects.new('q',me); col.objects.link(o); o.visible_shadow=False; o.visible_diffuse=False; o.visible_glossy=False; return o
class Lamp:                                      # the lure: a bulb, its halo and the light it casts
    def __init__(f,c=(.42,1,.86),r=.10,e=60):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=40,ring_count=20,radius=r); f.b=C.object; bpy.ops.object.shade_smooth(); m,f.be=emis('bulb',(.72,1,.93),5); f.b.data.materials.append(m); f.b.visible_shadow=False
        m,f.he=emis('halo',c,1.1,3.2); f.h=quad(m,r*22); m,f.h2e=emis('halo2',c,2.2,2.2); f.h2=quad(m,r*6); f.l=light('POINT',(0,0,0),(0,0,0),e,c); f.l.data.shadow_soft_size=r; f.e=e
    def at(f,p,k=1,cam=None):
        for o in(f.b,f.h,f.h2,f.l): o.location=p
        d=(cam.location-Ve(p)).normalized(); f.h.location=Ve(p)-d*.25; f.h2.location=Ve(p)-d*.18
        for o in(f.h,f.h2): o.rotation_euler=cam.rotation_euler
        f.be.default_value=5*min(k,1.2); f.he.default_value=1.1*k; f.h2e.default_value=2.2*k; f.l.data.energy=f.e*k
def ball():
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1); o=C.object; v=np.array([x.co for x in o.data.vertices]); f=[tuple(q.vertices) for q in o.data.polygons]; bpy.data.objects.remove(o); return v,f
def motes(n,box,seed,size=.009,e=.16,c=(.30,.75,.85)):
    r=np.random.default_rng(seed); ico,fc=ball(); P=np.stack([r.uniform(a,b,n) for a,b in box],1); S=size*r.lognormal(0,.5,n); V=(P[:,None]+ico[None]*S[:,None,None]).reshape(-1,3); F=[tuple(i+k*len(ico) for i in q) for k in range(n) for q in fc]
    me=bpy.data.meshes.new('mo'); me.from_pydata(V.tolist(),[],F); me.materials.append(emis('mote',c,e)[0]); o=bpy.data.objects.new('mo',me); col.objects.link(o); o.visible_shadow=False; o.visible_diffuse=False; return o
def look(c,loc,to,lens=None,roll=0):
    c.location=loc; q=(Ve(to)-Ve(loc)).to_track_quat('-Z','Y').to_euler(); c.rotation_euler=q
    if roll: c.rotation_euler.rotate_axis('Z',R_(roll))
    if lens: c.data.lens=lens*(WL if W_ else 1)
WL={'A':.60,'B':.56,'C':.80,'D':.92,'E':1.18,'F':.70,'G':.86}[SHOT]
def lure(f): v=f.V[(f.V[:,0]>.58)&(f.V[:,2]>.38)]; return Ve(v.mean(0))
DARK=(.0022,.0065,.016); NAVY=(.004,.018,.045)
def dark(k=.02): world(DARK,1); return Fog(DARK,k)
def go(frame,n,first=0):
    a,b,st=(RNG+[first,n,1][len(RNG):]) if RNG else (0,n,1)
    for f in range(a,min(b,n),st):
        p=os.path.join(OUT,f'{f:04d}.jpg')
        if os.path.exists(p) and PCT==100 and SPP>=32: continue
        frame(f/30); s.render.filepath=p; bpy.ops.render.render(write_still=True)
    print('SHOT DONE',SHOT)
def bob(t,a=.05): return a*math.sin(t*2.1)
# ---------- A: 0.0-4.0  a light in the dark, a small fish, and what is holding the light
if SHOT in('A','B','C'):
    fg=dark(.03); AS=8.4; an=Fish('angler',AS,fg,2.2); he=Fish('ember',1.3 if SHOT=='A' else 1.5,fg,1.2); lp=Lamp(r=.13,e=240); mo=motes(420,((-4,4),(-5,4),(-5,6)),2); c=cam((0,-9,0),(R_(90),0,0),lens=40)
    rim=[aim((-5.5,5,3.5),(0,1.5,-1),900,(.04,.55,1),2.5),aim((5.5,5,2.),(0,1.5,-1),700,(.42,.16,1),2.5)]; key=aim((.8,-5.5,3.4),(0,-2.6,0),0,(1,.95,.88),1.5); L=lure(an)
    def place(loc,rot,jaw,ph=0,amp=.05):
        an.pose(loc,rot,jaw,ph,amp); return Ve(loc)+Euler([R_(a) for a in rot]).to_matrix()@(L*AS)
    if SHOT=='A':
        def frame(t):
            rv=sm(1.75,3.0,t); jaw=.05+.80*sm(2.3,3.85,t)+.04*math.sin(t*9)*rv; tip=place((0,4.6-.5*sm(1.8,4,t),-2.05+bob(t,.04)),(0,0,-90),jaw); an.rev.default_value=rv
            p=Ve((tip.x+.10*math.sin(t*1.9),tip.y,tip.z+.05*math.sin(t*2.6))); k=1+.06*math.sin(t*11)+.03*math.sin(t*23); lp.at(p,k*(.62+.38*sm(.2,1.8,t)),c)
            up=out(.15,2.3,t); turn=sm(2.95,3.25,t); y=-1.9; x=mix(-1.5,-.02,up)+.10*math.sin(t*3.1)*(1-up); z=mix(-4.3,.30,up)+.06*math.sin(t*4)-.55*sm(3.3,4,t)
            he.pose((x,y,z),(0,mix(-48,-14,up)*(1-turn)+4*turn,mix(52,74,up)*(1-turn)-62*turn),.12+.10*math.sin(t*5)*(1-turn)+.55*sm(3.15,3.35,t),t*(15-5*turn),.17-.09*turn)
            for r,e in zip(rim,(900,700)): r.data.energy=e*rv
            key.data.energy=300*sm(.1,.7,t)+40*turn; mo.location=(0,0,t*.10); look(c,(0,-9.6+1.1*sm(0,4,t),.25),(0,0,.55+.0*t),40)
        go(frame,120)
    if SHOT=='B':     # from inside the mouth
        def frame(t):
            sh=inn(.42,.66,t); tip=place((0,4.1,-2.05),(0,0,-90),.95*(1-sh),0,0); lp.at(tip,1,c); an.rev.default_value=1; key.data.energy=170; key.location=(0,.6,1.2)
            he.pose((.04*math.sin(t*40),mix(-.75,-1.5,sm(0,.6,t)),-1.62+.03*math.sin(t*33)),(0,6,90+4*math.sin(t*30)),.95,t*34,.16); mo.location=(0,0,t*.1)
            for r in rim: r.data.energy=60
            look(c,(0,4.1-.36*AS,-2.05+.00*AS),(0,-4,-1.6),20,2*math.sin(t*20))
        go(frame,20)
    if SHOT=='C':     # clenched teeth, and somebody slips out
        def frame(t):
            tip=place((.05*math.sin(t*38)*math.exp(-t*7),4.4,-2.05+.03*math.sin(t*5)),(0,3*math.exp(-t*5),-90+7*sm(.85,1.35,t)),.0+.10*sm(.32,.5,t)*(1-sm(.62,.75,t)),t*4,.03); lp.at(tip,1+.15*math.sin(t*30)*math.exp(-t*3),c); an.rev.default_value=1
            q=sm(.30,.62,t); w=inn(.72,1.36,t); wig=math.sin(t*46)*(1-w)*.05; he.pose((mix(0,.34,q)+wig-mix(0,1.9,w),mix(.9,-1.05,q)-5.6*w,-1.50+.04*q+.5*w),(10*math.sin(t*30)*(1-w),-8*w,-90-22*q-20*w),.25+.3*q*(1-w),t*40,.17,.95)
            for r,e in zip(rim,(900,700)): r.data.energy=e
            key.data.energy=170; key.location=(.5,-4.5,1.2); mo.location=(0,0,t*.1); look(c,(0,-7.4+.3*sm(0,1.4,t),-1.2),(0,0,-1.35),42)
        go(frame,45)
# ---------- D: eight seas in eight beats: the same bite, a bigger fish each time
if SHOT=='D':
    SEAS=[('sprat',.50,1.15,'12a7cf','043f7c',['reef_arch','bed_reef','reef_a'],(1,.97,.9)),('moonfin',.55,1.35,'2f9e6e','053c37',['kelp_a','bed_kelp','kelp_b'],(1,1,.8)),('mackerel',.85,1.75,'e4798f','5a1b5a',['dusk_fan','bed_dusk','dusk_a'],(1,.8,.7)),('puffer',.95,2.2,'8fd0ea','2a6aa8',['ice_arch','bed_ice','ice_spire'],(.9,.97,1)),
          ('lionfish',1.3,2.7,'7a4fd0','1d0f4d',['crystal_arch','bed_crystal','crystal_a'],(.9,.85,1)),('grouper',1.9,3.3,'2a8a93','06343f',['city_arch','bed_city','city_tower'],(1,.97,.85)),('barracuda',2.6,4.0,'9a3560','2a0a2a',['lava_arch','bed_vent','lava_a'],(1,.7,.5)),('shark',3.1,5.5,'e8b98a','3a7f94',['dawn_arch','bed_dawn','dawn_a'],(1,.93,.8))]
    s.view_settings.view_transform='Standard'; s.view_settings.look='None'; world((.05,.12,.18),.5); c=cam((0,-11,0),(R_(90),0,0),lens=44); key=aim((1.5,-6.5,6),(0,0,0),520,(1,1,1),3); r1=aim((-5,4,3),(0,0,0),620,(.1,.7,1),2.5); r2=aim((5,4,2),(0,0,0),520,(.2,.8,1),2.5); fl=aim((0,-7,-5),(0,0,0),70,(.4,.7,1),3)
    he=Fish('ember',1,None,1.2); sets=[]
    def grad(a,b):
        m=bpy.data.materials.new('bg'); m.use_nodes=True; N=m.node_tree.nodes; L=m.node_tree.links; N.remove(N['Principled BSDF']); tc=N.new('ShaderNodeTexCoord'); x=N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'],x.inputs[0]); r=N.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.22; e[0].color=(*lin(b),1); e[1].position=.80; e[1].color=(*lin(a),1); L.new(x.outputs[1],r.inputs[0]); g=N.new('ShaderNodeEmission'); L.new(r.outputs[0],g.inputs[0]); L.new(g.outputs[0],N['Material Output'].inputs[0]); return m
    def spr(n,x,y,z,h,fogc,f):
        im=bpy.data.images.load(os.path.abspath(f'{HERE}/../out/env/{n}.png'),check_existing=True); m=bpy.data.materials.new(n); m.use_nodes=True; N=m.node_tree.nodes; L=m.node_tree.links; N.remove(N['Principled BSDF']); t=N.new('ShaderNodeTexImage'); t.image=im; mx=N.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.inputs[0].default_value=f; mx.inputs[7].default_value=(*fogc,1); L.new(t.outputs[0],mx.inputs[6]); g=N.new('ShaderNodeEmission'); g.inputs[1].default_value=1.0; L.new(mx.outputs[2],g.inputs[0]); tr=N.new('ShaderNodeBsdfTransparent'); q=N.new('ShaderNodeMixShader'); L.new(t.outputs[1],q.inputs[0]); L.new(tr.outputs[0],q.inputs[1]); L.new(g.outputs[0],q.inputs[2]); L.new(q.outputs[0],N['Material Output'].inputs[0])
        o=quad(m,h*im.size[0]/im.size[1],h); o.rotation_euler=(R_(90),0,0); o.location=(x,y,z+h/2); return o
    for i,(pr,ps,hs,a,b,ev,kc) in enumerate(SEAS):
        o=[quad(grad(a,b),60,34)]; o[0].rotation_euler=(R_(90),0,0); o[0].location=(0,16,1); fc=lin(b); lo=-6.9 if not W_ else -4.7
        o.append(spr(ev[0],(-3.2,3.4)[i%2],9,lo+.5,9.5,tuple((p+q)/2 for p,q in zip(fc,lin(a))),.42))
        for q in range(-2,3): o.append(spr(ev[1],q*6.2+i%3,5.5,lo-.5,4.6,fc,.24))
        o.append(spr(ev[2],(3.6,-3.6)[i%2],3.4,lo-.6,5.2,fc,.05))
        for q in range(-2,3): o.append(spr(ev[1],q*5.4+1.7*(i%2),1.6,lo-1.5,3.9,fc,.0))
        p=Fish(pr,ps,None,1.2); base=[x.location.copy() for x in o]; o.append(p.o); sets.append((o,p,base,kc,hs,ps))
    fnt=bpy.data.fonts.load(os.path.abspath(HERE+'/../../Docs/design-system/project/fonts/Lumivore-Display.ttf')); wm=emis('word',(1,.89,.60),1.0)[0]; words=[]
    for w in('EAT','GROW'):
        cu=bpy.data.curves.new(w,'FONT'); cu.body=w; cu.font=fnt; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.materials.append(wm); o=bpy.data.objects.new(w,cu); col.objects.link(o); C.view_layer.update(); o['k']=5.0/o.dimensions.x; o.rotation_euler=(R_(90),0,0); o.visible_shadow=False; o.visible_diffuse=False; o.visible_glossy=False; words.append(o)
    mo=motes(200,((-9,9),(-6,8),(-7,8)),5,.014,.35,(.8,1,1))
    def frame(t):
        i=min(int(t/.5+1e-6),7); u=(t-i*.5)/.5
        for j,(o,p,base,kc,hs,ps) in enumerate(sets):
            for x in o: x.hide_render=j!=i
        o,p,base,kc,hs,ps=sets[i]
        for x,b in zip(o[1:],base[1:]): x.location=(b.x-(t*3.2-i*1.6-.8)*(9/(9+b.y)),b.y,b.z)
        for j,w in enumerate(words): w.hide_render=j!=i%2; g=w['k']*(.74 if W_ else 1)*(1-.16*math.exp(-u*10)+.05*u); w.scale=(g,g,g); w.location=(0,1.3,1.75 if W_ else 1.62)
        key.data.color=kc; pop=1+.16*math.exp(-u*9)*math.cos(u*22); hx=-.15*hs; lun=inn(.35,.92,u); X=mix(-.62,-.02,out(0,.4,u)*.35+lun*.65); mouth=X*1.0+.46*hs
        jaw=1.5*sm(.25,.72,u)*(1-inn(.86,1.0,u))+.5*math.exp(-u*14); he.pose((X-.10*hs,0,.08*math.sin(t*9)),(6*math.sin(t*8),-3*lun,-30),jaw,t*24,.15,hs*pop)
        px=mix(1.75+.22*ps,X-.10*hs+.48*hs+.25*ps,inn(.0,.93,u)*.55+.45*sm(.45,.93,u)); k=mix(1,.34,sm(.84,1.0,u)); p.pose((px,-.0,.05+.10*math.sin(t*17)),(0,4*math.sin(t*20),8),.2,t*46,.16,ps*k); p.o.hide_render=u>.95
        mo.location=(-t*3.4%6,0,0); look(c,(0,-11+.55*lun,0),(0,0,0),44,1.2*math.sin(i*2.1))
    go(frame,120)
# ---------- E: the game itself, on a phone in the water, and the fish comes round it
if SHOT=='E':
    CLIP=os.path.join(HERE,'..','..','Build','social','clip'); a,b='0b6aa6','04163f'; fc=lin(b); world((.03,.09,.16),.8); fg=Fog(lin('063a70'),.014)
    c=cam((0,-11,0),(R_(90),0,0),lens=44); aim((-2,-6,6),(0,0,0),620,(1,.97,.92),3); aim((-5,4,3),(0,0,0),1000,(.05,.7,1),2.5); aim((5,4,1),(0,0,0),800,(.4,.3,1),2.5)
    m=bpy.data.materials.new('bg'); m.use_nodes=True; N=m.node_tree.nodes; L=m.node_tree.links; N.remove(N['Principled BSDF']); tc=N.new('ShaderNodeTexCoord'); x=N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'],x.inputs[0]); r=N.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.25; e[0].color=(*lin(b),1); e[1].position=.8; e[1].color=(*lin(a),1); L.new(x.outputs[1],r.inputs[0]); g=N.new('ShaderNodeEmission'); L.new(r.outputs[0],g.inputs[0]); L.new(g.outputs[0],N['Material Output'].inputs[0]); q=quad(m,60,34); q.rotation_euler=(R_(90),0,0); q.location=(0,16,1)
    pw,ph=4.35,4.35*886/1920; bz=.13
    def rr(w,h,rad,n=14): return [(sx*(w/2-rad)+rad*math.cos(R_(an_)),sy*(h/2-rad)+rad*math.sin(R_(an_))) for sx,sy,a0 in((1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)) for an_ in np.linspace(a0,a0+90,n)]
    root=bpy.data.objects.new('phone',None); col.objects.link(root)
    P=rr(pw+2*bz,ph+2*bz,.42); n=len(P); me=bpy.data.meshes.new('body'); me.from_pydata([(x,y,.0) for x,y in P]+[(x,y,-.22) for x,y in P],[],[tuple(range(n)),tuple(range(2*n-1,n-1,-1))]+[(i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n)]); bm=bpy.data.materials.new('metal'); bm.use_nodes=True; bs=bm.node_tree.nodes['Principled BSDF']; bs.inputs['Base Color'].default_value=(.012,.016,.03,1); bs.inputs['Metallic'].default_value=.85; bs.inputs['Roughness'].default_value=.24; me.materials.append(bm); body=bpy.data.objects.new('body',me); col.objects.link(body); body.parent=root; bv=body.modifiers.new('b','BEVEL'); bv.width=.05; bv.segments=4; bv.limit_method='ANGLE'
    P=rr(pw,ph,.31); me=bpy.data.meshes.new('scr'); me.from_pydata([(x,y,.012) for x,y in P],[],[tuple(range(n))]); u=me.uv_layers.new(); u.data.foreach_set('uv',[v for x,y in P for v in((x/pw+.5),(y/ph+.5))]); sm_=bpy.data.materials.new('scr'); sm_.use_nodes=True; N=sm_.node_tree.nodes; L=sm_.node_tree.links; N.remove(N['Principled BSDF']); tx=N.new('ShaderNodeTexImage'); g=N.new('ShaderNodeEmission'); g.inputs[1].default_value=1.35; L.new(tx.outputs[0],g.inputs[0]); L.new(g.outputs[0],N['Material Output'].inputs[0]); me.materials.append(sm_); sc=bpy.data.objects.new('scr',me); col.objects.link(sc); sc.parent=root; sl=aim((0,-1.5,0),(0,-6,0),0,(.6,.7,1),3)
    he=Fish('ember',1,fg,1.2); pals=[Fish('sprat',.5,fg) for _ in range(6)]; ring,rk=emis('ring',(1,.55,.18),0,1.1); ring=quad(ring,1); mo=motes(260,((-7,7),(-8,8),(-8,8)),7,.018,.7,(.8,1,1)); prev=[None]
    def frame(t):
        f=int(round(t*30)); im=bpy.data.images.load(os.path.abspath(f'{CLIP}/{f+1:04d}.jpg')); tx.image=im
        if prev[0]: bpy.data.images.remove(prev[0])
        prev[0]=im
        k=out(0,.7,t); root.location=(0,mix(9,0,k),mix(-4,.25,k)+.07*math.sin(t*2)); root.rotation_euler=(R_(90+mix(-50,-3,k)+2*math.sin(t*1.4)),R_(mix(40,-5,k)+3*math.sin(t*1.1)),R_(mix(-60,7,k)-5*sm(.7,3,t)))
        v=sm(1.42,2.35,t); w=inn(2.15,2.93,t); hs=mix(.12,2.5,v)+1.2*w; x0=root.matrix_world@Ve((.35,.10,.05)) if t>0 else Ve((0,0,0)); g=out(1.42,1.9,t)
        X=mix(x0.x,-.35,g)+.28*math.sin(t*4)*(1-w)*g+.35*w; Y=mix(x0.y-.02,-3.0,sm(1.42,2.2,t))-7.6*w; Z=mix(x0.z,-.55,g)+.95*math.sin(3.14*sm(1.42,2.3,t))+.42*w
        he.o.hide_render=t<1.42; he.pose((X,Y,Z),(8*math.sin(t*6)*(1-w),mix(-22,-4,sm(1.5,2.2,t))-10*w,mix(-30,-90,sm(1.55,2.3,t))),.15+.5*sm(1.45,1.6,t)*(1-sm(1.65,1.85,t))+1.35*sm(2.1,2.6,t),t*20,.15*(1-w),hs)
        rk.default_value=.9*math.exp(-max(t-1.42,0)*8)*(t>=1.40); ring.scale=(1.0+2.6*out(1.4,2.0,t),)*3; ring.location=(x0.x,x0.y-1.0,x0.z); ring.rotation_euler=c.rotation_euler; ring.hide_render=not 1.4<=t<2.2
        for i,p in enumerate(pals): q=out(1.36+.03*i,2.3,t); an_=i*1.05+.4; p.o.hide_render=t<1.36+.03*i or q>=1; p.pose((x0.x+math.cos(an_)*4.6*q,x0.y-.3-2.5*q,x0.z+math.sin(an_)*3.6*q),(0,-math.degrees(math.sin(an_))*.8,0 if math.cos(an_)>0 else 180),.2,t*44+i,.17,.12+.55*q)
        mo.location=(0,0,t*.35); look(c,(0,-11+.5*sm(0,3,t),0),(0,0,0),44)
    go(frame,90)
# ---------- F: the same light. This time the dark is looking at the angler.
if SHOT=='F':
    fg=dark(.018); AS=2.75; an=Fish('angler',AS,fg,2.4); he=Fish('ember',11.6,fg,.8); lp=Lamp(r=.085,e=60); L=lure(an); mo=motes(420,((-5,5),(-5,5),(-6,6)),9); c=cam((0,-9,0),(R_(90),0,0),lens=42)
    r1=aim((-3.5,1.4,2.8),(-.2,-1.6,-1),260,(.04,.6,1),1.6); r2=aim((3.5,1.,1.),(-.2,-1.6,-1),200,(.45,.18,1),1.6); fk=aim((0,-6,-3.8),(0,1,.6),0,(.30,.85,.85),3.5); tk=aim((-6,7,5),(0,3,1),0,(.05,.55,1),4); tk2=aim((6,7,5),(0,3,1),0,(1,.45,.12),4); ey=aim((1.8,-5,3.4),(.6,1.5,1.4),0,(1,.95,.88),1.2)
    def frame(t):
        rv=sm(.75,2.0,t); tu=sm(1.62,2.02,t); op=sm(1.55,2.45,t); ch=inn(2.55,2.86,t); fear=sm(1.9,2.1,t)
        loc=Ve((-.72+.05*math.sin(t*60)*fear,-2.0,-1.75+bob(t,.05)-.15*fear)); rot=(0,-24*tu,mix(-34,62,tu)); an.pose(loc,rot,mix(.35+.05*math.sin(t*4),1.0,fear),t*(6+26*fear),.06+.07*fear)
        tip=loc+Euler([R_(a) for a in rot]).to_matrix()@(L*AS); fl=1+.05*math.sin(t*12)-(.55*(math.sin(t*71)>.1)*fear); lp.at(tip,fl,c)
        he.rev.default_value=rv; he.pose((mix(-.12,-.15,ch),mix(8.0,6.9,sm(.7,2.6,t))-6.2*ch,mix(.55,1.05,op)-1.75*ch),(0,mix(3,-9,op)*(1-.5*ch),mix(-73,-90,sm(2.5,2.75,t))),mix(.02,1.32,op)*(1-inn(2.74,2.95,t)),t*3,.05)
        fk.data.energy=430*rv; tk.data.energy=1500*rv; tk2.data.energy=1500*rv; ey.data.energy=330*rv
        mo.location=(0,0,t*.1); look(c,(.03*math.sin(t*50)*fear,-9.4+.7*sm(0,3,t),-.2),(0,0,-.15),42)
    go(frame,88)
# ---------- G: full. The light still works. Ends on the first frame of the film.
if SHOT=='G':
    fg=dark(.012); he=Fish('ember',4.3,fg,.8); mo=motes(420,((-4,4),(-5,4),(-5,6)),2); c=cam((0,-9.6,.25),(R_(90),0,0),lens=40); lp=Lamp(r=.13,e=240)
    ks=[aim((-.5,-6.5,4.5),(0,0,-.6),620,(1,.95,.88),2.5),aim((-4.5,4,3),(0,0,-.6),900,(.04,.6,1),2.5),aim((4.5,4,2),(0,0,-.6),760,(.45,.2,1),2.5),aim((0,-5,-6),(0,0,-.8),60,(.2,.6,1),3)]
    nt=he.m.node_tree; b=nt.nodes['Principled BSDF']; tc=nt.nodes.new('ShaderNodeTexCoord'); mp=nt.nodes.new('ShaderNodeVectorMath'); mp.operation='DISTANCE'; mp.inputs[1].default_value=(.10,-.0,-.04); nt.links.new(tc.outputs['Object'],mp.inputs[0]); mr=nt.nodes.new('ShaderNodeMapRange'); mr.interpolation_type='SMOOTHERSTEP'; mr.inputs[1].default_value=.26; mr.inputs[2].default_value=.0; mr.inputs[3].default_value=0; mr.inputs[4].default_value=1; nt.links.new(mp.outputs['Value'],mr.inputs[0])
    be=nt.nodes.new('ShaderNodeEmission'); be.inputs[0].default_value=(.05,1,.62,1); st=nt.nodes.new('ShaderNodeMath'); st.operation='MULTIPLY'; nt.links.new(mr.outputs[0],st.inputs[0]); nt.links.new(st.outputs[0],be.inputs[1]); o=[n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'][0]; mxs=o.inputs[0].links[0].from_node; src=mxs.inputs[2].links[0].from_socket; ad=nt.nodes.new('ShaderNodeAddShader'); nt.links.new(src,ad.inputs[0]); nt.links.new(be.outputs[0],ad.inputs[1]); nt.links.new(ad.outputs[0],mxs.inputs[2])
    gm=bpy.data.materials.new('bub'); gm.use_nodes=True; q=gm.node_tree.nodes['Principled BSDF']; q.inputs['Base Color'].default_value=(.8,1,1,1); q.inputs['Roughness'].default_value=.03; q.inputs['IOR'].default_value=1.12; q.inputs['Transmission Weight'].default_value=1; q.inputs['Emission Color'].default_value=(.3,.9,1,1); q.inputs['Emission Strength'].default_value=.05
    bubs=[]
    for i in range(7): bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16,radius=1); o=C.object; bpy.ops.object.shade_smooth(); o.data.materials.append(gm); o.visible_shadow=False; bubs.append(o)
    la=np.load(f'{FD}/angler.npz')['V']; la=la[(la[:,0]>.58)&(la[:,2]>.38)].mean(0)*8.4; P0=Ve((0,4.6-la[0],-2.05+la[2]))    # where A's light hangs in its first frame
    def frame(t):
        inn_=sm(.12,.55,t); end=sm(3.35,3.88,t); sq=math.exp(-max(t-.95,0)*7)*math.sin(max(t-.95,0)*26) if t>.95 else 0; z=-.85+.06*math.sin(t*2.2)
        he.rev.default_value=inn_*(1-end); he.pose((-.1,0,z+.05*sq),(0,-5+4*sq,-36),.02+.62*sm(.86,.97,t)*(1-sm(1.12,1.3,t)),t*5,.07,4.3*(1+.03*sq))
        st.inputs[1].default_value=(.62+.14*math.sin(t*5)+.3*sq)*inn_*(1-end)
        for l,e in zip(ks,(620,1200,1000,130)): l.data.energy=e*inn_*(1-end)
        for i,o in enumerate(bubs):
            u=max(t-.95-.05*i,0); r=(.17 if i==0 else .05+.02*(i%3))*sm(0,.25,u); o.scale=(max(r,1e-4),)*3; o.location=(1.72+.25*math.sin(i*2.1+u*2)*min(u*2,1)+.12*i*.4,-.95,z+.05+u*(1.15-.08*i)); o.hide_render=u<=0 or end>.6
        lp.at(P0,max(end*.62,1e-4),c); 
        for x in(lp.b,lp.h,lp.h2): x.hide_render=end<.02
        mo.location=(0,0,0); look(c,(0,-9.6,.25),(0,0,.55),40)
    go(frame,120)
