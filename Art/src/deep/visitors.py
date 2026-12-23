"""The visitors' boat: a small research submersible with a clear dome. The three people in it come from crew.py.
All exports share one space (origin = centre of the dome, +x forward, +y port, +z up; dome radius 1.7):
  sub_hull   everything solid, seats and console included
  sub_screw  one rotor, used four times
  sub_pane   the dome itself, geometry only"""
import sys,os,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *
from mathutils import Matrix
DOME=1.7; FONT=ROOT+'/Assets/Lumivore/Art/Fonts/'
def box(name,c,s,mat,bev=.04,rot=(0,0,0),seg=2,sub=0):
    x,y,z=[q*.5 for q in s]; V=[(i*x,j*y,k*z) for i in(-1,1) for j in(-1,1) for k in(-1,1)]; o=mesh(name,V,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],mat); b=o.modifiers.new('B','BEVEL'); b.width=min(bev,min(s)*.49); b.segments=seg; b.limit_method='NONE'; apply(o)
    if sub: smooth(o,sub)
    R=np.array(Matrix.Rotation(rot[2],3,'Z')@Matrix.Rotation(rot[1],3,'Y')@Matrix.Rotation(rot[0],3,'X')); return move(o,lambda v:v@R.T+np.array(c))
def turn(name,x,r,mat,c=(0,0,0),axis=(1,0,0),sides=40,close=False,caps=True):
    """A turned part: radius r at distance x along an axis."""
    sides=max(min(sides,8),2*int(round(sides*.31))); ax=np.array(axis,float); ax/=np.linalg.norm(ax); u=np.cross(ax,[0,0,1.]); u=u if np.linalg.norm(u)>.1 else np.array([0,1.,0]); u/=np.linalg.norm(u); v=np.cross(ax,u); a=np.arange(sides)/sides*TAU; x,r=np.asarray(x,float),np.asarray(r,float)
    if close: x=np.r_[x,x[:1]]; r=np.r_[r,r[:1]]
    P=np.array(c,float)+x[:,None,None]*ax+r[:,None,None]*(np.cos(a)[None,:,None]*u+np.sin(a)[None,:,None]*v); B=np.zeros(P.shape[:2]+(4,)); B[...,0]=np.linspace(0,1,len(x))[:,None]; B[...,1]=a/TAU; return grid(name,P[:,::-1],mat,None,None,B[:,::-1],True,caps and not close)
def torus(c,R,r,mat,axis=(0,0,1),n=64,k=10): t=np.linspace(0,TAU,max(5,int(k*.7)),endpoint=False); return turn('Ring',r*np.sin(t),R+r*np.cos(t),mat,c,axis,n,True)
def pipe(P,r,mat,sides=10,n=None):
    P=np.array(P,float); 
    sides=max(5,int(round(sides*.7)))
    if n: n=max(8,int(n*.62)); q=np.linspace(0,1,len(P)); g=np.linspace(0,1,n); P=np.stack([np.interp(g,q,P[:,k]) for k in range(3)],-1); [P.__setitem__(slice(1,-1),(P[:-2]+2*P[1:-1]+P[2:])/4) for _ in range(3)]
    return tube('Pipe',P,r,sides,mat)
