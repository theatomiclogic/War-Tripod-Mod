"""clean dark-metal sheet for the new body: contact shade + which part, baked from the rigged model at rest -> source/bake_{ao,tone}.png"""
import bpy,os
P=__import__('os').path.dirname(__import__('os').path.dirname(__import__('os').path.abspath(__file__))).replace('\\','/')+'/'; bpy.ops.wm.open_mainfile(filepath=P+'source/WarTripod_Rig.blend'); sc=bpy.context.scene
ob=bpy.data.objects['Model_0']; ob.modifiers.clear(); ob.parent=None; occ=ob.copy(); occ.data=ob.data.copy(); sc.collection.objects.link(occ)
import bmesh
def keep(o,f):
    bm=bmesh.new(); bm.from_mesh(o.data); a=bm.faces.layers.int['mir']; bmesh.ops.delete(bm,geom=[q for q in bm.faces if not f(q.material_index==0 and not q[a])],context='FACES'); bm.to_mesh(o.data); bm.free()
keep(ob,lambda own:own); keep(occ,lambda own:not own)
at=ob.data.attributes['tone'].data; me=ob.data; me.materials.clear(); T=[0,.5,1]
for i,t in enumerate(T):
    m=bpy.data.materials.new('t%d'%i); m.use_nodes=True; n=m.node_tree.nodes; n['Principled BSDF'].inputs['Emission Color'].default_value=(t,t,t,1); n['Principled BSDF'].inputs['Emission Strength'].default_value=1; x=n.new('ShaderNodeTexImage'); n.active=x; me.materials.append(m)
for p in me.polygons: p.material_index=at[p.index].value
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=48; sc.world=bpy.data.worlds.new('w'); sc.world.light_settings.distance=5; sc.render.bake.margin=8; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active=ob
for name,kind,sm in(('ao','AO',48),('tone','EMIT',1)):
    im=bpy.data.images.new(name,2048,2048,float_buffer=False); im.colorspace_settings.name='Non-Color'; sc.cycles.samples=sm
    for m in me.materials: m.node_tree.nodes.active.image=im
    bpy.ops.object.bake(type=kind,margin=8); im.filepath_raw=P+'source/bake_%s.png'%name; im.file_format='PNG'; im.save(); print('BAKED',name)
