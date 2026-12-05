using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Tapasya.Environment;
using Tapasya.UI;

namespace Tapasya.Editor
{
    // Authored additions are saved into the scene; nothing is generated at runtime.
    public static class ChapterOneSacredValley
    {
        const string Folder = "Assets/Tapasya/Environment/Chapter1/SacredValley";
        const string Review = "Artifacts/Chapter1Review/SacredValley";
        static Transform root;
        static Terrain terrain;
        static Material wood, stone, straw, soil, green, gold, water, foam;
        static System.Random rng;
        static readonly Vector3[] Route = {
            new Vector3(18,25,12),new Vector3(44,26,12),new Vector3(55,29,26),
            new Vector3(65,34,39),new Vector3(55,40,55),new Vector3(74,46,64),
            new Vector3(91,55,71),new Vector3(82,58,83),new Vector3(90,63,96)};
        static float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        static float RiverX(float z)=>31+10*Mathf.Sin(z*.034f);
        static float WaterY(float z)=>z<80?22.4f:z<104?30.4f:40.4f;
        static float Segment(Vector2 p,Vector3 a,Vector3 b,out float t)
        {var u=new Vector2(a.x,a.z);var v=new Vector2(b.x,b.z)-u;t=Mathf.Clamp01(Vector2.Dot(p-u,v)/v.sqrMagnitude);return Vector2.Distance(p,u+v*t);}
        static float RouteDistance(float x,float z,out float y)
        {float best=999;y=25;for(int i=1;i<Route.Length;i++){float d=Segment(new Vector2(x,z),Route[i-1],Route[i],out float t);if(d<best){best=d;y=Mathf.Lerp(Route[i-1].y,Route[i].y,t);}}return best;}
        static float Ground(float x,float z)=>terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
        static Vector3 P(float x,float z,float up=0)=>new Vector3(x,Ground(x,z)+up,z);

