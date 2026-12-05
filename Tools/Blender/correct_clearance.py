import bpy,bmesh
obj=bpy.data.objects['SageDhoti'];backup=bpy.data.objects['Dhoti_Welded_Before_Clearance'];cutter=bpy.data.objects['Dhoti_Hip_And_Leg_Clearance_Cutter']
obj.data=backup.data.copy()
bm=bmesh.new();bm.from_mesh(obj.data);volume=bm.calc_volume(signed=True)
if volume<0:bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
bm.to_mesh(obj.data);bm.free();obj.data.update()
# Keep the existing surface and use a deliberately smaller interior cutter.
inner=bpy.data.materials['Dhoti_Inner_Cotton']
if inner.name not in obj.data.materials:obj.data.materials.append(inner)
bpy.ops.object.select_all(action='DESELECT');obj.hide_set(False);obj.select_set(True);bpy.context.view_layer.objects.active=obj
boolean=obj.modifiers.new('Interior_Clearance','BOOLEAN');boolean.operation='DIFFERENCE';boolean.solver='EXACT';boolean.object=cutter
bpy.ops.object.modifier_move_up(modifier=boolean.name);bpy.ops.object.modifier_apply(modifier=boolean.name)
bm=bmesh.new();bm.from_mesh(obj.data);after_volume=bm.calc_volume(signed=True);faces=len(bm.faces);bm.free()
result={'original_signed_volume':volume,'updated_signed_volume':after_volume,'faces':faces,'vertices':len(obj.data.vertices)}
bpy.context.scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/dhoti_clearance_corrected.png';bpy.context.scene.render.resolution_percentage=65
bpy.ops.render.render(write_still=True)
