import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
s=reset(48,2000,1250); world((.02,.10,.16),1)
ids=['lumi','sprat','moonfin','ember','puffer','mackerel','lionfish','grouper','barracuda','angler','eel','shark']
for i,k in enumerate(ids):
    fish(k,loc=((i%4)*1.25,0,-(i//4)*1.05),rot=(0,0,math.radians(-18)),jaw=.5 if k in('grouper','angler','shark','lumi') else 0,bend=.06,glow=2)
light('AREA',(1.5,-2,4),(math.radians(28),0,0),260,(.85,.97,1),4); light('AREA',(5,3,-1),(math.radians(-100),0,math.radians(-20)),120,(.2,.8,1),3); light('AREA',(-2,-4,-1),(math.radians(80),0,math.radians(-25)),45,(1,.75,.5),3)
cam((1.9,-10,-1.0),(math.radians(90),0,0),ortho=5.2); render(HERE+'/../preview/sheet.png')