        static float Noise(float x,float z)
        {
            return (Mathf.PerlinNoise(x*.018f+43,z*.018f+17)-.5f)*8
                +(Mathf.PerlinNoise(x*.055f+11,z*.055f+71)-.5f)*3
                +(Mathf.PerlinNoise(x*.15f+81,z*.15f+13)-.5f)*.7f;
        }
        static float ValleyHeight(float x,float z)
        {
            // Asymmetric ridgelines leave a valley open to the south and a visible sacred summit to the NE.
            float h=26+Noise(x,z);
            float backdrop=0;
            for(int i=0;i<9;i++)
            {
                float px=i<3?-151+i*8:i<6?-112+(i-3)*66:167;
                float pz=i<3?-87+i*78:i<6?169:-80+(i-6)*83;
                float dx=(x-px)/(i%2==0?36:46),dz=(z-pz)/(i%2==0?48:34);
                float mountain=(35+16*Mathf.Sin(i*2.1f)+i%3*8)*Mathf.Exp(-(dx*dx+dz*dz)*.8f);
                backdrop=Mathf.Max(backdrop,mountain);
            }
            h+=backdrop*(1+Noise(x*2,z*2)*.045f);
            // The main peak is isolated rather than hidden inside a ring of higher hills.
            float peak=Vector2.Distance(new Vector2(x,z),new Vector2(90,96));
            float mass=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,57,peak));
            h=Mathf.Max(h,25+38*mass+Noise(x,z)*mass*(1-mass));
            float village=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(32,47,Vector2.Distance(new Vector2(x,z),new Vector2(-10,-16))));
            h=Mathf.Lerp(h,25,village);
            float channel=Mathf.Abs(x-RiverX(z));
            if(z>-178 && z<158)
            {
                float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.9f,14,channel));
                h=Mathf.Lerp(h,WaterY(z)-1.7f,blend);
            }
            float rd=RouteDistance(x,z,out float ry);
            // The bridge spans the water; its approaches blend into the banks.
            if(x>17 && !(z<18 && channel<7))
                h=Mathf.Lerp(h,ry,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.7f,9,rd)));
            if(peak<30)h=Mathf.Lerp(h,Mathf.Max(h,63-Mathf.Max(0,peak-8)*.38f),1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(18,30,peak)));
            if(Mathf.Abs(z-12)<7 && channel>7)
                h=Mathf.Lerp(h,26.15f,(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,15,channel)))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,7,Mathf.Abs(z-12)))));
            // Keep both fields, the cowshed, and household yards genuinely level.
            if(x>-42&&x<17&&z>-47&&z<-16)h=Mathf.Lerp(h,25,Mathf.Min(1,Mathf.Min(Mathf.Min(x+42,17-x),Mathf.Min(z+47,-16-z))/2));
            return h;
        }

        [MenuItem("Tools/Tapasya/Chapter 1/Generate and Apply Valley Heightmap")]
        public static void GenerateHeightmap()
        {
            if(Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter)throw new Exception("Chapter 1 Edit mode required.");
            root=GameObject.Find("Chapter 1 Sacred Valley").transform;terrain=Terrain.activeTerrain;rng=new System.Random(10827);
            var data=terrain.terrainData;Undo.RegisterCompleteObjectUndo(data,"Apply generated valley heightmap");
            data.heightmapResolution=1025;data.size=new Vector3(400,110,400);int n=data.heightmapResolution;var heights=new float[n,n];
            var preview=new Texture2D(n,n,TextureFormat.RGB24,false);var colors=new Color[n*n];var raw=new byte[n*n*2];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                float h=Mathf.Clamp01(ValleyHeight(-200+x*400f/(n-1),-200+z*400f/(n-1))/data.size.y);heights[z,x]=h;
                int index=z*n+x;ushort sample=(ushort)Mathf.RoundToInt(h*65535);raw[index*2]=(byte)(sample&255);raw[index*2+1]=(byte)(sample>>8);colors[index]=new Color(h,h,h);
            }
            // Export first and decode the same 16-bit data used by Unity, keeping a reusable heightmap artifact.
            File.WriteAllBytes(Review+"/Chapter1-Valley-1025-16bit.raw",raw);
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){int k=(z*n+x)*2;heights[z,x]=(raw[k]|raw[k+1]<<8)/65535f;}
            data.SetHeights(0,0,heights);preview.SetPixels(colors);preview.Apply();File.WriteAllBytes(Review+"/Chapter1-Valley-heightmap.png",preview.EncodeToPNG());UnityEngine.Object.DestroyImmediate(preview);
            File.WriteAllText(Review+"/Heightmap-import.txt","1025 x 1025, unsigned 16-bit RAW, little endian, row order south to north. Terrain size 400 x 110 x 400 m; position (-200, 0, -200).\nGenerated from authored village terrace, river channel, asymmetric ridges, and mountain-route constraints.\n");
            // Re-ground existing natural scenery instead of leaving floating trees on the old terrain.
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!t||!t.gameObject.activeInHierarchy||t.IsChildOf(root)||HasNatureParent(t)||HasBanyanParent(t))continue;
                if(t.name.StartsWith("UNS_")||t.name.StartsWith("URP_Tree")||t.name=="Indian forest broadleaf")
                {var p=t.position;p.y=Ground(p.x,p.z);t.position=p;}
            }
            // Rebuild only the authored stair group so its treads follow the new heightmap.
            var stairs=root.Find("Mountain ascent - stone steps and sacred waypoints");if(stairs)UnityEngine.Object.DestroyImmediate(stairs.gameObject);
            var summit=root.Find("Summit Havan Kund - sacred mountain ritual site");if(summit)UnityEngine.Object.DestroyImmediate(summit.gameObject);
            wood=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Weathered timber.mat");stone=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Warm mountain stone.mat");gold=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Saffron cloth.mat");Summit();
            var rocks=root.Find("Rocky escarpments and distant mountain silhouettes");
            foreach(Transform t in rocks)
            {
                if(t.name=="UNS_Mountain"){t.gameObject.SetActive(false);continue;}
                var rs=t.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                t.position+=Vector3.up*(Ground(t.position.x,t.position.z)-3-b.min.y);
            }
            RepairNatureChildren();RestoreBanyan();SmoothStairCollision();PaintHeightmapTerrain();Lighting();terrain.Flush();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());Validate();Capture();
        }
        static bool HasBanyanParent(Transform t)
        {for(var p=t.parent;p;p=p.parent)if(p.name.StartsWith("Ancient Banyan"))return true;return false;}
        static void RestoreBanyan()
        {
            var positions=new Dictionary<ulong,Vector3>();
            string original=File.ReadAllText(Review+"/BeforeSacredValley.unity");
            foreach(var block in original.Split(new[]{"--- !u!4 &"},StringSplitOptions.None).Skip(1))
            {
                var idText=block.Split('\n')[0].Trim();if(!ulong.TryParse(idText,out ulong id))continue;
                var match=System.Text.RegularExpressions.Regex.Match(block,@"m_LocalPosition: \{x: ([-\d.Ee+]+), y: ([-\d.Ee+]+), z: ([-\d.Ee+]+)\}");
                if(!match.Success)continue;
                positions[id]=new Vector3(float.Parse(match.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture),float.Parse(match.Groups[2].Value,System.Globalization.CultureInfo.InvariantCulture),float.Parse(match.Groups[3].Value,System.Globalization.CultureInfo.InvariantCulture));
            }
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!t||!HasBanyanParent(t))continue;
                ulong id=GlobalObjectId.GetGlobalObjectIdSlow(t).targetObjectId;
                if(positions.TryGetValue(id,out var p))t.localPosition=p;
                if(t.parent&&t.parent.name.StartsWith("Ancient Banyan")&&t.name=="UNS_Bush")
                {var crown=t.localPosition;crown.y=8+.6f*Mathf.Sin(crown.x*.6f+crown.z*.4f);t.localPosition=crown;t.gameObject.SetActive(true);}
            }
        }
        public static void FinishReview()
        {
            if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter)throw new Exception("Chapter 1 Edit mode required.");
            root=GameObject.Find("Chapter 1 Sacred Valley").transform;terrain=Terrain.activeTerrain;
            SmoothStairCollision();RestoreBanyan();Physics.SyncTransforms();Validate();
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());Capture();
            Shot("06-home-shiva-temple",new Vector3(8,30,-15),new Vector3(0,28,1));
            var map=UnityEngine.Object.FindFirstObjectByType<LevelMinimap>();
            var camera=new GameObject("Temporary updated valley map").AddComponent<Camera>();var rt=new RenderTexture(512,512,24);var tex=new Texture2D(512,512,TextureFormat.RGB24,false);var prev=RenderTexture.active;bool fog=RenderSettings.fog;
            try
            {
                RenderSettings.fog=false;camera.orthographic=true;camera.orthographicSize=map.worldSize*.5f;camera.farClipPlane=600;camera.aspect=1;camera.transform.SetPositionAndRotation(new Vector3(map.worldCenter.x,300,map.worldCenter.y),Quaternion.Euler(90,0,0));
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,512,512),0,0);tex.Apply();
                const string path=Folder+"/SacredValleyMinimap.png";File.WriteAllBytes(path,tex.EncodeToPNG());AssetDatabase.ImportAsset(path);map.overview=AssetDatabase.LoadAssetAtPath<Texture2D>(path);EditorUtility.SetDirty(map);
            }
            finally{RenderSettings.fog=fog;RenderTexture.active=prev;UnityEngine.Object.DestroyImmediate(camera.gameObject);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
        static void SmoothStairCollision()
        {
            // The sculpted heightmap is the continuous walking surface. Thin stone inlays
            // decorate it without creating overlapping collision wedges at switchbacks.
            var stairs=root.Find("Mountain ascent - stone steps and sacred waypoints");
            var old=stairs.Find("Mountain walking surface");if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
            foreach(var t in stairs.GetComponentsInChildren<Transform>())
            {
                if(t.name!="Mountain trail stone tread")continue;
                foreach(var c in t.GetComponents<Collider>())c.enabled=false;
                var p=t.position;p.y=Ground(p.x,p.z)+.025f;t.position=p;
                var scale=t.localScale;scale.y=.05f;t.localScale=scale;
            }
            BuildSummitStairs(stairs);
        }

        [MenuItem("Tools/Tapasya/Chapter 1/Rebuild Summit Stairs")]
        public static void RebuildSummitStairs()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != ForestEnvironmentSetup.Chapter)
                throw new InvalidOperationException("Open Chapter 1 in Edit mode first.");
            var sceneRoots = scene.GetRootGameObjects();
            root = sceneRoots.First(go => go.name == "Chapter 1 Sacred Valley").transform;
            terrain = sceneRoots.Select(go => go.GetComponentInChildren<Terrain>()).First(value => value);
            BuildSummitStairs(root.Find("Mountain ascent - stone steps and sacred waypoints"));
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void BuildSummitStairs(Transform stairs)
        {
            const string groupName = "Upper summit stairs";
            var previous = stairs.Find(groupName);
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);

            Vector3 start = Route[6], corner = Route[7], end = Route[8];
            start.y = corner.y = end.y = 0;
            var incoming = (corner - start).normalized;
            var outgoing = (end - corner).normalized;
            foreach (var tread in stairs.Cast<Transform>().Where(t => t.name == "Mountain trail stone tread").ToArray())
            {
                var point = new Vector2(tread.position.x, tread.position.z);
                if (Mathf.Min(Segment(point, start, corner, out _), Segment(point, corner, end, out _)) < .08f)
                    UnityEngine.Object.DestroyImmediate(tread.gameObject);
            }

            var group = new GameObject(groupName).transform;
            group.SetParent(stairs, false);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Warm mountain stone.mat");
            AddStone("Summit switchback landing", corner, (incoming + outgoing).normalized, 4.1f, 2.7f, .28f);
            AddFlight(start, corner - incoming * 2.1f);
            AddFlight(corner + outgoing * 2.1f, end - outgoing * 6.1f);

            void AddFlight(Vector3 a, Vector3 b)
            {
                float length = Vector3.Distance(a, b);
                int count = Mathf.CeilToInt(length / .64f);
                float pitch = length / count;
                var forward = (b - a).normalized;
                for (int i = 0; i < count; ++i)
                    AddStone("Summit stone tread", a + forward * ((i + .5f) * pitch), forward, 3.2f, pitch - .025f, .32f);
            }

            void AddStone(string name, Vector3 point, Vector3 forward, float width, float depth, float thickness)
            {
                // Buried lower faces give the steps a visible downhill riser.
                // The sculpted terrain remains the continuous collision surface.
                point.y = Ground(point.x, point.z) + .12f - thickness * .5f;
                var block = Shape(name, PrimitiveType.Cube, point, new Vector3(width, thickness, depth), material, group);
                block.transform.rotation = Quaternion.LookRotation(forward);
            }
        }
        static bool IsNature(Transform t)=>t&&(t.name.StartsWith("UNS_")||t.name.StartsWith("URP_Tree")||t.name=="Indian forest broadleaf");
        static bool HasNatureParent(Transform t)
        {for(var p=t.parent;p;p=p.parent)if(IsNature(p))return true;return false;}
        static void RepairNatureChildren()
        {
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!t||!HasNatureParent(t))continue;
                var source=PrefabUtility.GetCorrespondingObjectFromSource(t);
                if(source){t.localPosition=source.localPosition;t.gameObject.SetActive(source.gameObject.activeSelf);}
            }
        }
        static void PaintHeightmapTerrain()
        {
            var data=terrain.terrainData;int n=data.alphamapResolution;var weights=new float[n,n,3];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                float wx=-200+x*400f/(n-1),wz=-200+z*400f/(n-1),r=new Vector2(wx,wz).magnitude;
                float d=RouteDistance(wx,wz,out _),channel=Mathf.Abs(wx-RiverX(wz));
                float dirt=wx>17?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,4.5f,d)):0;
                dirt=Mathf.Max(dirt,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,18,r)));
                foreach(var p in new[]{new Vector2(-11,-7),new Vector2(-29,-5),new Vector2(10,-25)})dirt=Mathf.Max(dirt,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,10,Vector2.Distance(new Vector2(wx,wz),p))));
                if(wx>-42&&wx<15&&wz>-46&&wz<-23)dirt=Mathf.Max(dirt,.8f);
                float slope=data.GetSteepness(x/(float)(n-1),z/(float)(n-1));
                float rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(29,53,slope));
                if(channel<11)rock=Mathf.Max(rock,.65f*(1-Mathf.InverseLerp(8,11,channel)));
                weights[z,x,0]=dirt*(1-rock);weights[z,x,1]=(1-dirt)*(1-rock);weights[z,x,2]=rock;
            }
            data.SetAlphamaps(0,0,weights);
        }

        [MenuItem("Tools/Tapasya/Chapter 1/Build Sacred Mountain Valley")]
        public static void Apply()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(Application.isPlaying || scene.path!=ForestEnvironmentSetup.Chapter || scene.isDirty)
                throw new InvalidOperationException("Open saved Chapter1JamadagnisAshram in Edit mode first.");
            if(GameObject.Find("Chapter 1 Sacred Valley"))throw new InvalidOperationException("Valley already authored. Edit existing objects rather than duplicate it.");
            terrain=Terrain.activeTerrain;if(!terrain)throw new Exception("Chapter terrain missing.");
            Directory.CreateDirectory(Folder);Directory.CreateDirectory(Review);
            EditorSceneManager.SaveScene(scene,Review+"/BeforeSacredValley.unity",true);
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(terrain.terrainData),Review+"/BeforeSacredValleyTerrain.asset");
            Undo.RegisterCompleteObjectUndo(terrain.terrainData,"Sculpt sacred river valley");
            rng=new System.Random(10827);
            root=new GameObject("Chapter 1 Sacred Valley").transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Author Chapter 1 sacred valley");
            wood=Mat("Weathered timber",new Color(.25f,.135f,.055f));
            stone=Mat("Warm mountain stone",new Color(.43f,.40f,.32f));
            straw=Mat("Golden thatch",new Color(.61f,.43f,.18f));
            soil=Mat("Cultivated dark earth",new Color(.22f,.13f,.055f));
            green=Mat("Young crop leaves",new Color(.28f,.43f,.08f));
            gold=Mat("Saffron cloth",new Color(.95f,.28f,.025f));
            water=Mat("Flowing turquoise river",new Color(.035f,.30f,.34f));water.shader=Shader.Find("Tapasya/Valley Water");
            foam=Mat("Waterfall whitewater",new Color(.72f,.9f,.87f));
            Sculpt();ClearConstructionSpace();River();Settlement();Summit();Cliffs();Labels();Lighting();
            terrain.Flush();EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Validate();Capture();
            Debug.Log("SACRED_VALLEY_PASS: eight locations, river/cascades, bridge, farms, cattle enclosure, summit ascent and ritual destination authored.");
        }
        static Material Mat(string name,Color color)
        {
            string path=Folder+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.color=color;m.SetFloat("_Smoothness",.12f);m.enableInstancing=true;return m;
        }
        static void Sculpt()
        {
            var data=terrain.terrainData;int n=data.heightmapResolution;
            var heights=data.GetHeights(0,0,n,n);
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                float wx=terrain.transform.position.x+x*data.size.x/(n-1),wz=terrain.transform.position.z+z*data.size.z/(n-1);
                float h=heights[z,x]*data.size.y;
                // Low cultivated terraces connect to the original courtyard without disturbing its floor.
                float village=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(25,39,Vector2.Distance(new Vector2(wx,wz),new Vector2(-10,-16))));
                h=Mathf.Lerp(h,25,village);
                float peak=Vector2.Distance(new Vector2(wx,wz),new Vector2(90,96));
                float mass=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,44,peak));
                h=Mathf.Max(h,25+38*mass);
                float channel=Mathf.Abs(wx-RiverX(wz));
                float channelWeight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.8f,11,channel));
                if(wz>-175 && wz<156)h=Mathf.Lerp(h,WaterY(wz)-2.2f,channelWeight);
                float rd=RouteDistance(wx,wz,out float ry);
                if(wx>18 && !(wz<18 && channel<7))h=Mathf.Lerp(h,ry,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.8f,6,rd)));
                if(peak<14)h=Mathf.Lerp(h,63,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,14,peak)));
                heights[z,x]=h/data.size.y;
            }
            data.SetHeights(0,0,heights);
            int a=data.alphamapResolution;var weights=data.GetAlphamaps(0,0,a,a);
            for(int z=0;z<a;z++)for(int x=0;x<a;x++)
            {
                float wx=terrain.transform.position.x+x*data.size.x/(a-1),wz=terrain.transform.position.z+z*data.size.z/(a-1);
                float rd=RouteDistance(wx,wz,out _),peak=Vector2.Distance(new Vector2(wx,wz),new Vector2(90,96));
                bool field=(wx>-40 && wx<-12 && wz>-44 && wz<-22)||(wx>-1 && wx<20 && wz>-46 && wz<-30);
                float dirt=field?1:wx>18?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.3f,4,rd)):0;
                if(peak<11)dirt=1;
                if(dirt>0){weights[z,x,0]=Mathf.Lerp(weights[z,x,0],1,dirt);weights[z,x,1]*=1-dirt;weights[z,x,2]*=1-dirt;}
                if(Mathf.Abs(wx-RiverX(wz))<9 && rd>6){weights[z,x,0]=.3f;weights[z,x,1]=.05f;weights[z,x,2]=.65f;}
            }
            data.SetAlphamaps(0,0,weights);
        }
        static void ClearConstructionSpace()
        {
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if(!t || t==root || t.IsChildOf(root))continue;
                bool nature=t.name.StartsWith("UNS_")||t.name.StartsWith("Indian forest broadleaf")||t.name.StartsWith("URP_Tree");
                if(!nature)continue;
                float x=t.position.x,z=t.position.z;
                bool site=(x>-43 && x<23 && z>-48 && z<-18)||(x>-36 && x<-20 && z>-13 && z<5);
                bool river=Mathf.Abs(x-RiverX(z))<11;
                bool route=x>18 && RouteDistance(x,z,out _)<7;
                bool peak=Vector2.Distance(new Vector2(x,z),new Vector2(90,96))<18;
                if(site||river||route||peak){Undo.RecordObject(t.gameObject,"Clear authored route");t.gameObject.SetActive(false);}
            }
        }
        static Transform Group(string name){var g=new GameObject(name).transform;g.SetParent(root);return g;}
        static GameObject Shape(string name,PrimitiveType type,Vector3 p,Vector3 s,Material mat,Transform parent,bool solid=false)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent);g.transform.position=p;g.transform.localScale=s;
            g.GetComponent<Renderer>().sharedMaterial=mat;if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());g.isStatic=true;return g;
        }
        static void Beam(string name,Vector3 a,Vector3 b,float radius,Material mat,Transform parent,bool solid=false)
        {var g=Shape(name,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius*2,Vector3.Distance(a,b)*.5f,radius*2),mat,parent,solid);g.transform.up=(b-a).normalized;}
        static GameObject Nature(string name,Vector3 p,float scale,Transform parent)
        {
            var path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/InnerverseInteractive"}).Select(AssetDatabase.GUIDToAssetPath).First(v=>Path.GetFileNameWithoutExtension(v)==name);
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            g.transform.SetParent(parent);g.transform.position=p;g.transform.localScale*=scale;g.transform.rotation=Quaternion.Euler(0,R(0,360),0);return g;
        }
        static void MeshObject(string name,List<Vector3> vertices,List<int> triangles,List<Vector2> uv,Material mat,Transform parent)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;go.isStatic=true;
        }
        static void River()
        {
            var group=Group("River and cascading waterfalls");
            for(int section=0;section<3;section++)
            {
                float start=section==0?-174:section==1?80:104,end=section==0?80:section==1?104:154;
                var v=new List<Vector3>();var tr=new List<int>();var uv=new List<Vector2>();
                int count=Mathf.CeilToInt((end-start)/1.5f);
                for(int i=0;i<=count;i++)
                {
                    float z=Mathf.Lerp(start,end,i/(float)count),y=WaterY((start+end)*.5f),width=4.4f+.4f*Mathf.Sin(z*.13f);
                    v.Add(new Vector3(RiverX(z)-width,y,z));v.Add(new Vector3(RiverX(z)+width,y,z));uv.Add(new Vector2(0,z*.14f));uv.Add(new Vector2(1,z*.14f));
                    if(i<count){int k=i*2;tr.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}
                }
                MeshObject("River reach "+section,v,tr,uv,water,group);
            }
            foreach(float z in new[]{80f,104f})
            {
                float x=RiverX(z),top=WaterY(z+.1f),bottom=WaterY(z-.1f);
                MeshObject("Waterfall curtain "+z,new List<Vector3>{new Vector3(x-4.4f,bottom,z-.7f),new Vector3(x+4.4f,bottom,z-.7f),new Vector3(x-4.4f,top,z),new Vector3(x+4.4f,top,z)},new List<int>{0,2,1,1,2,3},new List<Vector2>{new Vector2(0,0),new Vector2(1,0),new Vector2(0,3),new Vector2(1,3)},water,group);
                var ps=new GameObject("Waterfall spray "+z).AddComponent<ParticleSystem>();ps.transform.SetParent(group);ps.transform.position=new Vector3(x,bottom+.4f,z-1);
                var main=ps.main;main.startLifetime=1.5f;main.startSpeed=.8f;main.startSize=1.1f;main.startColor=new Color(.8f,.94f,.95f,.25f);main.maxParticles=80;
                var em=ps.emission;em.rateOverTime=22;var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(7,.2f,1);
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Tapasya/Materials/Forest/Rain.mat");
            }
            for(int i=0;i<100;i++)
            {
                float z=R(-150,148),side=i%2==0?-1:1,x=RiverX(z)+side*R(7.8f,10.7f);
                if(Mathf.Abs(z-12)<6)continue;
                Nature("UNS_Standard_Rock_0"+(i%5+1),P(x,z,-.3f),R(.4f,1.3f),group);
            }
            var bridge=Group("Timber bridge - village to mountain trail");float cx=RiverX(12);
            for(int i=0;i<38;i++)Shape("Bridge deck plank",PrimitiveType.Cube,new Vector3(cx-9.25f+i*.5f,26.2f,12),new Vector3(.47f,.22f,3.6f),wood,bridge,true);
            foreach(float z in new[]{10.3f,13.7f})
            {
                for(int i=0;i<8;i++)Beam("Bridge upright",new Vector3(cx-9+i*2.6f,25.8f,z),new Vector3(cx-9+i*2.6f,27.35f,z),.09f,wood,bridge,true);
                Beam("Bridge handrail",new Vector3(cx-9.5f,27.2f,z),new Vector3(cx+9.5f,27.2f,z),.08f,wood,bridge,true);
                Beam("Bridge support bearer",new Vector3(cx-9.5f,25.9f,z),new Vector3(cx+9.5f,25.9f,z),.18f,wood,bridge);
            }
        }
        static void Fence(Transform group,Vector2 a,Vector2 b,bool gap=false)
        {
            int n=Mathf.CeilToInt(Vector2.Distance(a,b)/2);
            for(int i=0;i<=n;i++)
            {float t=i/(float)n;var p=Vector2.Lerp(a,b,t);if(gap&&t>.35f&&t<.65f)continue;Beam("Split timber fence post",P(p.x,p.y),P(p.x,p.y,1.2f),.075f,wood,group);}
            for(int i=0;i<n;i++)
            {
                float t=(i+.5f)/n;if(gap&&t>.3f&&t<.7f)continue;
                var p=Vector2.Lerp(a,b,i/(float)n);var q=Vector2.Lerp(a,b,(i+1f)/n);
                foreach(float h in new[]{.45f,.9f})Beam("Fence rail",P(p.x,p.y,h),P(q.x,q.y,h),.045f,wood,group);
                if(group.name=="Cows and care enclosure")
                {
                    var start=P(p.x,p.y);var end=P(q.x,q.y);
                    var barrier=new GameObject("Cattle fence collision",typeof(BoxCollider));barrier.transform.SetParent(group);
                    barrier.transform.position=(start+end)*.5f+Vector3.up*.6f;
                    barrier.transform.rotation=Quaternion.LookRotation(new Vector3(end.x-start.x,0,end.z-start.z));
                    barrier.GetComponent<BoxCollider>().size=new Vector3(.18f,1.3f+Mathf.Abs(end.y-start.y),Vector2.Distance(p,q)+.12f);
                    barrier.isStatic=true;
                }
            }
        }
        static void Enclosure(Transform g,float x,float z,float w,float d)
        {Fence(g,new Vector2(x,z),new Vector2(x+w,z),true);Fence(g,new Vector2(x+w,z),new Vector2(x+w,z+d));Fence(g,new Vector2(x+w,z+d),new Vector2(x,z+d));Fence(g,new Vector2(x,z+d),new Vector2(x,z));}
        static GameObject Hut(string name,float x,float z,float scale,float angle)
        {
            var template=GameObject.Find("Ashram study shelter");if(!template)throw new Exception("Ashram shelter template missing.");
            var g=UnityEngine.Object.Instantiate(template,root);g.name=name;g.transform.position=P(x,z);g.transform.rotation=Quaternion.Euler(0,angle,0);g.transform.localScale=Vector3.one*scale;return g;
        }
        static void Settlement()
        {
            Hut("Renuka's Hut - household",-29,-5,1.35f,-20);
            Hut("Village grain store",-30,-18,.85f,5);
            Hut("Village weaving shelter",-7,-20,.8f,10);
            var cowshed=Hut("Cowshed - thatched cattle shelter",10,-25,1.5f,0);
            foreach(var child in cowshed.GetComponentsInChildren<Transform>())if(child.name.Contains("wall"))child.gameObject.SetActive(false);
            var cattle=Group("Cows and care enclosure");Enclosure(cattle,1,-30,21,15);
            Shape("Cattle feeding trough",PrimitiveType.Cube,P(16,-23,.4f),new Vector3(1,.6f,4),wood,cattle,true);
            for(int i=0;i<3;i++)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Animal pack deluxe/Prefabs/Cattle_prefab.prefab");
                var cow=(GameObject)PrefabUtility.InstantiatePrefab(prefab);cow.name="Ashram cow "+(i+1);cow.transform.SetParent(cattle);cow.transform.position=P(5+i*4,-20+i%2*2);cow.transform.rotation=Quaternion.Euler(0,80+i*65,0);
                foreach(var c in cow.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;
                foreach(var b in cow.GetComponentsInChildren<Rigidbody>(true)){b.isKinematic=true;b.useGravity=false;}
                foreach(var c in cow.GetComponentsInChildren<Collider>(true))c.enabled=false;
                var renderers=cow.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                cow.transform.localScale*=1.6f/Mathf.Max(.1f,bounds.size.y);
                var animator=cow.GetComponentInChildren<Animator>();if(animator)animator.applyRootMotion=false;
            }
            Field(-40,-43,25,17);Field(-6,-45,18,12);
            var household=Group("Household yard and village boundaries");
            Fence(household,new Vector2(-42,-18),new Vector2(-42,10));Fence(household,new Vector2(-42,10),new Vector2(-20,10),true);
            for(int i=0;i<5;i++)Shape("Household grain basket",PrimitiveType.Cylinder,P(-25+i*.6f,-10,.35f),new Vector3(.55f,.35f,.55f),straw,household);
            Shape("Renuka grinding stone",PrimitiveType.Cylinder,P(-25,-7,.2f),new Vector3(1.1f,.2f,1.1f),stone,household);
            // Modest paths keep the settlement legible from ground level.
            foreach(var pair in new[]{new[]{new Vector2(-28,-8),new Vector2(-12,-8)},new[]{new Vector2(-20,-26),new Vector2(-10,-12)},new[]{new Vector2(8,-28),new Vector2(7,-5)}})
            {for(int i=0;i<14;i++){var p=Vector2.Lerp(pair[0],pair[1],i/13f);Shape("Village footpath stone",PrimitiveType.Cylinder,P(p.x,p.y,.025f),new Vector3(.65f,.025f,.5f),stone,household);}}
        }
        static void Field(float x,float z,float w,float d)
        {
            var g=Group("Farmland - cultivated crop terrace "+x);Enclosure(g,x-1,z-1,w+2,d+2);
            for(int row=0;row<7;row++)
            {
                float rz=z+1+row*(d-2)/6;
                Shape("Raised cultivated bed",PrimitiveType.Cube,P(x+w*.5f,rz,.07f),new Vector3(w,.14f,.9f),soil,g);
                for(int j=0;j<48;j++)
                {
                    for(int tuft=0;tuft<2;tuft++)
                    {
                        var p=P(x+.35f+j*(w-.7f)/47+R(-.09f,.09f),rz+(tuft==0?-.19f:.19f)+R(-.07f,.07f),.15f);
                        float height=R(.65f,1.05f),yaw=R(0,360);
                        var tip=p+new Vector3(R(-.09f,.09f),height,R(-.09f,.09f));
                        Beam("Grain stem",p,tip,.012f,green,g);
                        for(int leaf=0;leaf<3;leaf++)CropLeaf(p+Vector3.up*(height*(.2f+leaf*.18f)),yaw+leaf*137,R(.3f,.48f),g);
                        var head=new GameObject("Golden grain head",typeof(MeshFilter),typeof(MeshRenderer));head.transform.SetParent(g);head.transform.position=tip;
                        head.GetComponent<MeshFilter>().sharedMesh=GrainMesh();head.GetComponent<MeshRenderer>().sharedMaterial=straw;
                        head.transform.up=(tip-p).normalized;
                    }
                }
            }
            Shape("Irrigation furrow",PrimitiveType.Cube,P(x+w+.5f,z+d*.5f,.02f),new Vector3(.35f,.04f,d),water,g);
            CombineDecoration(g);
            var bed=g.Find("Combined Cultivated dark earth");
            if(bed)
            {
                var mesh=bed.GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;
                for(int i=0;i<vertices.Length;i+=24)
                {
                    float low=float.MaxValue;for(int j=i;j<Mathf.Min(i+24,vertices.Length);j++)low=Mathf.Min(low,vertices[j].y);
                    for(int j=i;j<Mathf.Min(i+24,vertices.Length);j++){var p=vertices[j];p.y=terrain.SampleHeight(p)+terrain.transform.position.y+.015f+(p.y-low);vertices[j]=p;}
                }
                mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                bed.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
        }
        static Mesh cropLeafMesh;
        static Mesh grainMesh;
        static Mesh GrainMesh()
        {
            if(grainMesh)return grainMesh;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            vertices.Add(new Vector3(0,-.12f,0));
            for(int ring=0;ring<3;ring++)for(int side=0;side<8;side++)
            {float a=side*Mathf.PI*.25f,r=ring==1?.045f:.025f;vertices.Add(new Vector3(Mathf.Cos(a)*r,-.08f+ring*.08f,Mathf.Sin(a)*r));}
            vertices.Add(new Vector3(0,.16f,0));
            for(int side=0;side<8;side++)
            {
                int next=(side+1)%8;triangles.AddRange(new[]{0,1+side,1+next,25,17+next,17+side});
                for(int ring=0;ring<2;ring++){int a=1+ring*8+side,b=1+ring*8+next;triangles.AddRange(new[]{a,a+8,b,b,a+8,b+8});}
            }
            grainMesh=new Mesh{name="Tapered grain head"};grainMesh.SetVertices(vertices);grainMesh.SetTriangles(triangles,0);grainMesh.RecalculateNormals();return grainMesh;
        }
        static void CropLeaf(Vector3 position,float yaw,float length,Transform parent)
        {
            if(!cropLeafMesh)
            {
                cropLeafMesh=new Mesh{name="Curved tapered grain leaf"};
                cropLeafMesh.vertices=new[]{Vector3.zero,new Vector3(-.065f,.18f,.14f),new Vector3(.065f,.18f,.14f),new Vector3(-.045f,.24f,.32f),new Vector3(.045f,.24f,.32f),new Vector3(0,.16f,.5f)};
                cropLeafMesh.triangles=new[]{0,1,2,1,3,2,2,3,4,3,5,4,2,1,0,2,3,1,4,3,2,4,5,3};cropLeafMesh.RecalculateNormals();
            }
            var go=new GameObject("Curved crop leaf",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent);
            go.transform.position=position;go.transform.rotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=Vector3.one*(length/.5f);
            go.GetComponent<MeshFilter>().sharedMesh=cropLeafMesh;go.GetComponent<MeshRenderer>().sharedMaterial=green;
        }
        static void CombineDecoration(Transform group)
        {
            var filters=group.GetComponentsInChildren<MeshFilter>().Where(f=>!f.GetComponent<Collider>()).ToArray();
            foreach(var batch in filters.GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial))
            {
                var mesh=new Mesh{name=group.name+" "+batch.Key.name};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(batch.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix}).ToArray());
                string meshPath=Folder+"/"+mesh.name+".asset";
                var saved=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if(saved)
                {
                    // Assign mesh channels explicitly so Unity refreshes GPU buffers too.
                    saved.Clear();saved.indexFormat=mesh.indexFormat;saved.vertices=mesh.vertices;
                    saved.normals=mesh.normals;saved.uv=mesh.uv;saved.subMeshCount=mesh.subMeshCount;
                    for(int i=0;i<mesh.subMeshCount;i++)saved.SetTriangles(mesh.GetTriangles(i),i);
                    saved.RecalculateBounds();saved.UploadMeshData(false);
                    UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;EditorUtility.SetDirty(mesh);
                }
                else AssetDatabase.CreateAsset(mesh,meshPath);
                var go=new GameObject("Combined "+batch.Key.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(group);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=batch.Key;go.isStatic=true;
                foreach(var f in batch)UnityEngine.Object.DestroyImmediate(f.gameObject);
            }
        }
        public static void RebuildFieldsOnCurrentTerrain()
        {
            if(Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter)throw new Exception("Chapter 1 Edit mode required.");
            root=GameObject.Find("Chapter 1 Sacred Valley").transform;terrain=Terrain.activeTerrain;rng=new System.Random(10827);
            wood=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Weathered timber.mat");
            straw=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Golden thatch.mat");
            soil=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Cultivated dark earth.mat");
            green=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Young crop leaves.mat");
            water=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Flowing turquoise river.mat");
            foreach(var group in root.Cast<Transform>().Where(t=>t.name.StartsWith("Farmland - cultivated crop terrace")).ToArray())UnityEngine.Object.DestroyImmediate(group.gameObject);
            Field(-40,-43,25,17);Field(-6,-45,18,12);
        }
        public static void RebuildVillageFencesOnCurrentTerrain()
        {
            root=GameObject.Find("Chapter 1 Sacred Valley").transform;terrain=Terrain.activeTerrain;
            wood=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Weathered timber.mat");
            var cattle=root.Find("Cows and care enclosure");
            var household=root.Find("Household yard and village boundaries");
            foreach(var group in new[]{cattle,household})
                foreach(var t in group.Cast<Transform>().Where(t=>t.name=="Split timber fence post"||t.name=="Fence rail"||t.name=="Cattle fence collision").ToArray())
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            // The old east edge extended down the river cliff. Keep the cattle yard on land.
            Enclosure(cattle,1,-30,14,15);
            Fence(household,new Vector2(-42,-18),new Vector2(-42,10));
            Fence(household,new Vector2(-42,10),new Vector2(-20,10),true);
            var trough=cattle.Find("Cattle feeding trough");
            if(trough)trough.position=P(13,-23,.4f);
        }
        static void Summit()
        {
            var g=Group("Mountain ascent - stone steps and sacred waypoints");
            for(int segment=2;segment<Route.Length;segment++)
            {
                Vector3 a=Route[segment-1],b=Route[segment];int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.65f);
                for(int i=0;i<n;i++)
                {
                    var p=Vector3.Lerp(a,b,(i+.5f)/n);p.y=Ground(p.x,p.z)+.08f;
                    var step=Shape("Mountain trail stone tread",PrimitiveType.Cube,p,new Vector3(3.7f,.18f,.72f),stone,g,true);step.transform.rotation=Quaternion.LookRotation(new Vector3(b.x-a.x,0,b.z-a.z));
                }
            }
            BuildSummitStairs(g);
            foreach(int i in new[]{3,5,7})
            {
                var p=Route[i]+new Vector3(-3.8f,0,0);p.y=Ground(p.x,p.z);
                Shape("Trail shrine pedestal",PrimitiveType.Cylinder,p+Vector3.up*.25f,new Vector3(1.4f,.25f,1.4f),stone,g,true);
                Shape("Trail sacred stone",PrimitiveType.Capsule,p+Vector3.up*1.1f,new Vector3(.5f,.65f,.5f),gold,g);
                Flag(g,p+new Vector3(1,0,0));
            }
            var summit=Group("Summit Havan Kund - sacred mountain ritual site");var center=new Vector3(90,63,96);
            var platform=Shape("Summit circular stone platform",PrimitiveType.Cylinder,center+Vector3.up*.02f,new Vector3(13,.02f,13),stone,summit);
            platform.AddComponent<MeshCollider>().sharedMesh=platform.GetComponent<MeshFilter>().sharedMesh;
            for(int i=0;i<3;i++)Shape("Summit altar foundation",PrimitiveType.Cube,center+Vector3.up*(.32f+i*.17f),new Vector3(5-i*.65f,.18f,5-i*.65f),stone,summit,true);
            var clay=Mat("Summit terracotta",new Color(.55f,.23f,.085f));
            foreach(int side in new[]{-1,1})
            {Shape("Summit kund rim",PrimitiveType.Cube,center+new Vector3(side*1.25f,1,0),new Vector3(.3f,.6f,2.8f),clay,summit,true);Shape("Summit kund rim",PrimitiveType.Cube,center+new Vector3(0,1,side*1.25f),new Vector3(2.8f,.6f,.3f),clay,summit,true);}
            var fire=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vefects/Free Fire VFX URP/Particles/VFX_Fire_01_Small_Simple.prefab"));fire.name="Summit sacred flame";fire.transform.SetParent(summit);fire.transform.position=center+Vector3.up*.8f;fire.transform.localScale=Vector3.one*2;
            var interaction=new GameObject("Summit tapasya interaction");interaction.transform.SetParent(summit);interaction.transform.position=center;interaction.AddComponent<Tapasya.Combat.HavanTapasya>();
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var p=center+new Vector3(Mathf.Cos(a)*8,0,Mathf.Sin(a)*8);if(p.z<91)continue;Shape("Summit boundary pillar",PrimitiveType.Cylinder,p+Vector3.up*.9f,new Vector3(.5f,.9f,.5f),stone,summit,true);}
            Flag(summit,center+new Vector3(-6,0,1));Flag(summit,center+new Vector3(6,0,1));
        }
        static void Flag(Transform group,Vector3 p)
        {Beam("Sacred flagpole",p,p+Vector3.up*5,.06f,wood,group);MeshObject("Saffron pennant "+group.childCount,new List<Vector3>{p+new Vector3(0,4.8f,0),p+new Vector3(0,3.5f,0),p+new Vector3(1.7f,4.1f,.3f)},new List<int>{0,1,2,2,1,0},new List<Vector2>{Vector2.zero,Vector2.up,Vector2.one},gold,group);}
        static void Cliffs()
        {
            var g=Group("Rocky escarpments and distant mountain silhouettes");
            for(int i=0;i<22;i++)
            {
                float a=i*Mathf.PI*2/22;float x=90+Mathf.Cos(a)*R(17,25),z=96+Mathf.Sin(a)*R(18,27);
                if(RouteDistance(x,z,out _)<7)continue;
                Nature("UNS_Rock_Cliff_0"+(i%5+1),P(x,z,-4),R(1.5f,2.5f),g);
            }
            for(int i=0;i<14;i++)
            {
                float z=45+i*7,x=RiverX(z)+13;
                if(RouteDistance(x,z,out _)>8)Nature("UNS_Rock_Cliff_0"+(i%5+1),P(x,z,-3),R(1.1f,1.9f),g);
            }
            for(int i=0;i<8;i++)
            {
                var p=new Vector3(-150+i*43,20,172+R(-10,10));var mountain=Nature("UNS_Mountain",p,1,g);
                var rs=mountain.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                mountain.transform.localScale*=90/Mathf.Max(b.size.x,b.size.y);mountain.transform.position+=Vector3.up*(15-b.min.y);
                foreach(var c in mountain.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
            }
        }
        static void Labels()
        {
            var labels=UnityEngine.Object.FindFirstObjectByType<ChapterLocationLabels>();Undo.RecordObject(labels,"Author eight chapter locations");
            labels.places=new[]{Place("Sage Jamadagni's Hermitage","HOME / MAIN RESIDENCE",-11,-7,12),Place("Renuka's Hut","HOUSEHOLD / VILLAGE LIFE",-29,-5,9),Place("Village Fire Altar","DAILY RITUALS / TAPASYA",0,0,8),Place("Cowshed","COWS / CARE",10,-23,12),Place("Farmlands","CROPS / SUSTENANCE",-25,-34,16),Place("Forest Region","EXPLORATION / RESOURCES",0,64,30),Place("Mountain Path","ASCENT TO THE SACRED SITE",65,45,29),Place("Summit Havan Kund","SACRED FIRE / MOUNTAIN TAPASYA",90,96,15)};
            var old=GameObject.Find("Chapter 1 Named Locations");if(old)old.SetActive(false);
            var g=Group("Eight chapter map locations");foreach(var place in labels.places){var marker=new GameObject(place.title);marker.transform.SetParent(g);marker.transform.position=place.center;marker.AddComponent<LevelMapMarker>().label=place.title;}
            EditorUtility.SetDirty(labels);
        }
        static ChapterLocationLabels.Place Place(string title,string detail,float x,float z,float radius)=>new ChapterLocationLabels.Place{title=title,detail=detail,center=P(x,z),radius=radius};
        static void Lighting()
        {
            var sun=RenderSettings.sun;if(sun){sun.transform.rotation=Quaternion.Euler(36,-38,0);sun.color=new Color(1,.88f,.68f);sun.intensity=1.35f;sun.shadowStrength=.85f;}
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0024f;RenderSettings.fogColor=new Color(.57f,.67f,.69f);
            RenderSettings.ambientLight=new Color(.43f,.49f,.52f);
            var camera=Camera.main;if(camera)camera.farClipPlane=650;
        }
        [MenuItem("Tools/Tapasya/Chapter 1/Refine Sacred Valley")]
        public static void Refine()
        {
            if(Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter)throw new Exception("Chapter 1 Edit mode required.");
            root=GameObject.Find("Chapter 1 Sacred Valley").transform;terrain=Terrain.activeTerrain;rng=new System.Random(10827);
            wood=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Weathered timber.mat");stone=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Warm mountain stone.mat");straw=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Golden thatch.mat");soil=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Cultivated dark earth.mat");green=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Young crop leaves.mat");gold=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Saffron cloth.mat");water=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Flowing turquoise river.mat");
            // Re-sculpt from the original terrain, rather than accumulating edits on repeated passes.
            const string originalTerrain=Folder+"/Original terrain before valley.asset";
            if(!File.Exists(originalTerrain)){File.Copy(Review+"/BeforeSacredValleyTerrain.asset",originalTerrain);AssetDatabase.ImportAsset(originalTerrain);}
            var backup=AssetDatabase.LoadAssetAtPath<TerrainData>(originalTerrain);
            if(!backup)throw new Exception("Original terrain backup could not be imported.");
            terrain.terrainData.SetHeights(0,0,backup.GetHeights(0,0,backup.heightmapResolution,backup.heightmapResolution));Sculpt();
            var heights=terrain.terrainData.GetHeights(0,0,terrain.terrainData.heightmapResolution,terrain.terrainData.heightmapResolution);int n=heights.GetLength(0);
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                float wx=-200+x*400f/(n-1),wz=-200+z*400f/(n-1);
                // A wide, level approach onto each bridge end prevents an abrupt riverbank lip.
                if(Mathf.Abs(wz-12)<4.5f)
                {
                    float side=Mathf.Abs(wx-RiverX(12));
                    if(side>8 && side<15){float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,15,side));heights[z,x]=Mathf.Lerp(heights[z,x],26.15f/110f,blend);}
                }
            }
            terrain.terrainData.SetHeights(0,0,heights);
            // The second terrace sits entirely on the west bank.
            var field=root.Find("Farmland - cultivated crop terrace -1");if(field)UnityEngine.Object.DestroyImmediate(field.gameObject);
            if(!root.Find("Farmland - cultivated crop terrace -6"))Field(-6,-45,18,12);
            var cowMat=Mat("Cattle URP coat",Color.white);cowMat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Animal pack deluxe/Textures/iron_age_cattle_col_unity.tga");
            foreach(var cow in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Ashram cow ")))
            {foreach(var r in cow.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>cowMat).ToArray();}
            // Fit cliffs to real world dimensions; the source packs have different import scales.
            var rockMat=Mat("Valley weathered granite",Color.white);rockMat.mainTexture=GroundTexture("Granite",new Color(.24f,.26f,.24f),new Color(.51f,.49f,.42f));rockMat.mainTextureScale=new Vector2(3,3);
            var cliffRoot=root.Find("Rocky escarpments and distant mountain silhouettes");
            foreach(Transform child in cliffRoot)
            {
                var rs=child.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
                bool mountain=child.name=="UNS_Mountain";float max=mountain?65:15;
                child.localScale*=max/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
                bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
                float ground=mountain?28:Ground(child.position.x,child.position.z)-4;
                child.position+=Vector3.up*(ground-bounds.min.y);
                foreach(var r in rs)r.sharedMaterials=r.sharedMaterials.Select(_=>rockMat).ToArray();
                // Terrain owns traversal collision; decorative outcrops cannot invisibly block the route.
                foreach(var c in child.GetComponentsInChildren<Collider>())c.enabled=false;
                if(!mountain && RouteDistance(child.position.x,child.position.z,out _)<10)child.gameObject.SetActive(false);
            }
            for(int layer=0;layer<3;layer++)
            {
                var l=terrain.terrainData.terrainLayers[layer];
                l.diffuseTexture=GroundTexture("Valley ground "+layer,layer==0?new Color(.28f,.18f,.085f):layer==1?new Color(.14f,.22f,.065f):new Color(.24f,.25f,.22f),layer==0?new Color(.49f,.36f,.18f):layer==1?new Color(.34f,.39f,.16f):new Color(.47f,.46f,.39f));
                l.tileSize=Vector2.one*10;EditorUtility.SetDirty(l);
            }
            // Clear vegetation whose canopy or old position cuts through new banks and stairs.
            ClearConstructionSpace();
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if(!t || !t.gameObject.activeInHierarchy || t.IsChildOf(root))continue;
                if(!(t.name.StartsWith("URP_Tree")||t.name.StartsWith("UNS_")||t.name=="Indian forest broadleaf"))continue;
                var p=t.position;
                if(Mathf.Abs(p.x-RiverX(p.z))<17 || (p.x>18&&RouteDistance(p.x,p.z,out _)<9)){t.gameObject.SetActive(false);continue;}
                if(p.x>-45&&p.x<30&&p.z>-50&&p.z<-18){t.gameObject.SetActive(false);continue;}
            }
            Lighting();terrain.Flush();EditorUtility.SetDirty(terrain.terrainData);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());Validate();Capture();
        }
        static Texture2D GroundTexture(string name,Color dark,Color light)
        {
            string path=Folder+"/"+name+".asset";var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!texture){texture=new Texture2D(256,256,TextureFormat.RGB24,true);texture.name=name;AssetDatabase.CreateAsset(texture,path);}
            var colors=new Color[256*256];
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
            {
                float u=x/256f,v=y/256f;
                // Blend opposite noise samples for a seamless, non-directional soil texture.
                float f=0,weight=0;
                for(int k=0;k<4;k++){float s=4*(1<<k),w=1f/(1<<k);float a=Mathf.Lerp(Mathf.PerlinNoise(u*s+13,v*s+7),Mathf.PerlinNoise((u-1)*s+13,v*s+7),u);float b=Mathf.Lerp(Mathf.PerlinNoise(u*s+13,(v-1)*s+7),Mathf.PerlinNoise((u-1)*s+13,(v-1)*s+7),u);f+=Mathf.Lerp(a,b,v)*w;weight+=w;}
                colors[y*256+x]=Color.Lerp(dark,light,Mathf.Clamp01((f/weight-.25f)*2));
            }
            texture.SetPixels(colors);texture.Apply();texture.wrapMode=TextureWrapMode.Repeat;texture.anisoLevel=8;EditorUtility.SetDirty(texture);return texture;
        }
        [MenuItem("Tools/Tapasya/Chapter 1/Replace Home Kund with Shiva Temple")]
        public static void BuildHomeTemple()
        {
            if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter)throw new Exception("Chapter 1 Edit mode required.");
            root=GameObject.Find("Chapter 1 Sacred Valley").transform;terrain=Terrain.activeTerrain;
            if(root.Find("Home Shiva Temple"))throw new Exception("Home temple already authored.");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,Review+"/BeforeHomeTemple.unity",true);
            var forest=GameObject.Find("Sacred Forest Arena").transform;
            foreach(Transform t in forest)
            {
                if(new Vector2(t.position.x,t.position.z).magnitude>5)continue;
                if(new[]{"Havan kund ash bed","Hand formed clay altar rim","Ritual firewood","Sacred havan flame","Fire glow","Tapasya interaction","Stacked samidha firewood","Kusha grass meditation mat","Plain earthen water vessel","Clay pot neck","Dark vessel opening"}.Contains(t.name))
                {Undo.RecordObject(t.gameObject,"Replace home fire altar with temple");t.gameObject.SetActive(false);}
            }
            var landscape=GameObject.Find("Chapter 1 Landscape").transform;
            foreach(Transform t in landscape)
                if(t.name=="Havan flower offering"||t.name=="Rice flour sacred circle"||t.name=="Earthen diya offering")t.gameObject.SetActive(false);
            var g=Group("Home Shiva Temple");Undo.RegisterCreatedObjectUndo(g.gameObject,"Build Shiva temple");
            var sandstone=Mat("Temple warm sandstone",new Color(.57f,.48f,.34f));var trim=Mat("Temple carved stone trim",new Color(.72f,.63f,.45f));var dark=Mat("Temple dark sanctum stone",new Color(.25f,.27f,.26f));
            Shape("Temple raised foundation",PrimitiveType.Cube,new Vector3(0,25.3f,1),new Vector3(7.6f,.6f,7),sandstone,g,true);
            Shape("Temple foundation moulding",PrimitiveType.Cube,new Vector3(0,25.63f,1),new Vector3(7.9f,.12f,7.3f),trim,g,true);
            for(int i=0;i<4;i++)Shape("Temple entrance step",PrimitiveType.Cube,new Vector3(0,25.07f+i*.16f,-4.1f+i*.45f),new Vector3(3.5f,.16f,.65f),sandstone,g,true);
            foreach(float x in new[]{-3f,3f})foreach(float z in new[]{-1.7f,3.7f})
            {
                Shape("Temple pillar base",PrimitiveType.Cube,new Vector3(x,25.85f,z),new Vector3(.9f,.35f,.9f),trim,g,true);
                Beam("Temple sandstone column",new Vector3(x,26,z),new Vector3(x,29.6f,z),.23f,sandstone,g,true);
                foreach(float y in new[]{26.1f,27.1f,29.4f})Shape("Carved pillar collar",PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(.65f,.14f,.65f),trim,g);
                Shape("Temple pillar capital",PrimitiveType.Cube,new Vector3(x,29.7f,z),new Vector3(1.1f,.35f,1.1f),trim,g);
            }
            Shape("Temple rear sanctum wall",PrimitiveType.Cube,new Vector3(0,27.5f,4),new Vector3(6.4f,3.8f,.35f),sandstone,g,true);
            Shape("Shiva sanctum dark backdrop",PrimitiveType.Cube,new Vector3(0,27.6f,3.79f),new Vector3(3.4f,3.4f,.08f),dark,g);
            Shape("Temple mandapa roof",PrimitiveType.Cube,new Vector3(0,30,1),new Vector3(8.2f,.45f,7.8f),sandstone,g,true);
            Shape("Temple roof carved cornice",PrimitiveType.Cube,new Vector3(0,30.29f,1),new Vector3(8.5f,.14f,8.1f),trim,g);
            for(int i=0;i<6;i++)Shape("Temple stepped shikhara",PrimitiveType.Cube,new Vector3(0,30.6f+i*.42f,2.1f),new Vector3(4.4f-i*.56f,.46f,4.1f-i*.51f),i%2==0?sandstone:trim,g);
            Shape("Temple kalash",PrimitiveType.Sphere,new Vector3(0,33.16f,2.1f),new Vector3(.65f,.8f,.65f),trim,g);
            Beam("Temple finial",new Vector3(0,33.4f,2.1f),new Vector3(0,34,2.1f),.055f,trim,g);
            var shrine=GameObject.Find("Lord Shiva Shrine");Undo.RecordObject(shrine.transform,"Move Shiva into temple");shrine.transform.SetParent(g,true);shrine.transform.position=new Vector3(0,25.72f,1.4f);
            // Small lamps and flowers replace the large open fire.
            var brass=Mat("Temple brass lamps",new Color(.65f,.38f,.07f));
            foreach(float x in new[]{-2f,2f})
            {Shape("Temple diya bowl",PrimitiveType.Sphere,new Vector3(x,25.83f,-.5f),new Vector3(.45f,.12f,.45f),brass,g);var light=new GameObject("Temple warm lamp glow").AddComponent<Light>();light.lightmapBakeType=LightmapBakeType.Baked;light.transform.SetParent(g);light.transform.position=new Vector3(x,26.1f,-.5f);light.color=new Color(1,.57f,.2f);light.range=3;light.intensity=.5f;light.shadows=LightShadows.None;}
            var labels=UnityEngine.Object.FindFirstObjectByType<ChapterLocationLabels>();var places=labels.places;places[2]=Place("Shiva Temple","HOME SHRINE / LORD SHIVA",0,1,9);labels.places=places;EditorUtility.SetDirty(labels);
            var marker=root.Find("Eight chapter map locations/Village Fire Altar");if(marker){marker.name="Shiva Temple";marker.GetComponent<LevelMapMarker>().label="Shiva Temple";marker.position=P(0,1);}
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);Shot("06-home-shiva-temple",new Vector3(11,31,-14),new Vector3(0,28,1));
            Debug.Log("HOME_SHIVA_TEMPLE_PASS: home kund disabled, existing Shiva statue placed inside stone mandapa, summit havan preserved.");
        }
        public static void Validate()
        {
            terrain=Terrain.activeTerrain;Physics.SyncTransforms();var labels=UnityEngine.Object.FindFirstObjectByType<ChapterLocationLabels>();
            if(labels.places.Length!=8)throw new Exception("Expected eight chapter places.");
            float maxSlope=0,maxStep=0;int gaps=0;var routePoints=new List<Vector3>();
            for(int s=1;s<Route.Length;s++)for(int i=0;i<80;i++)
            {
                var a=Vector3.Lerp(Route[s-1],Route[s],i/80f);var b=Vector3.Lerp(Route[s-1],Route[s],(i+1)/80f);
                float ay=Surface(a),by=Surface(b);float delta=Mathf.Abs(ay-by);float distance=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
                // Per-tread slope is vertical by design; sample the longer terrain slope separately beyond the bridge.
                if(s>1){float dy=Mathf.Abs(Ground(a.x,a.z)-Ground(b.x,b.z));maxSlope=Mathf.Max(maxSlope,Mathf.Atan2(dy,distance)*Mathf.Rad2Deg);}
                maxStep=Mathf.Max(maxStep,delta);routePoints.Add(new Vector3(a.x,ay,a.z));
                if(float.IsNaN(ay)||float.IsNaN(by))gaps++;
            }
            int missing=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            File.WriteAllText(Review+"/validation.txt","Eight locations: "+labels.places.Length+"\nMissing scene scripts: "+missing+"\nMaximum sampled mountain path terrain slope (bridge excluded): "+maxSlope.ToString("F1")+" degrees\nMaximum walking-surface step: "+maxStep.ToString("F2")+" m\nMissing walking-surface samples: "+gaps+"\nBridge uses collidable planks. Mountain route uses the continuous TerrainCollider; summit platform uses a MeshCollider.\nScene and terrain backups preserved in this folder.\n");
            if(missing>0)Debug.LogWarning("Scene contains missing scripts: "+missing);
            Debug.Log("VALLEY_ROUTE_CHECK: max terrain slope "+maxSlope+"; missing scripts "+missing);
        }
        [Serializable] public sealed class TraversalResult
        {
            public bool passed;
            public int frame,samples;
            public float maximumHorizontalError;
            public Vector3 finalPosition;
            public string failure;
            public bool homeTemple,homeKundDisabled,summitKund;
        }
        public static string VerifyTraversal()
        {
            if(!Application.isPlaying)throw new Exception("Enter Play Mode for capsule validation.");
            var source=UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.ShastraCombatController>().GetComponent<CharacterController>();
            var go=new GameObject("Temporary valley traversal capsule");var cc=go.AddComponent<CharacterController>();
            cc.height=source.height;cc.radius=source.radius;cc.center=source.center;cc.skinWidth=source.skinWidth;cc.slopeLimit=source.slopeLimit;cc.stepOffset=source.stepOffset;
            go.transform.position=new Vector3(18,26,12);Physics.SyncTransforms();
            var result=new TraversalResult{frame=Time.frameCount,homeTemple=GameObject.Find("Home Shiva Temple")!=null,homeKundDisabled=GameObject.Find("Havan kund ash bed")==null,summitKund=GameObject.Find("Summit Havan Kund - sacred mountain ritual site")!=null};
            try
            {
                for(int s=1;s<Route.Length;s++)
                {
                    int count=Mathf.CeilToInt(Vector3.Distance(Route[s-1],Route[s])/.08f);
                    for(int i=1;i<=count;i++)
                    {
                        var target=Vector3.Lerp(Route[s-1],Route[s],i/(float)count);
                        for(int k=0;k<2;k++)cc.Move(new Vector3(target.x-go.transform.position.x,-.03f,target.z-go.transform.position.z));
                        result.samples++;
                        // Arrival is the usable tapasya radius beside the altar. The central
                        // fire has an intentional solid boundary and is not a walking target.
                        if(s==Route.Length-1&&Vector3.Distance(go.transform.position,new Vector3(90,63,96))<=3.45f)break;
                        float error=new Vector2(go.transform.position.x-target.x,go.transform.position.z-target.z).magnitude;
                        result.maximumHorizontalError=Mathf.Max(result.maximumHorizontalError,error);
                        if(error>.8f){result.failure="Blocked on segment "+s+" at "+go.transform.position;break;}
                    }
                    if(result.failure!=null)break;
                }
                result.finalPosition=go.transform.position;
                result.passed=result.failure==null&&result.homeTemple&&result.homeKundDisabled&&result.summitKund&&Vector3.Distance(go.transform.position,new Vector3(90,63,96))<=3.5f;
                string json=JsonUtility.ToJson(result,true);File.WriteAllText(Review+"/playmode-traversal.json",json);return json;
            }
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        static float Surface(Vector3 p)
        {
            var hits=Physics.RaycastAll(new Vector3(p.x,150,p.z),Vector3.down,160,~0,QueryTriggerInteraction.Ignore);
            float y=float.NaN;
            foreach(var hit in hits)
            {
                string name=hit.collider.name;
                if(!(hit.collider is TerrainCollider)&&name!="Mountain walking surface"&&name!="Mountain trail stone tread"&&name!="Bridge deck plank"&&name!="Timber bridge - village to mountain trail"&&name!="Summit circular stone platform")continue;
                if(float.IsNaN(y)||hit.point.y>y)y=hit.point.y;
            }
            return y;
        }
        public static void Capture()
        {
            Directory.CreateDirectory(Review);foreach(var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))if(!ps.name.Contains("Rain"))ps.Simulate(2,true,true);
            Shot("01-valley-overview",new Vector3(130,112,-122),new Vector3(18,35,35));
            Shot("02-village",new Vector3(40,65,-65),new Vector3(-13,25,-12));
            Shot("03-river-bridge",new Vector3(48,35,-9),new Vector3(33,26,15));
            Shot("04-summit",new Vector3(113,76,73),new Vector3(90,64,97));
            Shot("05-waterfalls",new Vector3(9,46,58),new Vector3(34,32,96));
        }
        static void Shot(string name,Vector3 position,Vector3 target)
        {
            var go=new GameObject("Temporary valley review camera");var camera=go.AddComponent<Camera>();var rt=new RenderTexture(1440,900,24);var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{camera.transform.position=position;camera.transform.LookAt(target);camera.farClipPlane=700;camera.fieldOfView=52;UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();File.WriteAllBytes(Review+"/"+name+".png",texture.EncodeToPNG());}
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(go);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}



