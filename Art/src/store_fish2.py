import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import Vector as V
R_=math.radians; O=HERE+'/../out/st_'
def aim(loc,to,e,c,s=1.5): o=light('AREA',loc,(0,0,0),e,c,s); o.rotation_euler=(V(to)-V(loc)).to_track_quat('-Z','Y').to_euler()
def shot(n,id,yaw,pitch,jaw,bend,warm=0,cold=(.6,.95,1),flip=False,key=80,glow=3,res=900,lens=118,sh=(0,0)):
    s=reset(110,res,res,True); world((.04,.14,.22),.9); fish(id,rot=(R_(2),R_(-pitch)*(1),R_(yaw)),scale=2,jaw=jaw,bend=bend,glow=glow)
    aim((.2,-2.6,3.4),(0,0,0),key,(.85,.98,1),2.4); aim((-2.6,1.8,1.6),(0,0,0),150,(.1,.8,1)); aim((2.6,1.8,1.4),(0,0,0),110,cold)
    if warm: light('POINT',(1.25,-1.2,-.1),(0,0,0),warm,(1,.55,.15))
    cam((sh[0],-9,sh[1]),(R_(90),0,0),lens=lens); render(O+n+'.png')
shot('angler','angler',204,-4,.85,-.1,0,(.4,.2,1),key=22,glow=6,res=1300,lens=100,sh=(-.12,.22)); shot('lumi','lumi',-22,8,.62,.14,40)
