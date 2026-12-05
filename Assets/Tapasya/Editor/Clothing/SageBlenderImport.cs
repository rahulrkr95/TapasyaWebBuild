using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Tapasya.Editor {
public static class SageBlenderImport {
[Serializable]public class Transfer{public Item[] objects;public string source_blend;public bool approved;}
[Serializable]public class Faces{public int[] indices;}
[Serializable]public class Item{public string name;public Vector3[] vertices,normals;public Vector2[] uv;public Faces[] submeshes;public string[] materials,bones;public int[] indices;public float[] weights;}
static string PathFor(string name)=>name=="SageDhoti"?"Assets/3DModels/SageDhoti/SageDhotiSkinned.asset":"Assets/3DModels/SageAccessories/"+name+".asset";
[MenuItem("Tools/Tapasya/Import Approved Blender Outfit")]
public static void Apply(){
 if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode before importing.");
 var source=JsonUtility.FromJson<Transfer>(File.ReadAllText("BlenderReview/approved_sage_to_unity.json"));if(!source.approved)throw new InvalidOperationException("Transfer is not marked approved");
 // Legacy Blender snapshots contain the retired dhoti; import accessories only.
 source.objects=source.objects.Where(item=>item.name!="SageDhoti").ToArray();
 var player=GameObject.Find("PlayerArmature");var map=player.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
 foreach(var item in source.objects){
  if(item.name=="Janeyu")for(int i=0;i<item.vertices.Length;i++){var v=item.vertices[i];float front=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.16f,v.z));v.z+=.015f*front;item.vertices[i]=v;}
  var mesh=new Mesh{name=item.name=="SageDhoti"?"SageDhotiSkinned":item.name};if(item.vertices.Length>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.vertices=item.vertices;mesh.normals=item.normals;mesh.uv=item.uv;
  mesh.subMeshCount=item.submeshes.Length;for(int i=0;i<mesh.subMeshCount;i++)mesh.SetTriangles(item.submeshes[i].indices,i);
  var w=new BoneWeight[item.vertices.Length];for(int i=0;i<w.Length;i++)w[i]=new BoneWeight{boneIndex0=item.indices[i*4],boneIndex1=item.indices[i*4+1],boneIndex2=item.indices[i*4+2],boneIndex3=item.indices[i*4+3],weight0=item.weights[i*4],weight1=item.weights[i*4+1],weight2=item.weights[i*4+2],weight3=item.weights[i*4+3]};mesh.boneWeights=w;
  mesh.bindposes=item.bones.Select(n=>map[n].worldToLocalMatrix*player.transform.localToWorldMatrix).ToArray();mesh.RecalculateBounds();mesh.RecalculateTangents();
  var existing=AssetDatabase.LoadAssetAtPath<Mesh>(PathFor(item.name));if(existing){existing.Clear();existing.indexFormat=mesh.indexFormat;existing.vertices=mesh.vertices;existing.normals=mesh.normals;existing.uv=mesh.uv;existing.boneWeights=mesh.boneWeights;existing.bindposes=mesh.bindposes;existing.subMeshCount=mesh.subMeshCount;for(int sub=0;sub<mesh.subMeshCount;sub++)existing.SetTriangles(mesh.GetTriangles(sub),sub);existing.RecalculateBounds();existing.RecalculateTangents();EditorUtility.SetDirty(existing);UnityEngine.Object.DestroyImmediate(mesh);}else AssetDatabase.CreateAsset(mesh,PathFor(item.name));
 }
 KeepSingleNecklace();
 var prefab=PrefabUtility.LoadPrefabContents("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");ApplyTo(prefab,source);PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Tapasya/Prefabs/ShastraPlayer.prefab");PrefabUtility.UnloadPrefabContents(prefab);ApplyTo(player,source);
 EditorSceneManager.MarkSceneDirty(player.scene);EditorSceneManager.SaveScene(player.scene);AssetDatabase.SaveAssets();
}
static void ApplyTo(GameObject player,Transfer source){
 var map=player.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());var group=player.GetComponentsInChildren<Transform>(true).First(t=>t.name=="SageAccessories");
 var materials=AssetDatabase.FindAssets("t:Material",new[]{"Assets/3DModels"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
 foreach(var item in source.objects){
  var transforms=player.GetComponentsInChildren<Transform>(true).Where(t=>t.name==item.name).ToArray();var t=transforms.FirstOrDefault();if(!t){t=new GameObject(item.name).transform;t.SetParent(item.name=="SageDhoti"?player.transform:group,false);}
  for(int i=1;i<transforms.Length;i++)UnityEngine.Object.DestroyImmediate(transforms[i].gameObject);
  var cloth=t.GetComponent<Cloth>();ClothSkinningCoefficient[] coefficients=null;CapsuleCollider[] capsules=null;if(cloth){coefficients=cloth.coefficients;capsules=cloth.capsuleColliders;UnityEngine.Object.DestroyImmediate(cloth);cloth=null;}
  var filter=t.GetComponent<MeshFilter>();if(filter)UnityEngine.Object.DestroyImmediate(filter);var old=t.GetComponent<MeshRenderer>();if(old)UnityEngine.Object.DestroyImmediate(old);
  t.SetParent(item.name=="SageDhoti"?player.transform:group,false);t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;
  var r=t.GetComponent<SkinnedMeshRenderer>();if(!r)r=t.gameObject.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=null;r.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(PathFor(item.name));r.bones=item.bones.Select(n=>map[n]).ToArray();r.rootBone=player.transform;r.quality=SkinQuality.Bone4;r.sharedMaterials=item.materials.Select(n=>materials.ContainsKey(n)?materials[n]:materials["SaffronFabric"]).ToArray();r.localBounds=new Bounds(r.sharedMesh.bounds.center,r.sharedMesh.bounds.size+Vector3.one*.6f);
  if(coefficients!=null){cloth=t.gameObject.AddComponent<Cloth>();cloth.coefficients=coefficients;cloth.capsuleColliders=capsules;cloth.useGravity=true;cloth.stretchingStiffness=.98f;cloth.bendingStiffness=.65f;cloth.damping=.35f;cloth.friction=.55f;cloth.useTethers=true;cloth.useContinuousCollision=1;cloth.clothSolverFrequency=90;cloth.worldVelocityScale=.2f;cloth.worldAccelerationScale=.15f;}
  if(item.name=="SageDhoti"){var contact=t.GetComponent<Tapasya.DhotiBodyCollision>();if(contact){contact.thighRadius=.09f;contact.shinRadius=.07f;contact.clearance=.006f;contact.hipRadii=new Vector2(.14f,.11f);EditorUtility.SetDirty(contact);}}
  if(item.name=="Janeyu"){
   if(!cloth)cloth=t.gameObject.AddComponent<Cloth>();
   EnsureChestCollider(player);
   var uv=r.sharedMesh.uv;var pins=new ClothSkinningCoefficient[uv.Length];for(int i=0;i<pins.Length;i++)pins[i]=new ClothSkinningCoefficient{maxDistance=uv[i].y<=.013f?0:.02f,collisionSphereDistance=0};cloth.coefficients=pins;
   cloth.capsuleColliders=player.GetComponentsInChildren<CapsuleCollider>(true).Where(c=>c.name.StartsWith("SageClothCollider_")).ToArray();cloth.useGravity=true;cloth.stretchingStiffness=1;cloth.bendingStiffness=.6f;cloth.damping=.4f;cloth.friction=.55f;cloth.useTethers=true;cloth.useContinuousCollision=1;cloth.clothSolverFrequency=120;cloth.externalAcceleration=Vector3.zero;cloth.randomAcceleration=new Vector3(.015f,.01f,.015f);cloth.worldVelocityScale=.15f;cloth.worldAccelerationScale=.1f;
  }
  EditorUtility.SetDirty(r);if(cloth)EditorUtility.SetDirty(cloth);
 }
 var jewelry=player.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="RudrakshaJewelry");var mala=jewelry.GetComponent<Tapasya.SageMalaPhysics>();if(!mala)mala=jewelry.gameObject.AddComponent<Tapasya.SageMalaPhysics>();mala.chest=player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.UpperChest);mala.characterRoot=player.transform;EditorUtility.SetDirty(mala);
 // Shoulder cloth stays removed from both the prefab and its instances.
 foreach(var t in player.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="SaffronShoulderCloth").ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
}
static void KeepSingleNecklace(){var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/3DModels/SageAccessories/RudrakshaJewelry.asset");var tris=mesh.triangles;var w=mesh.boneWeights;int count=0;for(int i=0;i<tris.Length;i+=3)if(w[tris[i]].boneIndex0==0)count++;if(count<=46*120)return;var kept=new System.Collections.Generic.List<int>();for(int i=0;i<tris.Length;i+=3){bool necklace=w[tris[i]].boneIndex0==0;if(necklace&&(tris[i]<38*77||tris[i]>=(38+46)*77))continue;kept.Add(tris[i]);kept.Add(tris[i+1]);kept.Add(tris[i+2]);}mesh.SetTriangles(kept,0);EditorUtility.SetDirty(mesh);}
static void EnsureChestCollider(GameObject player){var a=player.GetComponentInChildren<Animator>();var chest=a.GetBoneTransform(HumanBodyBones.Chest);var upper=a.GetBoneTransform(HumanBodyBones.UpperChest);var existing=chest.Find("SageClothCollider_Chest");var t=existing?existing:new GameObject("SageClothCollider_Chest").transform;if(!existing)t.SetParent(chest,false);t.gameObject.layer=2;var low=chest.position-player.transform.up*.025f;var high=upper.position+player.transform.up*.025f;t.SetPositionAndRotation((low+high)*.5f,Quaternion.FromToRotation(Vector3.up,high-low));t.localScale=Vector3.one;var c=t.GetComponent<CapsuleCollider>();if(!c)c=t.gameObject.AddComponent<CapsuleCollider>();c.center=Vector3.zero;c.direction=1;c.radius=.18f;c.height=Vector3.Distance(low,high)+c.radius*2;c.isTrigger=true;EditorUtility.SetDirty(c);}
public static string CheckJaneyuContacts(){var player=GameObject.Find("PlayerArmature");var c=player.GetComponentsInChildren<Cloth>().Single(x=>x.name=="Janeyu");var v=c.vertices;var coefficients=c.coefficients;int inside=0;float deepest=0;foreach(var collider in c.capsuleColliders.Where(x=>x.name=="SageClothCollider_Chest"||x.name=="SageClothCollider_Hips")){for(int i=0;i<v.Length;i++){if(coefficients[i].maxDistance==0)continue;var p=collider.transform.InverseTransformPoint(c.transform.TransformPoint(v[i]))-collider.center;float half=Mathf.Max(0,collider.height*.5f-collider.radius);var near=new Vector3(0,Mathf.Clamp(p.y,-half,half),0);float depth=collider.radius-(p-near).magnitude;if(depth>.003f){inside++;deepest=Mathf.Max(deepest,depth);}}}return "Janeyu torso/chest penetrating particle contacts="+inside+" deepest="+deepest+"m; pinned="+coefficients.Count(x=>x.maxDistance==0)+" free="+coefficients.Count(x=>x.maxDistance>0);}
public static string Check(){var p=GameObject.Find("PlayerArmature");var j=p.GetComponentsInChildren<Cloth>().Single(c=>c.name=="Janeyu");return "dhoti="+p.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="SageDhoti").sharedMesh.vertexCount+" Janeyu pinned="+j.coefficients.Count(c=>c.maxDistance==0)+" free="+j.coefficients.Count(c=>c.maxDistance>0)+" colliders="+j.capsuleColliders.Count(c=>c)+" shoulder cloth="+p.GetComponentsInChildren<Transform>().Count(t=>t.name=="SaffronShoulderCloth");}
}
}








