# Cuts the social film.  python social_cut.py v|p|w [now]     v 1080x1920, p 1080x1350, w 1920x1080
# Each shape comes with music and effects, with effects only, and silent.
import sys, os, subprocess, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Build/social')); K=sys.argv[1]; NOW='now' in sys.argv; W,H={'v':(1080,1920),'p':(1080,1350),'w':(1920,1080)}[K]; SRC='w' if K=='w' else 'v'; T=21.5; N=645
SHOTS=[('A',0,120),('B',120,20),('C',165,45),('D',210,120),('E',330,90),('F',420,88),('G',525,120)]
F='../../Docs/design-system/project/fonts/Lumivore-Display.ttf'; CREAM=np.array([255,242,200],np.float32); INK=np.array([2,6,18],np.float32); sm=lambda a,b,x:(lambda k:k*k*(3-2*k))(min(max((x-a)/(b-a),0),1)); out=lambda k:1-(1-min(max(k,0),1))**4
off=lambda t:0 if K!='p' else 110+110*sm(1.7,2.9,t) if t<4 else 430 if t<5 else 285 if t<14 else 250-105*sm(15.4,15.9,t) if t<17.2 else 285      # where the 4:5 window looks, a small tilt while the face appears
S1={'v':112,'p':104,'w':96}[K]
def Y(v,p,w): return {'v':v,'p':p,'w':w}[K]
XL,XR=(.5,.5) if K!='w' else (.205,.765); cta='Out now on the App Store and Google Play' if NOW else 'Coming soon to the App Store and Google Play'
# from, to, words, size, centre x, centre y
TX=[(.35,2.05,'Follow the light.',S1,XL,Y(.135,.085,.27)),(2.75,3.95,'Bad idea.',S1,XR,Y(.135,.07,.27)),(6.05,6.97,'Lucky.',S1,XR,Y(.16,.10,.42)),(11.45,12.5,'Eighteen seas. 216 dives.',Y(78,74,72),.5,Y(.655,.80,.885)),
    (14.2,15.35,'Follow the light.',S1,XL,Y(.115,.075,.27)),(15.8,16.72,'Bad idea.',S1,XR if K!='w' else .81,Y(.115,.065,.27)),(17.85,20.95,'Emberfin',Y(216,206,190),.5,Y(.235,.15,.17)),(18.25,20.95,'Eat small. Grow big.',Y(66,64,56),.5,Y(.315,.262,.305)),(18.75,20.95,cta,Y(42,42,40),.5,Y(.362,.322,.372))]
def art(w,s,x):
    f=ImageFont.truetype(F,s); L=f.getlength(w); assert L<W*.92,(w,L); im=Image.new('L',(W,int(s*1.5))); ImageDraw.Draw(im).text((min(max(W*x-L/2,W*.04),W*.96-L),s*.14),w,font=f,fill=255); g=im.filter(ImageFilter.GaussianBlur(s*.16)); return np.asarray(im,np.float32)/255,np.asarray(g,np.float32)/255
ART=[art(w,s,x) for _,_,w,s,x,_ in TX]
def titles(fr,t):
    for (a,b,w,s,x,y),(m,g) in zip(TX,ART):
        if not a<=t<b: continue
        h=m.shape[0]; e=out((t-a)/.55); q=min(1,(t-a)/.16)*min(1,(b-t)/.16); dy=int((1-e)*s*.55); r=np.zeros_like(m); r[dy:]=m[:h-dy]; z=np.zeros_like(g); z[dy:]=g[:h-dy]; y0=int(H*y-h/2); p=fr[y0:y0+h]; p=p*(1-.5*q*z[...,None])+INK*(.5*q*z[...,None]); fr[y0:y0+h]=p*(1-q*r[...,None])+CREAM*(q*r[...,None])
    return fr
rg=np.random.default_rng(1); GR=[rg.normal(0,1.7,(H,W,1)).astype(np.float32) for _ in range(9)]; yy,xx=np.mgrid[0:H,0:W]; VG=(1-.20*np.clip(((xx/W-.5)**2+(yy/H-.5)**2)*2-.12,0,1))[...,None].astype(np.float32)
def frame(i):
    t=i/30; fr=np.zeros((H,W,3),np.float32)
    for s,a,n in SHOTS:
        if a<=i<a+n:
            im=Image.open(f'{SRC}_{s}/{i-a:04d}.jpg').convert('RGB'); w,h=im.size; o=off(t)*h/1920; box=[0,o,w,o+h*(1350/1920 if K=='p' else 1)]; z=1; jx=jy=0; u=(i-a)/30
            if s=='D': z=1+.07*np.exp(-(u%.5)*17)
            if s=='C': k=np.exp(-u*6)*.012; z=1.02; jx=k*w*np.sin(u*70); jy=k*w*np.sin(u*91)
            if s=='E' and u>1.4: z=1+.05*np.exp(-(u-1.4)*7)
            cw,ch=box[2]-box[0],box[3]-box[1]; cx,cy=cw/2+jx,(box[1]+box[3])/2+jy; b=(cx-cw/2/z,cy-ch/2/z,cx+cw/2/z,cy+ch/2/z); fr=np.asarray(im.resize((W,H),Image.BICUBIC,box=(max(b[0],0),max(b[1],0),min(b[2],w),min(b[3],h))),np.float32)*VG
    fr=titles(np.array(fr),t); return np.clip(fr+GR[(i*5)%9]*(1 if any(a<=i<a+n for _,a,n in SHOTS) else .35),0,255).astype(np.uint8)
if __name__=='__main__':
    if 'still' in sys.argv: [Image.fromarray(frame(int(float(q)*30))).save(f'st_{K}_{q}.jpg',quality=90) for q in sys.argv[sys.argv.index('still')+1:]]; sys.exit()
    D='out-now/' if NOW else ''; os.makedirs('final/'+D,exist_ok=True); nm='final/'+D+'Emberfin-ad-'+{'v':'9x16','p':'4x5','w':'16x9'}[K]; ff=['ffmpeg','-y','-loglevel','error']; q=nm+'-silent.mp4'
    p=subprocess.Popen(ff+['-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','30','-i','-','-c:v','libx264','-preset','medium','-threads','6','-crf','17','-maxrate','18M','-bufsize','24M','-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-vf','scale=out_color_matrix=bt709','-movflags','+faststart',q],stdin=subprocess.PIPE)
    for i in range(N): p.stdin.write(frame(i).tobytes())
    p.stdin.close(); p.wait()
    for tag,fc,inp in(('music','[1:a]volume=0.95[m];[2:a]volume=0.80[s];[m][s]amix=inputs=2:normalize=0,',['-i','music.wav','-i','effects.wav']),('effects','[1:a]',['-i','effects.wav'])):
        subprocess.run(ff+['-i',q]+inp+['-filter_complex',fc+f'loudnorm=I={-14 if tag=="music" else -17}:TP=-1.5:LRA=11,aresample=48000[o]','-map','0:v','-map','[o]','-c:v','copy','-c:a','aac','-b:a','256k','-t',str(T),'-movflags','+faststart',f'{nm}-{tag}.mp4'],check=True)
    print(nm,'done')
