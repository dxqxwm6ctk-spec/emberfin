import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import Vector as V
R_=math.radians; O=HERE+'/../../Assets/Lumivore/Art/Portraits/'; os.makedirs(O,exist_ok=True)
def aim(loc,e,c,s=1.5): o=light('AREA',loc,(0,0,0),e,c,s); o.rotation_euler=(-V(loc)).to_track_quat('-Z','Y').to_euler()
for n in ('lumi','sprat','ember','moonfin','mackerel','puffer','lionfish','grouper','barracuda','angler','eel','shark'):
    s=reset(48,384,384,True); world((.10,.25,.34),1.0); fish(n,rot=(R_(3),R_(-6),R_(-24)),scale=2,jaw=.25,bend=.12,glow=2.5,loc=(0,0,-.12 if n=='angler' else 0))
    aim((.2,-2.6,3.4),90,(1,.98,.95),2.4); aim((-2.6,1.8,1.6),180,(.1,.8,1)); aim((2.6,1.8,1.4),130,(.6,.95,1))
    cam((0,-9,0),(R_(90),0,0),lens=134); render(O+n+'.png')
