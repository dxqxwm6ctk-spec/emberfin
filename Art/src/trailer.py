# Cuts the trailer from film.sh clips to trailer_score.wav.  python trailer.py g|i  ->  Build/trailer/Emberfin-play.mp4 | Emberfin-iphone.mp4
import sys, os, subprocess, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..')); K=sys.argv[1]; DRAFT='draft' in sys.argv; B='Build/trailer/'
W,H=(1920,1080) if K=='g' else (1920,886); FPS=30; BAR=240/104
# bar, length in bars, level, second in the clip
E=dict(g=[(0,2,3,9.75),(2,1,41,25.9),(3,.5,146,29.15),(3.5,.5,27,24.4),(4,.5,63,31.0),(4.5,.5,14,20.75),(5,1.5,75,40.2-BAR),(6.5,.5,86,25.4),(7,1,86,32.5),(8,.5,99,36.1),(8.5,.5,183,44.0),(9,.5,146,44.1),(9.5,.5,111,34.4),(10,1,63,20.2),(11,.5,14,22.2),(11.5,.5,52,27.2)],
 i=[(0,2,3,9.95),(2,1,27,29.9),(3,.5,111,37.6),(3.5,.5,99,44.5),(4,.5,63,29.45),(4.5,.5,146,40.12),(5,1.5,75,30.6-BAR),(6.5,.5,86,27.9),(7,1,86,35.9),(8,.5,52,22.0),(8.5,.5,146,41.9),(9,.5,14,28.1),(9.5,.5,63,27.0),(10,1,99,38.5),(11,.5,14,38.9),(11.5,.5,75,32.75)])[K]
END=12*BAR; T=31.6 if K=='g' else 29.9
# from bar, to bar, words
TITLES=[(.35,1.9,['Eat small.']),(2.52 if K=='g' else 2.1,3.94,['Dodge what','hunts you.']),(4.0,4.5,['Grow big.']),(6.08,7.9,['Light up','the sea.']),(8.05,9.95,['Eighteen seas.','216 dives.'])]
F='Docs/design-system/project/fonts/Lumivore-Display.ttf'; S=int(H*.118); font=ImageFont.truetype(F,S); out=lambda k:1-(1-min(max(k,0),1))**4
shade=np.zeros((H,W,1),np.float32); yy,xx=np.mgrid[0:H,0:W]; shade[...,0]=.62*np.clip((yy/H-.45)/.55,0,1)**1.2*np.clip(1.15-xx/W*1.35,0,1)
def line(words):
    im=Image.new('L',(W,int(S*1.35)),0); ImageDraw.Draw(im).text((0,int(S*.08)),words,font=font,fill=255); return np.asarray(im,np.float32)/255
lines={w:line(w) for t in TITLES for w in t[2]}; CREAM=np.array([255,242,200],np.float32); INK=np.array([5,10,51],np.float32)
def titles(fr,t):
    for a,b,ws in TITLES:
        a*=BAR;b*=BAR
        if not a<=t<b: continue
        g=min(1,(t-a)/.25)*min(1,(b-t)/.2); fr=fr.astype(np.float32); h2=int(H*.45); w2=int(W*.86); sh=shade[h2:,:w2]*g; fr[h2:,:w2]=fr[h2:,:w2]*(1-sh)+INK*sh; x=int(W*.055); y0=int(H*.90)-int(S*1.12)*len(ws)
        for i,w in enumerate(ws):
            m=lines[w]; h=m.shape[0]; k=out((t-a-.10*i)/.5); dy=int((1-k)*h); r=np.zeros_like(m); r[dy:]=m[:h-dy]; r=r*min(1,(b-t)/.2); y=y0+int(i*S*1.12); p=fr[y:y+h,x:W]; q=r[:p.shape[0],:W-x,None]; fr[y:y+h,x:W]=p*(1-q)+CREAM*q
    return fr
def clip(level,at,n): 
    p=subprocess.Popen(['ffmpeg','-loglevel','error','-ss',f'{at:.4f}','-i',f'{B}{K}_{level}/video.mp4','-frames:v',str(n),'-f','rawvideo','-pix_fmt','rgb24','-'],stdout=subprocess.PIPE)
    for _ in range(n):
        d=p.stdout.read(W*H*3)
        if len(d)<W*H*3: print('SHORT',level,at); break
        yield np.frombuffer(d,np.uint8).reshape(H,W,3)
    p.stdout.close(); p.wait()
