using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static partial class ForestArenaSetup
    {
        static Transform root;
        static Material earth, bark, leaf, stone, ash, clay, straw, rope, pathSoil;
        static System.Random random;
        static float R(float a, float b) => a + (float)random.NextDouble() * (b-a);
        [MenuItem("Tools/Tapasya/Build Sacred Forest Arena")]
        public static void Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MeleeEnemySetup.ScenePath) throw new InvalidOperationException("Open the melee arena first.");
            random = new System.Random(108);
            foreach (string name in new[] { "Temple Courtyard", "Sacred Forest Arena" })
            { var old = GameObject.Find(name); if (old) Undo.DestroyObjectImmediate(old); }
            root = new GameObject("Sacred Forest Arena").transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Build sacred forest");
            root.position = new Vector3(0,25,0);
            earth = Mat("Forest soil", new Color(.24f,.17f,.09f));
            bark = Mat("Banyan ridged bark",new Color(.24f,.19f,.12f));
            leaf = Mat("Banyan canopy",new Color(.12f,.25f,.065f));
            stone = Mat("Ritual rough stone",new Color(.28f,.26f,.20f));
            ash = Mat("Sacred ash",new Color(.08f,.065f,.045f));
            clay = Mat("Hand worked red clay",new Color(.44f,.20f,.095f));
            straw = Mat("Dry grass thatch",new Color(.43f,.35f,.16f));
            rope = Mat("Plant fibre lashings",new Color(.40f,.29f,.14f));
            pathSoil = Mat("Trodden ochre earth",new Color(.32f,.23f,.12f));
            var floor = GameObject.Find("Enemy Arena Floor");
            if (floor) { Undo.RecordObject(floor.GetComponent<Renderer>(),"Forest floor"); floor.GetComponent<Renderer>().sharedMaterial=earth; }
            Shape("Forest ground",PrimitiveType.Cube,new Vector3(0,-.22f,0),new Vector3(150,.35f,150),earth,true);
            // Retain the arena's original combat footprint; scenery is layered beyond it.
            for(int i=0;i<150;i++)
            {
                float angle=R(0,Mathf.PI*2), radius=R(19,68);
                var p=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                Broadleaf(p,R(.8f,1.6f));
                if(i<60) Nature("UNS_Bush",p*.85f,R(.7f,1.8f));
            }
            for(int i=0;i<160;i++)
            {
                var p=new Vector3(R(-40,40),0,R(-40,40));
                if(Mathf.Abs(p.x)<11 && Mathf.Abs(p.z)<12) continue;
                Nature(i%5==0?"UNS_Standard_Rock_01":"UNS_Grass",p,R(.6f,1.4f));
            }
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI*2/40; var p=new Vector3(Mathf.Cos(a)*16,0,Mathf.Sin(a)*16);
                if(i%4==0) Nature("UNS_Standard_Rock_01",p,R(.25f,.45f));
                if(i%3!=0) Nature("UNS_Bush",p,R(1.2f,1.9f));
                Shape("Hidden forest boundary",PrimitiveType.Cube,p+Vector3.up*1.5f,new Vector3(3,3,2),stone,true).GetComponent<Renderer>().enabled=false;
            }
            Banyan();
            Kund(Vector3.zero,true);
            Hermitage(new Vector3(-18,0,7),35);
            Hermitage(new Vector3(19,0,10),-45);
            RitualDetails();
            var waves=UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            if(waves){Undo.RecordObject(waves,"Time for tapasya between waves");waves.initialDelay=5;waves.waveDelay=5;EditorUtility.SetDirty(waves);}
            foreach(var p in new[]{new Vector3(-9,0,-9),new Vector3(9,0,-9),new Vector3(-9,0,9),new Vector3(9,0,9)}) Torch(p);
            foreach(var player in UnityEngine.Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None))
            {
                Configure(player);
                Undo.RecordObject(player.transform,"Forest entry spawn");
                player.transform.position=root.position+new Vector3(0,.1f,-10);
                player.transform.rotation=Quaternion.identity;
            }
            var prefab=PrefabUtility.LoadPrefabContents("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            try { Configure(prefab.GetComponent<ShastraCombatController>()); PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Tapasya/Prefabs/ShastraPlayer.prefab"); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional) { Undo.RecordObject(light,"Forest light"); light.lightmapBakeType=LightmapBakeType.Baked; light.color=new Color(1,.86f,.62f); light.intensity=1.1f; light.transform.rotation=Quaternion.Euler(62,-25,0); }
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.36f,.38f,.27f);
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.024f; RenderSettings.fogColor=new Color(.27f,.32f,.22f);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            ArenaPlayerCameraSetup.Apply();
            Selection.activeGameObject=root.gameObject;
            if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(root.position+new Vector3(0,4,0),Quaternion.Euler(26,25,0),32);
            Debug.Log("FOREST_ARENA_PASS: Vedic-inspired broadleaf forest, banyan, central clay havan kund, four timber torches and thatched hermitage shelters.");
        }
        static void Broadleaf(Vector3 position,float size)
        {
            var tree=new GameObject("Indian forest broadleaf").transform;
            tree.SetParent(root,false);tree.localPosition=position;tree.localScale=Vector3.one*size;
            var previous=root;root=tree;
            float height=R(7,11);
            Limb("Natural timber trunk",Vector3.zero,new Vector3(.3f,height,0),R(.24f,.4f),bark,true);
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5+R(-.3f,.3f);
                var crown=new Vector3(Mathf.Cos(a)*R(1.5f,3),height+R(-1,1),Mathf.Sin(a)*R(1.5f,3));
                Limb("Broadleaf bough",new Vector3(0,height*.6f,0),crown,.15f,bark,false);
                Nature("UNS_Bush",crown,R(2.2f,3.2f));
            }
            Nature("UNS_Bush",Vector3.up*(height+1),R(2.6f,3.8f));
            root=previous;
        }
        static void Hermitage(Vector3 position,float angle)
        {
            var hut=new GameObject("Timber and thatch forest hermitage").transform;
            hut.SetParent(root,false);hut.localPosition=position;hut.localRotation=Quaternion.Euler(0,angle,0);
            var previous=root;root=hut;
            Shape("Packed clay shelter floor",PrimitiveType.Cube,new Vector3(0,.08f,0),new Vector3(4.4f,.16f,4.8f),clay,true);
            foreach(float x in new[]{-1.9f,1.9f})foreach(float z in new[]{-2.1f,2.1f})
                Limb("Rough timber support",new Vector3(x,0,z),new Vector3(x,2.3f,z),.12f,bark,true);
            foreach(float x in new[]{-1.9f,1.9f})for(int i=0;i<15;i++)
            {
                float z=-2.1f+i*.3f;
                Limb("Woven reed wall upright",new Vector3(x,.15f,z),new Vector3(x,1.9f,z),.045f,straw,false);
            }
            for(int i=0;i<7;i++)
            {
                float y=.3f+i*.24f;
                Limb("Reed wall weaving",new Vector3(-1.9f,y,-2.1f),new Vector3(-1.9f,y,2.1f),.035f,rope,false);
                Limb("Reed wall weaving",new Vector3(1.9f,y,-2.1f),new Vector3(1.9f,y,2.1f),.035f,rope,false);
                Limb("Reed rear wall",new Vector3(-1.9f,y,2.1f),new Vector3(1.9f,y,2.1f),.055f,straw,false);
            }
            foreach(int side in new[]{-1,1})
            {
                var roof=Shape("Grass thatch roof",PrimitiveType.Cube,new Vector3(side*1.2f,2.65f,0),new Vector3(2.9f,.18f,5.3f),straw,false);
                roof.transform.localRotation=Quaternion.Euler(0,0,-side*29);
                for(int i=0;i<36;i++)
                {float z=-2.6f+i*.15f;Limb("Uneven bundled grass thatch",new Vector3(0,3.35f,z),new Vector3(side*2.5f,1.95f+R(-.1f,.1f),z),R(.035f,.065f),straw,false);}
            }
            Limb("Timber roof ridge",new Vector3(0,3.4f,-2.6f),new Vector3(0,3.4f,2.6f),.09f,bark,false);
            Pot(new Vector3(-1,0,-2.7f),.7f);Pot(new Vector3(-1.7f,0,-2.5f),.45f);
            root=previous;
        }
        static void Pot(Vector3 p,float size)
        {
            Shape("Plain earthen water vessel",PrimitiveType.Sphere,p+Vector3.up*size*.45f,new Vector3(size,size*.9f,size),clay,false);
            Shape("Clay pot neck",PrimitiveType.Cylinder,p+Vector3.up*size*.89f,new Vector3(size*.45f,size*.12f,size*.45f),clay,false);
            Shape("Dark vessel opening",PrimitiveType.Cylinder,p+Vector3.up*size*1.02f,new Vector3(size*.34f,.005f,size*.34f),ash,false);
        }
        static void RitualDetails()
        {
            var matCenter=new Vector3(-2.6f,.035f,-.3f);
            for(int i=0;i<25;i++)Limb("Kusha grass meditation mat",matCenter+new Vector3(i*.045f-.55f,0,-.6f),matCenter+new Vector3(i*.045f-.55f,0,.6f),.025f,straw,false);
            Pot(new Vector3(2.1f,0,-.4f),.55f);Pot(new Vector3(2.7f,0,-.1f),.36f);
            for(int i=0;i<7;i++)
                Limb("Stacked samidha firewood",new Vector3(2.2f+i*.09f,.08f,-1.5f),new Vector3(2.1f+i*.09f,.12f,-.65f),.045f,bark,false);
        }
        static void Configure(ShastraCombatController c)
        {
            if(!c)return;
            var lights=c.weaponStyle?c.weaponStyle.lightCombo:c.lightCombo;
            var heavy=c.weaponStyle?c.weaponStyle.heavy:c.heavy;
            if(lights==null || lights.Length<3)throw new InvalidOperationException("Expected three light moves.");
            c.forwardLight=Variant("Advancing light",lights[0],1.1f,.95f);
            c.backwardLight=Variant("Retreating light",lights[1],.85f,1.2f);
            c.leftLight=Variant("Left sweeping light",lights[1],1,.95f);
            c.rightLight=Variant("Right sweeping light",lights[2],1,.95f);
            c.forwardHeavy=Variant("Advancing heavy",heavy,1.2f,.9f);
            c.backwardHeavy=Variant("Guarded heavy",heavy,.9f,1.15f);
            c.leftHeavy=Variant("Left heavy sweep",lights[2],1.8f,.75f);
            c.rightHeavy=Variant("Right heavy sweep",lights[1],1.8f,.75f);
            EditorUtility.SetDirty(c); PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
        static CombatMove Variant(string name,CombatMove original,float damage,float speed)
        {
            string path="Assets/Tapasya/Combat/Moves/"+name+".asset";
            var move=AssetDatabase.LoadAssetAtPath<CombatMove>(path);
            if(!move){move=UnityEngine.Object.Instantiate(original);AssetDatabase.CreateAsset(move,path);}
            move.name=name;move.damage=original.damage*damage;move.playbackSpeed=original.playbackSpeed*speed;
            EditorUtility.SetDirty(move);return move;
        }
        static void Banyan() { SculptedBanyan(); }
        static void Torch(Vector3 p)
        {
            var holder=new GameObject("Primitive standing torch").transform;
            holder.SetParent(root,false); holder.localPosition=p;
            var previous=root; root=holder;
            Shape("Rough stone torch foot",PrimitiveType.Cylinder,new Vector3(0,.13f,0),new Vector3(.65f,.13f,.65f),stone,true);
            Limb("Timber torch post",new Vector3(0,.2f,0),new Vector3(0,1.8f,0),.13f,bark,true);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Limb("Bound firewood crown",v*.11f+Vector3.up*1.45f,v*.22f+Vector3.up*2.05f,.055f,bark,false);
            }
            Shape("Plant fibre torch binding",PrimitiveType.Cylinder,new Vector3(0,1.6f,0),new Vector3(.38f,.07f,.38f),rope,false);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vefects/Free Fire VFX URP/Particles/VFX_Fire_01_Small_Simple.prefab");
            if(!asset)throw new InvalidOperationException("Fire VFX missing.");
            var fire=(GameObject)PrefabUtility.InstantiatePrefab(asset);
            fire.name="Torch flame";fire.transform.SetParent(root,false);fire.transform.localPosition=Vector3.up*1.9f;fire.transform.localScale=Vector3.one*.65f;
            var glow=new GameObject("Torch glow").AddComponent<Light>();glow.lightmapBakeType=LightmapBakeType.Baked;glow.transform.SetParent(root,false);glow.transform.localPosition=Vector3.up*2.2f;glow.color=new Color(1,.35f,.06f);glow.range=5;glow.intensity=1.5f;
            root=previous;
        }
        static void Kund(Vector3 p,bool central)
        {
            float size=central?2.4f:.9f;
            Shape(central?"Havan kund ash bed":"Fire holder ash",PrimitiveType.Cube,p+Vector3.up*.15f,new Vector3(size,.3f,size),ash,false);
            for(int tier=0;tier<3;tier++) for(int side=0;side<4;side++)
            {
                float s=size+.3f-tier*.12f;
                var offset=side<2?new Vector3((side==0?-1:1)*s/2,.16f+tier*.15f,0):new Vector3(0,.16f+tier*.15f,(side==2?-1:1)*s/2);
                Shape("Hand formed clay altar rim",PrimitiveType.Cube,p+offset,side<2?new Vector3(.22f,.15f,s):new Vector3(s,.15f,.22f),clay,true);
            }
            for(int i=0;i<5;i++)
            {float a=i*1.3f;Limb("Ritual firewood",p+new Vector3(-size*.3f,.35f,Mathf.Sin(a)*size*.2f),p+new Vector3(size*.3f,.4f,Mathf.Cos(a)*size*.2f),.08f,bark,false);}
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(central ? "Assets/Vefects/Free Fire VFX URP/Particles/VFX_Fire_01_Medium_Smoke.prefab" : "Assets/Vefects/Free Fire VFX URP/Particles/VFX_Fire_01_Small_Simple.prefab");
            if(!asset)throw new InvalidOperationException("Fire VFX missing.");
            var fire=(GameObject)PrefabUtility.InstantiatePrefab(asset);fire.name=central?"Sacred havan flame":"Primitive holder flame";fire.transform.SetParent(root,false);fire.transform.localPosition=p+Vector3.up*.4f;fire.transform.localScale=Vector3.one*(central?1.2f:.55f);
            if (central)
            {
                foreach (var particles in fire.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (particles.name == "Flames" || particles.name == "Flames Secondary")
                    {
                        var main = particles.main;
                        main.startColor = new Color(1f, .62f, .42f);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(particles);
                    }
                    if (particles.name == "Lights")
                    {
                        particles.gameObject.SetActive(false);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(particles.gameObject);
                    }
                }
            }
            var glow=new GameObject("Fire glow").AddComponent<Light>();glow.lightmapBakeType=LightmapBakeType.Baked;glow.transform.SetParent(root,false);glow.transform.localPosition=p+Vector3.up;glow.color=new Color(1,.35f,.06f);glow.range=central?7:4;glow.intensity=central?3:1.2f;
            if(central){var shrine=new GameObject("Tapasya interaction");shrine.transform.SetParent(root,false);shrine.transform.localPosition=p;shrine.AddComponent<HavanTapasya>();}
        }
        static void Nature(string name,Vector3 p,float scale)
        {
            var path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/InnerverseInteractive"}).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(x=>System.IO.Path.GetFileNameWithoutExtension(x)==name);
            if(path==null)throw new InvalidOperationException("Nature prefab missing: "+name);
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localRotation=Quaternion.Euler(0,R(0,360),0);g.transform.localScale*=scale;
        }
        static void Limb(string name,Vector3 a,Vector3 b,float radius,Material material,bool solid)
        {var g=Shape(name,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius*2,Vector3.Distance(a,b)*.5f,radius*2),material,solid);g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);}
        static GameObject Shape(string name,PrimitiveType type,Vector3 p,Vector3 scale,Material material,bool solid)
        {var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
        static Material Mat(string name,Color color)
        {const string folder="Assets/Tapasya/Materials/Forest";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Tapasya/Materials","Forest");var path=folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Smoothness",.1f);EditorUtility.SetDirty(m);return m;}
    }
}


