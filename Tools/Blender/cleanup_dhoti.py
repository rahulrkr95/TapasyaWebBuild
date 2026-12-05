import bpy,bmesh,math
obj=bpy.data.objects['SageDhoti']
reference=obj.copy();reference.data=obj.data.copy();reference.name='Dhoti_Before_Blender_Cleanup';bpy.data.collections['Tapasya Sage - Dhoti Review'].objects.link(reference);reference.hide_render=True;reference.hide_set(True)
bm=bmesh.new();bm.from_mesh(obj.data)
initial={'vertices':len(bm.verts),'faces':len(bm.faces),'boundary_edges':sum(e.is_boundary for e in bm.edges)}
bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00002)
bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=.000001)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
bmesh.ops.join_triangles(bm,faces=[f for f in bm.faces if len(f.verts)==3],angle_face_threshold=.25,angle_shape_threshold=.35,cmp_uvs=True,cmp_materials=True)
bm.to_mesh(obj.data);bm.free();obj.data.update()
obj.data.normals_split_custom_set([(0,0,0)]*len(obj.data.loops))
for p in obj.data.polygons:p.use_smooth=True
bm=bmesh.new();bm.from_mesh(obj.data);seen=set();loops=[]
for edge in bm.edges:
 if not edge.is_boundary or edge in seen:continue
 stack=[edge];component=[]
 while stack:
  e=stack.pop()
  if e in seen:continue
  seen.add(e);component.append(e)
  for v in e.verts:stack.extend(x for x in v.link_edges if x.is_boundary and x not in seen)
 vs={v for e in component for v in e.verts};loops.append({'edges':len(component),'min':[min(v.co[i] for v in vs) for i in range(3)],'max':[max(v.co[i] for v in vs) for i in range(3)]})
result={'before':initial,'after':{'vertices':len(bm.verts),'faces':len(bm.faces),'quads':sum(len(f.verts)==4 for f in bm.faces),'boundary_edges':sum(e.is_boundary for e in bm.edges)},'boundary_loops':sorted(loops,key=lambda x:-x['edges'])[:12]}
bm.free();obj['blender_cleanup']='Welded coincident vertices, removed degenerates, paired compatible triangles into quads; original UVs retained'
bpy.ops.wm.save_as_mainfile(filepath='D:/UnityProjects/Tapasya/BlenderReview/SageDhoti_Review.blend')
bpy.context.scene.render.filepath='D:/UnityProjects/Tapasya/BlenderReview/dhoti_blender_cleanup.png'
bpy.context.scene.render.resolution_percentage=65
bpy.ops.render.render(write_still=True)
