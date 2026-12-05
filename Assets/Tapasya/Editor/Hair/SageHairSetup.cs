using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
namespace Tapasya.Editor {
public static class SageHairSetup {
 const string MeshPath="Assets/3DModels/SageWavyBun/SageWavyBunSkinned.asset";
 [MenuItem("Tools/Tapasya/Apply Sage Hair")]
 public static void Apply(){
 var preview=GameObject.Find("HairFitPreview");if(preview)Object.DestroyImmediate(preview);
 var folder=AssetDatabase.FindAssets("t:Model",new[]{"Assets/3DModels"}).Select(AssetDatabase.GUIDToAssetPath).First();
 var source=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(folder));source.transform.localScale=Vector3.one*42000;source.transform.position=new Vector3(0,-.035f,.015f);
 var mf=source.GetComponentInChildren<MeshFilter>();var mesh=Object.Instantiate(mf.sharedMesh);mesh.name="SageWavyBunSkinned";var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=mf.transform.TransformPoint(vertices[i]);mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();Object.DestroyImmediate(source);
 // Each lock region blends between its attachment and three simulated levels.
 var rest=new Vector3[18];for(int s=0;s<6;s++){float angle=s*Mathf.PI/3;for(int j=0;j<3;j++)rest[s*3+j]=new Vector3(Mathf.Cos(angle)*.105f,-.075f-j*.10f,Mathf.Sin(angle)*.075f);}
 var weights=new BoneWeight[vertices.Length];for(int i=0;i<vertices.Length;i++){var v=vertices[i];float level=Mathf.Clamp((.025f-v.y)/.1f,0,3);int sector=Mathf.RoundToInt(Mathf.Atan2(v.z,v.x)/(Mathf.PI/3)+6)%6;int lo=Mathf.FloorToInt(level),hi=Mathf.Min(lo+1,3);weights[i]=new BoneWeight{boneIndex0=lo==0?0:1+sector*3+lo-1,boneIndex1=hi==0?0:1+sector*3+hi-1,weight0=1-(level-lo),weight1=level-lo};}mesh.boneWeights=weights;
 var bind=new Matrix4x4[19];bind[0]=Matrix4x4.identity;for(int i=0;i<18;i++)bind[i+1]=Matrix4x4.Translate(-rest[i]);mesh.bindposes=bind;
 var serializedMesh=new SerializedObject(mesh);serializedMesh.FindProperty("m_IsReadable").boolValue=true;serializedMesh.ApplyModifiedPropertiesWithoutUndo();
 if(AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath)){EditorUtility.CopySerialized(mesh,AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath));Object.DestroyImmediate(mesh);mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);}else AssetDatabase.CreateAsset(mesh,MeshPath);
 var prefab=PrefabUtility.LoadPrefabContents("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");Attach(prefab,mesh,rest);PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Tapasya/Prefabs/ShastraPlayer.prefab");PrefabUtility.UnloadPrefabContents(prefab);
 foreach(var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Where(a=>a.isHuman&&a.transform.root.name=="PlayerArmature").ToArray())Attach(a.transform.root.gameObject,mesh,rest);
 EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
 }
 static void Attach(GameObject player,Mesh mesh,Vector3[] rest){var a=player.GetComponentInChildren<Animator>();var head=a.GetBoneTransform(HumanBodyBones.Head);foreach(var existing in head.Cast<Transform>().Where(t=>t.name=="SageWavyBun").ToArray())Object.DestroyImmediate(existing.gameObject);var beard=head.Find("SageBeard");if(beard)beard.gameObject.SetActive(false);
 var hair=new GameObject("SageWavyBun");hair.transform.SetParent(head,false);var bones=new Transform[19];bones[0]=hair.transform;for(int i=0;i<18;i++){bones[i+1]=new GameObject("HairLock_"+(i/3+1)+"_"+(i%3+1)).transform;bones[i+1].SetParent(hair.transform,false);bones[i+1].localPosition=rest[i];}
 var renderer=hair.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/3DModels/SageWavyBun/SageWavyBun.mat");renderer.bones=bones;renderer.rootBone=hair.transform;renderer.localBounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*.2f);
 var physics=hair.AddComponent<Tapasya.SageHairPhysics>();physics.bones=bones.Skip(1).ToArray();physics.restPositions=rest;physics.head=head;physics.chest=a.GetBoneTransform(HumanBodyBones.Chest);

 }
}}





