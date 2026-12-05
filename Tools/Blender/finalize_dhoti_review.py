import bpy,bmesh,math
from mathutils import Vector
obj=bpy.data.objects['SageDhoti'];arm=bpy.data.objects['SageReviewRig']
# Open just the hidden waist/hem caps, keeping the textured outside folds intact.
bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));remove=[];top=0;bottom=0
for f in bm.faces:
 c=f.calc_center_median()
 if c.z>.99 and f.normal.z>.35 and (c.x/.105)**2+((c.y-.018)/.080)**2<1:
  remove.append(f);top+=1
 elif c.z<.45 and f.normal.z<-.4 and min((c.x-.10)**2+(c.y-.028)**2,(c.x+.10)**2+(c.y-.028)**2)<.060**2:
  remove.append(f);bottom+=1
bmesh.ops.delete(bm,geom=remove,context='FACES');bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=.000001);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));boundaries=sum(e.is_boundary for e in bm.edges);bm.to_mesh(obj.data);bm.free();obj.data.update()
obj.data.normals_split_custom_set([(0,0,0)]*len(obj.data.loops))
for p in obj.data.polygons:p.use_smooth=True
# Normalize separate leg-panel influences; waistband remains on the hips.
obj.vertex_groups.clear();names=['Hips','Left_UpperLeg','Right_UpperLeg','Left_LowerLeg','Right_LowerLeg'];groups={n:obj.vertex_groups.new(name=n) for n in names}
for v in obj.data.vertices:
 z=v.co.z;x=v.co.x;hip=max(0,min(1,(z-.73)/.16));hip=hip*hip*(3-2*hip);side='Left' if x<0 else 'Right';other='Right' if side=='Left' else 'Left';knee=arm.data.bones[side+'_LowerLeg'].head_local.z
 lower=max(0,min(1,(knee+.09-z)/.2));lower=lower*lower*(3-2*lower);s=.5+.5*min(1,abs(x)/.04)
 values={'Hips':hip,side+'_UpperLeg':(1-hip)*(1-lower)*s,side+'_LowerLeg':(1-hip)*lower*s,other+'_UpperLeg':(1-hip)*(1-lower)*(1-s),other+'_LowerLeg':(1-hip)*lower*(1-s)}
 for name,w in values.items():
  if w>.00001:groups[name].add([v.index],w,'REPLACE')
# Lift the wide sash to the start of the dhoti, moving its knot and tails together.
for name in ['KnottedWaistSash','SashKnot','SashTailLeft','SashTailRight']:
 o=bpy.data.objects.get(name)
 if o:
  for v in o.data.vertices:v.co.z+=.157
  o.data.update()
  o['review_adjustment']='Raised to dhoti top edge with knot and tails'
# Use the authored shoulder-to-hip route for the Janeyu instead of edit-mode cloth cache positions.
j=bpy.data.objects.get('Janeyu')
path=[Vector(p) for p in [(-.18,-.01,1.49),(-.15,-.255,1.37),(-.015,-.265,1.195),(.16,-.21,1.022),(.17,-.12,.95),(.13,.17,1.0),(-.04,.17,1.216),(-.18,-.01,1.49)]]
def point(t):
 scaled=t*(len(path)-1);i=min(int(scaled),len(path)-2);u=scaled-i;a=path[max(0,i-1)];b=path[i];c=path[i+1];d=path[min(len(path)-1,i+2)];return .5*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u)
if j:
 for row in range(81):
  t=row/80;p=point(t);tangent=point(min(1,t+.005))-point(max(0,t-.005));side=tangent.cross(Vector((0,-1,0))).normalized()
  for col in range(3):j.data.vertices[row*3+col].co=p+side*(col/2-.5)*.010
 j.data.update()
# Pose review, kept on the timeline rather than committed into the standing fit.
for name in ['Left_UpperLeg','Right_UpperLeg','Left_LowerLeg','Right_LowerLeg']:
 bone=arm.pose.bones[name];bone.rotation_mode='XYZ';bone.rotation_euler=(0,0,0);bone.keyframe_insert(data_path='rotation_euler',frame=1)
for name,angle in [('Left_UpperLeg',.24),('Right_UpperLeg',-.24),('Left_LowerLeg',0),('Right_LowerLeg',0)]:
 bone=arm.pose.bones[name];bone.rotation_euler=(.12 if 'Lower' in name else 0,0,angle);bone.keyframe_insert(data_path='rotation_euler',frame=24)
 bone.rotation_euler=(0,0,0);bone.keyframe_insert(data_path='rotation_euler',frame=48)
if arm.animation_data and arm.animation_data.action:arm.animation_data.action.name='Dhoti_Leg_Clearance_Review'
obj['review_changes']='Coincident vertices welded; hidden cap openings; hips/thigh/shin weights normalized; UVs retained. Wider sash raised to dhoti start.'
obj['unity_status']='Blender review only; not reimported'
scene=bpy.context.scene;scene.frame_start=1;scene.frame_end=48;scene.frame_set(1);scene.render.resolution_percentage=85;scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Updated_Front.png'
bpy.ops.render.render(write_still=True)
scene.frame_set(24);scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Pose_Check.png';bpy.ops.render.render(write_still=True)
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT');obj.hide_set(False);obj.select_set(True);bpy.context.view_layer.objects.active=obj
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  area.spaces.active.region_3d.view_perspective='CAMERA';area.spaces.active.shading.type='MATERIAL';area.spaces.active.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Review.blend')
result={'vertices':len(obj.data.vertices),'faces':len(obj.data.polygons),'hidden_waist_caps_opened':top,'hidden_hem_caps_opened':bottom,'boundary_edges':boundaries,'waist_sash_lift_m':.157,'pose_review_frames':[1,24,48],'file':bpy.data.filepath}
