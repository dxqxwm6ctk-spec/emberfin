import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
s=reset(160,1400,1400,True); world((.03,.10,.22),.7)
fish('lumi',loc=(0,0,0),rot=(math.radians(4),math.radians(-9),math.radians(-27)),scale=2.0,jaw=.95,bend=.10,glow=2.2)
light('AREA',(.2,-2.2,3.0),(math.radians(36),0,0),75,(.75,.97,1),2.5)
light('AREA',(-2.6,1.6,1.6),(math.radians(-60),math.radians(-30),math.radians(35)),230,(.05,.8,1),2)
light('AREA',(1.0,2.0,2.4),(math.radians(-45),0,0),160,(.35,.9,1),2)
light('POINT',(1.28,-1.05,-.12),(0,0,0),75,(1,.50,.12)); light('POINT',(1.15,-.2,-.35),(0,0,0),16,(1,.42,.1))
c=cam((.36,-8,.04),(math.radians(90),0,0),lens=140); render(HERE+'/../out/lumi_icon.png')
