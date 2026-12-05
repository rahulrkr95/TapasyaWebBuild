using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static class ChapterOneEnvironmentRepair
    {
        const string Folder = "Assets/Tapasya/Environment/Chapter1/GroundedScenery";
        static Terrain terrain;
        static float Ground(Vector3 p) => terrain.SampleHeight(p) + terrain.transform.position.y;
        static bool Nature(Transform t) => t.name.StartsWith("UNS_") || t.name.StartsWith("URP_Tree");
        static bool HasNatureAncestor(Transform t)
        {
            for(var p=t.parent;p;p=p.parent)
                if(Nature(p) || p.name.StartsWith("Ancient Banyan")) return true;
            return false;
        }

        [MenuItem("Tools/Tapasya/Chapter 1/Repair Environment Grounding")]
        public static void Apply()
        {
            var scene=SceneManager.GetActiveScene();
            if(Application.isPlaying || scene.path!=ForestEnvironmentSetup.Chapter)
                throw new InvalidOperationException("Open Chapter 1 in Edit mode first.");
            terrain=Terrain.activeTerrain;
            if(!terrain) throw new InvalidOperationException("Chapter terrain missing.");
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory("Artifacts/Chapter1EnvironmentRepair");
            if(!File.Exists("Artifacts/Chapter1EnvironmentRepair/Before.unity"))
                EditorSceneManager.SaveScene(scene,"Artifacts/Chapter1EnvironmentRepair/Before.unity",true);
            int rocks=0,grass=0;
            AssetDatabase.StartAssetEditing();
            try
            {
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if(!t.gameObject.activeInHierarchy || HasNatureAncestor(t)) continue;
                bool rock=t.name.StartsWith("UNS_Standard_Rock") || t.name.StartsWith("UNS_Tiny_Rock") || t.name.StartsWith("UNS_Rock_Cliff");
                if(rock)
                {
                    var rs=t.GetComponentsInChildren<Renderer>(true);
                    if(rs.Length==0)continue;
                    var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                    // Seat the actual mesh, including prefabs whose pivot is below or above their base.
                    float embed=Mathf.Min(b.size.y*.2f,.7f);
                    t.position+=Vector3.up*(Ground(b.center)-embed-b.min.y);
                    rocks++;
                }
                if(t.name=="UNS_Grass")
                {
                    if(t.GetComponentsInChildren<MeshFilter>(true).All(f=>AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Folder)))
                    {grass++;continue;}
                    var p=t.position;p.y=Ground(p);t.position=p;
                    float u=(p.x-terrain.transform.position.x)/terrain.terrainData.size.x;
                    float v=(p.z-terrain.transform.position.z)/terrain.terrainData.size.z;
                    var normal=terrain.terrainData.GetInterpolatedNormal(u,v);
                    t.rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,t.eulerAngles.y,0);
                    // A patch can span several metres. Conform its base at every vertex rather
                    // than leaving the uphill edge buried and downhill edge suspended.
                    foreach(var f in t.GetComponentsInChildren<MeshFilter>(true))
                    {
                        string path=Folder+"/Grass-"+t.GetInstanceID()+"-"+f.name+".asset";
                        var mesh=f.sharedMesh;
                        if(AssetDatabase.GetAssetPath(mesh).StartsWith(Folder))continue;
                        var copy=UnityEngine.Object.Instantiate(mesh);copy.name="Terrain fitted grass";
                        var vertices=copy.vertices;
                        for(int i=0;i<vertices.Length;i++)
                        {
                            var basePoint=new Vector3(vertices[i].x,mesh.bounds.min.y,vertices[i].z);
                            var worldBase=f.transform.TransformPoint(basePoint);
                            var world=f.transform.TransformPoint(vertices[i]);
                            world.y+=Ground(worldBase)-worldBase.y+.015f;
                            vertices[i]=f.transform.InverseTransformPoint(world);
                        }
                        copy.vertices=vertices;copy.RecalculateNormals();copy.RecalculateBounds();
                        AssetDatabase.CreateAsset(copy,path);f.sharedMesh=copy;
                    }
                    foreach(var lod in t.GetComponentsInChildren<LODGroup>())lod.RecalculateBounds();
                    grass++;
                }
            }
            ChapterOneSacredValley.RebuildFieldsOnCurrentTerrain();
            ChapterOneSacredValley.RebuildVillageFencesOnCurrentTerrain();
            foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
                .Where(f=>f.name=="Combined Cultivated dark earth"))
            {
                var mesh=f.sharedMesh;var vertices=mesh.vertices;
                // Each bed is a 24-vertex cube. Keep the shallow bed thickness while
                // matching the terrain under both ends of these long rows.
                for(int i=0;i<vertices.Length;i+=24)
                {
                    float low=float.MaxValue;
                    for(int j=i;j<Mathf.Min(i+24,vertices.Length);j++)low=Mathf.Min(low,vertices[j].y);
                    for(int j=i;j<Mathf.Min(i+24,vertices.Length);j++)
                    {var p=vertices[j];p.y=Ground(p)+.015f+(p.y-low);vertices[j]=p;}
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var collider=f.GetComponent<MeshCollider>();if(!collider)collider=f.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh=null;collider.sharedMesh=mesh;
            }
            }
            finally{AssetDatabase.StopAssetEditing();}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Artifacts/Chapter1EnvironmentRepair/repairs.txt",$"Grounded rock roots: {rocks}\nSlope fitted grass patches: {grass}\nRebuilt both crop fields and fences against current terrain.\nCultivated beds have matching collision meshes.\n");
            Debug.Log($"CHAPTER1_ENVIRONMENT_REPAIRED rocks={rocks} grass={grass}");
        }

        public static void Capture()
        {
            terrain=Terrain.activeTerrain;
            Shot("Farmland",new Vector3(-25,28,-54),new Vector3(-24,25.6f,-34));
            Shot("Riverbank",new Vector3(43,27,-54),new Vector3(18,25,-33));
            Shot("SouthRiver",new Vector3(8,29,-112),new Vector3(37,27,-145));
            Shot("Cowshed",new Vector3(6,27,-33),new Vector3(10,26,-22));
            var patch=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t=>t.name=="UNS_Grass"&&!HasNatureAncestor(t))
                .OrderByDescending(t=>Vector3.Angle(t.up,Vector3.up)).First();
            var target=patch.position+Vector3.up*.4f;
            Shot("SlopeGrass",target+new Vector3(5,2,-5),target);
        }
        static void Shot(string name,Vector3 position,Vector3 target)
        {
            var go=new GameObject("Temporary environment repair review camera");
            var camera=go.AddComponent<Camera>();var rt=new RenderTexture(1440,900,24);
            var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                camera.transform.position=position;camera.transform.LookAt(target);camera.farClipPlane=650;camera.fieldOfView=58;
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
                RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();
                File.WriteAllBytes("Artifacts/Chapter1EnvironmentRepair/"+name+".png",texture.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(go);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
