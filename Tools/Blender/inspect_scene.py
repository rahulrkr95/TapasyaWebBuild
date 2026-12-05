import bpy
result={"version":bpy.app.version_string,"file":bpy.data.filepath,"objects":[{"name":o.name,"type":o.type} for o in bpy.context.scene.objects],"screens":[a.type for a in bpy.context.screen.areas]}
