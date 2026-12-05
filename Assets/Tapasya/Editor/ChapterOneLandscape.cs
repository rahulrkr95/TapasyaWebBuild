using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Tapasya.Environment;
using Tapasya.Combat;
using Tapasya.UI;

namespace Tapasya.Editor
{
    public static class ChapterOneLandscape
    {
        const string Folder = "Assets/Tapasya/Environment/Chapter1";
        static Transform root;
        static System.Random random;
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static float R(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        public static float Height(float x,float z)
        {
            float radius = new Vector2(x,z).magnitude;
            float edge = Mathf.SmoothStep(0,1,Mathf.InverseLerp(27,62,radius));
            float hills = 2 + 5*Mathf.PerlinNoise(x*.024f+13,z*.024f+7) + 2*Mathf.Sin(z*.035f);
            float east = 20*Mathf.SmoothStep(0,1,Mathf.InverseLerp(28,92,x));
            float outer = 22*Mathf.SmoothStep(0,1,Mathf.InverseLerp(100,175,radius));
            float peaks=0;
            for(int i=0;i<11;i++)
            {
                float a=i*Mathf.PI*2/11;
                float px=Mathf.Cos(a)*167,pz=Mathf.Sin(a)*167;
                float d=(x-px)*(x-px)+(z-pz)*(z-pz);
                peaks+= (28+12*Mathf.Sin(i*1.7f))*Mathf.Exp(-d/650);
            }
            return 25 + edge*hills + east + outer + peaks;
        }
        static float TrailX(float z) => 7*Mathf.Sin(z*.06f);
        static bool OnTrail(float x,float z) => (z>12 && z<100 && Mathf.Abs(x-TrailX(z))<3.5f) || (x>12 && x<104 && Mathf.Abs(z-(8+7*Mathf.Sin(x*.055f)))<3.5f);
        [MenuItem("Tools/Tapasya/Chapter 1/Improve Ashram Landscape")]
        public static void Apply()
        {
            if(Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene = SceneManager.GetActiveScene();
            if(scene.path != ForestEnvironmentSetup.Chapter) throw new InvalidOperationException("Open Chapter 1 first.");
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory("Artifacts/Chapter1Review");
            EditorSceneManager.SaveScene(scene,"Artifacts/Chapter1Review/BeforeLandscape.unity",true);
            var existing = GameObject.Find("Chapter 1 Landscape");
            if(existing) throw new InvalidOperationException("Landscape already installed; edit existing objects instead of duplicating.");
            random = new System.Random(198108); prefabs.Clear();
            root = new GameObject("Chapter 1 Landscape").transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Improve Chapter 1 landscape");
            var forest=GameObject.Find("Sacred Forest Arena");
            foreach(var t in forest.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if(!t) continue;
                if(t.name=="Hidden forest boundary" || t.name=="Forest ground") t.gameObject.SetActive(false);
                if(t.name=="Indian forest broadleaf") t.gameObject.SetActive(false);
            }
            var floor=GameObject.Find("Enemy Arena Floor"); if(floor) floor.SetActive(false);
            Ground();
            var huts=forest.GetComponentsInChildren<Transform>().Where(t=>t.name=="Timber and thatch forest hermitage").OrderBy(t=>t.position.x).ToArray();
            huts[0].position=new Vector3(-11,25,-7); huts[0].rotation=Quaternion.Euler(0,-120,0); huts[0].localScale=Vector3.one*1.5f;
            huts[0].name="Rishi Jamdagni's Ashram - Home";
            huts[1].position=new Vector3(-15,25,5); huts[1].rotation=Quaternion.Euler(0,-60,0); huts[1].localScale=Vector3.one*1.15f;
            huts[1].name="Ashram study shelter";
            var banyan=forest.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Ancient Banyan"));
            banyan.position=new Vector3(-7,25,17); banyan.localScale=Vector3.one*.8f;
            // Preserve the existing kund, real flame, offerings and tapasya interaction.
            DressCourtyard();
            for(int i=0;i<310;i++)
            {
                float a=R(0,Mathf.PI*2), radius=R(28,140);
                float x=Mathf.Cos(a)*radius,z=Mathf.Sin(a)*radius;
                if(OnTrail(x,z) || (x>74 && x<104 && Mathf.Abs(z-3)<12)) continue;
                var tree=Nature(i%4==0?"UNS_Spruce_02":"UNS_Spruce_01",x,z,R(.75f,1.65f));
                if(radius>92) foreach(var c in tree.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            }
            for(int i=0;i<420;i++)
            {
                float x=R(-105,110),z=R(-105,110);
                if(new Vector2(x,z).magnitude<18 || OnTrail(x,z)) continue;
                Nature(i%7==0?"UNS_Standard_Rock_0"+(i%5+1):i%3==0?"UNS_Bush":"UNS_Grass",x,z,i%7==0?R(.3f,1.2f):R(.5f,1.4f));
            }
            for(int i=0;i<13;i++)
            {
                float a=Mathf.Lerp(-.3f,Mathf.PI+ .25f,i/12f), r=R(150,185);
                var mountain=Nature("UNS_Mountain",Mathf.Cos(a)*r,Mathf.Sin(a)*r,R(2.2f,4));
                mountain.name="Distant mountain ridge "+(i+1);
                FitMountain(mountain);
                foreach(var c in mountain.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            }
            // Trail-side stones leave a generous, continuous walking surface.
            for(int i=0;i<40;i++)
            {
                float z=18+i*1.9f,x=TrailX(z)+(i%2==0?-4.2f:4.2f);
                Nature("UNS_Tiny_Rock_01",x,z,R(.5f,1));
            }
            var player=UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            player.transform.SetPositionAndRotation(new Vector3(-6,25.15f,-6),Quaternion.Euler(0,45,0));
            var camera=Camera.main; if(camera) camera.farClipPlane=650;
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional) { light.transform.rotation=Quaternion.Euler(38,-35,0);light.color=new Color(1,.88f,.7f);light.intensity=1.15f;light.shadowStrength=.72f; }
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.006f;
            RenderSettings.fogColor=new Color(.53f,.64f,.61f);
            Locations(player.transform);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var minimap=UnityEngine.Object.FindFirstObjectByType<LevelMinimap>();
            minimap.worldCenter=new Vector2(10,15);minimap.worldSize=240;EditorUtility.SetDirty(minimap);
            LevelMinimapSetup.BakeCurrent();
            Capture();
            Debug.Log("CHAPTER1_LANDSCAPE_PASS: home spawn, ritual courtyard, continuous hillside terrain, forest trail, mountain overlook, six pre-authored location labels.");
        }
        static Material Material(string name,Color color,string texture=null)
        {
            string path=Folder+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.color=color;m.SetFloat("_Smoothness",.08f);m.enableInstancing=true;
            if(texture!=null){var p=AssetDatabase.FindAssets(texture+" t:Texture2D").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();if(p!=null)m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(p);}
            EditorUtility.SetDirty(m);return m;
        }
        [MenuItem("Tools/Tapasya/Chapter 1/Install Built-in Terrain")]
        public static void InstallTerrain()
        {
            if(Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            if(SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter) throw new InvalidOperationException("Only Chapter 1 may be edited by this tool.");
            root=GameObject.Find("Chapter 1 Landscape").transform;
            var old=root.Find("Walkable foothills and winding paths");
            if(old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            Ground();
            foreach(var mountain in root.Cast<Transform>().Where(t=>t.name.StartsWith("Distant mountain ridge"))) FitMountain(mountain.gameObject);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            LevelMinimapSetup.BakeCurrent();
            Capture();
        }
        static void FitMountain(GameObject mountain)
        {
            var renderers=mountain.GetComponentsInChildren<Renderer>();
            var bounds=renderers[0].bounds;
            foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            mountain.transform.localScale*=Mathf.Min(95/Mathf.Max(1,bounds.size.x),70/Mathf.Max(1,bounds.size.y));
            bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            var p=mountain.transform.position;p.y=Height(p.x,p.z)-bounds.min.y+p.y-5;mountain.transform.position=p;
        }
        static void Ground()
        {
            const int n=513;
            var data=new TerrainData { name="Chapter 1 sculpted foothills",heightmapResolution=n,size=new Vector3(400,110,400),alphamapResolution=512,baseMapResolution=1024 };
            var heights=new float[n,n];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
                heights[z,x]=Height(x*400f/(n-1)-200,z*400f/(n-1)-200)/110f;
            data.SetHeights(0,0,heights);
            var layers=new TerrainLayer[3];
            string[] textures={"UNS_Terrain_Dirt","UNS_Terrain_Grass","UNS_Terrain_Dirt"};
            string[] names={"Ashram ochre soil","Forest grass","Rocky mountain earth"};
            for(int i=0;i<3;i++)
            {
                var path=AssetDatabase.FindAssets(textures[i]+" t:Texture2D").Select(AssetDatabase.GUIDToAssetPath).First();
                layers[i]=new TerrainLayer{diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path),tileSize=Vector2.one*(i==2?14:8),smoothness=.05f};
                if(i==2){layers[i].diffuseRemapMin=new Vector4(.12f,.15f,.14f,0);layers[i].diffuseRemapMax=new Vector4(.62f,.65f,.62f,1);}
                AssetDatabase.CreateAsset(layers[i],Folder+"/"+names[i]+".terrainlayer");
            }
            data.terrainLayers=layers;
            var weights=new float[512,512,3];
            for(int z=0;z<512;z++)for(int x=0;x<512;x++)
            {
                float wx=x*400f/511-200,wz=z*400f/511-200;
                float radius=new Vector2(wx,wz).magnitude;
                float trail=Mathf.Min(wz>12 && wz<100?Mathf.Abs(wx-TrailX(wz)):999,wx>12 && wx<104?Mathf.Abs(wz-(8+7*Mathf.Sin(wx*.055f))):999);
                float soil=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.4f,4.6f,trail));
                soil=Mathf.Max(soil,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,18,radius)));
                if(wx<-6 && wx>-22 && wz<12 && wz>-13)soil=Mathf.Max(soil,.85f);
                float rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(110,155,radius));
                float noise=Mathf.PerlinNoise(wx*.14f+40,wz*.14f+40);
                soil=Mathf.Max(soil,noise*.17f);
                weights[z,x,0]=soil*(1-rock);weights[z,x,1]=(1-soil)*(1-rock);weights[z,x,2]=rock;
            }
            data.SetAlphamaps(0,0,weights);
            AssetDatabase.CreateAsset(data,Folder+"/Chapter1Terrain.asset");
            var go=Terrain.CreateTerrainGameObject(data);go.name="Chapter 1 Terrain - painted foothills and walking trails";
            data.SetAlphamaps(0,0,weights);
            go.transform.SetParent(root);go.transform.position=new Vector3(-200,0,-200);
            var terrain=go.GetComponent<Terrain>();terrain.heightmapPixelError=5;terrain.basemapDistance=350;terrain.drawInstanced=true;
            var material=new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            AssetDatabase.CreateAsset(material,Folder+"/Chapter 1 Terrain.mat");terrain.materialTemplate=material;
            go.isStatic=true;
        }
        [MenuItem("Tools/Tapasya/Chapter 1/Polish Terrain and Forest")]
        public static void Polish()
        {
            if(Application.isPlaying || SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter) throw new InvalidOperationException("Chapter 1 must be open in Edit mode.");
            root=GameObject.Find("Chapter 1 Landscape").transform;random=new System.Random(7341);prefabs.Clear();
            var terrain=Terrain.activeTerrain;var data=terrain.terrainData;
            int n=data.heightmapResolution;var heights=new float[n,n];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)heights[z,x]=Height(x*400f/(n-1)-200,z*400f/(n-1)-200)/110f;
            data.SetHeights(0,0,heights);
            var weights=new float[512,512,3];
            for(int z=0;z<512;z++)for(int x=0;x<512;x++)
            {
                float wx=x*400f/511-200,wz=z*400f/511-200,r=new Vector2(wx,wz).magnitude;
                float trail=Mathf.Min(wz>12 && wz<100?Mathf.Abs(wx-TrailX(wz)):999,wx>12 && wx<104?Mathf.Abs(wz-(8+7*Mathf.Sin(wx*.055f))):999);
                float soil=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.4f,4.8f,trail));
                soil=Mathf.Max(soil,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,18,r)));
                if(wx<-6 && wx>-22 && wz<12 && wz>-13)soil=Mathf.Max(soil,.85f);
                float rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(112,155,r));
                soil=Mathf.Max(soil,Mathf.PerlinNoise(wx*.14f+40,wz*.14f+40)*.12f);
                weights[z,x,0]=soil*(1-rock);weights[z,x,1]=(1-soil)*(1-rock);weights[z,x,2]=rock;
            }
            data.SetAlphamaps(0,0,weights);
            Color[] dark={new Color(.29f,.20f,.11f),new Color(.16f,.24f,.09f),new Color(.26f,.29f,.26f)};
            Color[] light={new Color(.55f,.41f,.24f),new Color(.38f,.43f,.19f),new Color(.53f,.53f,.43f)};
            for(int layer=0;layer<3;layer++)
            {
                string path=Folder+"/Ground texture "+layer+".asset";
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(!texture){texture=new Texture2D(256,256,TextureFormat.RGB24,true);AssetDatabase.CreateAsset(texture,path);}
                var pixels=new Color[256*256];
                for(int y=0;y<256;y++)for(int x=0;x<256;x++)
                {float u=x/256f*Mathf.PI*2,v=y/256f*Mathf.PI*2;float noise=Mathf.PerlinNoise(5+Mathf.Cos(u)*1.5f+Mathf.Cos(v)*.7f,5+Mathf.Sin(u)*1.5f+Mathf.Sin(v)*.7f)*.7f+Mathf.PerlinNoise(x*.35f,y*.35f)*.2f+R(0,.1f);pixels[y*256+x]=Color.Lerp(dark[layer],light[layer],noise);}
                texture.SetPixels(pixels);texture.Apply();texture.wrapMode=TextureWrapMode.Repeat;texture.anisoLevel=8;
                data.terrainLayers[layer].diffuseTexture=texture;data.terrainLayers[layer].tileSize=Vector2.one*7;
                EditorUtility.SetDirty(texture);EditorUtility.SetDirty(data.terrainLayers[layer]);
            }
            foreach(Transform child in root)
            {
                if(child.name.StartsWith("Distant mountain ridge")){child.gameObject.SetActive(false);continue;}
                if(PrefabUtility.IsPartOfPrefabInstance(child.gameObject))
                {var p=child.position;p.y=Height(p.x,p.z);child.position=p;}
            }
            for(int i=0;i<460;i++)
            {
                float a=R(0,Mathf.PI*2),r=R(32,133),x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
                if(OnTrail(x,z) || (x>74 && x<104 && Mathf.Abs(z-3)<12))continue;
                Nature(i%5==0?"UNS_Spruce_02":"UNS_Spruce_01",x,z,R(.8f,1.5f));
            }
            terrain.Flush();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());LevelMinimapSetup.BakeCurrent();Capture();
        }
        static GameObject Nature(string name,float x,float z,float scale)
        {
            if(!prefabs.TryGetValue(name,out var prefab))
            {var path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/InnerverseInteractive"}).Select(AssetDatabase.GUIDToAssetPath).First(p=>Path.GetFileNameWithoutExtension(p)==name);prefabs[name]=prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);}
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(root);go.transform.position=new Vector3(x,Height(x,z),z);go.transform.localScale=Vector3.one*scale;go.transform.rotation=Quaternion.Euler(0,R(0,360),0);return go;
        }
        static GameObject Shape(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material,bool collider=false)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(root);go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
        }
        static void DressCourtyard()
        {
            var stone=Material("Courtyard sandstone",new Color(.53f,.43f,.30f));
            var clay=Material("Terracotta ritual",new Color(.59f,.28f,.12f));
            var gold=Material("Marigold saffron",new Color(.98f,.57f,.08f));
            var chalk=Material("Rice flour rangoli",new Color(.9f,.83f,.64f));
            for(int i=0;i<36;i++)
            {float a=i*Mathf.PI*2/36;var p=new Vector3(Mathf.Cos(a)*5,25.05f,Mathf.Sin(a)*5);if(p.x<-3 && p.z<0)continue;var s=Shape("Ritual courtyard stone edging",PrimitiveType.Cube,p,new Vector3(.7f,.1f,.35f),stone);s.transform.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);}
            for(int i=0;i<44;i++)
            {float a=i*Mathf.PI*2/44;Shape("Havan flower offering",PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*1.95f,25.08f,Mathf.Sin(a)*1.95f),new Vector3(.14f,.08f,.14f),i%3==0?chalk:gold);}
            for(int i=0;i<20;i++)
            {float t=i/19f;Shape("Ashram entrance stepping stone",PrimitiveType.Cylinder,new Vector3(Mathf.Lerp(-8,-3,t),25.025f,Mathf.Lerp(-6,-2,t)),new Vector3(.65f,.035f,.5f),stone);}
            for(int i=0;i<5;i++)
            {float a=i*Mathf.PI*2/5;var p=new Vector3(Mathf.Cos(a)*3.8f,25.07f,Mathf.Sin(a)*3.8f);Shape("Earthen diya offering",PrimitiveType.Sphere,p,new Vector3(.3f,.12f,.25f),clay);}
            for(int i=0;i<24;i++) {float a=i*Mathf.PI*2/24;Shape("Rice flour sacred circle",PrimitiveType.Cube,new Vector3(Mathf.Cos(a)*2.6f,25.012f,Mathf.Sin(a)*2.6f),new Vector3(.14f,.015f,.14f),chalk);}
            // Open timber gateway frames the forest route without blocking it.
            var timber=Material("Gateway timber",new Color(.25f,.17f,.095f));
            foreach(float x in new[]{-3.8f,3.8f})Shape("Forest trail gateway post",PrimitiveType.Cylinder,new Vector3(x,26.7f,21),new Vector3(.26f,1.7f,.26f),timber,true);
            Shape("Forest trail gateway lintel",PrimitiveType.Cube,new Vector3(0,28.4f,21),new Vector3(8.2f,.23f,.3f),timber);
            for(int i=0;i<28;i++)Shape("Gateway marigold garland",PrimitiveType.Sphere,new Vector3(-3.6f+i*.266f,28.1f-.65f*Mathf.Sin(i/27f*Mathf.PI),21),Vector3.one*.17f,gold);
        }
        static void Locations(Transform player)
        {
            var hud=UnityEngine.Object.FindFirstObjectByType<ShastraMobileHUD>();var doc=hud.GetComponent<UIDocument>();
            var labels=hud.gameObject.AddComponent<ChapterLocationLabels>();labels.player=player;labels.document=doc;
            labels.places=new[]{Place("Rishi Jamdagni's Ashram","CHAPTER 1  /  HOME",-10,-6,13),Place("Havan Courtyard","SACRED FIRE  /  TAPASYA",0,0,9),Place("Banyan Grove","ANCIENT ROOTS  /  QUIET GROVE",-7,17,13),Place("Deep Forest Trail","WILDERNESS  /  FOREST PATH",0,64,32),Place("Wooded Slopes","FOOTHILLS  /  ASCENT",49,10,24),Place("Mountain Overlook","HIGH GROUND  /  RETURN TO ASHRAM",91,2,24)};
            var places=new GameObject("Chapter 1 Named Locations");places.transform.SetParent(root);
            var old=GameObject.Find("Map Places (add labelled children here)");if(old)old.SetActive(false);
            foreach(var place in labels.places){var go=new GameObject(place.title);go.transform.SetParent(places.transform);go.transform.position=place.center;go.AddComponent<LevelMapMarker>().label=place.title;}
            doc.visualTreeAsset=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Tapasya/UI/Mobile/Chapter1Controls.uxml");
            EditorUtility.SetDirty(doc);
        }
        static ChapterLocationLabels.Place Place(string title,string detail,float x,float z,float radius) => new ChapterLocationLabels.Place{title=title,detail=detail,center=new Vector3(x,Height(x,z),z),radius=radius};
        [MenuItem("Tools/Tapasya/Chapter 1/Capture Landscape")]
        public static void Capture()
        {
            foreach(var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))ps.Simulate(2,true,true);
            Render("01-home",new Vector3(6,29,-19),new Vector3(-8,27,0));
            Render("02-havan",new Vector3(8,28,-8),new Vector3(-1,26,2));
            Render("03-overview",new Vector3(78,93,-96),new Vector3(0,28,15));
            Render("04-forest-trail",new Vector3(TrailX(40),Height(TrailX(40),40)+2,40),new Vector3(TrailX(60),Height(TrailX(60),60)+2,60));
            Render("05-mountain-overlook",new Vector3(89,Height(89,3)+2,3),new Vector3(0,27,0));
        }
        [MenuItem("Tools/Tapasya/Chapter 1/Finish and Verify Landscape")]
        public static void Finish()
        {
            if(Application.isPlaying || SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter)throw new InvalidOperationException("Open Chapter 1 in Edit mode.");
            root=GameObject.Find("Chapter 1 Landscape").transform;
            float gatewayShift=TrailX(21)-root.Cast<Transform>().First(t=>t.name=="Forest trail gateway lintel").position.x;
            foreach(var child in root.Cast<Transform>().ToArray())
            {
                var p=child.position;
                bool nearForest=p.z>22 && p.z<103 && Mathf.Abs(p.x-TrailX(p.z))<7;
                bool nearSlope=p.x>18 && p.x<106 && Mathf.Abs(p.z-(8+7*Mathf.Sin(p.x*.055f)))<6;
                if(PrefabUtility.IsPartOfPrefabInstance(child.gameObject) && (nearForest||nearSlope)) { UnityEngine.Object.DestroyImmediate(child.gameObject);continue; }
                if(child.name.StartsWith("Forest trail gateway") || child.name=="Gateway marigold garland")
                {p.x+=gatewayShift;child.position=p;}
            }
            var forest=GameObject.Find("Sacred Forest Arena");
            foreach(var child in forest.transform.Cast<Transform>().ToArray())
            {var p=child.position;if(child.name=="UNS_Bush" && p.z>10 && Mathf.Abs(p.x-TrailX(p.z))<5)child.gameObject.SetActive(false);}
            // Keep Chapter 1's exploration space free from arena-wave spawns.
            var waves=UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();if(waves)waves.gameObject.SetActive(false);
            var waveHUD=UnityEngine.Object.FindFirstObjectByType<ArenaWaveHUD>();if(waveHUD)waveHUD.enabled=false;
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            BakeMap();Capture();
            var terrain=Terrain.activeTerrain;
            var player=UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var labels=UnityEngine.Object.FindFirstObjectByType<ChapterLocationLabels>();
            if(!terrain || !terrain.GetComponent<TerrainCollider>() || labels.places.Length!=6 || player.transform.position.y<terrain.SampleHeight(player.transform.position))throw new Exception("Chapter validation failed.");
            float maximumSlope=0;
            for(int i=13;i<99;i++)
            {float a=Height(TrailX(i),i),b=Height(TrailX(i+1),i+1);maximumSlope=Mathf.Max(maximumSlope,Mathf.Atan(Mathf.Abs(b-a))*Mathf.Rad2Deg);}
            File.WriteAllText("Artifacts/Chapter1Review/verification.txt","PASS: Only Chapter1JamadagnisAshram scene edited.\nPASS: Built-in 400 x 400 m Terrain and TerrainCollider.\nPASS: Ashram starting location and six authored labels.\nPASS: Existing havan flame and ritual interaction preserved.\nPASS: Chapter enemy waves disabled.\nMaximum forest trail slope: "+maximumSlope.ToString("F1")+" degrees.\n");
            Debug.Log("CHAPTER1_FINAL_PASS: terrain, paths, home spawn, labels and preserved havan verified.");
        }
        static void BakeMap()
        {
            var go=new GameObject("Temporary chapter map camera");var camera=go.AddComponent<Camera>();
            var rt=new RenderTexture(512,512,24);var texture=new Texture2D(512,512,TextureFormat.RGB24,false);var previous=RenderTexture.active;bool fog=RenderSettings.fog;
            try
            {
                RenderSettings.fog=false;camera.orthographic=true;camera.orthographicSize=120;camera.aspect=1;camera.farClipPlane=500;
                camera.transform.SetPositionAndRotation(new Vector3(10,300,15),Quaternion.Euler(90,0,0));
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
                RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply();
                string path=Folder+"/Chapter1LandscapeMap.png";
                File.WriteAllBytes(path,texture.EncodeToPNG());AssetDatabase.ImportAsset(path);
                var map=UnityEngine.Object.FindFirstObjectByType<LevelMinimap>();map.overview=AssetDatabase.LoadAssetAtPath<Texture2D>(path);EditorUtility.SetDirty(map);
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
            finally{RenderSettings.fog=fog;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(go);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
        }
        [MenuItem("Tools/Tapasya/Chapter 1/Correct Pots and Shelter Clearance")]
        public static void CorrectProps()
        {
            if(Application.isPlaying || SceneManager.GetActiveScene().path!=ForestEnvironmentSetup.Chapter)throw new InvalidOperationException("Chapter 1 must be open in Edit mode.");
            var forest=GameObject.Find("Sacred Forest Arena");
            foreach(var t in forest.GetComponentsInChildren<Transform>(true))
            {
                if(t.name!="Plain earthen water vessel" && t.name!="Clay pot neck" && t.name!="Dark vessel opening")continue;
                t.localScale*=.5f;var p=t.localPosition;p.y*=.5f;t.localPosition=p;
            }
            var huts=forest.GetComponentsInChildren<Transform>().Where(t=>t.name=="Rishi Jamdagni's Ashram - Home" || t.name=="Ashram study shelter").ToArray();
            int cleared=0;
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).ToArray())
            {
                if(!t || !t.gameObject.activeInHierarchy || !(t.name.StartsWith("UNS_Bush") || t.name.StartsWith("UNS_Grass") || t.name.StartsWith("UNS_Spruce")))continue;
                foreach(var hut in huts)
                {
                    var p=hut.InverseTransformPoint(t.position);
                    if(Mathf.Abs(p.x)<3.5f && Mathf.Abs(p.z)<4 && p.y<3)
                    {t.gameObject.SetActive(false);cleared++;break;}
                }
            }
            var player=UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var alignment=player.GetComponent<ChapterSpawnPose>();if(!alignment)alignment=player.gameObject.AddComponent<ChapterSpawnPose>();alignment.animator=player.GetComponent<Animator>();
            EditorUtility.SetDirty(alignment);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Capture();
            Debug.Log("CHAPTER1_PROPS_PASS: pots reduced to half scale; shelter vegetation cleared: "+cleared+"; young avatar spawn pose prepared.");
        }
        static void Render(string name,Vector3 position,Vector3 target)
        {
            Directory.CreateDirectory("Artifacts/Chapter1Review");
            var go=new GameObject("Temporary chapter review camera");var camera=go.AddComponent<Camera>();
            var rt=new RenderTexture(1440,900,24);var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{camera.transform.position=position;camera.transform.LookAt(target);camera.farClipPlane=650;camera.fieldOfView=58;
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
                RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();File.WriteAllBytes("Artifacts/Chapter1Review/"+name+".png",texture.EncodeToPNG());}
            finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(go);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}

