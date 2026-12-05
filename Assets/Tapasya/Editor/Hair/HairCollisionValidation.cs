using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Tapasya.Editor {
public static class HairCollisionValidation {
 public static string Check(){
 var f=Object.FindFirstObjectByType<Tapasya.SageHairPhysics>();var r=f.GetComponent<SkinnedMeshRenderer>();var mesh=new Mesh();r.BakeMesh(mesh);int inside=0;float minimum=999;var radii=f.headRadii+Vector3.one*f.surfaceClearance;var matrix=f.head.worldToLocalMatrix*r.transform.localToWorldMatrix;
 foreach(var v in mesh.vertices){var p=matrix.MultiplyPoint3x4(v)-f.headCenter;float d=new Vector3(p.x/radii.x,p.y/radii.y,p.z/radii.z).magnitude;minimum=Mathf.Min(minimum,d);if(d<.999f)inside++;}Object.DestroyImmediate(mesh);
 return "frame="+Time.frameCount+" headPenetrations="+inside+" minNormalizedDistance="+minimum+" correctedVertices="+f.CorrectedVertexCount+" hairRenderers="+f.GetComponentsInChildren<Renderer>().Length;
 }
}}
