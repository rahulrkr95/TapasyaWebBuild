var folder="Assets/3DModels/Parshuram_BaseModel/Outfit";
if(!UnityEditor.AssetDatabase.IsValidFolder(folder))UnityEditor.AssetDatabase.CreateFolder("Assets/3DModels/Parshuram_BaseModel","Outfit");
var template=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
var outfitNames=new[]{"SageDhoti","KnottedWaistSash","SashKnot","SashTailLeft","SashTailRight","RudrakshaJewelry"};
var refRenderers=template.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Where(r=>outfitNames.Contains(r.name)).ToDictionary(r=>r.name);
var hairPath=UnityEditor.AssetDatabase.FindAssets("t:Model",new[]{"Assets/3DModels/SageWavyBun"}).Select(UnityEditor.AssetDatabase.GUIDToAssetPath).First();
var hairFilter=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(hairPath).GetComponentInChildren<UnityEngine.MeshFilter>();
var hairPoints=hairFilter.sharedMesh.vertices.Select(hairFilter.transform.TransformPoint).ToArray();
var hairBounds=new UnityEngine.Bounds(hairPoints[0],UnityEngine.Vector3.zero);foreach(var v in hairPoints)hairBounds.Encapsulate(v);
System.Func<UnityEngine.Mesh,string,UnityEngine.Mesh> save=(mesh,name)=>{var p=folder+"/"+name+".asset";var old=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(p);if(old!=null){old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;old.boneWeights=mesh.boneWeights;old.bindposes=mesh.bindposes;old.subMeshCount=mesh.subMeshCount;for(int sub=0;sub<mesh.subMeshCount;sub++)old.SetTriangles(mesh.GetTriangles(sub),sub);old.RecalculateBounds();old.RecalculateTangents();old.UploadMeshData(false);UnityEditor.EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(mesh);return old;}UnityEditor.AssetDatabase.CreateAsset(mesh,p);return mesh;};
System.Action<UnityEngine.GameObject> fit=player=>{
 var map=player.GetComponentsInChildren<UnityEngine.Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
 var rig=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/3DModels/Parshuram_BaseModel/Parshuram_BaseModel.fbx"); foreach(var t in rig.GetComponentsInChildren<UnityEngine.Transform>(true).Where(t=>t.name.StartsWith("mixamorig:"))){if(map.TryGetValue(t.name,out var dest)){dest.localPosition=t.localPosition;dest.localRotation=t.localRotation;dest.localScale=t.localScale;}} foreach(var name in outfitNames){
 var r=player.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.name==name);
 if(r==null){var obj=new UnityEngine.GameObject(name);obj.transform.SetParent(player.transform,false);r=obj.AddComponent<UnityEngine.SkinnedMeshRenderer>();}
 foreach(var b in r.GetComponents<UnityEngine.MonoBehaviour>())UnityEngine.Object.DestroyImmediate(b);
 var cloth=r.GetComponent<UnityEngine.Cloth>();if(cloth!=null)UnityEngine.Object.DestroyImmediate(cloth);
 r.transform.SetParent(player.transform,false);r.transform.localPosition=UnityEngine.Vector3.zero;r.transform.localRotation=UnityEngine.Quaternion.identity;r.transform.localScale=UnityEngine.Vector3.one;
 var reference=refRenderers[name];
 var original=name=="SageDhoti"?UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/3DModels/SageDhoti/SageDhotiSkinned.asset"):UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/3DModels/parshuram/Accessories/"+name+"Parshuram.asset");
 var mesh=UnityEngine.Object.Instantiate(original);mesh.name="Parshuram_"+name;
 var points=mesh.vertices;
 for(int i=0;i<points.Length;i++){var v=points[i];if(name=="SageDhoti"){v.x*=1.20f;v.y=1.135f+(v.y-original.bounds.max.y)*1.10f;v.z*=1.35f;}else if(name!="RudrakshaJewelry"){v.x*=1.05f;v.z*=1.0f;v.y+=.015f;}points[i]=v;}
 if(name=="RudrakshaJewelry"){
 var weights=mesh.boneWeights;
 for(int b=0;b<reference.bones.Length;b++){
 var indices=Enumerable.Range(0,points.Length).Where(i=>weights[i].boneIndex0==b).ToArray();if(indices.Length==0)continue;
 var bounds=new UnityEngine.Bounds(points[indices[0]],UnityEngine.Vector3.zero);foreach(var i in indices)bounds.Encapsulate(points[i]);
 var bone=map[reference.bones[b].name];var target=player.transform.InverseTransformPoint(bone.position);var scale=UnityEngine.Vector3.one;
 if(b==0){target=new UnityEngine.Vector3(0,1.43f,.015f);scale=new UnityEngine.Vector3(1.25f,1.65f,1.3f);}
 else if(b==1||b==2){var fore=map[b==1?"mixamorig:LeftForeArm":"mixamorig:RightForeArm"];target=player.transform.InverseTransformPoint(UnityEngine.Vector3.Lerp(bone.position,fore.position,.45f));scale=UnityEngine.Vector3.one*1.2f;}
 else if(b>=5){target.y+=.075f;}
 foreach(var i in indices)points[i]=target+UnityEngine.Vector3.Scale(points[i]-bounds.center,scale);
 }
}
mesh.vertices=points;r.bones=reference.bones.Select(b=>map[b.name]).ToArray();
 mesh.bindposes=r.bones.Select(b=>b.worldToLocalMatrix*r.transform.localToWorldMatrix).ToArray();mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
 r.sharedMesh=save(mesh,mesh.name);r.sharedMaterials=name=="SageDhoti"?new[]{UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/3DModels/SageDhoti/SageDhoti.mat")}:reference.sharedMaterials;
 r.rootBone=map["mixamorig:Hips"];r.localBounds=new UnityEngine.Bounds(r.sharedMesh.bounds.center,r.sharedMesh.bounds.size+UnityEngine.Vector3.one*.5f);r.enabled=true;r.gameObject.SetActive(true);
 UnityEditor.EditorUtility.SetDirty(r);
 }
 var head=map["mixamorig:Head"];
 var hair=player.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.name=="SageWavyBun");
 if(hair==null){var obj=new UnityEngine.GameObject("SageWavyBun");hair=obj.AddComponent<UnityEngine.SkinnedMeshRenderer>();}
 foreach(var b in hair.GetComponents<UnityEngine.MonoBehaviour>())UnityEngine.Object.DestroyImmediate(b);
 hair.transform.SetParent(head,false);hair.transform.localPosition=UnityEngine.Vector3.zero;hair.transform.localRotation=UnityEngine.Quaternion.identity;hair.transform.localScale=UnityEngine.Vector3.one;
 var hm=UnityEngine.Object.Instantiate(hairFilter.sharedMesh);hm.name="Parshuram_SageWavyBun";
 hm.vertices=hairPoints.Select(v=>head.InverseTransformPoint(player.transform.TransformPoint(UnityEngine.Vector3.Scale(v-hairBounds.center,new UnityEngine.Vector3(.30f/hairBounds.size.x,.42f/hairBounds.size.y,.29f/hairBounds.size.z))+new UnityEngine.Vector3(0,1.70f,-.04f)))).ToArray();
 hm.boneWeights=hm.vertices.Select(v=>new UnityEngine.BoneWeight{boneIndex0=0,weight0=1}).ToArray();hm.bindposes=new[]{UnityEngine.Matrix4x4.identity};hm.RecalculateBounds();hm.RecalculateNormals();hm.RecalculateTangents();
 hair.sharedMesh=save(hm,hm.name);hair.bones=new[]{head};hair.rootBone=head;hair.sharedMaterial=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/3DModels/SageWavyBun/SageWavyBun.mat");hair.localBounds=hair.sharedMesh.bounds;hair.enabled=true;hair.gameObject.SetActive(true);
 var body=player.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).First(r=>r.name=="Parshuram Body");
 var originalBody=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/3DModels/Parshuram_BaseModel/Parshuram_BaseModel.fbx").GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>().sharedMesh;
 var masked=UnityEngine.Object.Instantiate(originalBody);masked.name="Parshuram_BodyUnderDhoti";
 var baked=new UnityEngine.Mesh();body.sharedMesh=originalBody;body.BakeMesh(baked);var vertices=baked.vertices.Select(v=>player.transform.InverseTransformPoint(body.transform.TransformPoint(v))).ToArray();
 for(int sub=0;sub<masked.subMeshCount;sub++){var triangles=masked.GetTriangles(sub);var keep=new System.Collections.Generic.List<int>();for(int i=0;i<triangles.Length;i+=3){bool covered=true;for(int j=0;j<3;j++){var v=vertices[triangles[i+j]];covered&=v.y<1.10f&&v.y>.25f;}if(!covered){keep.Add(triangles[i]);keep.Add(triangles[i+1]);keep.Add(triangles[i+2]);}}masked.SetTriangles(keep,sub);}
 UnityEngine.Object.DestroyImmediate(baked);body.sharedMesh=save(masked,masked.name);
 foreach(var c in player.GetComponentsInChildren<UnityEngine.Component>(true))if(c!=null&&UnityEditor.PrefabUtility.IsPartOfPrefabInstance(c))UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(c);
};
foreach(var path in new[]{"Assets/Tapasya/Prefabs/ShastraPlayer.prefab","Assets/Tapasya/Prefabs/ParshuramPlayer.prefab"}){var p=UnityEditor.PrefabUtility.LoadPrefabContents(path);try{fit(p);UnityEditor.PrefabUtility.SaveAsPrefabAsset(p,path);}finally{UnityEditor.PrefabUtility.UnloadPrefabContents(p);}}
var scenePlayer=UnityEngine.GameObject.Find("PlayerArmature");fit(scenePlayer);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scenePlayer.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scenePlayer.scene);UnityEditor.AssetDatabase.SaveAssets();
var preview=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab"));try{preview.transform.SetPositionAndRotation(UnityEngine.Vector3.zero,UnityEngine.Quaternion.identity);Tapasya.Editor.HairPreview.Capture(preview,"Parshuram_Outfit_Front",new UnityEngine.Vector3(0,1,0),1.15f,new UnityEngine.Vector3(0,0,1));Tapasya.Editor.HairPreview.Capture(preview,"Parshuram_Outfit_Back",new UnityEngine.Vector3(0,1,0),1.15f,new UnityEngine.Vector3(0,0,-1));}finally{UnityEngine.Object.DestroyImmediate(preview);}
return "Hair and outfit fitted, saved, front/back previews captured.";




