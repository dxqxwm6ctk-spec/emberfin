import numpy as np; from fishgen import MB,OUT
m=MB(); th=np.linspace(0,1,16); ph=np.linspace(0,2*np.pi,33); T,P=np.meshgrid(th,ph,indexing='ij')
r=.32*np.sin(T*np.pi*.56)*(1+.05*np.cos(P*8)*T**6); z=.24*np.cos(T*np.pi*.56)**.8*np.sign(np.cos(T*np.pi*.56)) if False else .26*(1-(T**2.2)*1.12)
def add(V,U,W,C): m.grid(V,np.stack([U,W],-1),C)
c=np.zeros(T.shape+(4,)); c[...,0]=T**2; add(np.stack([r*np.cos(P),r*np.sin(P),z],-1),P/(2*np.pi),T*.5,c)
r2=r*.84; z2=z*.72-.01; c=c.copy(); c[...,1]=1; add(np.stack([r2*np.cos(P),r2*np.sin(P),z2],-1),P/(2*np.pi),T*.5,c)
rng=np.random.default_rng(2)
for i in range(20):
    arm=i<5; n=20; g=np.linspace(0,1,n); a=i*2.399; rad=.07 if arm else .285; L=.62 if arm else rng.uniform(.55,1.0); w=(.055*(1-g)**.6*(1+.45*np.sin(g*26+i)) if arm else .0075*(1-.7*g)); d=np.array([np.cos(a+1.57),np.sin(a+1.57)*.4,0]); base=np.array([rad*np.cos(a),rad*np.sin(a),.02 if arm else -.03])
    cen=base+np.stack([.02*np.sin(g*9+i),0*g,-L*g],-1); V=np.stack([cen-d*w[:,None],cen,cen+d*w[:,None]],1); c=np.zeros((n,3,4)); c[...,0]=(1-g[:,None])*(0 if arm else 1); c[...,2]=g[:,None]; c[...,3]=1 if arm else .5
    add(V,np.broadcast_to(np.array([0,.5,1.]),(n,3)),.5+.5*np.broadcast_to(g[:,None],(n,3)),c)
V,UV,C,F=m.done(); tri=V[F]; fn=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]); N=np.zeros_like(V)
for i in range(3): np.add.at(N,F[:,i],fn)
N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
with open(OUT+'/jelly.bytes','wb') as f:
    np.array([len(V),len(F)],np.int32).tofile(f); np.zeros(2,np.float32).tofile(f)
    for a in(V[:,[0,2,1]],N[:,[0,2,1]],UV,C): a.astype(np.float32).tofile(f)
    F[:,::-1].astype(np.int32).tofile(f)
print(len(V))
