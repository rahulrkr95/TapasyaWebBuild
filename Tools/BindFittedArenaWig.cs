if(UnityEditor.EditorApplication.isPlaying)throw new System.Exception("Exit Play mode before saving the default fit.");
var p=UnityEngine.GameObject.Find("PlayerArmature");if(p==null||p.scene.name!="ForestArena")throw new System.Exception("Arena player not found");
var t=p.GetComponentsInChildren<UnityEngine.Transform>(true).First(x=>x.name=="SageWavyBun");var filter=t.GetComponent<UnityEngine.MeshFilter>();var renderer=t.GetComponent<UnityEngine.MeshRenderer>();if(filter==null||renderer==null)throw new System.Exception("Expected adjustable wig mesh");
var head=p.GetComponentsInChildren<UnityEngine.Transform>(true).First(x=>x.name=="mixamorig:Head");
var originalPosition=t.localPosition;var originalRotation=t.localEulerAngles;var originalScale=t.localScale;
var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name="Arena Default Fitted Wig";
// Apply the artist's final transform to the vertices in head space so the default Transform can be identity.
var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=head.InverseTransformPoint(t.TransformPoint(vertices[i]));mesh.vertices=vertices;
mesh.boneWeights=vertices.Select(v=>new UnityEngine.BoneWeight{boneIndex0=0,weight0=1f}).ToArray();mesh.bindposes=new[]{UnityEngine.Matrix4x4.identity};mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
var path=UnityEditor.AssetDatabase.GenerateUniqueAssetPath("Assets/Tapasya/Combat/ArenaCharacter/DefaultFittedWig.asset");UnityEditor.AssetDatabase.CreateAsset(mesh,path);
var mats=renderer.sharedMaterials;var shadow=renderer.shadowCastingMode;var receive=renderer.receiveShadows;
UnityEditor.Undo.RegisterFullObjectHierarchyUndo(t.gameObject,"Save and bind fitted wig");UnityEditor.Undo.DestroyObjectImmediate(renderer);UnityEditor.Undo.DestroyObjectImmediate(filter);
t.SetParent(head,false);t.localPosition=UnityEngine.Vector3.zero;t.localRotation=UnityEngine.Quaternion.identity;t.localScale=UnityEngine.Vector3.one;
var skin=UnityEditor.Undo.AddComponent<UnityEngine.SkinnedMeshRenderer>(t.gameObject);skin.sharedMesh=mesh;skin.sharedMaterials=mats;skin.bones=new[]{head};skin.rootBone=head;skin.localBounds=mesh.bounds;skin.shadowCastingMode=shadow;skin.receiveShadows=receive;
// Verify that binding at the current pose leaves every fitted vertex in the same place.
var baked=new UnityEngine.Mesh();skin.BakeMesh(baked);var actual=baked.vertices;float error=0;for(int i=0;i<vertices.Length;i++)error=UnityEngine.Mathf.Max(error,UnityEngine.Vector3.Distance(vertices[i],actual[i]));UnityEngine.Object.DestroyImmediate(baked);if(error>.0001f)throw new System.Exception("Binding verification failed: "+error);
UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(t);UnityEditor.EditorUtility.SetDirty(skin);UnityEditor.AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(p.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(p.scene);UnityEditor.Selection.activeGameObject=t.gameObject;
return new{saved=true,mesh=path,previousPosition=originalPosition.ToString("F5"),previousRotation=originalRotation.ToString("F5"),previousScale=originalScale.ToString("F5"),maxVertexError=error,boundTo=head.name,sceneDirty=p.scene.isDirty};
