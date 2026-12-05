using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Tapasya.Editor {
public static class SageBlenderExport {
[Serializable]public class SceneData{public BoneData[] bones;public ObjectData[] objects;}
[Serializable]public class BoneData{public string name,parent;public Vector3 position;}
[Serializable]public class MaterialData{public string name,texture;public Color color;}
[Serializable]public class Faces{public int[] indices;}
[Serializable]public class ObjectData{public string name;public Vector3[] vertices,normals;public Vector2[] uv;public Faces[] submeshes;public MaterialData[] materials;public string[] bones;public int[] indices;public float[] weights;}
public static string Export(){var p=GameObject.Find("PlayerArmature");if(Application.isPlaying)throw new Exception("Export in Edit mode");var data=new List<ObjectData>();var transforms=new HashSet<Transform>();
foreach(var r in p.GetComponentsInChildren<Renderer>()){
if(!r.enabled||!r.gameObject.activeInHierarchy||r.name=="SaffronShoulderCloth")continue;
Mesh mesh;Mesh source;Transform[] bones=null;bool temporary=false;
if(r is SkinnedMeshRenderer sk){mesh=new Mesh();sk.BakeMesh(mesh);source=sk.sharedMesh;bones=sk.bones;temporary=true;}else{var mf=r.GetComponent<MeshFilter>();if(!mf)continue;mesh=source=mf.sharedMesh;}
var matrix=p.transform.worldToLocalMatrix*r.transform.localToWorldMatrix;var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);var normals=mesh.normals;for(int i=0;i<normals.Length;i++)normals[i]=matrix.inverse.transpose.MultiplyVector(normals[i]).normalized;
var record=new ObjectData{name=r.name,vertices=vertices,normals=normals,uv=source.uv,submeshes=Enumerable.Range(0,source.subMeshCount).Select(i=>new Faces{indices=source.GetTriangles(i)}).ToArray(),materials=r.sharedMaterials.Select(m=>new MaterialData{name=m.name,color=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):Color.white,texture=m.HasProperty("_BaseMap")&&m.GetTexture("_BaseMap")?Path.GetFullPath(AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap"))):""}).ToArray()};
if(bones!=null){record.bones=bones.Select(b=>b.name).ToArray();record.indices=new int[vertices.Length*4];record.weights=new float[vertices.Length*4];var w=source.boneWeights;for(int i=0;i<w.Length;i++){record.indices[i*4]=w[i].boneIndex0;record.indices[i*4+1]=w[i].boneIndex1;record.indices[i*4+2]=w[i].boneIndex2;record.indices[i*4+3]=w[i].boneIndex3;record.weights[i*4]=w[i].weight0;record.weights[i*4+1]=w[i].weight1;record.weights[i*4+2]=w[i].weight2;record.weights[i*4+3]=w[i].weight3;}foreach(var b in bones){var t=b;while(t&&t!=p.transform){transforms.Add(t);t=t.parent;}}}
else{var t=r.transform.parent;while(t&&t!=p.transform){transforms.Add(t);t=t.parent;}record.bones=new[]{r.transform.parent.name};record.indices=new int[vertices.Length*4];record.weights=new float[vertices.Length*4];for(int i=0;i<vertices.Length;i++)record.weights[i*4]=1;}
data.Add(record);if(temporary)UnityEngine.Object.DestroyImmediate(mesh);
}
var scene=new SceneData{bones=transforms.Select(t=>new BoneData{name=t.name,parent=transforms.Contains(t.parent)?t.parent.name:"",position=p.transform.InverseTransformPoint(t.position)}).ToArray(),objects=data.ToArray()};Directory.CreateDirectory("BlenderReview");var path=Path.GetFullPath("BlenderReview/sage_unity_snapshot.json");File.WriteAllText(path,JsonUtility.ToJson(scene));return path+" objects="+data.Count+" bones="+transforms.Count;
}
}}
