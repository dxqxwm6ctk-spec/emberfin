"""The Trench: 1000 m at a crack you could miss, 4000 m where the captain stopped.
Blender space again (x east, y north, z up), sunk 400 units so no daylight formula ever reaches it.
depth = 1000 + (-400 - z) * 16.4"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import env
from env import *
TOP=-400
BELL=dict(p=(0,-30,TOP-89),s=2.2)
CITY=[(-34,38,-92,6.5),(-22,47,-112,4.6),(-45,29,-107,5.2),(-29,25,-124,4.2),(-47,46,-119,4.6),(-17,33,-134,3.4),(-38,55,-131,3.7),(-56,38,-136,3.4),(-26,61,-141,3.2)]
SPIRES=[(46,-36,-100,8.5),(61,-9,-126,7),(-54,-46,-116,9),(12,-66,-128,7),(-12,-12,-148,6)]
THROAT=[(-62,-12,-150,7),(-84,4,-146,6),(-90,28,-141,7),(-72,50,-140,7.5)]
PIT=(34,54); SHRINE=[(34,58,-180,7.5),(35,73,-181,9.5)]
wide=curve([(-10,9),(0,9),(18,10),(40,23),(70,47),(110,68),(150,76),(200,68)]); long_=curve([(-10,12),(0,12),(18,14),(40,34),(70,64),(110,86),(150,90),(200,84)])
def ground(x,y): q=np.stack([x,y,0*x],-1); return -165+5*noise3(q,.021,103,3)+1.2*noise3(q,.09,104,2)-19*np.exp(-((x-PIT[0])**2+(y-PIT[1])**2)/(2*12.5**2))
def field(P0):
    P=P0-[0,0,TOP]; x,y,z=P[...,0],P[...,1],P[...,2]; t=-z; deepen=ss(12,60,t); w=noise3(P*[1,1,.5],.019,111,2)*deepen; terr=(z/12+noise3(P,.03,117,2)*.8); led=ss(.55,.95,terr-np.floor(terr))*3.6*deepen
    a=wide(t)+11*w-led-np.abs(x-13*np.sin(y*.034)*deepen); b=long_(t)+9*w-led-np.abs(y); d=smin(a,b,9)*.76; d=smin(d,(z-ground(x,y))*.93,8)
    for i,(cx,cy,h,r) in enumerate(CITY):      # carbonate towers: tall, fluted, a little drunk
        lean=(z-h)*.045*np.sin(i*2.1+.4); lean2=(z-h)*.045*np.cos(i*1.7); q=np.hypot(x-cx-lean,y-cy-lean2); an=np.arctan2(y-cy-lean2,x-cx-lean); rr=r*(.30+.95*ss(h+2,-170,z))+.55*np.sin(an*7+z*.05+i)+1.5*noise3(P*[1,1,.45],.13,130+i,2); d=smin(d,np.maximum((q-rr)*.85,z-h),3.4)
    for cx,cy,h,r in SPIRES: rr=r*(.50+.80*ss(h,-170,z))+2.3*noise3(P,.06,140+int(cx),2); d=smin(d,np.maximum((np.hypot(x-cx,y-cy)-rr)*.85,z-h),5)
    for p,q in(((-74,-37,-55,8),(0,-30,-63,4.6)),((0,-30,-63,4.6),(74,-24,-57,8)),((46,-36,-110,4.4),(54,-22,-116,3.1)),((54,-22,-116,3.1),(61,-9,-131,4.4))): d=smin(d,seg(P,p,q),4)
    cave=1e3+0*x
    for c in(THROAT,SHRINE):
        for p,q in zip(c,c[1:]): cave=smin(cave,seg(P,p,q),5)
    return smax(d,-cave,3)
def rough(P0,d):
    P=P0-[0,0,TOP]; a=1-np.abs(noise3(P*[1,1,1.5],.070,151,4)); b=noise3(P,.21,153,3); soft=.35+.65*(1-pale(P0)); return d-((a-.62)*6.5+b*1.0)*soft*(.45+.55*ss(8,34,-P[...,2]))
def pale(P0):
    """White carbonate on and around the towers; 1 where it is thickest."""
    P=P0-[0,0,TOP]; k=0*P[...,0]
    for cx,cy,h,r in CITY: k=np.maximum(k,ss(r*2.5,r*1.35,np.hypot(P[...,0]-cx,P[...,1]-cy))*ss(-172,-150,P[...,2]+0*h))
    return k
def shell(Q):
    """The bell as walls only, so a fish can swim in from below."""
    s=BELL['s']; q=Q/s; r=np.hypot(q[...,0],q[...,1]); z=q[...,2]; R=np.interp(z,[-1.6,-.4,.6,1.2,1.65,1.95,2.1],[1.6,1.48,1.36,1.18,.84,.42,.06]); wall=np.maximum(np.abs(r-R)-.16,np.abs(z-.28)-1.86); top=np.maximum(np.abs(z-2.0)-.18,r-.55); chain=np.maximum(r-.12,-(z-2.0)); return np.minimum(np.minimum(wall,top),chain)*s*.9
def grow(V,n,ao,D):
    rng=np.random.default_rng(21); out=[]; clear=env.samp(D,V+n*3.); X,Y,Z=V[:,0],V[:,1],V[:,2]-TOP; taken=[]; pit=np.hypot(X-34,Y-62); wh=pale(V); flat=n[:,2]>.78; wall=np.abs(n[:,2])<.5
    def item(name,p,up,s): out.append(dict(n=name,p=[round(float(p[0]),2),round(float(p[2]),2),round(float(p[1]),2)],u=[round(float(up[k]),3) for k in(0,2,1)],r=round(float(rng.uniform(0,360)),1),s=round(float(s),2)))
    def put(name,mask,count,gap,s,lean=.3):
        idx=np.flatnonzero(mask&(clear>1.6)); rng.shuffle(idx); k=0
        for i in idx:
            if k>=count: break
            p=V[i]
            if any(np.sum((p-q)**2)<(max(gap,g))**2 for q,g in taken): continue
            taken.append((p,gap*.55)); k+=1; up=n[i]*lean+np.array([0,0,1])*(1-lean); up/=np.linalg.norm(up); c=rng.uniform(*s); item(name,p-up*.12*c,up,c)
        print(name,k,flush=True)
    under=lambda x,y,z0:float(V[np.argmin(np.hypot(X-x,Y-y)*4+np.abs(Z-z0)),2])
    for i,(cx,cy,h,r) in enumerate(CITY[:7]): z=float(V[(np.hypot(X-cx,Y-cy)<3.2)&(np.abs(Z-h)<7),2].max()); item('chimney',(cx,cy,z-1.1),(0,0,1),[1.55,1.2,1.3,1.1,1.2,.95,1.][i])
    for x,y,s in((-8,40,1.5),(-2,48,1.1),(-60,22,1.3),(-12,22,1.0)): item('chimney',(x,y,under(x,y,-165)-.6),(0,0,1),s)
    # the oldest lantern, and its court
    z=under(35,70,-188); item('flower_basket',(35,70,z-.3),(0,0,1),1.45)
    for i in range(8): a=.5+i/8*TAU; x,y=35+5.6*np.cos(a),70+4.6*np.sin(a); item('glass_sponge',(x,y,under(x,y,-188)-.25),(0,0,1),rng.uniform(1.6,2.9))
    vent=np.min([np.hypot(X-a,Y-b) for a,b,_,_ in CITY]+[np.hypot(X+8,Y-40),np.hypot(X+2,Y-48),np.hypot(X+60,Y-22),np.hypot(X+12,Y-22)],0)
    put('tubeworms',(vent<11)&(vent>2.6)&(n[:,2]>.45)&(Z<-120),46,2.4,(.9,1.9),.5); put('anemone',(wh>.4)&(n[:,2]>.1),70,3.,(.6,1.5),.8); put('sea_lily',flat&(pit>9)&(vent>12)&(Z<-120),90,4.2,(.9,2.2),.15); put('glass_sponge',flat&(vent>12)&(Z<-70),46,5.5,(.9,2.4),.3); put('sea_lily',(n[:,2]>.5)&(pit<16)&(Z<-160),16,3.,(.8,1.5),.2)
    put('seapen',flat&(vent>14)&(Z<-140),46,5,(.8,1.9),.15); put('bamboo_coral',(n[:,2]>.35)&(vent>10)&(Z<-30),70,5.5,(1.,2.6),.45); put('coral_fan',wall&(Z<-14)&(Z>-150)&(ao>.45),110,4.6,(1.1,3.),.85); put('anemone',(n[:,2]>.2)&(Z<-20)&(vent>8),60,4,(.6,1.4),.8)
    json.dump(dict(items=out),open(OUT+'layout2.json','w')); print('items',len(out))
def trench(): env.carve(dict(name='terrain2',tag='2',lo=(-110,-110,TOP-200),n=(220,220,208),field=field,rough=rough,tris=128000,pale=pale,solids=[(dict(p=BELL['p']),shell)],grow=grow,
    lamps=(((0,-40,TOP-80),9e4),((-10,30,TOP-100),1.6e5),((-34,60,TOP-90),6e4),((34,56,TOP-168),2e4),((35,68,TOP-176),9e3),((30,-50,TOP-130),9e4),((0,0,TOP-14),6e3)),
    views=(((20,-62,TOP-104),(-30,40,TOP-120)),((0,-2,TOP-6),(-6,6,TOP-80)),((34,34,TOP-164),(35,70,TOP-184)))))
if __name__=='__main__': run(dict(trench=trench))
