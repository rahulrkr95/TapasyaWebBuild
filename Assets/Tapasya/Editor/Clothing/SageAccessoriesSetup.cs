using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
public static class SageAccessoriesSetup
{
 const string Folder="Assets/3DModels/SageAccessories/";
 static GameObject player; static Animator avatar; static Transform root;
 static readonly List<Vector3> verts=new List<Vector3>();
 static readonly List<int> triangles=new List<int>();
 static readonly List<BoneWeight> weights=new List<BoneWeight>();
 static Transform[] beadBones;
 static Material beads, orange, gold, thread;
 [MenuItem("Tools/Tapasya/Apply Sage Accessories")]
 public static void Apply()
 {
  if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode first");
  if(!AssetDatabase.IsValidFolder("Assets/3DModels/SageAccessories"))AssetDatabase.CreateFolder("Assets/3DModels","SageAccessories");
  beads=Material("Rudraksha",new Color(.115f,.055f,.025f),.08f);
  orange=Material("SaffronFabric",new Color(.72f,.205f,.035f),.12f);
  gold=Material("WovenGoldBorder",new Color(.85f,.48f,.115f),.22f);
  thread=Material("JaneyuCotton",new Color(.9f,.84f,.64f),.05f);
  player=GameObject.Find("PlayerArmature");avatar=player.GetComponentInChildren<Animator>();root=player.transform;
  foreach(var t in player.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="SageAccessories"||t.name=="SashKnot"||t.name.StartsWith("SageClothCollider_")).ToArray())if(t)UnityEngine.Object.DestroyImmediate(t.gameObject);
  var group=new GameObject("SageAccessories");group.transform.SetParent(root,false);
  beadBones=new[]{HumanBodyBones.UpperChest,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.LeftHand,HumanBodyBones.RightHand,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}.Select(avatar.GetBoneTransform).ToArray();
  verts.Clear();triangles.Clear();weights.Clear();
  for(int layer=1;layer<2;layer++)for(int i=0;i<38+layer*8;i++){
   float a=i*Mathf.PI*2/(38+layer*8),front=Mathf.Sin(a);float x=.105f*Mathf.Cos(a);
   float y=1.51f-(front>0?.19f*front:0);
   float z=front>=0?.14f*front:.07f*front;
   Bead(new Vector3(x,y,z),.012f,0);
  }
  Band(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,1,.17f,.072f,2);
  Band(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,2,.17f,.072f,2);
  Band(HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,3,.89f,.046f,2);
  Band(HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,4,.89f,.046f,2);
  Band(HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,5,.90f,.052f,1);
  Band(HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,6,.90f,.052f,1);
  var beadMesh=new Mesh{name="RudrakshaJewelry"};beadMesh.SetVertices(verts);beadMesh.SetTriangles(triangles,0);beadMesh.boneWeights=weights.ToArray();beadMesh.bindposes=beadBones.Select(b=>b.worldToLocalMatrix*root.localToWorldMatrix).ToArray();beadMesh.RecalculateNormals();beadMesh.RecalculateBounds();Save(beadMesh);
  var jewel=Skin("RudrakshaJewelry",beadMesh,beadBones,new[]{beads},group.transform);jewel.quality=SkinQuality.Bone1;
  var capsules=BuildColliders();
  var shoulder=new[]{new Vector3(-.18f,1.60f,-.08f),new Vector3(-.21f,1.64f,.03f),new Vector3(-.22f,1.49f,.245f),new Vector3(-.20f,1.27f,.24f),new Vector3(-.18f,.91f,.19f),new Vector3(-.23f,.68f,.20f),new Vector3(-.26f,.40f,.18f)};
  for(int i=0;i<shoulder.Length;i++)shoulder[i].y-=.15f*Mathf.Clamp01((shoulder[i].y-.95f)/.5f);

