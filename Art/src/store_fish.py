import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import Vector as V
R_=math.radians; O=HERE+'/../out/st_'
def aim(loc,to,e,c,s=1.5): o=light('AREA',loc,(0,0,0),e,c,s); o.rotation_euler=(V(to)-V(loc)).to_track_quat('-Z','Y').to_euler()
def shot(n,id,yaw,pitch,jaw,bend,warm=0,cold=(.6,.95,1),flip=False,key=80,glow=3,res=900):
    s=reset(110,res,res,True); world((.04,.14,.22),.9); fish(id,rot=(R_(2),R_(-pitch)*(1),R_(yaw)),scale=2,jaw=jaw,bend=bend,glow=glow)
    aim((.2,-2.6,3.4),(0,0,0),key,(.85,.98,1),2.4); aim((-2.6,1.8,1.6),(0,0,0),150,(.1,.8,1)); aim((2.6,1.8,1.4),(0,0,0),110,cold)
    if warm: light('POINT',(1.25,-1.2,-.1),(0,0,0),warm,(1,.55,.15))
    cam((0,-9,0),(R_(90),0,0),lens=118); render(O+n+'.png')
shot('lumi','lumi',-22,8,.9,.14,40); shot('sprat1','sprat',-14,-6,0,.10); shot('sprat2','sprat',-24,10,0,-.12); shot('moon','moonfin',-28,2,.15,.06); shot('ember','ember',160,-4,0,.1); shot('grouper','grouper',206,3,.55,.1); shot('angler','angler',204,-4,1.0,-.1,0,(.4,.2,1),key=22,glow=6); shot('lumi2','lumi',-26,6,.35,.2,18,key=36,glow=5)