def bolts(C,R,n,mat,axis,r=.030,sq=.6): ax=np.array(axis,float); ax/=np.linalg.norm(ax); u=np.cross(ax,[0,0,1.]); u=u if np.linalg.norm(u)>.1 else np.array([0,1.,0]); u/=np.linalg.norm(u); v=np.cross(ax,u); return [turn('Bolt',[-r*.4,r*sq*.7,r*sq],[r,r,r*.55],mat,np.array(C)+R*(np.cos(a)*u+np.sin(a)*v),ax,6) for a in np.arange(n)/n*TAU]
def words(t,size,mat,c,u,v,font='Lumivore-Display.ttf',deep=.02):
    """Raised lettering: u reads along, v points up."""
    cu=bpy.data.curves.new('Words','FONT'); cu.body=t; cu.size=size; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.extrude=deep; cu.resolution_u=2
    for f in(FONT+font,): 
        if os.path.exists(f): cu.font=bpy.data.fonts.load(f)
    o=bpy.data.objects.new('Words',cu); bpy.context.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.convert(target='MESH'); o=bpy.context.object
    for nm in('K','M','B'): o.data.color_attributes.new(nm,'FLOAT_COLOR','POINT')
    o.data.materials.clear(); o.data.materials.append(mat); u,v=np.array(u,float),np.array(v,float); w=np.cross(u,v); return move(o,lambda p:np.array(c)+p[:,:1]*u+p[:,1:2]*v+p[:,2:]*w)

def weigh(ob):
    n={}
    for o in ob: k=o.name.split('.')[0]; n[k]=n.get(k,0)+sum(len(p.vertices)-2 for p in o.data.polygons)
    print('WEIGHT',sum(n.values()),sorted(n.items(),key=lambda x:-x[1])[:14],flush=True)

# ------------------------------------------------------------------ paint and metal
def paint(name,a,b,wear=.5):
    m=Mat(name); g=m.noise(1.3,6,.62,warp=.3); s=m.noise(3,5,.6,vec=m.vec(m.x*2.2,m.y*2.2,m.z*.35)); c=m.mix(a,b,g.step(.35,.75)*.55); c=m.mix(c,'#6d6a5c',s.step(.60,.80)*wear*.55); chip=m.noise(9,6,.7).step(.70,.735)*m.noise(1.9,3).step(.50,.62); m.col=m.mix(c,'#54585a',chip*wear); m.rough=.34+g*.2+chip*.25; m.bump=g*.15-chip*.5+m.noise(40,2)*.05; m.depth=.006; return m.done()
def metal(name,a,b,r=.32): m=Mat(name); n=m.noise(5,6,.6,warp=.3); m.col=m.mix(a,b,n.step(.35,.68)); m.rough=r+n*.25; m.bump=n*.4+m.noise(30,3)*.2; m.depth=.006; return m.done()
def plain(name,c,rough=.5,glow=None,bump=None): m=Mat(name); m.col=c; m.rough=rough; m.glow=glow; (setattr(m,'bump',m.noise(bump,4)),setattr(m,'depth',.006)) if bump else None; return m.done()

