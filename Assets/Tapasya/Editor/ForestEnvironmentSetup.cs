using System;
using System.Linq;
using Tapasya.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static class ForestEnvironmentSetup
    {
        public const string Chapter = "Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity";
        const string Arena = "Assets/Tapasya/Scenes/ForestArena.unity";
        static Transform root;
        static System.Random random;
        static float R(float a,float b) => a+(float)random.NextDouble()*(b-a);
        [MenuItem("Tools/Tapasya/Separate Childhood and Forest Arena")]
        public static void Apply()
        {
            if(Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=Arena) scene=EditorSceneManager.OpenScene(Arena);
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Chapter))
            {
                if(!EditorSceneManager.SaveScene(scene,Chapter,true)) throw new Exception("Could not preserve ashram.");
                AssetDatabase.Refresh();
            }
            root=GameObject.Find("Sacred Forest Arena")?.transform;
            if(!root) throw new Exception("Expected current ashram environment.");
            random=new System.Random(108);
            foreach(var t in root.GetComponentsInChildren<Transform>(true).ToArray())
                if(t && (t.name.StartsWith("Ancient Banyan") || t.name=="Timber and thatch forest hermitage" || t.name=="Forest additions"))
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            var additions=new GameObject("Forest additions").transform;additions.SetParent(root,false);
            root=additions;
            for(int i=0;i<100;i++)
            {
                float a=R(0,Mathf.PI*2),r=R(20,64);
                Nature(i%2==0?"UNS_Spruce_01":"UNS_Spruce_02",new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r),R(.85f,1.6f));
            }
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI*2/24+R(-.09f,.09f),r=R(18,24);
                Nature("UNS_Standard_Rock_0"+(i%5+1),new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r),R(1.4f,2.6f));
            }
            // A few glades between the tree groups allow wildlife to remain visible.
            Animal("Deer_001",new Vector3(-18,0,-6),1);
            Animal("Deer_001",new Vector3(-20,0,-9),.8f);
            Animal("Deer_001",new Vector3(19,0,4),1);
            Animal("Deer_001",new Vector3(22,0,7),.75f);
            PrepareWildlifeGlades();
            Weather();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var chapter=EditorSceneManager.OpenScene(Chapter);
            var oldAnimals=GameObject.Find("Ashram animals");
            if(!oldAnimals)
            {
                root=new GameObject("Ashram animals").transform;root.position=new Vector3(0,25,0);
                Animal("Deer_001",new Vector3(-22,0,-4),1);
                Animal("Deer_001",new Vector3(-24,0,-7),.8f);
                Animal("Chicken_001",new Vector3(-16,0,4),.9f);
                Animal("Chicken_001",new Vector3(-17,0,3),.8f);
                Animal("Dog_001",new Vector3(19,0,6),.9f);
                EditorSceneManager.MarkSceneDirty(chapter);EditorSceneManager.SaveScene(chapter);
            }
            var scenes=EditorBuildSettings.scenes.Where(s=>s.path!=Chapter).ToList();
            scenes.Add(new EditorBuildSettingsScene(Chapter,true));EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(Arena);
            Debug.Log("FOREST_ENVIRONMENT_PASS: ashram preserved, forest arena, four deer, weather cycle, story registered; no tigers.");
        }
        static void Nature(string name,Vector3 p,float size)
        {
            var path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/InnerverseInteractive"}).Select(AssetDatabase.GUIDToAssetPath).First(x=>System.IO.Path.GetFileNameWithoutExtension(x)==name);
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localRotation=Quaternion.Euler(0,R(0,360),0);g.transform.localScale*=size;
        }
        public static void PrepareWildlifeGlades()
        {
            var forest=GameObject.Find("Sacred Forest Arena").transform;
            var additions=forest.Find("Forest additions");
            var deer=additions.GetComponentsInChildren<Animator>().Where(a=>a.name=="Deer_001").ToArray();
            foreach(var parent in new[]{forest,additions})
            foreach(var t in parent.Cast<Transform>().ToArray())
            {
                bool tree=t.name=="Indian forest broadleaf"||t.name.StartsWith("UNS_Spruce");
                if(!tree&&!t.name.StartsWith("UNS_"))continue;
                bool blocked=deer.Any(a=>Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(a.transform.position.x,a.transform.position.z))<3);
                if(!tree&&!blocked)
                    blocked=t.GetComponentsInChildren<Renderer>().Any(r=>deer.Any(a=>{var b=r.bounds;b.Expand(3);return b.Contains(a.transform.position+Vector3.up);}));
                if(blocked)UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
        }
        static void Animal(string name,Vector3 p,float scale)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/"+name+".prefab");
            if(!prefab) throw new Exception("Missing animal "+name);
            var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab);g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale*=scale;
            // Decorative animals must not receive player input or obstruct combat.
            foreach(var c in g.GetComponentsInChildren<MonoBehaviour>(true)) c.enabled=false;
            foreach(var c in g.GetComponentsInChildren<Collider>(true)) c.enabled=false;
            foreach(var b in g.GetComponentsInChildren<Rigidbody>(true)) {b.isKinematic=true;b.useGravity=false;}
            var animator=g.GetComponentInChildren<Animator>();
            if(animator)animator.applyRootMotion=false;
            // Keep idle/grazing animation in place rather than sliding a walk pose.
        }
        static void Weather()
        {
            var g=new GameObject("Forest weather • Sunny Rainy Night Rainy");g.transform.SetParent(root,false);
            var cycle=g.AddComponent<ForestWeatherCycle>();
            cycle.sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);
            var fill=new GameObject("Combat visibility fill").AddComponent<Light>();fill.transform.SetParent(g.transform,false);fill.type=LightType.Directional;fill.shadows=LightShadows.None;fill.color=new Color(.55f,.68f,1);fill.transform.rotation=Quaternion.Euler(65,145,0);cycle.sun.lightmapBakeType=LightmapBakeType.Baked;fill.lightmapBakeType=LightmapBakeType.Baked;cycle.combatFill=fill;
            const string skyPath="Assets/Tapasya/Materials/Forest/Arena Sky.mat";
            var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(!sky){sky=new Material(Shader.Find("Skybox/Procedural"));AssetDatabase.CreateAsset(sky,skyPath);}
            cycle.sky=sky;RenderSettings.skybox=sky;RenderSettings.sun=cycle.sun;
            var rain=new GameObject("Rain curtain").AddComponent<ParticleSystem>();rain.transform.SetParent(g.transform,false);rain.transform.localPosition=Vector3.up*18;
            var main=rain.main;main.loop=true;main.prewarm=true;main.startLifetime=1.1f;main.startSpeed=0;main.startSize=.025f;main.maxParticles=2600;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startColor=new Color(.65f,.8f,.94f,.36f);
            var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(46,1,46);
            var velocity=rain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=-1.5f;velocity.y=-21;velocity.z=.5f;
            var emission=rain.emission;emission.rateOverTime=0;
            var renderer=rain.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=3;renderer.velocityScale=.008f;
            const string rainPath="Assets/Tapasya/Materials/Forest/Rain.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(rainPath);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",5);mat.SetFloat("_DstBlend",10);mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;AssetDatabase.CreateAsset(mat,rainPath);}
            renderer.sharedMaterial=mat;cycle.rain=rain;
            cycle.rainAudio=Audio(g,"Rain ambience");cycle.nightAudio=Audio(g,"Night insects");cycle.forestAudio=Audio(g,"Forest breeze");
            var clips=Resources.LoadAll<AudioClip>("Audio/Ambience");
            if(clips.Length>0)cycle.forestAudio.clip=clips[0];
            cycle.Preview(ForestWeatherCycle.Phase.Sunny);
        }
        static AudioSource Audio(GameObject parent,string name)
        {var a=new GameObject(name).AddComponent<AudioSource>();a.transform.SetParent(parent.transform,false);a.loop=true;a.playOnAwake=true;a.volume=0;a.spatialBlend=0;return a;}
    }
}
