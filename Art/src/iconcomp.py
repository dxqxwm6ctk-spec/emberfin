import numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter as G, shift
S=1024; yy,xx=np.mgrid[0:S,0:S]/S
col=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
f=Image.open('../out/lumi_icon.png').convert('RGBA').resize((1130,1130),Image.LANCZOS); cv=Image.new('RGBA',(S,S)); cv.paste(f,(-75,-45)); F=np.asarray(cv)/255.; a=F[...,3:]; fg=F[...,:3]
L=(.845,.545)                                   # the morsel of light
d=np.hypot(xx-.5,yy-.40); bg=col('0a1a5c')*(1-0)+0*xx[...,None]; k=np.clip(1-d/.78,0,1)[...,None]
bg=col('050a33')*(1-k**.8)+col('0f8fb8')*k**.8; k2=np.clip(1-d/.40,0,1)[...,None]**1.6; bg=bg*(1-k2)+col('6ff0ea')*k2
ang=np.arctan2(xx-.36,yy+.28); r=sum(np.cos(ang*w+p)*q for w,p,q in((23,1,.5),(41,2.2,.3),(67,.4,.25))); r=np.clip(r,0,1)**1.3*np.clip(1.05-yy,0,1); bg=bg+r[...,None]*col('8ffff2')*.30
sh=G(np.pad(a[...,0],0),30); bg=bg*(1-.45*shift(sh,(26,-8),order=1,mode="nearest"))[...,None]
im=bg*(1-a)+fg*a; ed=np.clip(a[...,0]-G(a[...,0],5),0,1); im+=ed[...,None]*col('9ffcff')*.55
rl=np.hypot(xx-L[0],yy-L[1]); im=im+np.exp(-(rl/.055)**2)[...,None]*1.6*col('fff2c8')+np.exp(-(rl/.15)**1.25)[...,None]*1.05*col('ffa227')
st=np.exp(-np.abs(yy-L[1])/.004-np.abs(xx-L[0])/.09)+np.exp(-np.abs(xx-L[0])/.004-np.abs(yy-L[1])/.09); im+=G(st,1.6)[...,None]*col('ffe9b0')*.9
rng=np.random.default_rng(4); sp=np.zeros((S,S))
for _ in range(34):
    x,y=rng.integers(20,S-20,2); q=rng.uniform(1.5,6); sp=np.maximum(sp,np.exp(-(((xx*S-x)**2+(yy*S-y)**2)/q**2))*rng.uniform(.3,1))
im+=sp[...,None]*col('ffe6a8')*(1-a*.9)
b=np.clip(im-.72,0,None); im=im+G(b,(26,26,0))*.9; v=1-.35*np.clip(np.hypot(xx-.5,yy-.5)-.42,0,1)*2; im*=v[...,None]
im=im/(1+np.clip(im-.85,0,None)*.7); im=np.clip(im,0,1); l=im.mean(-1,keepdims=True); im=np.clip(l+(im-l)*1.18,0,1)
o=Image.fromarray((im*255).astype(np.uint8)); o.save('../out/icon.png')
sheet=Image.new('RGB',(1024,420),(238,240,242)); x=20
from PIL import ImageDraw
for z in(360,180,96,48): m=Image.new('L',(z*4,z*4)); ImageDraw.Draw(m).rounded_rectangle((0,0,z*4,z*4),z*4*.225,fill=255); m=m.resize((z,z)); sheet.paste(o.resize((z,z),Image.LANCZOS),(x,30),m); x+=z+30
sheet.save('../preview/icon_sizes.png')
