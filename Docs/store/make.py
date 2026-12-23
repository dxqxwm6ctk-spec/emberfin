# Builds every store screenshot as an HTML page and exports it to PNG with headless Chrome. Usage: python make.py [i|p|d|g ...]
import sys, os, subprocess, pathlib, concurrent.futures as cf
from PIL import Image
ROOT=pathlib.Path(__file__).resolve().parents[2]; CAP=ROOT/'Build/store'; OUT=ROOT/'Build/store/final'; TMP=ROOT/'Build/store/html'; OUT.mkdir(exist_ok=True); TMP.mkdir(exist_ok=True)
FONT=(ROOT/'Docs/design-system/project/fonts').as_uri()
CHROME=r'C:\Program Files\Google\Chrome\Application\chrome.exe'
SIZE={'i':(2868,1320),'p':(2752,2064),'d':(2853,2007),'g':(1920,1080)}
# Apple shows ten, Google Play eight. (kind, headline, line, {device: capture}); kind play = full-bleed gameplay, menu = framed screen
D='_deep/' # the deep's pictures: film.sh stills, same frame in every size
def deep(f): return {k:k+D+f for k in 'ipdg'}
S=[('play','Eat small.<br>Grow big.','Start as the littlest fish in the sea.',dict(i='i_04/L04_14',p='p_04/L04_08',d='d_04/L04_13',g='g_04/L04_07')),
('play','Swim into<br>the Deep.','27 real sea animals to meet.',deep('01951_sperm_whale')),
('top','Swim with<br>turtles.','Stay close and your light comes back.',deep('00511_turtle')),
('play','Find the<br>hidden garden.','The Deep opens as you explore it.',deep('03991_garden')),
('play','Escape the<br>giant squid.','It is watching your light.',deep('04981_squid')),
('play','Light up<br>the sea.','Fill the Bloom and eat anything.',dict(i='i_09/L15_bloom',p='p_04/L04_bloom',d='d_16/L64_bloom',g='g_16/L64_bloom')),
('menu','Choose how<br>you change.','A new power every time you grow.',dict(i='i_16/L64_draft',p='p_09/L15_17',d='d_16/L64_draft',g='g_04/L04_draft')),
('play','Eighteen<br>seas to cross.','216 dives, each with its own goal.',dict(i='i_dawn/L97_18',p='p_dawn/L97_end',d='d_dawn/L97_17',g='g_dawn/L97_09')),
('play','Come back<br>after dark.','Every sea has a night of its own.',dict(i='i_nrose/L181_11',p='p_nrose/L181_12',d='d_nrose/L181_08')),
('menu','Find<br>your fish.','Five heroes. Five ways to swim.',dict(i='i_menus/fish',p='p_menus/fish',d='d_menus/fish'))]
def html(d,k,h,l,cap):
    W,H=SIZE[d]; u=min(H/1080,W/1920); f=round((132 if d!='g' else 124)*u); src=(CAP/(cap+'.png')).as_uri(); m=round(90*u)
    base=f"<!DOCTYPE html><meta charset=utf-8><style>@font-face{{font-family:D;src:url({FONT}/Lumivore-Display.ttf)}}@font-face{{font-family:T;src:url({FONT}/Lumivore-Text.ttf)}}*{{margin:0;box-sizing:border-box}}body{{width:{W}px;height:{H}px;overflow:hidden;background:#050a33;position:relative}}h1{{font:800 {f}px/{round(f*.96)}px D;letter-spacing:-{f*.032:.1f}px;color:#fff2c8}}p{{font:600 {round(f*.31)}px/{round(f*.42)}px T;color:#e8f7fb;margin-top:{round(f*.24)}px}}img{{display:block}}</style>"
    if k=='play': return base+f"<img src='{src}' style='position:absolute;inset:0;width:{W}px;height:{H}px'><div style='position:absolute;inset:0;background:radial-gradient(ellipse {round(W*.62)}px {round(H*.80)}px at 0% 100%,rgba(5,10,51,.86) 0%,rgba(5,10,51,.58) 45%,rgba(5,10,51,0) 100%)'></div><div style='position:absolute;left:{m}px;bottom:{round(m*.9)}px'><h1>{h}</h1><p>{l}</p></div>"
    if k=='top': return base+f"<img src='{src}' style='position:absolute;inset:0;width:{W}px;height:{H}px'><div style='position:absolute;left:{m}px;top:{round(H*.2)}px'><h1>{h}</h1><p>{l}</p></div>"
    if d in 'pd':  # tablets: headline above a wide frame
        iw=round(W*.80); return base+f"<body style='background:linear-gradient(160deg,#0f7cc0 0%,#0b3a90 48%,#050a33 100%)'><div style='position:absolute;left:{m}px;top:{m}px;display:flex;align-items:flex-end;gap:{m}px'><div><h1>{h.replace('<br>',' ')}</h1><p>{l}</p></div></div><img src='{src}' style='position:absolute;right:{m}px;left:{m}px;width:{W-2*m}px;top:{round(H*.27)}px;border-radius:{round(48*u)}px;box-shadow:0 {round(30*u)}px {round(90*u)}px rgba(3,6,30,.6)'></body>"
    iw=round(W*.615); ih=round(iw*H/W); f2=round(f*(.86 if d=='i' else .74)); return base+f"<body style='background:linear-gradient(115deg,#0f7cc0 0%,#0b3a90 45%,#050a33 100%)'><div style='position:absolute;left:{m}px;top:0;height:{H}px;width:{round(W*.32)}px;display:flex;flex-direction:column;justify-content:center'><h1 style='font-size:{f2}px;line-height:{round(f2*.98)}px'>{h}</h1><p style='font-size:{round(f2*.32)}px;line-height:{round(f2*.42)}px'>{l}</p></div><img src='{src}' style='position:absolute;right:{round(W*.032)}px;top:{round((H-ih)/2)}px;width:{iw}px;height:{ih}px;border-radius:{round(40*u)}px;box-shadow:0 {round(30*u)}px {round(90*u)}px rgba(3,6,30,.6)'></body>"
