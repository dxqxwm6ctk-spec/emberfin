"""Visitors from above: two turtles, a manta and a sunfish. +x is the nose. K.g is the wing or flipper beat, K.b the soft trailing parts."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from deeplib import *
from creatures import simple
CV=lambda pts,g:np.stack([curve(np.stack([np.linspace(0,1,len(pts)),np.array(pts,float)[:,k]],-1))(g) for k in range(3)],-1)
def scales(name,plate,gap,pale,size,rough=.42,belly=-.10):
    """Skin of small plates, each with a light border, fading to a plain pale underside."""
    m=Mat(name); e=m.cells(size,'DISTANCE_TO_EDGE'); n=m.noise(7,4); c=m.mix(gap,plate,e.step(.02,.12)*(.75+.5*n)); m.col=m.mix(c,pale,(m.z+(n-.5)*.08).step(belly+.03,belly-.05)); m.rough=rough+n*.2; m.bump=e.step(0,.16)+m.noise(30,3)*.25; m.depth=.012; return m.done()
def flipper(lead,trail,mat,thick,beat,n=20,nv=8):
    """Both sides at once. beat(y) is how much of the stroke each point takes, soft(y) its trailing kick."""
    o=[]; g=np.linspace(0,1,n)
    for s in(1,-1):
        f=np.array([1,s,1.]); a,b=CV(lead,g)*f,CV(trail,g)*f; q=sheet('Flipper',a if s>0 else a,b,mat,nv,thick,0,0,0); y=np.abs(points(q)[:,1]); K=np.zeros((len(y),4)); K[:,1],K[:,2]=beat(y); setattr_(q,'K',K); o.append(q)
    return o
def head(x0,L,h,w,z,mat,drop=.0,n=22):
    """Neck, skull and beak in one piece; the neck starts inside the shell."""
    t=np.linspace(0,1,n); T=lambda p:np.interp(t,*zip(*p)); c=lambda p:curve(p)(t)
    return loft('Head',t,x0-L*t,h*c([(0,.10),(.05,.42),(.16,.80),(.32,1.),(.5,.86),(.7,.80),(1,1.0)]),h*c([(0,.16),(.05,.44),(.16,.66),(.32,.80),(.5,.80),(.7,.84),(1,1.05)]),w*c([(0,.10),(.05,.40),(.16,.72),(.32,1.),(.5,.88),(.7,.86),(1,1.15)]),z+drop*T([(0,-1),(.3,-.3),(1,0)]),26,.94,mat)
def eyes(x,y,z,r,ring,iris):
    o=[]
    for s in(1,-1): o+=[ball('Lid',(x,s*(y-r*.42),z),r*1.34,(.12,s,.12),ring,seg=22,rings=12,cut=.62),ball('Eye',(x+r*.10,s*(y-r*.10),z+r*.02),r*1.04,(.18,s,.10),iris,seg=22,rings=14,cut=.7)]
    return o
def loggerhead():
    m=Mat('Shell'); ay=m.y.abs(); C=[(.60,0),(.28,0),(-.05,0),(-.38,0),(-.68,0),(.50,.31),(.24,.41),(-.05,.42),(-.33,.37),(-.60,.25)]; d=[(m.x-a,ay-b) for a,b in C]; r=[(u*u+v*v)**.5 for u,v in d]; f1=r[0]
    for q in r[1:]: f1=f1.min(q)
    f2=None
    for q in r: k=q+q._m('LESS_THAN',f1+.0004)*9; f2=k if f2 is None else f2.min(k)
    ax=ay_=None
    for q,(u,v) in zip(r,d): w=q._m('LESS_THAN',f1+.0004); ax=u*w if ax is None else ax+u*w; ay_=v*w if ay_ is None else ay_+v*w
    f=f1.max(.01); streak=m.noise(3.4,3,.6,vec=m.vec(ax/f,ay_/f,f1*1.1+m.x*.6)); seam=(f2-f1).step(.030,.006); rim=m.v.step(.70,.62); cut=((m.x*7.5).frac()-.5).abs().step(.455,.49)*rim; edge=((m.v-.66).abs()).step(.022,.006); line=seam*(1-rim); line=line.max(cut).max(edge)
    c=m.mix('#2c1208','#9c4a1e',streak.step(.36,.62)); c=m.mix(c,'#d08a44',streak.step(.60,.74)*.7); c=m.mix(c,'#3c3c1c',m.noise(2.2).step(.5,.7)*.45); m.col=m.mix(c,'#1a120a',line*.85); m.rough=.46+streak*.2+line*.2; m.bump=(1-line)*.8+streak*.18; m.depth=.022; shell=m.done()
    sk=scales('Skin','#4a3420','#a88a5a','#e6d8b0',13); fs=scales('FlipSkin','#3e2c1a','#a08454','#e2d3a8',11,belly=-.30); bl=Mat('Plastron'); bl.col=bl.mix('#cdb47c','#f0e2b8',bl.noise(4)); q=((bl.x*3.4).frac()-.5).abs().step(.46,.495).max(bl.y.abs().step(.014,.004)); bl.col=bl.mix(bl.col,'#8a6c3c',q*.6); bl.rough=.45; bl.bump=(1-q); bl.depth=.01; bl=bl.done()
    t=np.linspace(0,1,34); x=.80-1.72*t; W=curve([(0,.10),(.04,.27),(.14,.47),(.32,.62),(.5,.63),(.7,.52),(.87,.30),(.97,.10),(1,.03)])(t); H=curve([(0,.05),(.06,.14),(.2,.27),(.4,.34),(.6,.31),(.8,.18),(.95,.06),(1,.02)])(t); ob=[loft('Shell',t,x,H,.035+0*t,W,.02+0*t,48,.92,shell)]
    u=np.linspace(0,1,24); ob.append(loft('Under',u,.74-1.52*u,.05+0*u,curve([(0,.05),(.1,.15),(.35,.20),(.7,.17),(1,.04)])(u),curve([(0,.12),(.1,.34),(.35,.52),(.7,.42),(1,.08)])(u),0*u,34,.85,bl))
    hd=head(1.34,.76,.180,.168,.05,sk,.035); beak=simple('Lid','#8a6c44',.5); ob+=[hd]+eyes(1.165,.142,.092,.040,beak,eye('TEye','#1c1006','#a8743a',.30,.60,'#0c0906',.0))
    ob+=flipper([(.50,.24,-.03),(.66,.72,-.04),(.52,1.12,-.08),(.18,1.48,-.13),(-.10,1.66,-.16)],[(.16,.28,-.05),(.27,.70,-.06),(.16,1.02,-.09),(-.02,1.36,-.13),(-.13,1.64,-.16)],fs,.050,lambda y:(ss(.34,.74,y),0*y))
    ob+=flipper([(-.52,.30,-.05),(-.74,.60,-.07),(-1.02,.78,-.09),(-1.14,.80,-.10)],[(-.74,.16,-.06),(-.94,.36,-.08),(-1.12,.56,-.10),(-1.18,.76,-.10)],fs,.036,lambda y:(0*y,ss(.26,.8,y)),14,6)
    g=np.linspace(0,1,7); ob.append(tube('Tail',np.stack([-.80-.26*g,0*g,-.04-.05*g],-1),.055*(1-.85*g),9,sk)); finish(ob,'loggerhead','creatures',1024,(.38,-.03),((.9,-1,.45),(.5,-.9,-.15)))
def leatherback():
    m=Mat('Leather'); s=m.cells(15).step(.20,.10)*m.noise(3.2).step(.44,.56); n=m.noise(6,5); c=m.mix('#0c1218','#26323a',n); c=m.mix(c,'#c6d2d6',s*.75); m.col=m.mix(c,'#d8a8a4',((m.z+(n-.5)*.10).step(-.10,-.20)*m.y.abs().step(.75,.55)).max(m.x.step(1.0,1.2)*.8)*m.noise(5).step(.46,.60)*.75); m.rough=.26+n*.22; m.bump=n*.5+s*.35; m.depth=.014; k=m.done()
    t=np.linspace(0,1,48); x=.95-2.2*t; W=curve([(0,.14),(.05,.33),(.16,.55),(.32,.66),(.5,.62),(.7,.42),(.86,.20),(.96,.06),(1,.015)])(t); H=curve([(0,.10),(.06,.20),(.2,.32),(.4,.36),(.6,.29),(.8,.16),(.95,.05),(1,.015)])(t); B_=curve([(0,.10),(.08,.20),(.3,.27),(.6,.20),(.85,.09),(1,.015)])(t); o=loft('Shell',t,x,H,B_,W,0*t,84,.94,k)
    def ridges(v):
        w=np.interp(-v[:,0],-x,W); q=v[:,1]/np.maximum(w,.02); e=sum(np.exp(-((q-c0)/.045)**2) for c0 in(-.96,-.66,-.34,0,.34,.66,.96)); v=v.copy(); v[:,2]+=(v[:,2]>-.02)*e*.055*np.clip(w*2.2,0,1)*np.sqrt(np.clip(1-q*q*.9,0,1)); return v
    move(o,ridges); ob=[o,head(1.54,.96,.235,.225,.03,k,.05)]+eyes(1.31,.190,.085,.046,simple('Lid','#46545c',.4),eye('LEye','#06080a','#241c16',.40,.55,'#050607',.0))
    ob+=flipper([(.62,.42,-.05),(.80,.86,-.07),(.62,1.42,-.13),(.20,1.92,-.20),(-.16,2.16,-.24)],[(.20,.46,-.07),(.30,.82,-.09),(.18,1.30,-.14),(-.04,1.78,-.20),(-.20,2.13,-.24)],k,.060,lambda y:(ss(.40,.86,y),0*y))
    ob+=flipper([(-.62,.32,-.06),(-.90,.66,-.09),(-1.24,.86,-.11),(-1.40,.86,-.12)],[(-.86,.14,-.07),(-1.12,.36,-.09),(-1.34,.60,-.11),(-1.44,.82,-.12)],k,.040,lambda y:(0*y,ss(.28,.86,y)),14,6)
    finish(ob,'leatherback','creatures',1024,(.44,-.05),((.9,-1,.5),(.5,-.9,-.12)))
def manta():
    m=Mat('Manta'); ay=m.y.abs(); n=m.noise(5,5); top=m.z.step(-.012,.012); sh=(m.x+ay*.55+(n-.5)*.10-.42).abs().step(.13,.03)*ay.step(.16,.30)*ay.step(.78,.52); up=m.mix(m.mix('#0a0d12','#1e2730',n),'#c8d2d6',sh*.85)
    spots=m.cells(5.5).step(.15,.10)*m.x.step(.05,-.05)*ay.step(.55,.40); gill=(((m.x*13).frac()-.5).abs().step(.16,.06))*m.x.step(-.06,-.02)*m.x.step(.36,.32)*(ay-.19).abs().step(.075,.055); dn=m.mix(m.mix('#dfe6e6','#f8faf8',n),'#4a565e',ay.step(.70,1.15).max(m.x.step(-.25,-.55)*.5)); dn=m.mix(dn,'#0c1014',spots.max(gill)); c=m.mix(dn,up,top.max(m.x.step(.60,.68)*(ay-.26).abs().step(.0,.05))); mouth=m.x.step(.585,.60)*ay.step(.235,.21); m.col=m.mix(c,'#07090b',mouth); m.rough=.34+n*.2; m.bump=n*.5+(1-gill*(1-top))*.6; m.depth=.012; k=m.done()
    q=np.linspace(-1,1,57); a=np.abs(q); le=curve([(0,.64),(.10,.635),(.19,.615),(.30,.52),(.5,.36),(.75,.02),(.92,-.30),(1,-.46)])(a); te=curve([(0,-.64),(.10,-.60),(.22,-.42),(.4,-.28),(.6,-.24),(.8,-.32),(.93,-.43),(1,-.48)])(a); th=curve([(0,.165),(.14,.145),(.25,.095),(.45,.052),(.75,.022),(1,.003)])(a); an=np.arange(30)/30*TAU; cc=.5+.5*np.cos(an); sh_=np.sin(an)*(.55+.75*cc)*np.where(np.sin(an)>0,1,.72)
    P=np.stack([te[:,None]+(le-te)[:,None]*cc,np.broadcast_to((q*1.32)[:,None],(57,30)),th[:,None]*sh_[None]-(a**2)[:,None]*.05],-1); K=np.zeros((57,30,4)); K[...,1]=(np.clip((a-.20)/.80,0,1)**1.15)[:,None]; ob=[grid('Wing',P,k,K,None,None,True,True)]
    for s in(1,-1):
        g=np.linspace(0,1,12); inn=np.stack([.54+.42*g,s*(.215-.03*g+.02*np.sin(g*3)),.03-.11*g**1.6],-1); out=inn+np.stack([-.02*g,s*(.055+.05*np.sin(np.pi*np.clip(g*.9+.05,0,1))),-.04-.12*np.sin(np.pi*np.clip(g*.85+.1,0,1))],-1); ob.append(sheet('Horn',inn,out,k,5,.022,0,0,0))
    ob+=eyes(.525,.292,.012,.030,simple('Lid','#10151a',.3),eye('MEye','#05070a','#2c2a22',.38,.55,'#060708',.0))
    g=np.linspace(0,1,20); ob.append(tube('Tail',np.stack([-.58-1.15*g,0*g,.01-.03*g],-1),.026*(1-.88*g)+.002,8,k)); b=np.linspace(0,1,8); ob.append(sheet('Dorsal',np.stack([-.46-.15*b,0*b,.045-.01*b],-1),np.stack([-.55-.12*b,0*b,.125-.055*b],-1),k,4,.012,0,0,0)); finish(ob,'manta','creatures',1024,(.26,0),((1,-.9,.6),(.8,-.8,-.55)))
def sunfish():
    m=Mat('Mola'); n=m.noise(3.2,5,.6,warp=.5); az=m.z.abs(); c=m.mix('#5c6b74','#a9b6ba',n.step(.34,.66)); c=m.mix(c,'#dfe6e4',m.noise(6.5,3).step(.54,.64)*.55); c=m.mix(c,'#39464e',(m.z+(n-.5)*.3).step(.18,.62)*.55); c=m.mix(c,'#3a464d',az.step(.60,1.10)*.7); gill=((m.x-.17)**2+(m.z+.02)**2)**.5; m.col=m.mix(c,'#20282c',gill.step(.040,.022)*m.y.abs().step(.05,.09)); m.rough=.36+n*.2; m.bump=m.noise(26,3)*.5+m.cells(40)*.3+n*.5; m.depth=.012; k=m.done()
    t=np.linspace(0,1,40); x=.66-1.22*t; pr=lambda p:curve(p)(t); ob=[loft('Body',t,x,pr([(0,.035),(.04,.11),(.14,.25),(.32,.40),(.55,.48),(.8,.46),(1,.41)]),pr([(0,.040),(.04,.10),(.14,.23),(.32,.39),(.55,.48),(.8,.46),(1,.41)]),pr([(0,.030),(.04,.075),(.14,.14),(.32,.185),(.55,.165),(.8,.085),(1,.022)]),0*t,40,.94,k)]
    for s in(1,-1):
        g=np.linspace(0,1,14); base=np.stack([-.16-.36*g,0*g,s*(.46-.05*g)],-1); tip=np.stack([-.50-.13*g,0*g,s*(1.20-.10*g**2)],-1); f=sheet('Tall',base,tip,k,14,.040,0,0,0,curl=(-.05,0,0)); z=np.abs(points(f)[:,2]); K=np.zeros((len(z),4)); K[:,2]=5*ss(.40,1.25,z)**1.1; setattr_(f,'K',K); ob.append(f)
    g=np.linspace(0,1,49); z=.43*(1-2*g); ob.append(sheet('Clavus',np.stack([-.535+0*g,0*g,z],-1),np.stack([-.66-.045*np.cos(g*TAU*4.5)*np.sin(np.pi*g)-.05*np.sin(np.pi*g),0*g,z*1.02],-1),k,6,.022,0,0,0)); K=attr(ob[-1],'K').copy(); K[:,2]=1.2*ss(-.54,-.72,points(ob[-1])[:,0]*1.) if 0 else 1.2*ss(.54,.72,-points(ob[-1])[:,0]); setattr_(ob[-1],'K',K)
    for s in(1,-1): h=np.linspace(0,1,9); ob.append(sheet('Pec',np.stack([.12-.02*h,s*(.178+0*h),-.05+.12*h],-1),np.stack([-.06-.05*np.sin(np.pi*h),s*(.245+0*h),-.08+.19*h],-1),k,6,.012,.5,0,7))
    a=np.linspace(0,TAU,21); ob.append(tube('Lip',np.stack([.655+0*a,.030*np.cos(a),.040*np.sin(a)-.002],-1),.013,8,simple('Lip','#8d989b',.35),caps=False)); ob.append(ball('Mouth',(.640,0,-.002),.032,(1,0,0),simple('MouthIn','#120c0c',.5),seg=14,rings=8,cut=.6)); ob+=eyes(.445,.118,.075,.038,simple('Lid','#8a979b',.35),eye('SEye','#0a0c10','#5a6a70',.36,.52,'#d8dedc',.0)); finish(ob,'sunfish','creatures',1024,(0,0),((.5,-1,.12),(1,-.6,.15)))
if __name__=='__main__': run(dict(loggerhead=loggerhead,leatherback=leatherback,manta=manta,sunfish=sunfish))
