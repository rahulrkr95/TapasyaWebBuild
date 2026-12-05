import bpy,bmesh,math
from mathutils import Vector
obj=bpy.data.objects['SageDhoti'];arm=bpy.data.objects['SageReviewRig'];collection=bpy.data.collections['Tapasya Sage - Dhoti Review']
# Preserve the welded stage separately before cutting the inside of the solid AI mesh.
backup=obj.copy();backup.data=obj.data.copy();backup.name='Dhoti_Welded_Before_Clearance';collection.objects.link(backup);backup.hide_render=True;backup.hide_set(True)
inner=bpy.data.materials.new('Dhoti_Inner_Cotton');inner.use_nodes=True;inner.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.56,.46,.28,1);inner.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.9
obj.data.materials.append(inner)
cutters=[]
def sphere(name,center,scale):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=16,location=center);o=bpy.context.object;o.name=name;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);cutters.append(o)
def capsule(a,b,radius):
 delta=b-a;bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=radius,depth=delta.length,location=(a+b)*.5);o=bpy.context.object;o.rotation_euler=delta.to_track_quat('Z','Y').to_euler();bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);cutters.append(o);sphere('LegClearanceCap',a,(radius,radius,radius));sphere('LegClearanceCap',b,(radius,radius,radius))
sphere('HipClearance',(0,.018,.91),(.128,.098,.15))
bpy.ops.mesh.primitive_cylinder_add(vertices=40,radius=1,depth=.38,location=(0,.018,1.085));o=bpy.context.object;o.name='WaistOpening';o.scale=(.118,.092,1);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);cutters.append(o)
for side in ['Left','Right']:
 thigh=arm.data.bones[side+'_UpperLeg'].head_local.copy();knee=arm.data.bones[side+'_LowerLeg'].head_local.copy();foot=arm.data.bones[side+'_Foot'].head_local.copy()
 capsule(thigh,knee,.082);capsule(knee,Vector((foot.x,foot.y,.17)),.064)
bpy.ops.object.select_all(action='DESELECT')
for o in cutters:o.select_set(True)
bpy.context.view_layer.objects.active=cutters[0];bpy.ops.object.join();cutter=bpy.context.object;cutter.name='Dhoti_Hip_And_Leg_Clearance_Cutter'
remesh=cutter.modifiers.new('UnifyClearanceVolumes','REMESH');remesh.mode='VOXEL';remesh.voxel_size=.008;remesh.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=remesh.name)
cutter.data.materials.clear();cutter.data.materials.append(obj.data.materials[0]);cutter.data.materials.append(inner)
for p in cutter.data.polygons:p.material_index=1
bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
boolean=obj.modifiers.new('HollowWaistAndLegOpenings','BOOLEAN');boolean.operation='DIFFERENCE';boolean.solver='EXACT';boolean.object=cutter
# Operate on rest geometry, before the armature deforms it.
bpy.ops.object.modifier_move_up(modifier=boolean.name)
bpy.ops.object.modifier_apply(modifier=boolean.name)
cutter.hide_render=True;cutter.hide_set(True)
# Skin the waistband to hips, and use local leg segments rather than stretching both legs together.
obj.vertex_groups.clear();names=['Hips','Left_UpperLeg','Right_UpperLeg','Left_LowerLeg','Right_LowerLeg'];groups={n:obj.vertex_groups.new(name=n) for n in names}
for v in obj.data.vertices:
 z=v.co.z;x=v.co.x
 hip=max(0,min(1,(z-.70)/.18));hip=hip*hip*(3-2*hip)
 side='Left' if x<0 else 'Right'
 knee=arm.data.bones[side+'_LowerLeg'].head_local.z
 lower=max(0,min(1,(knee+.09-z)/.20));lower=lower*lower*(3-2*lower)
 # A small midline blend avoids a hard visible seam in the central fabric.
 side_weight=max(0,min(1,(abs(x)-.008)/.045));side_weight=.78+.22*side_weight
 other='Right' if side=='Left' else 'Left'
 values={'Hips':hip,side+'_UpperLeg':(1-hip)*(1-lower)*side_weight,side+'_LowerLeg':(1-hip)*lower*side_weight,other+'_UpperLeg':(1-hip)*(1-lower)*(1-side_weight),other+'_LowerLeg':(1-hip)*lower*(1-side_weight)}
 for name,w in values.items():
  if w>.00001:groups[name].add([v.index],w,'REPLACE')
# Bevel-weight-free smooth shading retains the sculpted pleats and the existing outside UVs.
bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000005);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free();obj.data.update()
for p in obj.data.polygons:p.use_smooth=True
obj.data.normals_split_custom_set([(0,0,0)]*len(obj.data.loops))
obj['review_changes']='Welded UV-split geometry; hollow hip and two-leg clearance; normalized hips/thigh/shin weights; original outer texture retained'
obj['unity_status']='REVIEW ONLY - not exported back to Unity'
scene=bpy.context.scene;scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/dhoti_blender_updated.png';scene.render.resolution_percentage=85
bpy.ops.wm.save_as_mainfile(filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Review.blend')
bpy.ops.render.render(write_still=True)
result={'vertices':len(obj.data.vertices),'faces':len(obj.data.polygons),'inside_material_faces':sum(p.material_index==1 for p in obj.data.polygons),'weights':'hips + corresponding thigh/shin, normalized','render':scene.render.filepath}
