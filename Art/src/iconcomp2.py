import numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter as G, shift
S=1024; yy,xx=np.mgrid[0:S,0:S]/S; col=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
noise=np.asarray(Image.open('../out/tex/noise.png').resize((S,S),Image.BICUBIC)).astype(float)/255
def comp(name,z,ox,oy,bg,mid,hot,c,lights,rays=.0,seed=1,rim='9ffcff',haze=.25,rimk=.5,sat=1.15,front=None):
    f=Image.open(f'../out/ic_{name}.png').convert('RGBA'); n=int(S*z); f=f.resize((n,n),Image.LANCZOS); cv=Image.new('RGBA',(S,S)); cv.paste(f,(int(ox*S),int(oy*S))); F=np.asarray(cv)/255.; a=F[...,3]; fg=F[...,:3]
    d=np.hypot(xx-c[0],yy-c[1]); k=np.clip(1-d/.85,0,1)[...,None]**1.1; k2=np.clip(1-d/.42,0,1)[...,None]**1.7; im=col(bg)*(1-k)+col(mid)*k; im=im*(1-k2)+col(hot)*k2; im*=(.78+.5*noise)[...,None]
    if rays: an=np.arctan2(xx-.42,yy+.3); r=sum(np.cos(an*w+p)*q for w,p,q in((21,1,.5),(37,2.2,.3),(61,.4,.25))); im+=(np.clip(r,0,1)**1.4*np.clip(1.0-yy*1.05,0,1))[...,None]*col('8ffff2')*rays
    im*=(1-.5*shift(G(a,34),(22,0),order=1,mode='nearest'))[...,None]
    for (x,y,cc,r,s) in lights: im+=np.exp(-(np.hypot(xx-x,yy-y)/r)**1.3)[...,None]*col(cc)*s*.35
    im=im*(1-a[...,None])+fg*a[...,None]; e=np.clip(a-G(a,6),0,1); im+=e[...,None]*col(rim)*rimk
    low=np.clip((yy-.72)/.4,0,1)*haze; im=im*(1-low[...,None])+col(bg)*low[...,None]
    for (x,y,cc,r,s) in lights:
        q=np.hypot(xx-x,yy-y); im+=np.exp(-(q/r)**1.4)[...,None]*col(cc)*s*.40
    rng=np.random.default_rng(seed); sp=np.zeros((S,S)); big=sp.copy()
    for i in range(30): x,y=rng.integers(0,S,2);q=rng.uniform(1.2,5);t=sp if i>8 else big; q=q if i>8 else rng.uniform(12,26); np.maximum(t,np.exp(-(((xx*S-x)**2+(yy*S-y)**2)/q**2))*rng.uniform(.25,.9),out=t)
    free=(1-a)[...,None]; im+=(sp*.55+big*.10)[...,None]*free*col('d8fbff')
    b=np.clip(im-.70,0,None); im+=G(b,(30,30,0))*.85+G(b,(9,9,0))*.25; im*=(1-.55*np.clip(np.hypot(xx-.5,yy-.5)-.40,0,1)*2)[...,None]; im=im/(1+np.clip(im-.82,0,None)*.75); l=im.mean(-1,keepdims=True); im=np.clip(l+(im-l)*sat,0,1); im=np.clip(im+(im*im*(3-2*im)-im)*.35,0,1)
    im+=(np.random.default_rng(1).random((S,S))-.5)[...,None]*.008; Image.fromarray((np.clip(im,0,1)*255).astype('uint8')).save(f'../out/icon_{name}.png')

import sys
J=dict(
 ember=lambda:comp('ember',1.34,-.17,-.16,'031a3f','0a6fae','4fe6ee',(.52,.34),[],.34,6,rim='bff8ff',rimk=.42,sat=1.12),
 emberface=lambda:comp('emberface',1.46,-.27,-.21,'031a3f','0a63a6','3fdcea',(.60,.30),[],.30,9,rim='bff8ff',rimk=.42,sat=1.12),
 portrait=lambda:comp('portrait',1.42,-.20,-.13,'060a30','0d4f9c','2fd0e6',(.60,.32),[],.30,3,rimk=.45),
 duel=lambda:comp('duel',1.20,-.115,-.03,'02041a','07255f','0f7f9c',(.30,.22),[(.107,.166,'7dffe6',.12,.8)],0,5,rimk=.35),
 lure=lambda:comp('lure',1.22,-0.2,-0.0,'03031c','141a5e','5a2a8a',(.70,.25),[(0.806,0.178,'ffb347',.12,.8)],0,8,rim='6fd8ff',rimk=.4),
 bite=lambda:comp('bite',1.12,-.10,-.10,'050a33','0f7fb4','6ff0ea',(.52,.36),[],.34,4,rimk=.5))
for k in sys.argv[1:]: J[k]()
