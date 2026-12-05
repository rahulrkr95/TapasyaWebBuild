import bpy,bmesh
obj=bpy.data.objects['SageDhoti']
verts=obj.data.vertices
result={'bounds':[[min(v.co[i] for v in verts),max(v.co[i] for v in verts)] for i in range(3)],'bones':{n:list(bpy.data.objects['SageReviewRig'].data.bones[n].head_local) for n in ['Hips','Left_UpperLeg','Right_UpperLeg','Left_LowerLeg','Right_LowerLeg'] if n in bpy.data.objects['SageReviewRig'].data.bones},'group_names':[g.name for g in obj.vertex_groups]}
