"""The leap: a rigged Emberfin in Blender, keyed by hand, baked to curves the game plays on any hero.
  blender -b -P Art/src/leap.py -- build                    make Art/src/leap.blend from the keys below, then export
  blender -b Art/src/leap.blend -P Art/src/leap.py -- export   bake the keys you edited in Blender
  add `sheet` to either to render a contact sheet to Art/preview/
Rig: "Leap" (empty) carries height, travel and pitch; "Ember" carries roll, the arch modifier and the shape keys wag and jaw.
Each clip is a pair of timeline markers, NAME and NAME_end. Height and travel run 0..1; the game scales them.
"""
import bpy, json, math, os, struct, sys
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.join(HERE,'..','..'); FISH=os.path.join(ROOT,'Assets','Lumivore','Art','Fish')
OUT=os.path.join(FISH,'leap.json'); FPS=60; UP=2.6; AHEAD=3.4   # preview scale only
arc=lambda n=8:[(i/n,1-(2*i/n-1)**2) for i in range(n+1)]
CLIPS={
 # a clean arc with one roll around the body
 'leap':dict(seconds=1.15,height=arc(),travel=[(0,0),(1,1)],
  pitch=[(0,76),(.25,50),(.5,0),(.75,-50),(1,-76)], roll=[(0,0),(.16,0),(.74,360),(1,360)],
  arch=[(0,-.55),(.18,-.35),(.5,1.15),(.8,.45),(1,0)], wag=[(0,.55),(.1,-.6),(.2,.5),(.32,-.3),(.46,.2),(.62,-.12),(1,0)], jaw=[(0,0),(.2,.1),(.4,.75),(.62,.5),(.85,0),(1,0)]),
 # out of a dash: a tight forward somersault that opens before the water
 'flip':dict(seconds=1.5,height=arc(),travel=[(0,0),(1,1)],
  pitch=[(0,82),(.2,56),(.76,-368),(1,-436)], roll=[(0,0),(.3,-18),(.55,22),(.85,0),(1,0)],
  arch=[(0,-.65),(.18,-.3),(.42,1.9),(.6,1.8),(.82,.3),(1,0)], wag=[(0,.6),(.08,-.65),(.17,.5),(.3,-.25),(.5,.12),(1,0)], jaw=[(0,0),(.3,.2),(.5,.85),(.75,.3),(.9,0),(1,0)]),
}
CH=['height','travel','pitch','roll','arch','wag','jaw']

def read(id):
    b=open(os.path.join(FISH,id+'.bytes'),'rb').read(); n,t=struct.unpack_from('<ii',b); h=struct.unpack_from('<ff',b,8); f=np.frombuffer(b,'<f4',n*12,16)
    V=f[:n*3].reshape(-1,3); UV=f[n*6:n*8].reshape(-1,2); C=f[n*8:n*12].reshape(-1,4); return V[:,[0,2,1]].astype(float),UV,C,np.frombuffer(b,'<i4',t*3,16+n*48).reshape(-1,3),h
def rig():
    bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.render.fps=FPS
    V,UV,C,F,h=read('ember'); me=bpy.data.meshes.new('Ember'); me.from_pydata(V.tolist(),[],F.tolist()); me.uv_layers.new().data.foreach_set('uv',UV[F.ravel()].astype(np.float32).ravel()); me.polygons.foreach_set('use_smooth',[True]*len(F))
    o=bpy.data.objects.new('Ember',me); s.collection.objects.link(o); o.rotation_mode='XYZ'
    m=bpy.data.materials.new('Ember'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(os.path.join(FISH,'ember_c.png')); t.image.alpha_mode='CHANNEL_PACKED'
    nt.links.new(t.outputs['Color'],b.inputs['Base Color']); nt.links.new(t.outputs['Color'],b.inputs['Emission Color']); nt.links.new(t.outputs['Alpha'],b.inputs['Emission Strength']); b.inputs['Roughness'].default_value=.3; me.materials.append(m)
    o.shape_key_add(name='Basis'); q=np.clip(.5-V[:,0],0,1)
    k=o.shape_key_add(name='wag'); W=V.copy(); W[:,1]+=q*q; k.data.foreach_set('co',W.ravel()); k.slider_min,k.slider_max=-1,1; k.value=0
    k=o.shape_key_add(name='jaw'); a=-C[:,0]*.72+C[:,1]*.26; x,z=V[:,0]-h[0],V[:,2]-h[1]; J=V.copy(); J[:,0]=h[0]+x*np.cos(a)-z*np.sin(a); J[:,2]=h[1]+x*np.sin(a)+z*np.cos(a); k.data.foreach_set('co',J.ravel()); k.value=0
    b=o.modifiers.new('arch','SIMPLE_DEFORM'); b.deform_method='BEND'; b.deform_axis='Z'
    g=bpy.data.objects.new('ArchAxis',None); s.collection.objects.link(g); g.empty_display_size=.1; g.parent=o; g.rotation_euler.x=math.pi/2; b.origin=g # Blender bends X toward Y; this turns it into nose and tail down
    p=bpy.data.objects.new('Leap',None); s.collection.objects.link(p); p.empty_display_size=.3; o.parent=p; return p,o
def span(o): x=[v.co.x for v in o.data.vertices]; return max(x)-min(x)
def bent(o):
    dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg).to_mesh(); r=np.empty(len(e.vertices)*3); e.vertices.foreach_get('co',r); return r.reshape(-1,3)
