import bpy,os
scene=bpy.context.scene;scene.frame_set(1)
notes=bpy.data.texts.get('DHOTI_REVIEW_NOTES') or bpy.data.texts.new('DHOTI_REVIEW_NOTES')
notes.clear();notes.write('TAPASYA - BLENDER DHOTI REVIEW\n\nShoulder cloth removed.\nWide waist sash, knot and tails raised together to the dhoti top edge.\nDhoti UVs and outer fold silhouette retained.\nCoincident geometry welded, degenerate faces removed, compatible triangles paired.\nHidden top/hem caps opened; hip/thigh/shin skin weights normalized.\n\nTimeline: frame 1 standing, frame 24 spread-leg review, frame 48 standing.\nThe two hidden Dhoti reference objects preserve earlier stages.\n\nREVIEW ONLY: these Blender dhoti and sash edits have not been exported back into Unity.\nFinal retopology and cloth simulation should be checked against the eventual human body and actual attack animations.\n')
cutter=bpy.data.objects.get('Dhoti_Hip_And_Leg_Clearance_Cutter')
if cutter:bpy.data.objects.remove(cutter,do_unlink=True)
scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Updated_Front.png'
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Review.blend')
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  area.spaces.active.region_3d.view_perspective='CAMERA';area.spaces.active.shading.type='MATERIAL';area.spaces.active.overlay.show_overlays=False
bpy.ops.screen.screenshot(filepath='D:/UnityProjects/Tapasya/BlenderReview/Blender_Review_Viewport.png')
result={'file':bpy.data.filepath,'active_object':bpy.context.view_layer.objects.active.name,'frame':scene.frame_current,'shoulder_cloth_objects':len([o for o in scene.objects if 'ShoulderCloth' in o.name]),'textures_packed':True,'viewport':'D:/UnityProjects/Tapasya/BlenderReview/Blender_Review_Viewport.png'}
