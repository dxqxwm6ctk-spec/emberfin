"""The king's crown of the open sea: blender -b -P Art/src/crown.py  ->  Assets/Lumivore/Art/Tex/ic_crown.png"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from fish_lib import *
import bmesh
from mathutils import Vector as V
s=reset(128,512,384,True); s.view_settings.view_transform='Standard'; s.view_settings.look='None'; world((.62,.50,.36),.55); R=1.0; N=5; W=N*24
def mat(n,c,rough,metal=0,glow=0,coat=0):
    m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; b.inputs['Emission Color'].default_value=(*c,1); b.inputs['Emission Strength'].default_value=glow; b.inputs['Coat Weight'].default_value=coat; return m
gold=mat('gold',(1.0,.52,.07),.27,1,.16); pearl=mat('pearl',(.92,.84,.74),.2,0,.04,1); gem=mat('gem',(.0,.55,.62),.08,0,.35,1); ember=mat('ember',(1,.13,.02),.08,0,.35,1)
# wall: a flared band whose top edge rises into five points, the middle one facing us
bm=bmesh.new(); H=16; rows=[]
for j in range(H+1):
    row=[]
    for i in range(W):
        a=2*math.pi*i/W; t=(a*N/(2*math.pi)+.0)%1; k=abs(1-2*t); top=.44+.62*k**1.5; z=top*j/H; r=R*(1+.17*z**1.3); row.append(bm.verts.new((r*math.sin(a),-r*math.cos(a),z)))
    rows.append(row)
for j in range(H):
    for i in range(W): bm.faces.new((rows[j][i],rows[j][(i+1)%W],rows[j+1][(i+1)%W],rows[j+1][i]))
me=bpy.data.meshes.new('wall'); bm.to_mesh(me); o=bpy.data.objects.new('wall',me); bpy.context.collection.objects.link(o); me.materials.append(gold)
for p in me.polygons: p.use_smooth=True
m=o.modifiers.new('t','SOLIDIFY'); m.thickness=.085; m.offset=0; m=o.modifiers.new('b','BEVEL'); m.width=.022; m.segments=3
def ring(z,r,t): bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=120,minor_segments=20,location=(0,0,z)); x=bpy.context.object; x.data.materials.append(gold); bpy.ops.object.shade_smooth()
ring(.02,R,.085); ring(.33,R*1.045,.045)
def ball(at,r,m,sc=(1,1,1),rz=0): bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=at,segments=40,ring_count=24,rotation=(0,0,rz)); x=bpy.context.object; x.scale=sc; x.data.materials.append(m); bpy.ops.object.shade_smooth()
for i in range(N):
    a=2*math.pi*i/N; z=1.06; r=R*(1+.17*z**1.3); ball((r*math.sin(a),-r*math.cos(a),z+.07),.135,pearl)
    r=R*1.075; ball((r*math.sin(a),-r*math.cos(a),.185),.105,gem if i==0 else ember,(1.25 if i==0 else 1,.55,1),a)
    a+=math.pi/N; r=R*1.06; ball((r*math.sin(a),-r*math.cos(a),.185),.055,pearl)
def aim(loc,e,c,sz=1.5): o=light('AREA',loc,(0,0,0),e,c,sz); o.rotation_euler=(V((0,0,.5))-V(loc)).to_track_quat('-Z','Y').to_euler()
aim((-1.4,-5.0,.9),190,(1,.93,.78),3.2); aim((-1.2,-2.6,4.2),110,(1,.96,.88),1.6); aim((3.2,-1.6,1.4),70,(1,.62,.28)); aim((-3.2,1.8,2.2),130,(.30,.88,1)); aim((0,2.4,3.4),90,(1,.9,.7))
c=cam((0,-9,2.45),(math.radians(90-12),0,0),lens=112); render(HERE+'/../../Assets/Lumivore/Art/Tex/ic_crown.png')
