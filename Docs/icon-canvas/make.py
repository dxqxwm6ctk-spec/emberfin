import json,datetime,math,os,subprocess
AB,TR,SH,TI,LU,EM,GL,FO,TH='#050a33','#0a1a5c','#12307a','#0f8fb8','#6ff0ea','#ffa227','#fff2c8','#e8f7fb','#ff5a4e'
def bite(p): return f'''<defs><radialGradient id="{p}w" cx="815" cy="545" r="760" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#2fd0e0"/><stop offset=".38" stop-color="{TI}"/><stop offset="1" stop-color="{TR}"/></radialGradient><radialGradient id="{p}l" cx="815" cy="545" r="470" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="{EM}" stop-opacity=".95"/><stop offset=".55" stop-color="{EM}" stop-opacity=".28"/><stop offset="1" stop-color="{EM}" stop-opacity="0"/></radialGradient><linearGradient id="{p}b" x1="0" y1="200" x2="0" y2="850" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#1b3fb0"/><stop offset=".45" stop-color="#1fa8d8"/><stop offset=".8" stop-color="{LU}"/></linearGradient><clipPath id="{p}c"><path d="M-60 520C60 440 170 236 430 212C600 196 736 292 800 398C816 428 792 456 758 448C690 436 622 462 582 520C602 596 662 640 736 648C772 654 776 694 746 714C650 812 510 858 380 836C200 806 90 700 -60 672Z"/></clipPath></defs>
<rect width="1024" height="1024" fill="url(#{p}w)"/>
<g fill="{LU}" opacity=".16"><path d="M560-40L700-40L420 1064L180 1064Z"/><path d="M820-40L900-40L760 1064L620 1064Z"/><path d="M330-40L390-40L90 1064L-20 1064Z"/></g>
<path d="M196 306C214 150 370 40 590 78C538 128 512 172 520 230C404 214 300 246 196 306Z" fill="#ff7a2b"/><path d="M262 262C300 176 400 112 520 104M352 228C390 170 450 134 540 118M446 214C464 176 498 146 548 128" fill="none" stroke="{GL}" stroke-width="14" stroke-linecap="round" opacity=".75"/>
<path d="M250 812C262 930 372 984 486 962C452 920 446 880 460 836Z" fill="#ff7a2b"/>
<g clip-path="url(#{p}c)"><rect x="-60" y="180" width="900" height="700" fill="url(#{p}b)"/><path d="M-60 700C150 640 360 700 520 640C600 612 640 640 780 620L800 900L-60 900Z" fill="{GL}" opacity=".9"/><path d="M430 200C330 330 330 640 440 850L520 850C400 640 400 340 505 200Z" fill="{AB}" opacity=".20"/><rect width="1024" height="1024" fill="url(#{p}l)"/></g>
<path d="M800 398C816 428 792 456 758 448C690 436 622 462 582 520C602 596 662 640 736 648C772 654 776 694 746 714" fill="none" stroke="#ff7a2b" stroke-width="34" stroke-linecap="round" stroke-linejoin="round"/>
<path d="M338 560C250 560 176 612 168 706C262 744 356 690 372 604Z" fill="#ff7a2b"/><path d="M326 590C268 604 222 640 208 690M346 612C312 640 280 672 262 700" fill="none" stroke="{GL}" stroke-width="12" stroke-linecap="round" opacity=".75"/>
<g fill="{FO}"><circle cx="286" cy="450" r="24"/><circle cx="206" cy="476" r="19"/><circle cx="138" cy="504" r="15"/><circle cx="82" cy="530" r="11"/></g>
<circle cx="560" cy="376" r="112" fill="{FO}"/><circle cx="574" cy="382" r="86" fill="{AB}"/><circle cx="540" cy="344" r="32" fill="#fff"/><circle cx="612" cy="420" r="18" fill="{EM}"/>
<circle cx="826" cy="548" r="150" fill="{EM}" opacity=".45"/><circle cx="826" cy="548" r="106" fill="{EM}"/><circle cx="826" cy="548" r="70" fill="{GL}"/>'''
def face(p):
    fin=''.join(f'<path d="M512 330L{512+math.sin(a)*330:.0f} {420-math.cos(a)*330:.0f}" stroke="{GL}" stroke-width="13" stroke-linecap="round" opacity=".7"/>' for a in(-.26,-.13,0,.13,.26))
    eye=lambda x,s:f'<circle cx="{x}" cy="436" r="156" fill="{AB}"/><circle cx="{x}" cy="436" r="140" fill="{FO}"/><circle cx="{x+s*14}" cy="454" r="106" fill="{AB}"/><path d="M{x+s*14-78} 506A106 106 0 0 0 {x+s*14+78} 506A150 150 0 0 1 {x+s*14-78} 506Z" fill="{EM}"/><circle cx="{x+s*14-36}" cy="410" r="36" fill="#fff"/>'
    return f'''<defs><radialGradient id="{p}l" cx="512" cy="800" r="620" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="{EM}"/><stop offset=".5" stop-color="{EM}" stop-opacity=".30"/><stop offset="1" stop-color="{EM}" stop-opacity="0"/></radialGradient><linearGradient id="{p}b" x1="0" y1="180" x2="0" y2="980" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#1b3fb0"/><stop offset=".5" stop-color="#22b4dc"/><stop offset="1" stop-color="{LU}"/></linearGradient></defs>
<rect width="1024" height="1024" fill="{TR}"/><circle cx="512" cy="600" r="620" fill="{SH}"/><circle cx="512" cy="600" r="500" fill="{TI}" opacity=".55"/>
<path d="M330 300C350 120 430 20 512 6C594 20 674 120 694 300Z" fill="#ff7a2b"/>{fin}
<path d="M150 560C40 520-40 560-70 660C0 740 110 740 180 690ZM874 560C984 520 1064 560 1094 660C1024 740 914 740 844 690Z" fill="#ff7a2b"/>
<path d="M512 196C780 196 930 380 930 620C930 850 770 1000 512 1000C254 1000 94 850 94 620C94 380 244 196 512 196Z" fill="url(#{p}b)"/><path d="M512 196C780 196 930 380 930 620C930 850 770 1000 512 1000C254 1000 94 850 94 620C94 380 244 196 512 196Z" fill="url(#{p}l)" opacity=".8"/>
<path d="M270 680C340 640 684 640 754 680C790 860 660 952 512 952C364 952 234 860 270 680Z" fill="{AB}" stroke="#ff7a2b" stroke-width="34" stroke-linejoin="round"/><path d="M330 850C400 806 624 806 694 850C650 916 580 936 512 936C444 936 374 916 330 850Z" fill="{TH}"/>
<circle cx="512" cy="780" r="118" fill="{EM}" opacity=".5"/><circle cx="512" cy="780" r="84" fill="{EM}"/><circle cx="512" cy="780" r="54" fill="{GL}"/>{eye(316,1)}{eye(708,-1)}'''
def eclipse(p): return f'''<defs><radialGradient id="{p}g" cx="600" cy="430" r="700" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="{TI}"/><stop offset=".6" stop-color="{TR}"/><stop offset="1" stop-color="{AB}"/></radialGradient></defs>
<rect width="1024" height="1024" fill="url(#{p}g)"/><circle cx="590" cy="440" r="400" fill="{TI}" opacity=".55"/><circle cx="590" cy="440" r="318" fill="{LU}" opacity=".55"/><circle cx="590" cy="440" r="250" fill="{EM}"/><circle cx="590" cy="440" r="184" fill="{GL}"/>
<path d="M-20 1044V880C120 800 220 860 330 900C470 950 560 860 700 850C850 838 920 900 1044 830V1044Z" fill="{AB}"/>
<g fill="{AB}"><path d="M-30 372C60 452 120 520 176 566C120 620 60 690-30 800C110 776 214 704 270 640C360 724 480 760 590 744C740 722 850 640 890 570C900 552 884 540 866 542L770 552L872 500C886 490 884 474 872 462C800 384 690 346 580 352C450 360 350 430 270 510C210 440 110 384-30 372Z"/><path d="M400 420C440 270 560 210 700 232C654 276 640 320 650 372Z"/><path d="M470 736C480 820 560 868 650 858C614 820 606 780 612 730Z"/></g>
<circle cx="724" cy="478" r="52" fill="{LU}"/><circle cx="732" cy="480" r="30" fill="{AB}"/><circle cx="718" cy="466" r="12" fill="#fff"/><g fill="{LU}"><circle cx="516" cy="580" r="17"/><circle cx="446" cy="590" r="14"/><circle cx="384" cy="592" r="11"/><circle cx="330" cy="588" r="8"/></g><path d="M612 430C566 490 566 600 612 668" fill="none" stroke="{TI}" stroke-width="12" stroke-linecap="round"/>'''
D=[('Main','Bite',bite),('Face','Face',face),('Eclipse','Eclipse',eclipse)]
def page(title,w,h,body): return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>{title}</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<style>
body{{margin:0}}
</style>
</helmet>
{body}
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{{"$preview":{{"width":{w},"height":{h}}}}}'>
class Component extends DCLogic {{
renderVals() {{ return {{}}; }}
}}
</script>
</body>
</html>'''
svg=lambda f,p,s,r=0,l='':f'<svg viewBox="0 0 1024 1024" width="{s}" height="{s}" role="img" aria-label="{l}" style="display:block;flex:none;border-radius:{r}px">{f(p)}</svg>'
for i,(fn,t,f) in enumerate(D): open(f'project/{fn}.dc.html','w').write(page(f'Icon: {t}',1024,1024,f'<div style="width:1024px;height:1024px;overflow:hidden">{svg(f,"a"+str(i),1024,0,t+" icon")}</div>'))
rows=''.join('<div style="display:flex;align-items:center;gap:48px">'+f'<div style="width:150px;font-size:30px;font-weight:600;color:#050a33">{t}</div>'+''.join(svg(f,f's{i}{s}',s,round(s*.225),f'{t} at {s} pixels') for s in(240,160,96,56))+'</div>' for i,(fn,t,f) in enumerate(D))
rows+='<div style="display:flex;align-items:center;gap:48px"><div style="width:150px;font-size:30px;font-weight:600;color:#050a33">Render</div>'+''.join(f'<img src="/_blob/4c0c13c3e5e63914d948cd6045e85144" alt="Blender render at {s} pixels" style="width:{s}px;height:{s}px;border-radius:{round(s*.225)}px">' for s in(240,160,96,56))+'</div>'
open('project/Sizes.dc.html','w').write(page('Icons at store and home-screen sizes',1024,1180,f'<div style="width:1024px;height:1180px;box-sizing:border-box;padding:56px 64px;background:#e8f7fb;font-family:Inter,system-ui,sans-serif;display:flex;flex-direction:column;justify-content:space-between">{rows}</div>'))
xs={'Main.dc.html':0,'Face.dc.html':1104,'Eclipse.dc.html':2208,'Sizes.dc.html':3312}
json.dump({"v":3,"createdOnFiles":{"v":1,"at":datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ')},"title":"Lumivore app icon","launch":{"view":"canvas"},"pages":[],"boards":{k:{"x":x,"y":0,"w":1024,"h":1180 if 'Sizes' in k else 1024,"title":t} for (k,x),t in zip(xs.items(),('Bite','Face','Eclipse','At real sizes'))},"order":list(xs),"notes":{},"designSystems":[{"title":"Lumivore design system","namespace":"lumivore","artifact":"https://claude.ai/artifact/7WDU3RgxW4H7ohSs6aVqNH","version":None,"copiedAt":datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ')}]},open('project/canvas.json','w'),indent=1)
open('preview.html','w').write('<body style="margin:0;display:flex">'+''.join(svg(f,'p'+str(i),600) for i,(_,_,f) in enumerate(D)))
