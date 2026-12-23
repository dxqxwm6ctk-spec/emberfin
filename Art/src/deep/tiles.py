"""Tileable rock, silt and old wood: lattice noise that wraps, so the edges meet.  -> tile_*_c.png (colour, A height) and tile_*_n.png"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *

Z=512
def torus(sx,sy,seed,oct=5,h=.9,warp=0):
    """Periodic fractal noise: lattice values wrap at the tile edge."""
    rng=np.random.default_rng(seed); out=np.zeros((Z,Z)); a=1.;t=0; yy,xx=np.mgrid[0:Z,0:Z]/Z
    if warp: w=torus(3,3,seed+99,3); xx=xx+w*warp; yy=yy+torus(3,3,seed+98,3)*warp
    for o in range(oct):
        nx,ny=sx*2**o,sy*2**o; g=rng.random((ny,nx))*2-1; x=xx*nx; y=yy*ny; i=np.floor(x).astype(int); j=np.floor(y).astype(int); fx,fy=x-i,y-j; fx=fx*fx*fx*(fx*(fx*6-15)+10); fy=fy*fy*fy*(fy*(fy*6-15)+10); q=lambda b,c:g[(j+b)%ny,(i+c)%nx]; out+=a*((q(0,0)*(1-fx)+q(0,1)*fx)*(1-fy)+(q(1,0)*(1-fx)+q(1,1)*fx)*fy); t+=a; a*=h*.6
    return out/t
def cells(n,seed):
    rng=np.random.default_rng(seed); p=rng.random((n,2)); yy,xx=np.mgrid[0:Z,0:Z]/Z; d1=np.full((Z,Z),9.);d2=d1.copy()
    for q in p: dx=np.abs(xx-q[0]);dy=np.abs(yy-q[1]); d=np.hypot(np.minimum(dx,1-dx),np.minimum(dy,1-dy)); d2=np.where(d<d1,d1,np.minimum(d2,d)); d1=np.minimum(d1,d)
    return d1*np.sqrt(n),(d2-d1)*np.sqrt(n)
def write(name,h,col,strength,gloss):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*strength; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*strength; l=np.sqrt(dx*dx+dy*dy+1); hh=(h-h.min())/np.ptp(h)
    for suf,a in(('_c',np.dstack([col,hh])),('_n',np.dstack([.5-.5*dx/l,.5-.5*dy/l,gloss,np.ones((Z,Z))]))):
        im=bpy.data.images.new('w',Z,Z,alpha=True); im.alpha_mode='CHANNEL_PACKED'; im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(np.clip(a,0,1).astype(np.float32).ravel()); im.filepath_raw=OUT+name+suf+'.png'; im.file_format='PNG'; im.save()
def C(h): h=h.lstrip('#'); return np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
def mix(a,b,m): return a*(1-m[...,None])+b*m[...,None]
bpy.ops.wm.read_factory_settings(use_empty=True); one=np.ones((Z,Z,3))
r=1-np.abs(torus(4,4,1,6,warp=.05)); d1,ed=cells(26,2); n=torus(6,6,3,6); f=torus(40,40,4,3); crack=ss(.16,.0,ed); h=r*.9+n*.5+f*.10-crack*.35; c=mix(one*C('#4b5257'),one*C('#8a8f8c'),ss(-.5,.6,n+f*.4)); c=mix(c,one*C('#6e5f50'),ss(.05,.5,torus(3,3,7,4))*.6); c=mix(c,one*C('#23282c'),crack*.8); write('tile_rock',h,c,7,.25+.3*ss(-.2,.6,n))
n=torus(5,5,11,6); f=torus(80,80,12,2); rp=np.sin((np.mgrid[0:Z,0:Z][0]/Z*9+torus(3,3,13,3)*.8)*TAU); h=n*.5+rp*.13+f*.09; c=mix(one*C('#7d7a70'),one*C('#b3ab98'),ss(-.6,.6,n+f*.5)); write('tile_silt',h,c,5,.12+0*n)
g=torus(3,26,21,5,warp=.012); g2=torus(4,90,22,3); s=torus(5,5,23,5); h=g*.6+g2*.35+s*.2; c=mix(one*C('#3a2d22'),one*C('#8c7257'),ss(-.6,.6,g+g2*.6)); c=mix(c,one*C('#5e6a58'),ss(.1,.5,s)*.65); c=mix(c,one*C('#1c1610'),ss(.35,.6,-g)*.8); write('tile_wood',h,c,6,.12+.2*ss(-.3,.5,g))
yy,xx=np.mgrid[0:Z,0:Z]/Z; n=torus(4,4,31,6,warp=.06); f=torus(34,34,32,3); b=torus(9,9,33,4,warp=.05); st=torus(26,2,34,4,warp=.01); d1,ed=cells(70,35); blister=ss(.34,.05,d1)*ss(.0,.35,b); near=lambda q,w:ss(w,w*.45,np.minimum(q,1-q)); seam=np.maximum(near(xx,.012),near(yy,.012)); lap=np.maximum(ss(.075,.068,xx),ss(.075,.068,yy)); riv=0*xx
for k in range(14):
    for q in((.042,(k+.5)/14),((k+.5)/14,.042)): riv=np.maximum(riv,ss(.0125,.006,np.hypot(xx-q[0],yy-q[1])))
paint=ss(.10,.24,n+.35*b)*(1-blister); h=n*.35+b*.30+f*.16+blister*.55+lap*.30+riv*.8-seam*.7+paint*.10
c=mix(one*C('#43210f'),one*C('#8f4a1c'),ss(-.45,.45,n+f*.5)); c=mix(c,one*C('#c4762c'),ss(.12,.5,b+f*.4)*.65); c=mix(c,one*C('#4d5550'),paint*.55); c=mix(c,one*C('#1f1410'),np.maximum(seam*.9,ss(.15,.5,-b)*.55)); c=mix(c,one*C('#b5641f'),ss(.10,.45,st)*.45); c=mix(c,one*C('#7a3d18'),riv*.5); write('tile_rust',h,c,6,.16+.12*paint+.1*ss(0,.5,f))
print('tiles ok')