def sub_hull():
    white=paint('White','#e9e6dc','#cfd2cd'); ember=paint('Ember','#e8641c','#d24a10',.6); dark=plain('Rubber','#14171a',.72,bump=22); steel=metal('Steel','#5c646a','#a8b0b2'); black=metal('Black','#1b2024','#343b40',.42); lens=plain('Lens','#fff0cf',.12,1.); amber=plain('Amber','#ff9a3a',.2,.8); hide=plain('Hide','#2b2f35',.55,bump=9); trim=plain('Trim','#c2541a',.6,bump=30); deck=plain('Deck','#23282c',.8,bump=60); yell=paint('Yellow','#e8b020','#cf9012',.7); ob=[]; add=lambda *o:ob.extend(q for z in o for q in(z if isinstance(z,(list,tuple)) else [z]))
    scr=Mat('Screen'); q=(scr.x*70.).sin().step(.3,.6)*(scr.y*26.+scr.x*4.).sin().step(-.2,.1); scr.col=scr.mix('#0e3a44','#7fe8e0',q*.8+.12); scr.rough=.15; scr.glow=.22+q*.35; scr=scr.done()
    # ---- two side hulls carry everything
    Wi=curve([(0,.03),(.03,.20),(.09,.34),(.2,.45),(.5,.47),(.75,.44),(.9,.34),(1,.25)]); To=curve([(0,.03),(.03,.19),(.09,.33),(.2,.46),(.5,.50),(.75,.46),(.9,.35),(1,.25)]); form=lambda t:(t,2.10-5.15*t,Wi(t),To(t),-1.06+.10*ss(.72,1,t)+.03*(1-ss(0,.2,t)),np.interp(t,[0,.12,.8,1],[1,.62,.62,1])); t,x,wid,top,mid,pw=form(np.r_[np.linspace(0,.2,10),np.linspace(.26,1,13)])
    for s in(1,-1):
        yy=s*1.80; o=loft('Pontoon',t,x,top,top*1.04,wid,mid,28,pw,white); add(move(o,lambda v:v+[0,yy,0]))
        # an ember band wraps the middle, a walkway runs on top
        q=form(np.linspace(.30,.40,4)); o=loft('Band',q[0],q[1],q[3]+.012,q[3]*1.04+.012,q[2]+.012,q[4],28,q[5],ember); add(move(o,lambda v:v+[0,yy,0]))
        for u in(.18,.475,.80): r=[np.interp(u,t,k) for k in(top,wid,mid,pw)]; a=np.linspace(0,TAU,29); c,q=np.cos(a),np.sin(a); add(tube('Seam',np.stack([0*a+np.interp(u,t,x),yy+np.sign(c)*abs(c)**r[3]*(r[1]+.002),r[2]+np.sign(q)*abs(q)**r[3]*(r[0]*np.where(q<0,1.04,1)+.002)],-1),.012,3,dark,caps=False))
        for k in range(9): add(box('Tread',(.95-.36*k,yy,-1.06+.505),(.26,.44,.035),deck,.012,seg=1))
        add(pipe([(1.35,yy-s*.0,-.60),(1.35,yy,-.30),(1.15,yy,-.24),(-1.5,yy,-.24),(-1.7,yy,-.30),(-1.7,yy,-.62)],.030,steel,8,40)); [add(pipe([(q,yy,-.58),(q,yy,-.25)],.024,steel,8)) for q in(.5,-.4)]
        add(words('INES',.46,ember,(-1.19,yy+s*(.457-.010),-1.00),(-s,0,0),(0,0,1)),words('LANTERN ROSE EXPEDITION',.098,black,(-1.19,yy+s*.462,-1.27),(-s,0,0),(0,0,1),deep=0))
        # skids and their struts
        add(pipe([(1.55,yy,-1.72),(1.35,yy,-1.90),(.9,yy,-1.94),(-2.1,yy,-1.94),(-2.5,yy,-1.88)],.062,black,10,36)); [add(pipe([(q,yy,-1.45),(q+.06,yy,-1.93)],.05,steel,8)) for q in(.95,-.3,-1.7)]
        # lamps on the shoulders
        for k,(lx,ly,lz) in enumerate(((1.52,yy-.20,-.44),(1.52,yy+.20,-.44))): add(turn('Lamp',[-.22,-.20,-.10,.08,.12,.13,.10],[.03,.10,.145,.155,.155,.13,.125],black,(lx,ly,lz),(1,0,-.10),24),turn('Glass',[.075,.10,.108],[.127,.10,.004],lens,(lx,ly,lz),(1,0,-.10),24),torus((lx+.12,ly,lz-.012),.142,.016,steel,(1,0,-.10),28,6),pipe([(lx-.02,ly,lz-.10),(lx-.05,ly,-.66)],.03,steel,7))
        add(ball('Beacon',(1.98,yy,-1.02),.06,(1,0,0),amber,0,None,12,8))
        # rear thruster: duct, vanes, hub
        c=(-3.32,yy,-.96); q=np.linspace(0,TAU,20,endpoint=False); add(turn('Duct',.27*np.cos(q),.445+.052*np.sin(q)+.012*np.cos(q),ember,c,(1,0,0),44,True)); add(turn('Hub',[-.20,-.18,-.08,.12,.32,.42],[.02,.07,.095,.105,.17,.24],black,c,(1,0,0),24)); [add(box('Vane',np.array(c)+[.19,.27*np.cos(a),.27*np.sin(a)],(.16,.36,.022),steel,.008,(a,0,0))) for a in np.arange(3)/3*TAU+.5]
    # ---- the dome sits in a cradle, its back in a collar
    cx=-1.16; add(torus((cx,0,0),math.sqrt(DOME**2-cx**2)+.035,.105,steel,(1,0,0),72,10)); add(bolts((cx+.10,0,0),math.sqrt(DOME**2-cx**2)+.045,30,black,(1,0,0))); add(torus((0,0,-1.42),.985,.085,steel,(0,0,1),56,9)); add(bolts((0,0,-1.33),1.03,22,black,(0,0,1),.024))
    for sx in(.62,-.62):
        for s in(1,-1): add(pipe([(sx,s*.78,-1.44),(sx*1.05,s*1.05,-1.50),(sx*1.1,s*1.45,-1.28)],.075,white,10,14),ball('Boot',(sx*1.09,s*1.43,-1.29),.12,(0,s,.2),black,0,None,16,10))
    # ---- aft body: batteries, air, and a dark heat grille
    t=np.linspace(0,1,21); x=-1.10-2.35*t; R=math.sqrt(DOME**2-1.1**2)+.10; w=curve([(0,R),(.12,R+.02),(.4,1.18),(.75,.86),(.93,.50),(1,.30)])(t); tp=curve([(0,R),(.12,R-.01),(.4,1.02),(.75,.66),(.93,.42),(1,.28)])(t); bt=curve([(0,R),(.12,R-.05),(.4,1.0),(.75,.70),(.93,.42),(1,.28)])(t); pw=np.interp(t,[0,.15,.5,1],[1,.95,.72,.9]); add(loft('Aft',t,x,tp,bt,w,.02+.10*t,40,pw,white)); f=lambda u,k:float(np.interp(u,t,k)); q=np.linspace(.20,.31,4); g=lambda k:np.interp(q,t,k); add(loft('AftBand',q,g(x),g(tp)+.014,g(bt)+.014,g(w)+.014,.02+.10*q,40,g(pw),ember))
    
    for u in(.40,.66,.86): a=np.linspace(0,TAU,41); c,q=np.cos(a),np.sin(a); p=f(u,pw); add(tube('Seam',np.stack([0*a+f(u,x),np.sign(c)*abs(c)**p*(f(u,w)+.003),.02+.1*u+np.sign(q)*abs(q)**p*np.where(q>0,f(u,tp)+.003,f(u,bt)+.003)],-1),.012,3,dark,caps=False))
    for s in(1,-1):
        for k in range(6): u=.47+.026*k; add(box('Grille',(f(u,x),s*(f(u,w)-.03),.16),(.030,.10,.46),black,.010,seg=1))
        # sideways and vertical thrusters in their own rings
        c=(-2.05,s*1.52,.28); q=np.linspace(0,TAU,18,endpoint=False); add(turn('Duct',.17*np.cos(q),.36+.045*np.sin(q),ember,c,(0,0,1),40,True),turn('Hub',[-.15,-.13,.0,.14,.17],[.02,.07,.085,.08,.02],black,c,(0,0,1),20),box('Arm',(-2.05,s*1.24,.28),(.20,.42,.14),white,.05),[box('Vane',np.array(c)+[.21*np.cos(a),.21*np.sin(a),-.06],(.32,.022,.10),steel,.008,(0,0,a)) for a in np.arange(3)/3*TAU+.3])
        add(pipe([(-1.55,s*1.10,-.55),(-1.6,s*1.5,-.86)],.10,white,12,8),pipe([(-2.6,s*.80,-.45),(-2.7,s*1.55,-.84)],.09,white,12,8))
        # air bottles
        add(turn('Air',[-.62,-.58,-.45,.45,.58,.62],[.05,.13,.17,.17,.13,.05],yell,(-2.15,s*.98,-.78),(1,0,.02),24),[torus((-2.15+k,s*.98,-.78+k*.02),.178,.020,black,(1,0,0),30,6) for k in(-.3,.3)],turn('Valve',[0,.05,.09],[.055,.05,.03],steel,(-1.54,s*.98,-.77),(1,0,0),14))
    g=np.linspace(0,1,12); fin=np.stack([-2.55-.95*g,0*g,.80-.30*g],-1); tip=np.stack([-3.05-.62*g,0*g,1.62-.16*g],-1); add(sheet('Fin',fin,tip,white,4,.055,0,0,0)); add(sheet('FinTip',tip+[.02,0,-.02],tip+[-.06,0,.14],ember,4,.050,0,0,0))
    # ---- hatch, mast, tow eye
    z0=1.52; add(turn('HatchCollar',[0,.02,.10,.22,.25,.25],[.70,.735,.72,.62,.60,.50],steel,(0,0,z0),(0,0,1),56),turn('Lid',[.24,.27,.33,.40,.435],[.575,.585,.55,.34,.02],white,(0,0,z0),(0,0,1),56)); add(bolts((0,0,z0+.10),.70,18,black,(0,0,1),.026)); add(torus((0,0,z0+.50),.17,.022,ember,(0,0,1),30,8),pipe([(0,0,z0+.40),(0,0,z0+.51)],.035,steel,8),[pipe([(0,0,z0+.50),(.165*np.cos(a),.165*np.sin(a),z0+.50)],.014,steel,6) for a in np.arange(3)/3*TAU],box('Hinge',(-.62,0,z0+.27),(.20,.30,.12),black,.03))
    add(pipe([(-1.75,.42,.98),(-1.80,.42,1.95)],.026,steel,8),ball('Strobe',(-1.80,.42,1.99),.055,(0,0,1),amber,0,None,12,8),pipe([(-1.75,.42,1.55),(-1.75,.18,1.62)],.018,steel,6),box('Sonar',(-1.75,.12,1.64),(.12,.16,.10),black,.03))
    [add(torus((-2.0,0,1.12),.13,.030,steel,(0,1,0),26,8)) for _ in(0,)]
    for s in(1,-1): c=(-1.35,s*.62,1.22); add(turn('Lamp',[-.18,-.16,-.06,.08,.12,.10],[.03,.09,.12,.13,.13,.105],black,c,(1,0,-.12),22),turn('Glass',[.075,.10,.107],[.108,.085,.004],lens,c,(1,0,-.12),22),pipe([(c[0],c[1],c[2]-.08),(c[0]-.03,c[1]-s*.03,.92)],.028,steel,7))
    # ---- a tray for samples and one patient arm
    for y in np.linspace(-.62,.62,9): add(pipe([(1.45,y,-1.62),(2.12,y,-1.62),(2.16,y,-1.40)],.011,steel,4))
    for q in(1.45,1.62,1.79,1.96,2.12): add(pipe([(q,-.62,-1.62),(q,.62,-1.62)],.011,steel,4))
    add(pipe([(1.42,-.66,-1.40),(2.18,-.66,-1.40),(2.18,.66,-1.40),(1.42,.66,-1.40)],.026,black,8)); [add(pipe([(.80,s*.60,-1.50),(1.45,s*.64,-1.42)],.045,black,8),pipe([(1.45,s*.64,-1.42),(1.45,s*.62,-1.62)],.02,black,6)) for s in(1,-1)]
    for c,h,k in(((1.68,.34,-1.60),.26,amber),((1.92,.12,-1.60),.20,scr)): add(turn('Jar',[0,.01,h,h+.01],[.02,.075,.075,.02],k,c,(0,0,1),18),turn('JarLid',[h,h+.02,h+.05],[.085,.085,.02],black,c,(0,0,1),18))
    P=np.array([(1.45,-1.42,-1.22),(1.92,-1.30,-1.02),(2.38,-1.02,-1.30),(2.62,-.80,-1.46)]); 
    for a,b,r in zip(P,P[1:],(.075,.062,.045)): add(pipe([a,b],r,yell,12)); 
    for p,r in zip(P,(.13,.105,.085,.07)): add(ball('Joint',p,r,(.2,1,.1),black,0,None,16,10))
    d=(P[3]-P[2])/np.linalg.norm(P[3]-P[2]); u=np.cross(d,[0,0,1.]); u/=np.linalg.norm(u)
    for s in(1,-1): g=np.linspace(0,1,8); add(tube('Claw',P[3]+d*(.30*g)[:,None]+u*s*(.09*np.sin(g*2.9))[:,None],.024*(1-.55*g),7,steel))
    # ---- the cabin: a dark padded wall behind the people, so that lit faces stand out against it
    pad=Mat('Padding'); q=((pad.y*7.4).sin()*(pad.z*7.4).sin()).abs(); n=pad.noise(24,4); pad.col=pad.mix('#171c22','#2c343c',q.step(.02,.40)*.8+n*.2); pad.rough=.62+n*.2; pad.bump=q.step(0,.5)*1.3+n*.08; pad.depth=.03; pad=pad.done(); cream=paint('Locker','#c9c6ba','#aeb0aa',.5); red=paint('Red','#b8261a','#8f1a12',.6)
    add(turn('Wall',[0,.03,.055,.06],[1.27,1.27,1.20,.02],pad,(-1.095,0,0),(1,0,0),64)); add([box('Locker',(-.99,s*.84,.34),(.14,.40,.56),cream,.035,seg=2) for s in(1,-1)],[box('Latch',(-.912,s*.70,.34),(.02,.03,.12),black,.006,seg=1) for s in(1,-1)],[box('Label',(-.915,s*.88,.50),(.008,.20,.05),ember,.002,seg=1) for s in(1,-1)])
    add(turn('Bottle',[-.24,-.22,.14,.20,.22],[.02,.075,.075,.035,.03],red,(-.93,-.94,-.36),(0,0,1),20),turn('Nozzle',[.22,.29],[.03,.022],black,(-.93,-.94,-.36),(0,0,1),10),pipe([(-.93,-.94,-.08),(-.86,-.98,-.16),(-.87,-.99,-.42)],.014,black,6,12)); add([torus((-1.02,y,.98-.10*abs(y)),.062,.014,steel,(1,0,0),22,6) for y in(-.17,0,.17)],[turn('Dial',[0,.012],[.056,.052],scr,(-1.03,y,.98-.10*abs(y)),(1,0,0),20) for y in(-.17,0,.17)])
    add([pipe([(-1.0,s*1.10,-.30),(-1.0,s*1.02,.02),(-1.0,s*1.08,.75),(-1.0,s*.80,.98),(-1.0,s*.30,1.10)],.026,steel if s>0 else trim,7,26) for s in(1,-1)])
    add(turn('Floor',[0,.02,.05,.06],[1.26,1.29,1.29,1.22],deck,(0,0,-1.10),(0,0,1),56)); add(torus((0,0,-1.04),1.24,.022,trim,(0,0,1),60,6))
    for (sx,sy,sz,yaw,k) in SEATS:
        R=np.array(Matrix.Rotation(yaw,3,'Z')); seat=[box('Cushion',(.10,0,-.10),(.66,.56,.15),hide,.07,(0,-.06,0),4),box('Back',(-.27,0,.42),(.15,.54,.98),hide,.07,(0,-.14,0),4),box('Rest',(-.37,0,.98),(.12,.30,.20),hide,.05,(0,-.12,0),4),turn('Post',[0,.02,.5,.52],[.13,.10,.07,.12],black,(.06,0,-.70),(0,0,1),18)]
        seat+=[pipe([(-.18,y,-.03),(-.17-.14*.5,y,.42),(-.30,y,.86)],.013,trim,6,14) for y in(.21,-.21)]; seat+=[pipe([(-.14,y,-.02),(.38,y,-.01)],.013,trim,6) for y in(.21,-.21)]; add([move(o,lambda v:(v*k)@R.T+[sx,sy,sz]) for o in seat])
    add(box('Console',(1.02,0,-.80),(.30,.86,.34),black,.06,(0,-.5,0)),box('Panel',(.975,0,-.655),(.05,.74,.20),hide,.02,(0,-1.05,0)),[box('Screen',(.968,y,-.628),(.02,.28,.15),scr,.008,(0,-1.05,0)) for y in(.17,-.17)],pipe([(.98,0,-1.06),(1.0,0,-.90)],.07,black,10))
    add(pipe([(.02,.30,-.86),(.03,.30,-.46)],.022,black,8),ball('Stick',(.03,.30,-.43),.048,(0,0,1),ember,0,None,12,8),box('Armrest',(-.10,.30,-.90),(.30,.12,.10),black,.03))
    a=np.linspace(-1.15,1.15,24); add(tube('Strip',np.stack([-.92-.0*a,1.36*np.sin(a),1.36*np.cos(a)*.98-.02],-1),.020,6,amber)); weigh(ob); finish(ob,'sub_hull','visitors',2048,views=((.9,-1,.28),(-.9,-1,.45),(1,-.05,.1)),angle=58)