def one(a):
    d,n=a; k,h,l,c=S[n]; k='top' if 'squid' in c[d] else k; f=sorted(CAP.glob(c[d]+'*.png')); assert f,('no capture',c[d]); c=dict(c,**{d:f[0].relative_to(CAP).with_suffix('').as_posix()}) if not (CAP/(c[d]+'.png')).exists() else c; W,H=SIZE[d]; at=sum(d in q[3] for q in S[:n])+1; name=f"{dict(i='iphone',p='ipad',d='duo',g='play')[d]}_{at:02d}"; p=TMP/(name+'.html'); p.write_text(html(d,k,h,l,c[d]),encoding='utf8'); o=OUT/(name+'.png')
    subprocess.run([CHROME,'--headless=new','--disable-gpu','--hide-scrollbars','--allow-file-access-from-files',f'--user-data-dir={TMP/("prof_"+name)}',f'--window-size={W},{H}','--force-device-scale-factor=1',f'--screenshot={o}',p.as_uri()],capture_output=True,timeout=60)
    im=Image.open(o).convert('RGB'); assert im.size==(W,H),(name,im.size); im.save(o); return name
if __name__=='__main__':
    with cf.ThreadPoolExecutor(1) as ex: print(*ex.map(one,[(d,n) for d in (sys.argv[1:] or 'ipdg') for n in range(len(S)) if d in S[n][3]]))
    # Google Play feature graphic, 1024 x 500
    Image.open(ROOT/'Art/out/store/feature_art.jpg').convert('RGB').resize((1024,500),Image.LANCZOS).save(OUT/'play_feature.png'); Image.open(ROOT/'Assets/Lumivore/Art/Icon/icon.png').convert('RGB').resize((512,512),Image.LANCZOS).save(OUT/'play_icon.png')
