import numpy as np, json; from PIL import Image; from scipy.ndimage import gaussian_filter as G
col=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
def scene(out,W,H,top,mid,deep,items,lights,rays,seed,sun,dark=0):
    yy,xx=np.mgrid[0:H,0:W].astype(np.float32); xx/=H; yy/=H; A=W/H
    noise=np.asarray(Image.open('../out/tex/noise.png').resize((W,H),Image.BICUBIC)).astype(np.float32)/255
    t=yy[...,None]; sea=np.where(t<.45,col(top)*(1-t/.45)+col(mid)*(t/.45),col(mid)*(1-(t-.45)/.55)+col(deep)*((t-.45)/.55)); im=sea*(.82+.4*noise)[...,None]
    d=np.hypot((xx-A*sun[0])*.75,yy+.05); im+=np.exp(-(d/.55)**1.5)[...,None]*col('c8fff6')*sun[1]
    an=np.arctan2(xx-A*sun[0]*.9,yy+.45); r=sum(np.cos(an*w+p)*q for w,p,q in((19,1,.5),(33,2.2,.3),(57,.4,.25))); R=(np.clip(r,0,1)**1.3*np.clip(1.05-yy,0,1))[...,None]*col('9ffff0')*rays
    im+=R*.6
    for it in items:   # file,cx,bottomY,height,fog,blur,mult
        f,cx,by,h,fog,bl,mu=it[:7]; p=Image.open(f'../out/{f}.png').convert('RGBA'); hh=int(h*H); ww=int(p.width*hh/p.height)
        if len(it)>7 and it[7]: p=p.transpose(Image.FLIP_LEFT_RIGHT)
        p=p.resize((ww,hh),Image.LANCZOS); cv=Image.new('RGBA',(W,H)); cv.paste(p,(int(cx*W-ww/2),int(by*H-hh))); F=np.asarray(cv).astype(np.float32)/255; a=F[...,3]; c=F[...,:3]
        if bl: a=G(a,bl); c=G(c*F[...,3:],(bl,bl,0))/(a[...,None]+1e-4)
        c=np.clip(c,0,1)*mu; 
        for (x,y,cc,rr,s) in lights: c=c+np.clip(c,0,1)*np.exp(-(np.hypot(xx-x*A,yy-y)/(rr*3.2))**1.6)[...,None]*col(cc)*s*1.1
        c=c*(1-fog)+sea*fog; im=im*(1-a[...,None])+c*a[...,None]
        if f=='BREAK': pass
    im+=R*.35
    for (x,y,cc,rr,s) in lights: q=np.hypot(xx-x*A,yy-y); im+=np.exp(-(q/rr)**1.25)[...,None]*col(cc)*s*.42+np.exp(-(q/(rr*.22))**2)[...,None]*(col(cc)*.4+.6)*s*(1.2 if len(cc)==6 and s>.7 else 0)
    rng=np.random.default_rng(seed); 
    for i in range(110):
        x,y=rng.uniform(0,A),rng.uniform(0,1); q=rng.uniform(.0012,.004) if i>12 else rng.uniform(.01,.022); s=rng.uniform(.2,.8) if i>12 else .13; x0,x1=max(0,int((x-q*3)*H)),int((x+q*3)*H)+1; y0,y1=max(0,int((y-q*3)*H)),int((y+q*3)*H)+1; im[y0:y1,x0:x1]+=(np.exp(-((xx[y0:y1,x0:x1]-x)**2+(yy[y0:y1,x0:x1]-y)**2)/q**2)*s)[...,None]*col('e6fff6')
    b=np.clip(im-.75,0,None); im+=G(b,(H*.03,H*.03,0))*.7; im*=(1-.5*np.clip(np.hypot((xx/A-.5),(yy-.5))-.42,0,1)*2)[...,None]; im=im/(1+np.clip(im-.85,0,None)*.75); l=im.mean(-1,keepdims=True); im=np.clip(l+(im-l)*1.14,0,1); im=im+(im*im*(3-2*im)-im)*.3
    Image.fromarray((np.clip(im,0,1)*255).astype('uint8')).save(out,quality=93)
E='env/'
import sys
AX,AB,AH=.74,1.02,1.18
q=np.asarray(Image.open('../out/st_angler.png').convert('RGBA')).astype(float); m=(q[...,:3].min(-1)>215)&(q[...,3]>200); m[int(q.shape[0]*.4):]=False; ly,lx=[v.mean() for v in np.nonzero(m)]; LX=AX+(lx/q.shape[1]-.5)*AH*1080/1920; LY=AB-AH+ly/q.shape[0]*AH; print('lure',LX,LY)
if 'ios' in sys.argv:
 scene('../out/store_ios.jpg',2868,1320,'36c9dd','0f78b4','0b2f78',[
  (E+'reef_arch',.80,.98,.50,.72,5,1),(E+'reef_b',.16,1.0,.42,.66,5,1),(E+'ruin',.47,.95,.40,.74,5,1),(E+'bed_reef',.25,1.08,.34,.42,3,.9),(E+'bed_reef',.75,1.08,.34,.42,3,.9),
  (E+'reef_a',.90,1.05,.36,.12,0,.95),(E+'reef_c',.40,1.06,.26,.16,0,.95),(E+'bed_reef',.17,1.24,.40,.03,0,.92),(E+'bed_reef',.63,1.24,.40,.03,0,.92),(E+'bed_reef',1.09,1.24,.40,.03,0,.92),
  ('st_grouper',.90,.66,.52,.22,2,.95),('st_moon',.70,.50,.30,.04,0,1),('st_ember',.60,.86,.24,.02,0,1),
  ('st_sprat1',.735,.76,.20,0,0,1),('st_sprat2',.79,.67,.19,.02,0,1),('st_sprat1',.83,.80,.18,.02,0,1),('st_sprat2',.765,.88,.17,.02,0,1),('st_sprat1',.875,.90,.16,.04,0,1),
  ('st_lumi',.545,.83,.66,0,0,1.04),(E+'coral_branch',.02,1.25,.60,.0,16,.22),(E+'coral_fan',.985,1.28,.62,.0,18,.2)],
  [],.42,2,(.70,.8))
if 'android' in sys.argv:
 scene('../out/store_android.jpg',1920,1080,'14306e','0a1b52','040a26',[
  (E+'ribs',.30,.93,.42,.62,4,1),(E+'abyss_a',.86,.98,.44,.60,4,1),(E+'bed_abyss',.5,1.10,.55,.40,3,.85),
  (E+'abyss_b',.20,1.05,.26,.12,0,.9),(E+'glowpoly',.52,1.04,.24,.08,0,.9),(E+'bed_abyss',.30,1.26,.44,.02,0,.8),(E+'bed_abyss',1.0,1.26,.44,.02,0,.8),
  ('st_angler',AX,AB,AH,0,0,.95),('st_lumi2',.36,.92,.50,0,0,1.05),(E+'coral_fan',.0,1.3,.66,0,14,.12)],
  [(LX,LY,'7dffe6',.10,1.0),(.42,.66,'ffb54a',.13,.30)],.10,4,(.45,.18))