def shader_arch(V,k): R=1/k; a=V[:,0]*k; return np.stack([(R+V[:,2])*np.sin(a),V[:,1],(R+V[:,2])*np.cos(a)-R],-1)
def build():
    p,o=rig(); V=np.array([v.co[:] for v in o.data.vertices]); L=span(o); mod=o.modifiers['arch']
    # what you see in Blender has to be what the fish shader does
    err={}
    for sg in(1,-1): mod.angle=sg*1.2*L; bpy.context.view_layer.update(); err[sg]=np.abs(bent(o)-shader_arch(V,1.2)).max()
    sg=min(err,key=err.get); print('[leap] arch matches the shader within',round(err[sg],4)); assert err[sg]<.05,err
    o['arch_sign']=sg; s=bpy.context.scene; at=1
    for name,c in CLIPS.items():
        n=round(c['seconds']*FPS); s.timeline_markers.new(name,frame=at); s.timeline_markers.new(name+'_end',frame=at+n)
        def key(ch,put): 
            for t,v in c[ch]: put(v,at+t*n)
        def k1(v,f): p.location.z=v*UP; p.keyframe_insert('location',index=2,frame=f)
        def k2(v,f): p.location.x=v*AHEAD; p.keyframe_insert('location',index=0,frame=f)
        def k3(v,f): p.rotation_euler.y=-math.radians(v); p.keyframe_insert('rotation_euler',index=1,frame=f)
        def k4(v,f): o.rotation_euler.x=math.radians(v); o.keyframe_insert('rotation_euler',index=0,frame=f)
        def k5(v,f): mod.angle=sg*v*L; mod.keyframe_insert('angle',frame=f)
        def k6(v,f): b=o.data.shape_keys.key_blocks['wag']; b.value=v; b.keyframe_insert('value',frame=f)
        def k7(v,f): b=o.data.shape_keys.key_blocks['jaw']; b.value=v; b.keyframe_insert('value',frame=f)
        for ch,put in zip(CH,(k1,k2,k3,k4,k5,k6,k7)): key(ch,put)
        at+=n+30
    for ad in(p.animation_data,o.animation_data,o.data.shape_keys.animation_data):
        for bag in ad.action.layers[0].strips[0].channelbags:
            for fc in bag.fcurves:
                line='location' in fc.data_path
                for i,kp in enumerate(fc.keyframe_points):
                    kp.interpolation='LINEAR' if line and fc.array_index==0 else 'BEZIER'; kp.handle_left_type=kp.handle_right_type='AUTO' if line else 'AUTO_CLAMPED'
                    if line and round(kp.co[1],3)==0 and fc.array_index==2: kp.handle_left_type=kp.handle_right_type='VECTOR'
                fc.update()
    s.frame_start=1; s.frame_end=at-30; stage(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE,'leap.blend')); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_mainfile()
def stage():
    s=bpy.context.scene; c=bpy.data.cameras.new('Cam'); c.type='ORTHO'; c.ortho_scale=6; o=bpy.data.objects.new('Cam',c); o.location=(AHEAD/2,-10,UP/2); o.rotation_euler=(math.pi/2,0,0); s.collection.objects.link(o); s.camera=o
    l=bpy.data.lights.new('Sun','SUN'); l.energy=4; o=bpy.data.objects.new('Sun',l); o.rotation_euler=(.7,.3,0); s.collection.objects.link(o)
    w=bpy.data.worlds.new('Sky'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.6,.8,1); s.render.resolution_x=480; s.render.resolution_y=360; s.view_settings.view_transform='Standard'
def export():
    s=bpy.context.scene; p,o=bpy.data.objects['Leap'],bpy.data.objects['Ember']; L=span(o); mk={m.name:m.frame for m in s.timeline_markers}; clips=[]
    for name in [m for m in mk if m+'_end' in mk]:
        a,b=mk[name],mk[name+'_end']; N=48; rows={c:[] for c in CH}
        for i in range(N+1):
            f=a+(b-a)*i/N; s.frame_set(int(f),subframe=f-int(f)); kb=o.data.shape_keys.key_blocks
            for ch,v in zip(CH,(p.location.z/UP,p.location.x/AHEAD,-math.degrees(p.rotation_euler.y),math.degrees(o.rotation_euler.x),o.modifiers['arch'].angle/L*o['arch_sign'],kb['wag'].value,kb['jaw'].value)): rows[ch].append(round(v,4))
        clips.append(dict(name=name,seconds=round((b-a)/s.render.fps,4),**rows)); print('[leap]',name,clips[-1]['seconds'],'s, apex',max(rows['height']),'ends',rows['height'][0],rows['height'][-1])
    json.dump(dict(clips=clips),open(OUT,'w'),separators=(',',':')); print('[leap] wrote',os.path.normpath(OUT))
def sheet():
    s=bpy.context.scene; d=os.path.join(ROOT,'Art','preview'); os.makedirs(d,exist_ok=True); mk={m.name:m.frame for m in s.timeline_markers}; s.render.engine='CYCLES'; s.cycles.samples=12; s.cycles.use_denoising=False
    for name in [m for m in mk if m+'_end' in mk]:
        for i in range(12): s.frame_set(round(mk[name]+(mk[name+'_end']-mk[name])*i/11)); s.render.filepath=os.path.join(d,f'{name}_{i:02}.png'); bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    arg=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    if 'build' in arg: build()
    export()
    if 'sheet' in arg: sheet()
