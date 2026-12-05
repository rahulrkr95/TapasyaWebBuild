var sourcePath="Assets/3DModels/Parshuram_BaseModel/Parshuram_BaseModel.fbx";
var source=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(sourcePath);
var skin=source.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
var avatar=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Avatar>("Assets/3DModels/Parshuram_BaseModel/Parshuram_PlayerAvatar.asset");
var materialPath="Assets/3DModels/Parshuram_BaseModel/Parshuram_BaseModel.mat";
var material=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(materialPath);
if(material==null){material=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(material,materialPath);}
material.SetTexture("_BaseMap",UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/3DModels/Parshuram_BaseModel/Parshuram_BaseModel.png"));
material.SetColor("_BaseColor",UnityEngine.Color.white); material.SetFloat("_Smoothness",0.25f); UnityEditor.EditorUtility.SetDirty(material);
var changed=new System.Collections.Generic.List<string>();
System.Action<UnityEngine.GameObject> replace=root=>{
 var body=root.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.name=="Parshuram Body");
 if(body==null)return;
 var bones=root.GetComponentsInChildren<UnityEngine.Transform>(true).Where(t=>t.name.StartsWith("mixamorig:")).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
 foreach(var b in skin.bones)if(!bones.ContainsKey(b.name))throw new System.Exception("Missing bone "+b.name);
 foreach(var t in source.GetComponentsInChildren<UnityEngine.Transform>(true).Where(t=>t.name.StartsWith("mixamorig:"))){if(bones.TryGetValue(t.name,out var dest)){dest.localPosition=t.localPosition;dest.localRotation=t.localRotation;dest.localScale=t.localScale;}}
 body.transform.localPosition=skin.transform.localPosition;body.transform.localRotation=skin.transform.localRotation;body.transform.localScale=skin.transform.localScale;
 body.sharedMesh=skin.sharedMesh;body.bones=skin.bones.Select(b=>bones[b.name]).ToArray();body.rootBone=bones[skin.rootBone.name];body.localBounds=skin.localBounds;body.sharedMaterials=new[]{material};body.enabled=true;
 foreach(var a in root.GetComponentsInChildren<UnityEngine.Animator>(true)){a.avatar=avatar;UnityEditor.EditorUtility.SetDirty(a);}
 foreach(var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)){
 if(r==body)continue;
 var filter=r.GetComponent<UnityEngine.MeshFilter>(); var mesh=r is UnityEngine.SkinnedMeshRenderer sk?sk.sharedMesh:(filter!=null?filter.sharedMesh:null);
 var path=mesh==null?"":UnityEditor.AssetDatabase.GetAssetPath(mesh);
 if(path.StartsWith("Assets/3DModels/parshuram/Accessories/")||path.StartsWith("Assets/3DModels/SageWavyBun/")||path.StartsWith("Assets/3DModels/SageDhoti/")){r.enabled=false;UnityEditor.EditorUtility.SetDirty(r);}
 }
 foreach(var t in bones.Values)UnityEditor.EditorUtility.SetDirty(t);
 UnityEditor.EditorUtility.SetDirty(body);
 if(UnityEditor.PrefabUtility.IsPartOfPrefabInstance(root))foreach(var c in root.GetComponentsInChildren<UnityEngine.Component>(true))if(c!=null)UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(c);
 changed.Add(root.name);
};
foreach(var path in new[]{"Assets/Tapasya/Prefabs/ParshuramPlayer.prefab","Assets/Tapasya/Prefabs/ShastraPlayer.prefab"}){
 var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);try{replace(root);UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);}finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
}
for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++){
 var scene=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
 if(scene.path!="Assets/Tapasya/Scenes/ForestArena.unity")continue;
 foreach(var root in scene.GetRootGameObjects())foreach(var a in root.GetComponentsInChildren<UnityEngine.Animator>(true).ToArray())if(a.avatar==avatar||UnityEditor.AssetDatabase.GetAssetPath(a.avatar).Contains("OldBaseModel"))replace(a.gameObject);
 UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
}
UnityEditor.AssetDatabase.SaveAssets();
return "Replaced: "+string.Join(", ",changed)+"; new avatar valid="+avatar.isValid+" human="+avatar.isHuman;


