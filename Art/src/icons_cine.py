import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
R_=math.radians; W=sys.argv[sys.argv.index('--')+1:]
def area(l,r,e,c,s=2): light('AREA',l,tuple(R_(x) for x in r),e,c,s)
def aim(kind,loc,to,e,c,s=1.5):
    from mathutils import Vector as V
    o=light(kind,loc,(0,0,0),e,c,s); o.rotation_euler=(V(to)-V(loc)).to_track_quat('-Z','Y').to_euler(); return o
O=HERE+'/../out/ic_'
AMB=(1,.50,.13); CY=(.08,.8,1)
if 'portrait' in W:
    s=reset(200,1300,1300,True); world((.02,.07,.18),.6)
    fish('lumi',rot=(R_(3),R_(-7),R_(-58)),scale=2.35,jaw=1.0,bend=.25,glow=3,loc=(-.12,0,.02))
    aim('AREA',(.4,-3.2,2.6),(0,-.4,.1),70,(.8,.97,1),2); aim('AREA',(-2.8,1.2,1.4),(0,0,.1),260,CY,1.6); aim('AREA',(2.6,1.4,1.2),(0,0,.1),220,(.45,.35,1),1.6); light('POINT',(.75,-2.0,-.62),(0,0,0),62,AMB)
    cam((0,-8,0),(R_(90),0,0),lens=128); render(O+'portrait.png')
if 'duel' in W:
    s=reset(200,1300,1300,True); world((.01,.03,.08),.5)
    fish('angler',loc=(.62,.55,-.02),rot=(0,R_(6),R_(180+24)),scale=2.15,jaw=1.0,bend=-.1,glow=5)
    fish('lumi',loc=(-.74,-.55,-.34),rot=(0,R_(-12),R_(-26)),scale=.62,jaw=.45,bend=.15,glow=4)
    light('POINT',(-.72,-.05,.55),(0,0,0),34,(.35,1,.85)); aim('AREA',(2.2,2.0,2.4),(.5,.4,0),240,(.05,.55,1),1.5); aim('AREA',(-2.4,.8,1.6),(-.6,-.5,-.3),60,(.2,.95,1),1.2); light('POINT',(-.35,-.95,-.30),(0,0,0),14,AMB); aim('AREA',(.2,-3,-2.2),(.4,.2,-.4),24,(.55,.25,1),2)
    cam((-.02,-9,.05),(R_(90),0,0),lens=132); render(O+'duel.png')
if 'rise' in W:
    s=reset(200,1300,1300,True); world((.01,.05,.12),.5)
    fish('shark',loc=(.0,.55,-1.02),rot=(R_(0),R_(-68),R_(-18)),scale=2.55,jaw=1.15,bend=.12,glow=1)
    fish('lumi',loc=(.10,-.55,.52),rot=(R_(4),R_(-6),R_(-34)),scale=.86,jaw=.35,bend=.22,glow=5)
    aim('AREA',(.3,-.6,3.2),(0,0,0),170,(.55,.95,1),2); aim('AREA',(-2.6,1.8,.6),(0,.5,-.6),200,CY,1.4); aim('AREA',(2.6,1.8,.2),(0,.5,-.6),150,(.2,.45,1),1.4); light('POINT',(.15,-.9,.10),(0,0,0),20,AMB); aim('AREA',(0,-4,-.8),(0,.5,-.8),26,(.5,.8,1),3)
    cam((0,-9,0),(R_(90),0,0),lens=132); render(O+'rise.png')
if 'lure' in W:
    s=reset(200,1300,1300,True); world((.008,.02,.06),.5)
    fish('angler',loc=(-.34,0,-.26),rot=(R_(2),R_(-4),R_(-40)),scale=2.3,jaw=.62,bend=.1,glow=7)
    light('POINT',(1.02,-.95,.72),(0,0,0),60,(1,.62,.22)); aim('AREA',(-2.6,1.6,1.6),(-.2,0,0),260,(.05,.7,1),1.5); aim('AREA',(2.4,1.8,.4),(-.2,0,0),120,(.55,.2,1),1.5)
    c=cam((0,-8,.16),(R_(90),0,0),lens=112); render(O+'lure.png')
    from bpy_extras.object_utils import world_to_camera_view as wc