  var janeyu=new[]{new Vector3(-.18f,1.63f,.01f),new Vector3(-.15f,1.51f,.255f),new Vector3(-.015f,1.29f,.265f),new Vector3(.16f,1.05f,.21f),new Vector3(.17f,.95f,.12f),new Vector3(.13f,1.02f,-.17f),new Vector3(-.04f,1.32f,-.17f),new Vector3(-.18f,1.63f,.01f)};
  for(int i=0;i<janeyu.Length;i++)janeyu[i].y-=.14f*Mathf.Clamp01((janeyu[i].y-.95f)/.5f);
  Ribbon("Janeyu",janeyu,.010f,80,2,new[]{thread},group.transform,capsules,true,false);
  Sash(group.transform);
  Ribbon("SashTailLeft",new[]{new Vector3(.015f,.88f,.205f),new Vector3(.01f,.76f,.25f),new Vector3(-.025f,.57f,.25f)},.065f,25,5,new[]{orange,gold},group.transform,capsules,false,true);
  Ribbon("SashTailRight",new[]{new Vector3(.045f,.88f,.205f),new Vector3(.075f,.69f,.25f),new Vector3(.10f,.49f,.23f)},.065f,29,5,new[]{orange,gold},group.transform,capsules,false,true);
  SavePrefabAccessories(group);
  CleanupSceneDuplicates();
  EditorSceneManager.MarkSceneDirty(player.scene);EditorSceneManager.SaveScene(player.scene);AssetDatabase.SaveAssets();
  if(System.IO.File.Exists("BlenderReview/approved_sage_to_unity.json"))SageBlenderImport.Apply();
 }
 static Material Material(string name,Color color,float smooth){var path=Folder+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Smoothness",smooth);m.SetFloat("_Cull",0);EditorUtility.SetDirty(m);return m;}
 static void Save(Mesh m){string path=Folder+m.name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){existing.Clear();existing.indexFormat=m.indexFormat;existing.vertices=m.vertices;existing.normals=m.normals;existing.uv=m.uv;existing.boneWeights=m.boneWeights;existing.bindposes=m.bindposes;existing.subMeshCount=m.subMeshCount;for(int sub=0;sub<m.subMeshCount;sub++)existing.SetTriangles(m.GetTriangles(sub),sub);existing.RecalculateBounds();EditorUtility.SetDirty(existing);UnityEngine.Object.DestroyImmediate(m);}else AssetDatabase.CreateAsset(m,path);}
 static SkinnedMeshRenderer Skin(string name,Mesh mesh,Transform[] bones,Material[] materials,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);var r=g.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+name+".asset");r.bones=bones;r.sharedMaterials=materials;r.rootBone=bones[0];r.localBounds=new Bounds(new Vector3(0,1,0),new Vector3(2,3,2));r.quality=SkinQuality.Bone2;return r;}
 static void Bead(Vector3 center,float radius,int bone){int start=verts.Count;const int rings=6,sides=10;for(int y=0;y<=rings;y++){float phi=y*Mathf.PI/rings;for(int x=0;x<=sides;x++){float theta=x*Mathf.PI*2/sides;float rough=1+.09f*Mathf.Sin(theta*5)*Mathf.Sin(phi*4);verts.Add(center+new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(theta))*radius*rough);weights.Add(new BoneWeight{boneIndex0=bone,weight0=1});}}for(int y=0;y<rings;y++)for(int x=0;x<sides;x++){int a=start+y*(sides+1)+x,b=a+sides+1;triangles.AddRange(new[]{a,a+1,b,a+1,b+1,b});}}
 static void Band(HumanBodyBones from,HumanBodyBones to,int bone,float t,float radius,int rows){var a=root.InverseTransformPoint(avatar.GetBoneTransform(from).position);var b=root.InverseTransformPoint(avatar.GetBoneTransform(to).position);var axis=(b-a).normalized;var u=Vector3.Cross(axis,Vector3.forward).normalized;var v=Vector3.Cross(axis,u).normalized;var center=Vector3.Lerp(a,b,t);for(int row=0;row<rows;row++)for(int i=0;i<18;i++){float angle=(i+(row%2)*.5f)*Mathf.PI*2/18;Bead(center+axis*((row-(rows-1)*.5f)*.022f)+(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*radius,.012f,bone);}}
 static CapsuleCollider[] BuildColliders(){var all=new List<CapsuleCollider>();Collider(HumanBodyBones.Hips,HumanBodyBones.UpperChest,.15f,all);Collider(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,.065f,all);Collider(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,.065f,all);Collider(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,.095f,all);Collider(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,.095f,all);return all.ToArray();}
 static void Collider(HumanBodyBones from,HumanBodyBones to,float radius,List<CapsuleCollider> list){var a=avatar.GetBoneTransform(from);var b=avatar.GetBoneTransform(to);var g=new GameObject("SageClothCollider_"+from);g.layer=2;g.transform.SetParent(a,false);g.transform.SetPositionAndRotation((a.position+b.position)*.5f,Quaternion.FromToRotation(Vector3.up,b.position-a.position));var c=g.AddComponent<CapsuleCollider>();c.radius=radius;c.height=Vector3.Distance(a.position,b.position)+radius*2;c.isTrigger=true;list.Add(c);}
 static Vector3 Point(Vector3[] path,float t){float scaled=t*(path.Length-1);int i=Mathf.Min(Mathf.FloorToInt(scaled),path.Length-2);float u=scaled-i;var a=path[Mathf.Max(0,i-1)];var b=path[i];var c=path[i+1];var d=path[Mathf.Min(path.Length-1,i+2)];return .5f*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u);}
 static void Ribbon(string name,Vector3[] path,float width,int rows,int cols,Material[] materials,Transform parent,CapsuleCollider[] colliders,bool sacred,bool tail){
  var v=new List<Vector3>();var uv=new List<Vector2>();var w=new List<BoneWeight>();var coeff=new List<ClothSkinningCoefficient>();var tris=new[]{new List<int>(),new List<int>()};
  var bones=new[]{avatar.GetBoneTransform(HumanBodyBones.UpperChest),avatar.GetBoneTransform(HumanBodyBones.Hips)};
  for(int row=0;row<=rows;row++){float t=row/(float)rows;var p=Point(path,t);var tangent=Point(path,Mathf.Min(1,t+.005f))-Point(path,Mathf.Max(0,t-.005f));var side=Vector3.Cross(tangent,Vector3.forward).normalized;if(side.sqrMagnitude<.1f)side=Vector3.right;float hip=Mathf.Clamp01((1.50f-p.y)/.52f);
   for(int col=0;col<=cols;col++){float s=col/(float)cols;var pos=p+side*(s-.5f)*width;if(!sacred)pos.z+=Mathf.Sin(s*Mathf.PI*6)*.006f;v.Add(pos);uv.Add(new Vector2(s,t));w.Add(new BoneWeight{boneIndex0=0,weight0=1-hip,boneIndex1=1,weight1=hip});float freedom=sacred?.018f:tail?.10f:.065f;if(!sacred&&!tail&&p.y<.87f)freedom=.17f;bool pinned=row<=1||(sacred&&row>=rows-1)||(!sacred&&!tail&&Mathf.Abs(p.y-.91f)<.025f);coeff.Add(new ClothSkinningCoefficient{maxDistance=pinned?0:freedom,collisionSphereDistance=0});}
  }
  for(int row=0;row<rows;row++)for(int col=0;col<cols;col++){int a=row*(cols+1)+col,b=a+cols+1;int material=materials.Length>1&&(col==0||col==cols-1)?1:0;tris[material].AddRange(new[]{a,a+1,b,a+1,b+1,b});}
  var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.boneWeights=w.ToArray();mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*root.localToWorldMatrix).ToArray();mesh.subMeshCount=materials.Length;for(int i=0;i<materials.Length;i++)mesh.SetTriangles(tris[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();Save(mesh);
  var r=Skin(name,mesh,bones,materials,parent);r.rootBone=root;var cloth=r.gameObject.AddComponent<Cloth>();cloth.coefficients=coeff.ToArray();cloth.capsuleColliders=colliders;cloth.useGravity=true;cloth.stretchingStiffness=.98f;cloth.bendingStiffness=sacred?.8f:.65f;cloth.damping=.35f;cloth.friction=.55f;cloth.useTethers=true;cloth.useContinuousCollision=1f;cloth.clothSolverFrequency=90;cloth.externalAcceleration=new Vector3(.03f,0,.025f);cloth.randomAcceleration=new Vector3(.07f,.02f,.07f);cloth.worldVelocityScale=.2f;cloth.worldAccelerationScale=.15f;
 }
 static void Sash(Transform parent){var hip=avatar.GetBoneTransform(HumanBodyBones.Hips);var vs=new List<Vector3>();var uv=new List<Vector2>();var ts=new List<int>();for(int row=0;row<=12;row++)for(int i=0;i<=80;i++){float angle=i*Mathf.PI*2/80;float y=.835f+row*.009f;float fold=.006f*Mathf.Cos(row*Mathf.PI*.7f);vs.Add(new Vector3(Mathf.Cos(angle)*(.178f+fold),y,Mathf.Sin(angle)*(.145f+fold)));uv.Add(new Vector2(i/80f,row/12f));}for(int row=0;row<12;row++)for(int i=0;i<80;i++){int a=row*81+i,b=a+81;ts.AddRange(new[]{a,b,a+1,a+1,b,b+1});}var mesh=new Mesh{name="KnottedWaistSash"};mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.SetTriangles(ts,0);mesh.boneWeights=vs.Select(v=>new BoneWeight{boneIndex0=0,weight0=1}).ToArray();mesh.bindposes=new[]{hip.worldToLocalMatrix*root.localToWorldMatrix};mesh.RecalculateNormals();mesh.RecalculateBounds();Save(mesh);Skin("KnottedWaistSash",mesh,new[]{hip},new[]{orange},parent);
  var knot=GameObject.CreatePrimitive(PrimitiveType.Sphere);knot.name="SashKnot";UnityEngine.Object.DestroyImmediate(knot.GetComponent<Collider>());knot.transform.SetParent(hip,false);knot.transform.position=root.TransformPoint(new Vector3(.025f,.875f,.18f));knot.transform.rotation=root.rotation*Quaternion.Euler(0,0,-25);knot.transform.localScale=new Vector3(.095f,.065f,.065f);knot.GetComponent<Renderer>().sharedMaterial=orange;
 }
 static Dictionary<Cloth,Vector3[]> clothSnapshot;
 public static void BeginPhysicsCheck(){var p=GameObject.Find("PlayerArmature");clothSnapshot=p.GetComponentsInChildren<Cloth>().ToDictionary(c=>c,c=>c.vertices);}
 public static string EndPhysicsCheck(){var result=new List<string>();foreach(var pair in clothSnapshot){var now=pair.Key.vertices;float motion=0;bool finite=true;for(int i=0;i<now.Length;i++){finite&=float.IsFinite(now[i].x)&&float.IsFinite(now[i].y)&&float.IsFinite(now[i].z);motion=Mathf.Max(motion,Vector3.Distance(now[i],pair.Value[i]));}result.Add(pair.Key.name+": motion="+motion.ToString("F4")+"m, finite="+finite+", pinned="+pair.Key.coefficients.Count(c=>c.maxDistance==0)+", colliders="+pair.Key.capsuleColliders.Count(c=>c));}return string.Join("\n",result);}
 static void CleanupSceneDuplicates(){foreach(var t in player.GetComponentsInChildren<Transform>(true).Where(t=>(t.name=="SageAccessories"||t.name=="SashKnot"||t.name.StartsWith("SageClothCollider_"))&&PrefabUtility.IsAddedGameObjectOverride(t.gameObject)).ToArray())if(t)UnityEngine.Object.DestroyImmediate(t.gameObject);}
 static void SavePrefabAccessories(GameObject group){
  var prefab=PrefabUtility.LoadPrefabContents("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");foreach(var t in prefab.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="SageAccessories"||t.name=="SashKnot"||t.name.StartsWith("SageClothCollider_")).ToArray())if(t)UnityEngine.Object.DestroyImmediate(t.gameObject);
  var destination=new Dictionary<string,Transform>();foreach(var t in prefab.GetComponentsInChildren<Transform>(true))if(!destination.ContainsKey(t.name))destination[t.name]=t;
  var mapping=new Dictionary<Transform,Transform>();mapping[root]=prefab.transform;foreach(var t in player.GetComponentsInChildren<Transform>(true))if(destination.TryGetValue(t.name,out var dest))mapping[t]=dest;
  var colliderMap=new Dictionary<CapsuleCollider,CapsuleCollider>();foreach(var c in player.GetComponentsInChildren<CapsuleCollider>().Where(c=>c.name.StartsWith("SageClothCollider_"))){var copy=UnityEngine.Object.Instantiate(c.gameObject,mapping[c.transform.parent],false);copy.name=c.name;colliderMap[c]=copy.GetComponent<CapsuleCollider>();}
  var clone=UnityEngine.Object.Instantiate(group,prefab.transform,false);clone.name=group.name;foreach(var r in clone.GetComponentsInChildren<SkinnedMeshRenderer>()){r.bones=r.bones.Select(t=>mapping[t]).ToArray();r.rootBone=mapping[r.rootBone];}foreach(var cloth in clone.GetComponentsInChildren<Cloth>())cloth.capsuleColliders=cloth.capsuleColliders.Select(c=>colliderMap[c]).ToArray();
  var knot=player.GetComponentsInChildren<Transform>().First(t=>t.name=="SashKnot");var knotCopy=UnityEngine.Object.Instantiate(knot.gameObject,mapping[knot.parent],false);knotCopy.name="SashKnot";
  PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Tapasya/Prefabs/ShastraPlayer.prefab");PrefabUtility.UnloadPrefabContents(prefab);
 }
}
}













