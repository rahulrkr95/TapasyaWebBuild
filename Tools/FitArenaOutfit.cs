if(UnityEditor.EditorApplication.isPlaying)throw new System.Exception("Exit play mode first");
var p=UnityEngine.GameObject.Find("PlayerArmature");if(p.scene.name!="ForestArena")throw new System.Exception("Wrong scene");
var folder="Assets/Tapasya/Combat/ArenaCharacter";
foreach(var r in p.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Where(r=>new[]{"SageDhoti","KnottedWaistSash","SashKnot","SashTailLeft","SashTailRight","SageWavyBun"}.Contains(r.name))){
var path=folder+"/Fitted"+r.name+".asset";if(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path)!=null)throw new System.Exception("Already fitted");
var mesh=UnityEngine.Object.Instantiate(r.sharedMesh);var bake=new UnityEngine.Mesh();r.BakeMesh(bake);var vertices=mesh.vertices;var posed=bake.vertices;
for(int i=0;i<vertices.Length;i++){var v=p.transform.InverseTransformPoint(r.transform.TransformPoint(posed[i]));var target=v;
if(r.name=="SageDhoti"){float w=UnityEngine.Mathf.SmoothStep(0,1,UnityEngine.Mathf.InverseLerp(.72f,1.10f,v.y));target.x=UnityEngine.Mathf.Lerp(v.x,v.x*.94f,w);target.z=UnityEngine.Mathf.Lerp(v.z,(v.z+.04f)*.86f,w);}
else if(r.name=="SageWavyBun"){target.x*=.95f;target.y-=.035f;target.z+=.012f;}
else{target.z=(v.z-.028f)*.84f-.005f;target.y-=.025f;}
vertices[i]+=r.transform.InverseTransformVector(p.transform.TransformVector(target-v));}
mesh.vertices=vertices;mesh.name="Arena Fitted "+r.name;mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();UnityEditor.AssetDatabase.CreateAsset(mesh,path);UnityEditor.Undo.RecordObject(r,"Fit Arena outfit");r.sharedMesh=mesh;r.localBounds=mesh.bounds;UnityEditor.EditorUtility.SetDirty(r);UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(r);UnityEngine.Object.DestroyImmediate(bake);
}
UnityEditor.AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(p.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(p.scene);return "Saved six Arena-only fitted meshes";
