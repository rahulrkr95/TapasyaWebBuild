import bpy,bmesh,numpy as np
obj=bpy.data.objects['SageDhoti'];backup=bpy.data.objects['Dhoti_Welded_Before_Clearance'];obj.data=backup.data.copy()
mesh=obj.data
mat=mesh.materials[0];image=next(n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and n.image)
pixels=np.empty(len(image.pixels),dtype=np.float32);image.pixels.foreach_get(pixels);pixels=pixels.reshape((image.size[1],image.size[0],4))
red=[];uv=mesh.uv_layers.active
for loop in mesh.loops:
 v=mesh.vertices[loop.vertex_index]
 if v.co.z<.78:continue
 coord=uv.data[loop.index].uv;x=int((coord.x%1)*(image.size[0]-1));y=int((coord.y%1)*(image.size[1]-1));r,g,b,_=pixels[y,x]
 if r>g*1.6 and r>b*1.5 and r>.12:red.append(v.co.z)
result={'red_waist_heights':np.percentile(red,[5,25,50,75,95]).tolist(),'count':len(red),'restored_faces':len(mesh.polygons)}
