import bpy, json, math, bmesh, os
from mathutils import Vector
base='D:/UnityProjects/Tapasya/BlenderReview'
with open(base+'/sage_unity_snapshot.json',encoding='utf8') as f:data=json.load(f)
collection=bpy.data.collections.new('Tapasya Sage - Dhoti Review')
bpy.context.scene.collection.children.link(collection)
def xyz(v):return (v['x'],-v['z'],v['y'])
armdata=bpy.data.armatures.new('SageReviewSkeleton')
arm=bpy.data.objects.new('SageReviewRig',armdata);collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
heads={b['name']:Vector(xyz(b['position'])) for b in data['bones']}
children={n:[] for n in heads}
for b in data['bones']:
 if b['parent'] in children:children[b['parent']].append(b['name'])
for b in data['bones']:
 bone=armdata.edit_bones.new(b['name']);bone.head=heads[b['name']]
 candidates=sorted(children[b['name']],key=lambda n:('Twist' in n,'Eye' in n,'Hair' in n))
 tail=heads[candidates[0]] if candidates else bone.head+Vector((0,0,.035))
 if (tail-bone.head).length<.008:tail=bone.head+Vector((0,0,.035))
 bone.tail=tail
for b in data['bones']:
 if b['parent'] in heads:armdata.edit_bones[b['name']].parent=armdata.edit_bones[b['parent']]
bpy.ops.object.mode_set(mode='OBJECT');arm.select_set(False);arm.show_in_front=False
mats={}
for record in data['objects']:
 mesh=bpy.data.meshes.new(record['name']+'_Mesh');faces=[];material_ids=[]
 for i,sub in enumerate(record['submeshes']):
  seq=sub['indices'];faces.extend([tuple(seq[j:j+3]) for j in range(0,len(seq),3)]);material_ids.extend([i]*(len(seq)//3))
 mesh.from_pydata([xyz(v) for v in record['vertices']],[],faces);mesh.update()
 obj=bpy.data.objects.new(record['name'],mesh);collection.objects.link(obj)
 for info in record['materials']:
  if info['name'] not in mats:
   mat=bpy.data.materials.new(info['name']);mat.use_nodes=True;bsdf=mat.node_tree.nodes.get('Principled BSDF');color=info['color'];bsdf.inputs['Base Color'].default_value=(color['r'],color['g'],color['b'],color['a']);bsdf.inputs['Roughness'].default_value=.7
   if info['texture'] and os.path.exists(info['texture']):
    image=bpy.data.images.load(info['texture'],check_existing=True);node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;mat.node_tree.links.new(node.outputs['Color'],bsdf.inputs['Base Color'])
   mats[info['name']]=mat
  mesh.materials.append(mats[info['name']])
 for poly,mat_id in zip(mesh.polygons,material_ids):poly.material_index=min(mat_id,max(0,len(mesh.materials)-1));poly.use_smooth=True
 if len(record['uv'])==len(mesh.vertices):
  uv=mesh.uv_layers.new(name='UVMap')
  for poly in mesh.polygons:
   for loop in poly.loop_indices:
    coord=record['uv'][mesh.loops[loop].vertex_index];uv.data[loop].uv=(coord['x'],coord['y'])
 if len(record['normals'])==len(mesh.vertices):
  mesh.normals_split_custom_set_from_vertices([xyz(n) for n in record['normals']])
 if record['bones']:
  groups=[obj.vertex_groups.new(name=n) for n in record['bones']]
  indices=record['indices'];weights=record['weights']
  for i in range(len(mesh.vertices)):
   for slot in range(4):
    w=weights[i*4+slot]
    if w>.00001:groups[indices[i*4+slot]].add([i],w,'REPLACE')
  mod=obj.modifiers.new('SageSkeleton','ARMATURE');mod.object=arm;obj.parent=arm
 obj['source']='Unity fitted snapshot; Blender review only'
scene=bpy.context.scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=1000;scene.render.resolution_y=1100;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('SageStudio') if not scene.world else scene.world;scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.16,.18,.22,1);world.node_tree.nodes['Background'].inputs[1].default_value=.45
camdata=bpy.data.cameras.new('ReviewCamera');cam=bpy.data.objects.new('ReviewCamera',camdata);collection.objects.link(cam);cam.location=(2.5,-6,2.35);direction=Vector((0,0,1))-cam.location;cam.rotation_euler=direction.to_track_quat('-Z','Y').to_euler();camdata.type='ORTHO';camdata.ortho_scale=2.3;scene.camera=cam
for name,pos,power,size in [('Key',(3,-4,5),650,4),('Fill',(-3,-2,3),400,3),('Rim',(2,3,4),700,3)]:
 ld=bpy.data.lights.new(name,'AREA');ld.energy=power;ld.shape='DISK';ld.size=size;o=bpy.data.objects.new(name,ld);collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  area.spaces.active.region_3d.view_perspective='CAMERA';area.spaces.active.shading.type='MATERIAL';area.spaces.active.overlay.show_overlays=False
obj=bpy.data.objects.get('SageDhoti');bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bm=bmesh.new();bm.from_mesh(obj.data)
result={'objects':len(collection.objects),'dhoti_vertices':len(bm.verts),'dhoti_faces':len(bm.faces),'boundary_edges':sum(e.is_boundary for e in bm.edges),'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),'dhoti_dimensions':list(obj.dimensions),'file':base+'/SageDhoti_Review.blend'}
bm.free()
bpy.ops.wm.save_as_mainfile(filepath=base+'/SageDhoti_Review.blend')