SEATS=[(-.58,0,-.10,0,1.),(.02,.60,-.36,.14,1.),(.02,-.60,-.30,-.14,.92)]   # pilot, scientist, boy: where their hips rest
def sub_screw():
    steel=metal('Steel','#6b747a','#c0c8c8',.25); ember=paint('Ember','#e8641c','#d24a10',.4); ob=[turn('Boss',[-.10,-.07,.03,.10,.13],[.02,.06,.075,.06,.01],ember,(0,0,0),(1,0,0),20)]
    for i in range(5):
        a=i/5*TAU; g=np.linspace(0,1,9); r=.05+.325*g; tw=1.0-.62*g; ch=.10+.075*np.sin(g*2.6); e,f=np.array([0,np.cos(a),np.sin(a)]),np.array([0,-np.sin(a),np.cos(a)]); L=np.stack([r[k]*e+ch[k]*(np.cos(tw[k])*f*.8+np.sin(tw[k])*np.array([.55,0,0])) for k in range(9)]); T=np.stack([r[k]*e-ch[k]*(np.cos(tw[k])*f*.8+np.sin(tw[k])*np.array([.55,0,0])) for k in range(9)]); ob.append(sheet('Blade',L,T,steel,6,.012,0,0,0))
    finish(ob,'sub_screw','visitors',256,views=((1,-.4,.2),(.3,-1,.2)))
def sub_pane():
    """The dome: one clear skin. K.x = how close to a frame, where thick acrylic catches the light."""
    n,m=26,56; a=np.arange(m)/m*TAU; th=np.linspace(math.acos(1.50/DOME),math.acos(-1.42/DOME),n)[:,None]; V=(DOME*np.stack([np.sin(th)*np.cos(a),np.sin(th)*np.sin(a),np.cos(th)*np.ones(m)],-1)).reshape(-1,3); i=np.arange(n*m).reshape(n,m); j=np.roll(i,-1,1); F=np.stack([i[:-1],i[1:],j[1:],j[:-1]],-1).reshape(-1,4); F=F[(V[F][...,0]>-1.24).any(1)]
    K=np.zeros((len(V),4)); K[:,0]=np.maximum(np.maximum(ss(.34,0,V[:,0]+1.10),ss(.26,0,V[:,2]+1.38)),ss(.22,0,1.52-V[:,2])); K[:,3]=1; export(mesh('Pane',V,F,None,K=K),'sub_pane')
if __name__=='__main__': run(dict(sub_hull=sub_hull,sub_screw=sub_screw,sub_pane=sub_pane))
