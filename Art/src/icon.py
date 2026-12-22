import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
import random
def bg(top,bot):
    me=bpy.data.meshes.new('bg'); me.from_pydata([(-9,7,-9),(9,7,-9),(9,7,9),(-9,7,9)],[],[(0,1,2,3)]); o=bpy.data.objects.new('bg',me); bpy.context.collection.objects.link(o); m=bpy.data.materials.new('bg'); m.use_nodes=True; nt=m.node_tree; N=nt.nodes;L=nt.links; N.remove(N['Principled BSDF']); e=N.new('ShaderNodeEmission'); L.new(e.outputs[0],N['Material Output'].inputs[0]); tc=N.new('ShaderNodeTexCoord'); mp=N.new('ShaderNodeMapping'); mp.inputs['Location'].default_value=(-.62,0,-.70); mp.inputs['Scale'].default_value=(1,1,1); L.new(tc.outputs['Generated'],mp.inputs[0]); ln=N.new('ShaderNodeVectorMath'); ln.operation='LENGTH'; L.new(mp.outputs[0],ln.inputs[0]); r=N.new('ShaderNodeValToRGB'); c=r.color_ramp.elements; c[0].position=0;c[0].color=(*top,1);c[1].position=.42;c[1].color=(*bot,1); k=c.new(.16); k.color=(top[0]*.25,top[1]*.45,top[2]*.62,1); L.new(ln.outputs['Value'],r.inputs[0]); L.new(r.outputs[0],e.inputs[0]); me.materials.append(m)
def orb(loc,r,col,st):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=loc); o=bpy.context.object; m=bpy.data.materials.new('o'); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value=(*col,1); b.inputs['Emission Strength'].default_value=st; o.data.materials.append(m); bpy.ops.object.shade_smooth()
def rays(n=9):
    R=random.Random(2)
    for i in range(n):
        x=-2.4+i*.55+R.uniform(-.2,.2); w=R.uniform(.05,.22); me=bpy.data.meshes.new('r'); me.from_pydata([(x+1.7,3.5,4),(x+1.7+w,3.5,4),(x-1.0+w*3,3.5,-4),(x-1.0,3.5,-4)],[],[(0,1,2,3)]); o=bpy.data.objects.new('r',me); bpy.context.collection.objects.link(o); m=bpy.data.materials.new('r'); m.use_nodes=True; N=m.node_tree.nodes;L=m.node_tree.links; N.remove(N['Principled BSDF']); e=N.new('ShaderNodeEmission'); e.inputs[0].default_value=(.35,.95,1,1); e.inputs[1].default_value=R.uniform(.05,.16); t=N.new('ShaderNodeBsdfTransparent'); a=N.new('ShaderNodeAddShader'); L.new(e.outputs[0],a.inputs[0]);L.new(t.outputs[0],a.inputs[1]); L.new(a.outputs[0],N['Material Output'].inputs[0]); me.materials.append(m)
mode=sys.argv[sys.argv.index('--')+1]
if mode=='icon':
    s=reset(160,1024,1024); world((.02,.12,.2),.9); bg((.35,1.6,1.7),(.002,.018,.07)); rays()
    fish('lumi',loc=(-.10,0,-.03),rot=(math.radians(2),math.radians(-14),math.radians(-40)),scale=1.72,jaw=.62,bend=.28,glow=3)
    orb((.80,-.95,.10),.085,(1,.72,.22),16); light('POINT',(.80,-1.05,.10),(0,0,0),22,(1,.66,.25)); 
    R=random.Random(5)
    for i in range(16): orb((R.uniform(-1.2,1.2),R.uniform(-.8,2),R.uniform(-1.2,1.2)),R.uniform(.006,.018),(1,.85,.5) if i%3 else (.4,1,.95),7)
    light('AREA',(.6,-1.6,3.2),(math.radians(28),math.radians(8),0),95,(.8,1,1),2); light('AREA',(-2.4,1.8,1.2),(math.radians(-70),math.radians(-20),math.radians(35)),130,(.1,.85,1),2); light('AREA',(2.2,1.6,-.6),(math.radians(-100),0,math.radians(-40)),70,(.5,.3,1),2)
    c=cam((0,-7,0),(math.radians(90),0,0),lens=112); render(HERE+'/../out/icon.png')
else:
    s=reset(96,1024,1024,True); world((.03,.12,.18),1); fish('lumi',rot=(0,math.radians(-10),math.radians(-38)),scale=1.6,jaw=.62,bend=.28,glow=3); light('AREA',(.6,-1.6,3.2),(math.radians(28),math.radians(8),0),95,(.8,1,1),2); light('AREA',(-2.4,1.8,1.2),(math.radians(-70),math.radians(-20),math.radians(35)),130,(.1,.85,1),2); light('POINT',(1.1,-1.3,0),(0,0,0),20,(1,.66,.25)); cam((0,-7,0),(math.radians(90),0,0),lens=112); render(HERE+'/../out/lumi_cut.png')
