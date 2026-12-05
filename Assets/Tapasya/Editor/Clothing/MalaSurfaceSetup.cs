using System;using System.Linq;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
namespace Tapasya.Editor {
public static class MalaSurfaceSetup {
[MenuItem("Tools/Tapasya/Fit Mala To Animated Body")]
public static void Apply(){
 if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode and use the neutral player pose before fitting.");
 var player=UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.ShastraCombatController>().gameObject;
 var body=player.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="Parshuram Body");
 var surface=body.GetComponent<Tapasya.MalaBodySurface>();if(!surface)surface=body.gameObject.AddComponent<Tapasya.MalaBodySurface>();
 var baked=new Mesh();body.BakeMesh(baked);var probe=new GameObject("Temporary mala body probe");probe.transform.SetPositionAndRotation(body.transform.position,body.transform.rotation);probe.transform.localScale=body.transform.lossyScale;var collider=probe.AddComponent<MeshCollider>();collider.sharedMesh=baked;
 try {var triangles=baked.triangles;foreach(var motion in player.GetComponentsInChildren<Tapasya.SageMalaPhysics>()){
 var skin=motion.GetComponent<SkinnedMeshRenderer>();var mesh=skin.sharedMesh;var vertices=mesh.vertices;var toWorld=skin.bones[0].localToWorldMatrix*mesh.bindposes[0];var fromWorld=toWorld.inverse;
 var indices=new int[motion.beadCount*3];var barycentrics=new Vector3[motion.beadCount];var normals=new Vector3[motion.beadCount];
 float clearance=motion.name=="RudrakshaNeck3"?.030f:.025f;
 for(int i=0;i<motion.beadCount;i++){int start=i*77;var center=(vertices[start]+vertices[start+66])*.5f;var world=toWorld.MultiplyPoint3x4(center);var local=player.transform.InverseTransformPoint(world);var direction=player.transform.forward*(local.z>=-.065f?1:-1);
 if(!collider.Raycast(new Ray(world+direction*.4f,-direction),out var hit,.8f))throw new InvalidOperationException("No body surface below "+motion.name+" bead "+i);
 int triangle=hit.triangleIndex*3;for(int j=0;j<3;j++)indices[i*3+j]=triangles[triangle+j];barycentrics[i]=hit.barycentricCoordinate;normals[i]=motion.chest.InverseTransformDirection(hit.normal);
 var offset=fromWorld.MultiplyPoint3x4(hit.point+hit.normal*clearance)-center;for(int j=0;j<77;j++)vertices[start+j]+=offset;
 }
 Undo.RecordObject(mesh,"Fit mala body clearance");mesh.vertices=vertices;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
 motion.bodySurface=surface;motion.surfaceTriangles=indices;motion.surfaceBarycentrics=barycentrics;motion.clearanceNormals=normals;motion.surfaceClearance=clearance;motion.maximumTravel=.018f;EditorUtility.SetDirty(motion);
 }
 }finally{UnityEngine.Object.DestroyImmediate(probe);UnityEngine.Object.DestroyImmediate(baked);}
 EditorSceneManager.MarkSceneDirty(player.scene);EditorSceneManager.SaveScene(player.scene);AssetDatabase.SaveAssets();
}
}}
