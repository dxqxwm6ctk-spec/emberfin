import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
from mathutils import Vector as V
R_=math.radians; O=HERE+'/../out/ic_'
def aim(loc,to,e,c,s=1.5): o=light('AREA',loc,(0,0,0),e,c,s); o.rotation_euler=(V(to)-V(loc)).to_track_quat('-Z','Y').to_euler()
def base(): 
    s=reset(220,1400,1400,True); world((.03,.10,.20),.7); return s
base(); fish('ember',rot=(R_(3),R_(-9),R_(-26)),scale=2.2,jaw=.5,bend=.14,glow=2,loc=(-.08,0,0))
aim((.4,-2.8,3.2),(0,0,.1),95,(1,.97,.92),2.2); aim((-2.6,1.7,1.6),(0,0,.1),300,(.05,.75,1)); aim((2.4,1.9,1.8),(.4,0,.1),260,(.15,.9,1)); light('POINT',(1.6,-2.4,.2),(0,0,0),22,(1,.86,.70)); aim((0,-3,-2.6),(0,0,-.2),26,(.2,.6,1),2)
cam((.14,-9,.02),(R_(90),0,0),lens=140); render(O+'ember.png')
base(); fish('ember',rot=(R_(4),R_(-6),R_(-60)),scale=2.7,jaw=.55,bend=.24,glow=2,loc=(-.10,0,-.02))
aim((.4,-3.4,2.8),(0,-.4,.1),90,(1,.97,.92),2); aim((-2.8,1.2,1.5),(0,0,.1),330,(.05,.75,1)); aim((2.7,1.3,1.4),(0,0,.1),260,(.15,.85,1)); light('POINT',(.7,-3.0,-.4),(0,0,0),26,(1,.86,.70))
cam((.02,-9,.0),(R_(90),0,0),lens=140); render(O+'emberface.png')

base(); fish('lumi',rot=(R_(4),R_(-9),R_(-27)),scale=2.0,jaw=.6,bend=.10,glow=2.2)
aim((.2,-2.6,3.0),(0,0,.1),85,(1,.98,.94),2.4); aim((-2.6,1.7,1.6),(0,0,.1),260,(.05,.75,1)); aim((2.4,1.9,1.8),(.4,0,.1),220,(.25,.9,1)); light('POINT',(1.6,-2.4,.1),(0,0,0),20,(1,.86,.70))
cam((.10,-9,.02),(R_(90),0,0),lens=140); render(O+'bite.png')
