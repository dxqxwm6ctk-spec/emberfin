"""Makes the captain look like the person he is: works on this computer only, from photographs that never enter the project.
  blender -b --factory-startup -P likeness.py -- WORK    what the head looks like from each photograph's camera, and where every texel sits
  python likeness.py WORK PHOTOS OUT                      lines the photographs up with the head and lifts the skin off them, without their light (OUT/skin.png)
OUT is the private folder beside the project that people.py reads when it is there."""
import sys,os
VIEWS=('b','a','c1','c2','c3')
def shoot(W):
    sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from people import heads,LOOKS,paint,Skin,captain,ax,uvface,scalp,FULL,I_,ss,reset,light,bpy,np,Matrix,Vector
    z=np.load(W+('/cams.npz' if os.path.exists(W+'/cams.npz') else '/fit.npz'),allow_pickle=True); C=z['C']/1000; vs=list(z['views']); reset(16,543,724); p=heads('captain'); L=LOOKS['captain']; s=paint(Skin(p,calm=True),L); S=bpy.context.scene; parts=captain(s,L); wd=bpy.data.worlds.new('w'); S.world=wd; wd.use_nodes=True; bg=wd.node_tree.nodes['Background']; bg.inputs[0].default_value=(.46,.45,.43,1); c=p.c
    for d,e,sz in(((.8,.5,.9),14,.7),((.9,-.8,.3),8,.8)): light(tuple(c+np.array(d)),tuple(c),e,(1,.98,.95),sz)
    cd=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cd); bpy.context.collection.objects.link(co); S.camera=co; cd.clip_start=.01; S.view_settings.view_transform='Standard'; S.view_settings.look='None'; P={}
    def aim(k):
        i=vs.index(k); q=z['cams'][i]; w,h=1086,1448; f=q[6]*1000*(1 if k in 'ab' else 2); a=np.linalg.norm(q[:3]); R=np.array(Matrix.Rotation(a,3,Vector(q[:3]/a))); t=np.array([q[3]*.1,q[4],q[5]*.1]); pos=ax(C-R.T@t); r,fo,u=[ax(R.T@np.array(e,float)) for e in((1,0,0),(0,1,0),(0,0,1))]; M=Matrix.Identity(4)
        for j in range(3): M[j][0]=r[j]; M[j][1]=u[j]; M[j][2]=-fo[j]; M[j][3]=pos[j]
        co.matrix_world=M; cd.sensor_width=36; cd.sensor_fit='HORIZONTAL'; cd.lens=f/w*36; S.render.resolution_x,S.render.resolution_y=w,h; P[k]=np.r_[pos,r,fo,u,f,w/2,h/2]
    for k in VIEWS: aim(k); S.render.filepath=f'{W}/lk_{k}.png'; bpy.ops.render.render(write_still=True)
    # the same views again as plain numbers: place on the skin, painted colour without hair, and what kind of skin it is
    for o in parts:
        if not o.name.startswith('Head'): o.hide_render=True
    skin=next(o for o in parts if o.name.startswith('Head')); f=s.F[s.hf]; k_=np.unique(f); rim=np.min([np.abs(np.linalg.norm(s.v-q,axis=1)-p.er) for q in p.eye],0); near=np.min([np.linalg.norm(s.v-q,axis=1) for q in p.eye],0); no=np.clip(np.maximum.reduce([s.inside*1.5,ss(.60,.86,s.cave)*(np.abs(s.v[:,1])<.024),ss(.0010,.0002,rim)*(s.v[:,0]>p.c[0]-.03)]),0,1); K=np.stack([np.clip(np.maximum(s.fuzz,s.browm)*1.4,0,1),s.lip,no,scalp(s)],-1)
    for n_,q in(('C0',np.c_[s.C0,np.ones(len(s.v))]),('KA',np.c_[K[:,:3],np.ones(len(s.v))]),('KB',np.c_[K[:,3],near*20,ss(-3,16,s.z-I_(s.aa,FULL))*K[:,3],np.ones(len(s.v))])): skin.data.color_attributes.new(n_,'FLOAT_COLOR','POINT').data.foreach_set('color',q[k_].astype(np.float32).ravel())
    for o in list(S.objects):
        if o.type=='LIGHT': bpy.data.objects.remove(o)
    bg.inputs[0].default_value=(0,0,0,1); S.cycles.samples=1; S.cycles.use_denoising=False; S.cycles.pixel_filter_type='BOX'; S.cycles.filter_width=.01; S.render.image_settings.file_format='OPEN_EXR'; S.render.image_settings.color_depth='32'; S.view_settings.view_transform='Raw'; m=bpy.data.materials.new('Where'); m.use_nodes=True; n=m.node_tree.nodes; n.clear(); e=n.new('ShaderNodeEmission'); o_=n.new('ShaderNodeOutputMaterial'); m.node_tree.links.new(e.outputs[0],o_.inputs[0]); src={'w':n.new('ShaderNodeNewGeometry').outputs['Position']}
    for q,a in(('c','C0'),('ka','KA'),('kb','KB')): at=n.new('ShaderNodeAttribute'); at.attribute_name=a; src[q]=at.outputs['Color']
    skin.data.materials.clear(); skin.data.materials.append(m)
    def pix(path): im=bpy.data.images.load(path); im.colorspace_settings.name='Non-Color'; a=np.empty(im.size[0]*im.size[1]*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(im.size[1],im.size[0],4)[::-1,:,:3].copy(); bpy.data.images.remove(im); os.remove(path); return a
    out={}
    for q in src:
        m.node_tree.links.new(src[q],e.inputs[0])
        for k in VIEWS: aim(k); S.render.filepath=f'{W}/tmp_{q}{k}.exr'; bpy.ops.render.render(write_still=True); out[f'{q}_{k}']=pix(f'{W}/tmp_{q}{k}.exr').astype(np.float32 if q=='w' else np.float16)
    # texel by texel
    uvface(skin,2,s.hf); skin.data.uv_layers['Face'].active=True; H=2048; S.render.image_settings.file_format='PNG'; bpy.ops.object.select_all(action='DESELECT'); skin.select_set(True); bpy.context.view_layer.objects.active=skin; S.render.bake.margin=0; im=bpy.data.images.new('T',H*2,H,float_buffer=True,is_data=True); q=n.new('ShaderNodeTexImage'); q.image=im; n.active=q; S.render.bake.normal_space='OBJECT'
    def bake(kind): bpy.ops.object.bake(type=kind); a=np.empty(H*H*8,np.float32); im.pixels.foreach_get(a); return a.reshape(H,H*2,4)[::-1,:,:3].copy()
    out['POSITION'],out['NORMAL']=bake('POSITION'),bake('NORMAL')
    for q_ in('c','ka','kb'): m.node_tree.links.new(src[q_],e.inputs[0]); out['T'+q_]=bake('EMIT').astype(np.float16)
    np.savez(W+'/lk.npz',cams=np.stack([P[k] for k in VIEWS]),eye=p.eye,er=p.er,mouth=p.mouth,c=p.c,**out); print('shot',flush=True)
def picture(PH,k):
    import cv2,glob,numpy as np
    if len(k)==1: f=[g for g in glob.glob(f'{PH}/{k}/*') if g.lower().endswith('.png')][0]; return cv2.imdecode(np.fromfile(f,np.uint8),1)
    f=glob.glob(PH+'/c/*.png')[0]; im=cv2.imdecode(np.fromfile(f,np.uint8),1); n=int(k[1])-1; x,y=(n%2)*543,(n//2)*724; return cv2.resize(im[y:y+724,x:x+543],(1086,1448),interpolation=cv2.INTER_LANCZOS4)
def line_up(R,P,seen,sg=(26,12)):
    """Dense match from the rendered head R to the photograph P: how far each pixel of R has to go, and how sure that is."""
    import cv2,numpy as np
    def prep(I): g=cv2.cvtColor(I,cv2.COLOR_BGR2GRAY).astype(np.float32); m=cv2.GaussianBlur(g,(0,0),26); s=np.sqrt(cv2.GaussianBlur((g-m)**2,(0,0),26))+9; return np.clip(128+46*(g-m)/s,0,255).astype(np.uint8)
    a,b=prep(R),prep(P); d=cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM); d.setFinestScale(1); d.setPatchSize(16); d.setPatchStride(4); d.setGradientDescentIterations(40); d.setVariationalRefinementIterations(12); d.setVariationalRefinementAlpha(60.); F=d.calc(a,b,None); back=d.calc(b,a,None)
    # trust it where both pictures have edges, spread it smoothly elsewhere
    gx,gy=cv2.Sobel(a,cv2.CV_32F,1,0),cv2.Sobel(a,cv2.CV_32F,0,1); H,W_=a.shape; yy,xx=np.mgrid[:H,:W_].astype(np.float32); rt=cv2.remap(back,xx+F[...,0],yy+F[...,1],cv2.INTER_LINEAR); bad=np.linalg.norm(F+rt,axis=-1); w=((np.clip(cv2.GaussianBlur(np.hypot(gx,gy),(0,0),4)/60,0,1)**1.5+1e-3)*(seen>0)*np.exp(-(bad/5.)**2)+1e-7).astype(np.float32); out=np.zeros_like(F)
    for i,sig in enumerate(sg): q=np.stack([cv2.GaussianBlur(F[...,i_]*w,(0,0),sig)/(cv2.GaussianBlur(w,(0,0),sig)+1e-9) for i_ in(0,1)],-1); c=np.clip(cv2.GaussianBlur(w,(0,0),sig)*3,0,1)[...,None] if i else 1.; out=out*(1-c)+q*c
    return out,cv2.GaussianBlur(w,(0,0),8),bad
def project(X,C): import numpy as np; d=X-C[:3]; x,y,z=d@C[3:6],d@C[9:12],d@C[6:9]; return C[13]+C[12]*x/z,C[14]-C[12]*y/z,x,y,z
def sample(I,x,y):
    import cv2,numpy as np
    n=len(x); q=-n%8192; f=lambda v:np.pad(v.astype(np.float32),(0,q)).reshape(-1,8192); return cv2.remap(I.astype(np.float32),f(x),f(y),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE).ravel()[:n]
def clear(z,k,X,N,C,tol=.0030):
    """How well a camera sees each point: not hidden, and facing it."""
    import cv2,numpy as np
    x,y,_,_,_=project(X,C); W=cv2.erode(np.linalg.norm(z['w_'+k]-C[:3].astype(np.float32),axis=-1).astype(np.float32)+0,np.ones((3,3))); d=X-C[:3]; L=np.linalg.norm(d,axis=1); vis=np.clip(1-(L-sample(W,x,y)-tol)/tol,0,1)*(sample((np.abs(z['w_'+k]).sum(-1)>0).astype(np.float32),x,y)>.99); return vis,-np.sum(N*d,1)/L,x,y
TRUST=dict(b=1.,a=0.,c1=.62,c2=.30,c3=.62)
def spread(D,m,sigma):
    import cv2
    w=cv2.GaussianBlur(m,(0,0),sigma); return cv2.GaussianBlur(D*m[...,None],(0,0),sigma)/(w[...,None]+1e-6),w
def skin(W,PH,OUT):
    """Lifts the skin off the photographs. The light in a photograph changes slowly over bare skin, hair and lips do not count: that slow part is taken out and the painted skin's own put in."""
    import cv2,numpy as np
    z=np.load(W+'/lk.npz'); T=z['POSITION']; ok=np.abs(T).sum(-1)>0; X=T[ok].astype(float); N=(z['NORMAL'][ok]*2-1).astype(float); lin=lambda a:np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4); srgb=lambda a:np.where(a<=.0031308,a*12.92,1.055*np.clip(a,1e-9,None)**(1/2.4)-.055); ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); lw=np.array([.30,.59,.11],np.float32); acc=np.zeros((len(X),3)); tot=np.zeros(len(X)); H=1448; W_=1086
    for i,k in enumerate(VIEWS):
        if TRUST[k]==0: continue
        C=z['cams'][i]; R=cv2.imread(f'{W}/lk_{k}.png'); P=picture(PH,k); on=(np.abs(z['w_'+k]).sum(-1)>0); F,_,_=line_up(R,P,cv2.dilate(on.astype(np.uint8),np.ones((9,9),np.uint8))); yy,xx=np.mgrid[:H,:W_].astype(np.float32); sx,sy=xx+F[...,0],yy+F[...,1]; A=np.clip(cv2.remap(lin(P[...,::-1]/255.).astype(np.float32),sx,sy,cv2.INTER_CUBIC),0,1); inside=ss(3,22,np.minimum(np.minimum(sx,W_-1-sx),np.minimum(sy,H-1-sy))).astype(np.float32)
        # nothing from the rim of what the camera sees: there the background begins
        dp=np.where(on,np.linalg.norm(z['w_'+k]-C[:3].astype(np.float32),axis=-1),9.).astype(np.float32); cut=(cv2.dilate(dp,np.ones((3,3)))-dp)>.006; rim=cv2.distanceTransform((~cut&on).astype(np.uint8),cv2.DIST_L2,5); inside*=ss(2,11,rim).astype(np.float32)
        base=z['c_'+k].astype(np.float32); ka,kb=z['ka_'+k].astype(np.float32),z['kb_'+k].astype(np.float32); LA,LB=np.log(A+.004),np.log(np.clip(base,0,1)+.004); D=(LA-LB)*on[...,None]; Dl=D@lw; bare=(on*np.clip(1-ka.max(-1)*1.6,0,1)*(kb[...,0]<.02)*inside).astype(np.float32); bare=cv2.erode(bare,np.ones((5,5))); med=np.median(Dl[bare>.8]); m=bare*(np.abs(Dl-med)<.9)
        for _ in range(4): f,_w=spread(D,m.astype(np.float32),30); r=Dl-f@lw; m=bare*(np.abs(Dl-med)<.9)*(np.abs(r)<.24)
        m=m.astype(np.float32); far,_=spread(D,m,95); mid,w1=spread(D,m,44); near,w2=spread(D,m,24); f=far+(mid-far)*ss(.03,.22,w1)[...,None]; f=f+(near-f)*ss(.10,.45,w2)[...,None]*.9; fl=(f@lw)[...,None]; fc=f-fl; mc=np.median((D-Dl[...,None])[m>.5],0); fld=fl+mc+(fc-mc)*.40; det=LA-fld; e=(det-LB)@lw; hi=np.maximum(e-.10,0)*.65*(1-ka[...,1]*.4); eye=ss(.0118*20+.17,.0118*20+.05,kb[...,1]); hi=hi+np.minimum(e+.26,0)*.75*eye; det=det-hi[...,None]; print(k,'light over the face',np.percentile(fl[m>.5],[5,50,95]).round(2),'hue',mc.round(3)); alb=np.clip(np.exp(det)-.004,0,1).astype(np.float32); cv2.imwrite(f'{W}/ab_{k}.png',(srgb(alb)*on[...,None]*255).clip(0,255).astype(np.uint8)[...,::-1])
        vis,cs,x,y=clear(z,k,X,N,C); w=(TRUST[k]*vis*(ss(.10,.80,cs) if k!='b' else ss(.30,.86,cs))*sample(inside,x,y))**6; q=np.stack([sample(alb[...,j],x,y) for j in range(3)],1); acc+=q*w[:,None]; tot+=w
    q0=X-z['c']; an=np.abs(np.degrees(np.arctan2(q0[:,1],q0[:,0]+.085))); neck=ss(-13,-3,q0[:,2]*1000-np.interp(an,[0,10,20,30,40,51,58,66,78,92,180],[-123,-121.5,-118,-111,-104,-96,-89,-77,-58,-46,-40])); ka,kb=z['Tka'][ok].astype(float),z['Tkb'][ok].astype(float); q=acc/np.maximum(tot,1e-14)[:,None]; a=ss(1e-9,1e-5,tot)*neck*(1-np.clip(ka[:,2],0,1))*(1-ss(.10,.80,kb[:,2]))*(1-np.clip(kb[:,0]*1.5,0,1)*ss(70,82,an)); h,w_=ok.shape; O=np.zeros((h,w_,4),np.float32); O[ok,:3]=srgb(np.clip(q,0,1)); O[ok,3]=a; good=ok.copy(); good[ok]=tot>1e-9
    lab=cv2.distanceTransformWithLabels((~good).astype(np.uint8),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)[1]; gi=np.flatnonzero(good.ravel()); mp=np.zeros(lab.max()+1,np.int64); mp[lab.ravel()[gi]]=gi; O[...,:3]=O.reshape(-1,4)[mp[lab.ravel()],:3].reshape(h,w_,3); al=O[...,3].copy(); g2=ok.copy(); lab=cv2.distanceTransformWithLabels((~g2).astype(np.uint8),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)[1]; gi=np.flatnonzero(g2.ravel()); mp=np.zeros(lab.max()+1,np.int64); mp[lab.ravel()[gi]]=gi; O[...,3]=al.ravel()[mp[lab.ravel()]].reshape(h,w_)
    os.makedirs(OUT,exist_ok=True); I=(O*255+.5).clip(0,255).astype(np.uint8); cv2.imwrite(OUT+'/skin.png',I[...,[2,1,0,3]]); print('covered',round(float((a>.5).mean()),3))
if __name__=='__main__':
    if '--' in sys.argv: shoot(sys.argv[sys.argv.index('--')+1])
    else: skin(*sys.argv[1:4])
