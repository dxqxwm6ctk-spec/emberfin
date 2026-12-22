# High-resolution fish for the store header and search artwork. blender -b --factory-startup -P key_fish.py -- <name>
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import Vector as V
R_=math.radians; O=HERE+'/../out/key_'
def aim(loc,to,e,c,s=1.5): o=light('AREA',loc,(0,0,0),e,c,s); o.rotation_euler=(V(to)-V(loc)).to_track_quat('-Z','Y').to_euler()
def shot(n,id,rot,jaw,bend,res,key,warm,lens,spp=96):
    reset(spp,res,res,True); world((.03,.12,.21),.8); fish(id,rot=tuple(R_(a) for a in rot),scale=2.2,jaw=jaw,bend=bend,glow=2)
    aim((.4,-2.8,3.3),(0,0,.1),key,(1,.97,.92),2.2); aim((-2.6,1.7,1.7),(0,0,.1),260,(.05,.75,1)); aim((2.4,1.9,1.8),(.4,0,.1),220,(.15,.9,1)); aim((0,-3,-2.6),(0,0,-.2),24,(.2,.6,1),2)
    if warm: light('POINT',(1.6,-2.4,.2),(0,0,0),warm,(1,.86,.70))
    cam((.0,-9,.02),(R_(90),0,0),lens=lens); render(O+n+'.png')
S={'ember':('ember',(3,-7,-24),.55,.16,2200,95,22,118),'shark':('shark',(0,-4,-30),.85,.10,1600,34,0,104),'moon':('moonfin',(0,5,158),.3,.1,700,80,0,110),'sprat':('sprat',(0,-12,-18),.35,.14,600,85,0,110),'mack':('mackerel',(0,6,-20),.3,.12,800,80,0,110)}
for n in sys.argv[sys.argv.index('--')+1:]: shot(n,*S[n])
