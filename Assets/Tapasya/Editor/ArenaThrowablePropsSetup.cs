using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class ArenaThrowablePropsSetup
    {
        const string Folder = "Assets/Tapasya/Props/Throwables";
        const string Group = "Future throwable props";

        [MenuItem("Tools/Tapasya/Place Future Throwable Props")]
        public static void Place()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(MeleeEnemySetup.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(MeleeEnemySetup.ScenePath, OpenSceneMode.Additive);
            if (scene.isDirty) throw new InvalidOperationException("Save the arena before placing props.");
            if (scene.GetRootGameObjects().Any(g => g.name == Group)) throw new InvalidOperationException("Throwable props already placed.");
            System.IO.Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var clay = Material("Terracotta", new Color(.52f,.23f,.12f));
            var wood = Material("Crate timber", new Color(.29f,.17f,.075f));
            var bands = Material("Crate dark braces", new Color(.14f,.085f,.04f));
            var potMesh = PotMesh();
            var root = new GameObject(Group); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
            Undo.RegisterCreatedObjectUndo(root,"Place future throwable props");
            var excluded = new List<Vector3>();
            foreach(var wave in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<EnemyWaveController>(true)))
                foreach(var w in wave.waves ?? Array.Empty<EnemyWaveController.Wave>()) excluded.AddRange(w.positions ?? Array.Empty<Vector3>());
            excluded.AddRange(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ShastraCombatController>(true)).Select(c=>c.transform.position));
            Vector2[] sites = { new Vector2(-10,-10),new Vector2(9,-11),new Vector2(-14,-3),new Vector2(13,-2),new Vector2(-10,7),new Vector2(11,8),new Vector2(-6,-7),new Vector2(6,-6),new Vector2(-16,4),new Vector2(15,5),new Vector2(-7,13),new Vector2(7,14),new Vector2(-13,-8),new Vector2(13,-8),new Vector2(-12,11),new Vector2(14,11),new Vector2(-17,-1),new Vector2(17,-1) };
            Physics.SyncTransforms();
            int placed=0;
            for(int i=0;i<sites.Length;i++)
            {
                var p=new Vector3(sites[i].x,25,sites[i].y);
                if(excluded.Any(e=>new Vector2(e.x-p.x,e.z-p.z).sqrMagnitude<9)) continue;
                var hits=Physics.RaycastAll(p+Vector3.up*12,Vector3.down,30,~0,QueryTriggerInteraction.Ignore)
                    .Where(h=>h.collider.gameObject.scene==scene && h.normal.y>.85f && h.point.y<26).OrderByDescending(h=>h.point.y).ToArray();
                if(hits.Length==0) continue;
                p.y=hits[0].point.y;
                GameObject item;
                if(i%3==0)
                {
                    var guid=AssetDatabase.FindAssets("UNS_Tiny_Rock_0"+(i%5+1)+" t:Prefab").First();
                    item=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)),scene);
                    foreach(var c in item.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
                    var before=Bounds(item); item.transform.localScale*=.55f/Mathf.Max(.01f,before.size.x,before.size.y,before.size.z);
                    var b=Bounds(item); var col=item.AddComponent<BoxCollider>(); col.center=item.transform.InverseTransformPoint(b.center); col.size=new Vector3(b.size.x/item.transform.lossyScale.x,b.size.y/item.transform.lossyScale.y,b.size.z/item.transform.lossyScale.z);
                    item.name="Throwable rock "+(i/3+1);
                }
                else
                {
                    item=new GameObject(i%3==1?"Throwable clay pot "+(i/3+1):"Throwable wooden crate "+(i/3+1));
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(item,scene);
                    if(i%3==1)
                    {
                        item.AddComponent<MeshFilter>().sharedMesh=potMesh; item.AddComponent<MeshRenderer>().sharedMaterial=clay;
                        var c=item.AddComponent<CapsuleCollider>(); c.center=new Vector3(0,.29f,0);c.height=.58f;c.radius=.245f;
                    }
                    else
                    {
                        for(int side=0;side<4;side++) for(int plank=0;plank<4;plank++)
                        {
                            bool x=side<2; float edge=side%2==0?-.295f:.295f;
                            Cube(item,"Side plank",x?new Vector3(edge,.078f+plank*.145f,0):new Vector3(0,.078f+plank*.145f,edge),x?new Vector3(.045f,.135f,.6f):new Vector3(.6f,.135f,.045f),wood);
                        }
                        for(int n=0;n<4;n++) Cube(item,"Lid plank",new Vector3(-.225f+n*.15f,.58f,0),new Vector3(.14f,.045f,.6f),wood);
                        foreach(float x in new[]{-.235f,.235f}) foreach(float z in new[]{-.32f,.32f}) Cube(item,"Corner brace",new Vector3(x,.3f,z),new Vector3(.075f,.61f,.045f),bands);
                        var c=item.AddComponent<BoxCollider>();c.center=new Vector3(0,.3f,0);c.size=new Vector3(.64f,.62f,.68f);
                    }
                }
                item.transform.SetParent(root.transform,true); item.transform.rotation=Quaternion.Euler(0,i*137.5f,0);
                var bounds=Bounds(item); item.transform.position+=p-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)+Vector3.up*.015f;
                item.isStatic=false; placed++;
            }
            if(placed<12) { Undo.DestroyObjectImmediate(root); throw new InvalidOperationException("Too few safe prop positions: "+placed); }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Placed "+placed+" future throwable props. Pickup and throw behavior intentionally pending.");
        }
        static Material Material(string name,Color color)
        {
            string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.color=color;m.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(m);return m;
        }
        static Bounds Bounds(GameObject item)
        {
            var renderers=item.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;
        }
        static void Cube(GameObject root,string name,Vector3 p,Vector3 size,Material material)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root.transform,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        }
        static Mesh PotMesh()
        {
            string path=Folder+"/Clay pot mesh.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh)return mesh;
            Vector2[] profile={new Vector2(0,0),new Vector2(.12f,0),new Vector2(.2f,.06f),new Vector2(.25f,.22f),new Vector2(.23f,.37f),new Vector2(.15f,.48f),new Vector2(.15f,.55f),new Vector2(.17f,.56f),new Vector2(.17f,.585f),new Vector2(.125f,.585f),new Vector2(.12f,.5f),new Vector2(.2f,.36f),new Vector2(.215f,.22f),new Vector2(.16f,.08f),new Vector2(0,.065f)};
            var vertices=new List<Vector3>();var triangles=new List<int>();const int segments=32;
            foreach(var v in profile)for(int i=0;i<=segments;i++){float a=i*Mathf.PI*2/segments;vertices.Add(new Vector3(Mathf.Cos(a)*v.x,v.y,Mathf.Sin(a)*v.x));}
            for(int row=0;row<profile.Length-1;row++)for(int i=0;i<segments;i++){int a=row*(segments+1)+i,b=a+segments+1;triangles.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
            mesh=new Mesh{name="Clay pot"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
    }
}
