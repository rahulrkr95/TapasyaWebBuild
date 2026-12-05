using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ArenaRiverSetup
    {
        private const string Folder = "Assets/Tapasya/Environment/ArenaRiver";
        private const float RiverCenterX = 39;
        private static float Center(float z) => RiverCenterX + Mathf.Sin(z * .065f) * .9f;
        private static float WaterY(float z) => 24.85f + (z + 17) * .002f;
        [MenuItem("Tools/Tapasya/Add Arena River And Waterfall")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != MeleeEnemySetup.ScenePath || scene.isDirty)
                throw new InvalidOperationException("Use the saved Melee Enemy Arena in Edit mode.");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Tapasya/Environment", "ArenaRiver");
            var forest = GameObject.Find("Sacred Forest Arena");
            var ground = GameObject.Find("Secluded clearing terrain").GetComponent<MeshFilter>();
            var source = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Tapasya/Materials/Forest/Clearing terrain.asset");
            if (!source) throw new InvalidOperationException("Original clearing mesh missing.");
            RestoreOriginalScenery(forest);
            var old = GameObject.Find("Arena river and waterfall");
            if (old) Undo.DestroyObjectImmediate(old);
            var root = new GameObject("Arena river and waterfall").transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Add arena river and waterfall");
            var terrain = UnityEngine.Object.Instantiate(source);
            terrain.name = "Riverbank terrain";
            var verts = terrain.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                var p = ground.transform.TransformPoint(verts[i]);
                // Preserve the complete original clearing and its immediate rim.
                if(p.x <= 26) continue;
                float distance = Mathf.Abs(p.x - Center(p.z));
                float influence = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 13, distance));
                if (p.z >= -17)
                {
                    float bed = Mathf.Lerp(WaterY(p.z) - 1.35f, WaterY(p.z) + .25f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.1f, 4.3f, distance)));
                    p.y = Mathf.Lerp(p.y, bed, influence);
                }
                else
                {
                    float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-17, -23, p.z));
                    float bed = Mathf.Lerp(25.1f, 3.6f, drop);
                    p.y = Mathf.Lerp(p.y, bed, influence);
                }
                // A broad dry approach connects the original rim to the near riverbank.
                float approach=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,7,Mathf.Abs(p.z-6)));
                float rampStart=ground.transform.position.y+ForestArenaSetup.ClearingHeight(26,p.z);
                float rampY=Mathf.Lerp(rampStart,25.1f,Mathf.InverseLerp(26,32,p.x));
                if(p.x < Center(p.z)-3.5f)p.y=Mathf.Lerp(p.y,rampY,approach);
                verts[i] = ground.transform.InverseTransformPoint(p);
            }
            terrain.vertices = verts; terrain.RecalculateNormals(); terrain.RecalculateBounds();
            terrain = SaveMesh(terrain, "Riverbank terrain");
            Undo.RecordObject(ground, "Carve riverbank");ground.sharedMesh = terrain;
            var collider = ground.GetComponent<MeshCollider>();
            Undo.RecordObject(collider, "Carve river collider");collider.sharedMesh = terrain;
            var riverMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Tapasya/Environment/Chapter1/SacredValley/Flowing turquoise river.mat");
            var fallsMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Tapasya/Environment/Chapter1/SacredValley/One Click waterfall.mat");
            if(!riverMat || !fallsMat)throw new InvalidOperationException("Chapter 1 water materials are missing.");
            var points = new List<Vector3>();var widths = new List<float>();
            for (int i = 0; i <= 164; i++) { float z=65-i*.5f;points.Add(new Vector3(Center(z),WaterY(z),z));widths.Add(5.6f+Mathf.Sin(z*.17f)*.45f); }
            Ribbon(root,"Flowing river",points,widths,riverMat);
            points.Clear();widths.Clear();
            for(int i=0;i<=44;i++)
            {
                float t=i/44f;
                points.Add(new Vector3(Center(-17),24.85f-19.8f*t*t,-17-5.5f*t));
                widths.Add(Mathf.Lerp(5.6f,6.8f,t));
            }
            Ribbon(root,"Waterfall over the plateau edge",points,widths,fallsMat);
            points.Clear();widths.Clear();
            for(int i=0;i<=75;i++) {float z=-22.5f-i*.5f;points.Add(new Vector3(Center(z),5.06f-i*.006f,z));widths.Add(7+Mathf.Sin(i*.08f));}
            Ribbon(root,"River below the falls",points,widths,riverMat);
            // Remove only scenery occupying the new channel or exposed drop.
            var dressing=forest.transform.Find("Nature pack dressing");
            if(dressing) foreach(Transform t in dressing.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if(!t || t==dressing)continue;
                bool prefabRoot=PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)==t.gameObject;
                if(!prefabRoot && !t.GetComponent<Renderer>() && !t.GetComponent<Collider>())continue;
                var p=t.position;
                if(p.x<=26)continue;
                if(Mathf.Abs(p.x-Center(p.z))<8 || (p.z< -17 && p.z> -39 && Mathf.Abs(p.x-RiverCenterX)<12) ||
                    (p.x<Center(p.z)-3.5f && Mathf.Abs(p.z-6)<5))
                { Undo.RecordObject(t.gameObject,"Clear river scenery");t.gameObject.SetActive(false); }
            }
            // Keep the original arena perimeter; open only the dry riverside approach.
            foreach(var t in forest.GetComponentsInChildren<Transform>(true))
                if(t.name=="Natural boundary collider" && t.position.x>21 && Mathf.Abs(t.position.z-6)<3)
                { Undo.RecordObject(t.gameObject,"Open riverside view");t.gameObject.SetActive(false); }
            var rockPath=AssetDatabase.FindAssets("UNS_Standard_Rock_01 t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First();
            var rock=AssetDatabase.LoadAssetAtPath<GameObject>(rockPath);
            var random=new System.Random(108);
            for(int i=0;i<37;i++)
            {
                float z=-16+i*2.2f;
                for(int side=-1;side<=1;side+=2)
                {
                    var g=(GameObject)PrefabUtility.InstantiatePrefab(rock);
                    g.name="Riverbank boulder";g.transform.SetParent(root);
                    g.transform.position=new Vector3(Center(z)+side*(3.8f+(float)random.NextDouble()*.7f),WaterY(z)-.35f,z);
                    g.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                    g.transform.localScale=Vector3.one*(1.1f+(float)random.NextDouble()*.6f);
                    if(g.GetComponentsInChildren<Collider>().Length==0)g.AddComponent<BoxCollider>();
                }
            }
            // Rock buttresses make the waterfall lip read as a cliff rather than a water sheet.
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<6;i++)
            {
                var g=(GameObject)PrefabUtility.InstantiatePrefab(rock);g.name="Waterfall cliff buttress";g.transform.SetParent(root);
                g.transform.position=new Vector3(Center(-17)+side*(4+i*.65f),14-i*.6f,-18-i*.6f);
                g.transform.rotation=Quaternion.Euler(8*i,31*i,13*i);
                g.transform.localScale=new Vector3(3.5f,8,3.5f);
            }
            Mist(root);
            var arrivals=new GameObject("Future riverside enemy arrival points").transform;arrivals.SetParent(root);
            var waterEntry=new GameObject("Water emergence point (future waves)").transform;
            waterEntry.SetParent(arrivals);waterEntry.position=new Vector3(Center(14),WaterY(14),14);
            var dryExit=new GameObject("Dry bank arrival point (future waves)").transform;
            dryExit.SetParent(arrivals);dryExit.position=new Vector3(32,25.2f,6);
            var camera=Camera.main;
            if(camera)
            {
                var data=camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if(data)
                {
                    Undo.RecordObject(data,"Enable chapter water depth and refraction");
                    data.requiresDepthOption=UnityEngine.Rendering.Universal.CameraOverrideOption.On;
                    data.requiresColorOption=UnityEngine.Rendering.Universal.CameraOverrideOption.On;
                }
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("ARENA_RIVER_READY: flowing river, 20m waterfall, lower river, carved banks and visible bank rocks. Enemy waves unchanged.");
        }
        private static void RestoreOriginalScenery(GameObject forest)
        {
            const string backup="Artifacts/ArenaRiver/before-river.unity";
            if(!System.IO.File.Exists(backup))throw new InvalidOperationException("Pre-river scene backup required to restore original scenery.");
            var preview=EditorSceneManager.OpenPreviewScene(backup);
            try
            {
                var original=preview.GetRootGameObjects().First(g=>g.name==forest.name);
                RestoreActive(forest.transform,original.transform);
            }
            finally {EditorSceneManager.ClosePreviewScene(preview);}
        }
        private static void RestoreActive(Transform live,Transform original)
        {
            if(live.name!=original.name || live.childCount!=original.childCount)
                throw new InvalidOperationException("Forest hierarchy differs from the backup at "+live.name+"; refusing an ambiguous restoration.");
            if(live.gameObject.activeSelf!=original.gameObject.activeSelf)
            {Undo.RecordObject(live.gameObject,"Restore original arena scenery");live.gameObject.SetActive(original.gameObject.activeSelf);}
            for(int i=0;i<live.childCount;i++)RestoreActive(live.GetChild(i),original.GetChild(i));
        }
        private static void Mist(Transform root)
        {
            const string texturePath=Folder+"/Soft mist.asset";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if(!texture)
            {
                texture=new Texture2D(32,32,TextureFormat.RGBA32,false);texture.name="Soft circular mist";
                var pixels=new Color[1024];
                for(int y=0;y<32;y++)for(int x=0;x<32;x++)
                {float d=new Vector2((x-15.5f)/15.5f,(y-15.5f)/15.5f).magnitude;pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2));}
                texture.SetPixels(pixels);texture.Apply();AssetDatabase.CreateAsset(texture,texturePath);
            }
            string path=Folder+"/Waterfall mist.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);
                mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;
                mat.SetTexture("_BaseMap",texture);AssetDatabase.CreateAsset(mat,path);
            }
            var g=new GameObject("Waterfall spray and drifting mist");g.transform.SetParent(root);g.transform.position=new Vector3(Center(-17),6,-23);
            var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=true;main.playOnAwake=true;main.prewarm=true;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;main.duration=6;main.startLifetime=new ParticleSystem.MinMaxCurve(3,5);
            main.startSize=new ParticleSystem.MinMaxCurve(3,6);main.startSpeed=.6f;main.startColor=new Color(.76f,.87f,.85f,.25f);main.maxParticles=70;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=ps.emission;emission.rateOverTime=12;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(5,1,2);
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.y=.75f;velocity.z=-.6f;
            var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});fade.color=gradient;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;ps.Play();
        }
        private static Mesh SaveMesh(Mesh mesh,string name)
        {
            string path=Folder+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing)
            {
                // Assign geometry explicitly so live Editor rendering refreshes GPU buffers too.
                existing.Clear();existing.indexFormat=mesh.indexFormat;
                existing.vertices=mesh.vertices;existing.uv=mesh.uv;existing.colors=mesh.colors;
                existing.triangles=mesh.triangles;existing.normals=mesh.normals;existing.tangents=mesh.tangents;
                existing.bounds=mesh.bounds;EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);return existing;
            }
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        private static void Ribbon(Transform root,string name,List<Vector3> points,List<float> widths,Material material)
        {
            var v=new Vector3[points.Count*2];var uv=new Vector2[v.Length];var triangles=new int[(points.Count-1)*6];float length=0;
            for(int i=0;i<points.Count;i++)
            {
                if(i>0)length+=Vector3.Distance(points[i],points[i-1]);
                v[i*2]=points[i]+Vector3.left*widths[i]*.5f;v[i*2+1]=points[i]+Vector3.right*widths[i]*.5f;
                uv[i*2]=new Vector2(0,-length*.14f);uv[i*2+1]=new Vector2(1,-length*.14f);
                if(i==points.Count-1)continue;int t=i*6,a=i*2;
                triangles[t]=a;triangles[t+1]=a+1;triangles[t+2]=a+2;triangles[t+3]=a+1;triangles[t+4]=a+3;triangles[t+5]=a+2;
            }
            var mesh=new Mesh{name=name,vertices=v,uv=uv,triangles=triangles};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();SaveMesh(mesh,name);
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root);
            g.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/"+name+".asset");
            var renderer=g.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
