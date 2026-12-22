import bpy, numpy as np, os, math
HERE=os.path.dirname(os.path.abspath(__file__)); FD=os.path.join(HERE,'..','out','fish')
def reset(samples=64,rx=1920,ry=1080,transparent=False):
    bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.render.engine='CYCLES'
    p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='OPTIX'; p.get_devices()
    for d in p.devices: d.use=(d.type=='OPTIX')
    s.cycles.device='GPU'; s.cycles.samples=samples; s.cycles.use_denoising=True
    try: s.cycles.denoiser='OPTIX'
    except Exception: pass
    s.render.resolution_x=rx; s.render.resolution_y=ry; s.render.film_transparent=transparent; s.render.image_settings.file_format='PNG'
    s.render.image_settings.color_mode='RGBA' if transparent else 'RGB'
    s.view_settings.view_transform='AgX'
    try: s.view_settings.look='AgX - Medium High Contrast'
    except Exception: pass
    return s
def fish(id,loc=(0,0,0),rot=(0,0,0),scale=1,jaw=0.0,bend=0.0,glow=6):
    d=np.load(f'{FD}/{id}.npz'); V=d['V'].copy(); C=d['C']; h=d['h']
    for ch,s in((0,-1),(1,.35)):
        a=C[:,ch]*jaw*s*-1; x=V[:,0]-h[0]; z=V[:,2]-h[1]; ca,sa=np.cos(-a),np.sin(-a)
        V[:,0]=h[0]+x*ca-z*sa*-1*-1; V[:,2]=h[1]+x*sa+z*ca
    q=np.clip(.5-V[:,0],0,1.2); V[:,1]+=bend*np.sin(q*4.2-.6)*q**1.5
    me=bpy.data.meshes.new(id); me.from_pydata(V.tolist(),[],d['F'].tolist()); uv=me.uv_layers.new(); uv.data.foreach_set('uv',d['UV'][d['F'].ravel()].astype(np.float32).ravel())
    me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); o=bpy.data.objects.new(id,me); bpy.context.collection.objects.link(o); o.location=loc;o.rotation_euler=rot;o.scale=(scale,)*3
    m=bpy.data.materials.new(id); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f'{FD}/{id}_c.png',check_existing=True); t.image.alpha_mode='CHANNEL_PACKED'
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(f'{FD}/{id}_n.png',check_existing=True); n.image.colorspace_settings.name='Non-Color'
    nt.links.new(t.outputs['Color'],b.inputs['Base Color'])
    sep=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(n.outputs['Color'],sep.inputs[0]); inv=nt.nodes.new('ShaderNodeMath'); inv.operation='MULTIPLY_ADD'; inv.inputs[1].default_value=-.75; inv.inputs[2].default_value=.85; nt.links.new(sep.outputs[2],inv.inputs[0]); nt.links.new(inv.outputs[0],b.inputs['Roughness'])
    cm=nt.nodes.new('ShaderNodeCombineColor'); cm.inputs[2].default_value=.9; nt.links.new(sep.outputs[0],cm.inputs[0]); nt.links.new(sep.outputs[1],cm.inputs[1]); nm=nt.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value=.6; nt.links.new(cm.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal'])
    nt.links.new(t.outputs['Color'],b.inputs['Emission Color']); mu=nt.nodes.new('ShaderNodeMath'); mu.operation='MULTIPLY'; mu.inputs[1].default_value=glow; nt.links.new(t.outputs['Alpha'],mu.inputs[0]); nt.links.new(mu.outputs[0],b.inputs['Emission Strength'])
    b.inputs['Subsurface Weight'].default_value=.12; b.inputs['Subsurface Radius'].default_value=(.05,.03,.02); b.inputs['Coat Weight'].default_value=.35; b.inputs['Coat Roughness'].default_value=.15
    me.materials.append(m); return o
def light(kind,loc,rot,energy,color,size=2):
    l=bpy.data.lights.new('l',kind); l.energy=energy; l.color=color
    if kind=='AREA': l.size=size
    o=bpy.data.objects.new('l',l); o.location=loc; o.rotation_euler=rot; bpy.context.collection.objects.link(o); return o
def world(c,s=1):
    w=bpy.data.worlds.new('w'); bpy.context.scene.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(*c,1); w.node_tree.nodes['Background'].inputs[1].default_value=s
def cam(loc,rot,ortho=None,lens=50):
    c=bpy.data.cameras.new('c'); o=bpy.data.objects.new('c',c); o.location=loc;o.rotation_euler=rot; bpy.context.collection.objects.link(o); bpy.context.scene.camera=o; c.lens=lens
    if ortho: c.type='ORTHO'; c.ortho_scale=ortho
    return o
def render(path): bpy.context.scene.render.filepath=os.path.abspath(path); bpy.ops.render.render(write_still=True)
