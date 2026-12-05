import bpy
from mathutils import Vector
band=bpy.data.objects['KnottedWaistSash']
before=[max(v.co[i] for v in band.data.vertices)-min(v.co[i] for v in band.data.vertices) for i in range(3)]
for v in band.data.vertices:v.co.x*=.86;v.co.y*=.86
band.data.update();band['review_radius_reduction']=.14
knot=bpy.data.objects.get('SashKnot')
if knot:
 center=sum((v.co.copy() for v in knot.data.vertices),Vector())/len(knot.data.vertices)
 delta=Vector((center.x*(-.14),center.y*(-.14),0))
 for v in knot.data.vertices:v.co+=delta
 knot.data.update()
for name in ['SashTailLeft','SashTailRight']:
 o=bpy.data.objects.get(name)
 if o:
  top=max(v.co.z for v in o.data.vertices);rootverts=[v.co for v in o.data.vertices if v.co.z>top-.02]
  center=sum(rootverts,Vector())/len(rootverts);delta=Vector((center.x*(-.14),center.y*(-.14),0))
  for v in o.data.vertices:v.co+=delta
  o.data.update()
scene=bpy.context.scene;scene.frame_set(1);scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Updated_Front.png';bpy.ops.render.render(write_still=True)
scene.frame_set(24);scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Pose_Check.png';bpy.ops.render.render(write_still=True)
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT');band.select_set(True);bpy.context.view_layer.objects.active=band
bpy.ops.wm.save_as_mainfile(filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Review.blend')
bpy.ops.screen.screenshot(filepath='D:/UnityProjects/Tapasya/BlenderReview/Blender_Review_Viewport.png')
after=[max(v.co[i] for v in band.data.vertices)-min(v.co[i] for v in band.data.vertices) for i in range(3)]
result={'radius_reduction_percent':14,'size_before':before,'size_after':after,'waist_height_unchanged':True,'file':bpy.data.filepath}
