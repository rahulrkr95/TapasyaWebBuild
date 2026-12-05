var p=UnityEngine.GameObject.Find("PlayerArmature");
var outfit=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
var oldScale=p.transform.localScale;p.transform.localScale=UnityEngine.Vector3.one;
try {
var a=p.GetComponent<UnityEngine.Animator>();
var srcHuman=outfit.GetComponent<UnityEngine.Animator>().avatar.humanDescription.human;
var dstHuman=a.avatar.humanDescription.human.ToDictionary(h=>h.humanName,h=>h.boneName);
var dst=p.GetComponentsInChildren<UnityEngine.Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
var names=srcHuman.Where(h=>dstHuman.ContainsKey(h.humanName)).ToDictionary(h=>h.boneName,h=>dst[dstHuman[h.humanName]]);
foreach(var name in new[]{"SageDhoti","RudrakshaJewelry","Janeyu"}) {
var source=outfit.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Single(r=>r.name==name);
var target=p.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Single(r=>r.name==name);
var baked=new UnityEngine.Mesh();source.BakeMesh(baked);
var vertices=baked.vertices;var weights=source.sharedMesh.boneWeights;
var bones=source.bones.Select(b=>names[b.name]).ToArray();
for(int i=0;i<vertices.Length;i++) {
var v=outfit.transform.InverseTransformPoint(source.transform.TransformPoint(vertices[i]));
if(name!="RudrakshaJewelry") vertices[i]=new UnityEngine.Vector3(v.x*.9f,1.04f+(v.y-1.09f)*.9f,v.z*.85f);
else {
int index=weights[i].boneIndex0;
var srcBone=source.bones[index];var dstBone=bones[index];
var anchor=outfit.transform.InverseTransformPoint(srcBone.position);
var dest=p.transform.InverseTransformPoint(dstBone.position);
var rotation=UnityEngine.Quaternion.identity;
if(index==1||index==2) {
var srcChild=srcBone.GetChild(0);var dstChild=dstBone.GetChild(0);
rotation=UnityEngine.Quaternion.FromToRotation(outfit.transform.InverseTransformVector(srcChild.position-srcBone.position),p.transform.InverseTransformVector(dstChild.position-dstBone.position));
}
vertices[i]=dest+rotation*((v-anchor)*.9f);
}
}
var mesh=target.sharedMesh;mesh.vertices=vertices;mesh.boneWeights=weights;
mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*p.transform.localToWorldMatrix).ToArray();
mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
target.bones=bones;target.localBounds=new UnityEngine.Bounds(mesh.bounds.center,mesh.bounds.size+UnityEngine.Vector3.one*.1f);
UnityEditor.EditorUtility.SetDirty(mesh);UnityEditor.EditorUtility.SetDirty(target);
UnityEngine.Object.DestroyImmediate(baked);
}
}finally{p.transform.localScale=oldScale;}
UnityEditor.AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(p.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(p.scene);
return "Refitted accessories from baked source pose, preserving bone weights and rebinding to replacement rig.";