def card(n):
    if K!='g': yield from clip(-1,.5,n); return
    art=Image.open('Art/out/store/pc_feature.jpg').convert('RGB'); f=ImageFont.truetype(F,230); w=f.getlength('Emberfin'); m=Image.new('L',(W,330),0); ImageDraw.Draw(m).text(((W-w)/2,20),'Emberfin',font=f,fill=255); m=np.asarray(m,np.float32)/255; ms=np.asarray(Image.fromarray((m*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(14)),np.float32)/255
    f2=ImageFont.truetype(F,58); s2=Image.new('L',(W,90),0); ImageDraw.Draw(s2).text(((W-f2.getlength('Eat small. Grow big.'))/2,8),'Eat small. Grow big.',font=f2,fill=255); s2=np.asarray(s2,np.float32)/255
    for i in range(n):
        t=i/FPS; z=1.10-.055*out(t/3.6); cw,ch=1920/z,1080/z; fr=np.asarray(art.crop(((1920-cw)/2,(1080-ch)*.7,(1920+cw)/2,(1080-ch)*.7+ch)).resize((W,H),Image.BICUBIC),np.float32)*(.80+.0*t); k=out(t/.6); dy=int((1-k)*330); y=235
        for mm,c in((ms*.55,INK),(m,CREAM)): r=np.zeros_like(mm); r[dy:]=mm[:330-dy]; fr[y:y+330]=fr[y:y+330]*(1-r[...,None])+c*r[...,None]
        q=s2[...,None]*min(1,max(0,(t-.55)/.35)); fr[y+300:y+390]=fr[y+300:y+390]*(1-q)+CREAM*q; e=min(1,(n-i)/12) if n-i<12 else 1; yield fr*e
name=B+('Emberfin-play' if K=='g' else 'Emberfin-iphone'); N=round(T*FPS)
v=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','30','-i','-','-c:v','libx264','-preset','veryfast' if DRAFT else 'fast','-crf','16','-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-vf','scale=out_color_matrix=bt709',name+'.v.mp4'],stdin=subprocess.PIPE)
R=48000; fx=np.zeros((int(T*R)+R,2),np.float32); i=0
for bar,L,lv,at in E+[(12,(T-END)/BAR,None,0)]:
    e=min(N,round((bar+L)*BAR*FPS)); n=e-i
    for k,fr in enumerate(card(n) if lv is None else clip(lv,at,n)): f=titles(fr,(i+k)/FPS); v.stdin.write((f if f.dtype==np.uint8 else np.clip(f,0,255).astype(np.uint8)).tobytes())
    if lv is not None: 
        a=np.memmap(f'{B}{K}_{lv}/audio.f32',np.float32,'r').reshape(-1,2); s=np.array(a[int(at*R):int(at*R)+n*1600]); f=960; s[:f]*=np.linspace(0,1,f)[:,None]; s[-f:]*=np.linspace(1,0,f)[:,None]; fx[i*1600:i*1600+len(s)]+=s
    i=e
v.stdin.close(); v.wait(); fx[:int(T*R)].tofile(name+'.f32')
subprocess.run(['ffmpeg','-y','-loglevel','error','-i',name+'.v.mp4','-i',B+'score.wav','-f','f32le','-ar','48000','-ac','2','-i',name+'.f32','-filter_complex',f'[1:a]aresample=48000,volume=0.9[m];[2:a]volume=0.8[s];[m][s]amix=inputs=2:normalize=0,atrim=0:{T},afade=t=out:st={T-.7:.2f}:d=0.7,loudnorm=I=-14:TP=-1.5:LRA=9,aresample=48000[o]','-map','0:v','-map','[o]','-c:v','copy','-c:a','aac','-b:a','256k','-movflags','+faststart',name+'.mp4'],check=True); os.remove(name+'.v.mp4'); os.remove(name+'.f32'); print('frames',i,'of',N)
