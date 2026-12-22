import json,re
src=open('make.py').read(); ns={}; exec(src[src.index("def page("):src.index("svg=lambda")],ns); page=ns['page']
R=[('Morsel','Lumi','d775e2b89a1802745abaa8166c676088'),('Portrait','Portrait','41d3fabbdbebef8bf0c3ed64fe2ffe1c'),('Duel','Duel','f636405c56e5fd3e57dcc348cc44a5b9'),('Lure','Lure','6baaad1304cf4551818732378a9779a7')]
im=lambda i,t,s,r=0:f'<img src="/_blob/{i}" alt="{t} icon at {s} pixels" style="display:block;flex:none;width:{s}px;height:{s}px;border-radius:{r}px">'
for f,t,i in R: open(f'project/Render{f}.dc.html','w').write(page(f'Render: {t}',1024,1024,f'<div style="width:1024px;height:1024px;overflow:hidden">{im(i,t,1024)}</div>'))
rows=''.join(f'<div style="display:flex;align-items:center;gap:40px"><div style="width:190px;font-size:28px;line-height:34px;font-weight:600;color:#e8f7fb">{t}</div>'+''.join(im(i,t,s,round(s*.225)) for s in(220,150,96,56))+'</div>' for f,t,i in R)
open('project/RenderSizes.dc.html','w').write(page('Rendered icons at real sizes',1024,1080,f'<div style="width:1024px;height:1080px;box-sizing:border-box;padding:48px 64px;background:#050a33;font-family:Inter,system-ui,sans-serif;display:flex;flex-direction:column;justify-content:space-between">{rows}</div>'))
c=json.load(open('project/canvas.json')); x=0
for f,t in [(f'Render{r[0]}',r[1]) for r in R]+[('RenderSizes','Renders at real sizes')]:
    c['boards'][f+'.dc.html']={"x":x,"y":1700,"w":1024,"h":1080 if 'Sizes' in f else 1024,"title":t}; c['order'].append(f+'.dc.html'); x+=1104
c['notes'].update({"t1":{"x":0,"y":-260,"text":"Drawn directions","kind":"title1","maxW":4300},"t2":{"x":0,"y":1440,"text":"Cinematic renders","kind":"title1","maxW":5400}})
json.dump(c,open('project/canvas.json','w'),indent=1)
