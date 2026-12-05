import bpy,json,os
scene=bpy.context.scene;scene.frame_set(1);bpy.context.view_layer.update()
names=['SageDhoti','KnottedWaistSash','SashKnot','SashTailLeft','SashTailRight','Janeyu']
records=[]
for name in names:
 obj=bpy.data.objects[name];mesh=obj.data;mesh.calc_loop_triangles();matrix=obj.matrix_world
 def unity(v):return {'x':float(v.x),'y':float(v.z),'z':float(-v.y)}
 vertices=[unity(matrix@v.co) for v in mesh.vertices]
 normal_matrix=matrix.to_3x3().inverted().transposed();normals=[unity((normal_matrix@v.normal).normalized()) for v in mesh.vertices]
 # Split vertices at UV seams and hard normals so Blender's per-loop data survives Unity import.
 out_v=[];out_n=[];out_uv=[];indices=[];weights=[];submeshes=[[] for _ in mesh.materials];lookup={}
 for tri in mesh.loop_triangles:
  face=[]
  for loop_id in tri.loops:
   loop=mesh.loops[loop_id];i=loop.vertex_index;uv=mesh.uv_layers.active.data[loop_id].uv if mesh.uv_layers.active else (0,0)
   key=(i,round(float(uv[0]),7),round(float(uv[1]),7))
   if key not in lookup:
    lookup[key]=len(out_v);out_v.append(vertices[i]);out_n.append(normals[i]);out_uv.append({'x':float(uv[0]),'y':float(uv[1])})
    influences=sorted([(g.group,g.weight) for g in mesh.vertices[i].groups if obj.vertex_groups[g.group].name in bpy.data.objects['SageReviewRig'].data.bones],key=lambda x:-x[1])[:4]
    if not influences:influences=[(0,1)]
    total=sum(w for _,w in influences)
    for slot in range(4):
     indices.append(influences[slot][0] if slot<len(influences) else 0);weights.append(float(influences[slot][1]/total) if slot<len(influences) else 0.)
   face.append(lookup[key])
  submeshes[min(tri.material_index,len(submeshes)-1)].extend(face)
 records.append({'name':name,'vertices':out_v,'normals':out_n,'uv':out_uv,'submeshes':[{'indices':s} for s in submeshes],'materials':[m.name for m in mesh.materials],'bones':[g.name for g in obj.vertex_groups],'indices':indices,'weights':weights})
path='D:/UnityProjects/Tapasya/BlenderReview/approved_sage_to_unity.json'
with open(path,'w',encoding='utf8') as f:json.dump({'objects':records,'source_blend':bpy.data.filepath,'approved':True},f,separators=(',',':'))
# Keep a standard interchange copy alongside the review file.
bpy.ops.object.select_all(action='DESELECT')
for name in names:bpy.data.objects[name].select_set(True)
arm=bpy.data.objects['SageReviewRig'];arm.select_set(True);bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath='D:/UnityProjects/Tapasya/BlenderReview/SageApprovedOutfit.fbx',use_selection=True,object_types={'ARMATURE','MESH'},use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='COPY',embed_textures=True)
result={'json':path,'objects':[{'name':r['name'],'vertices':len(r['vertices'])} for r in records],'fbx':'D:/UnityProjects/Tapasya/BlenderReview/SageApprovedOutfit.fbx'}
