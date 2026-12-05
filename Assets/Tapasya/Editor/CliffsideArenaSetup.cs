using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using Tapasya.Environment;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static class CliffsideArenaSetup
    {
        const string Folder = "Assets/Tapasya/Environment/Cliffside";
        static Transform root, geometry, dressing;
        static Material rock, rockDark, earth;
        public static readonly Vector3[] RouteOne = {
            new(15,22,-20),new(25,22,-16),new(30,27,-5),new(23,32,3),new(15,32,3)};
        public static readonly Vector3[] RouteTwo = {
            new(-16,32,0),new(-28,32,5),new(-31,37,16),new(-25,43,26),new(-14,43,24)};

        [MenuItem("Tools/Tapasya/Build Himalayan Cliffside Arena")]
        public static void Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene = SceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Chapter2AkhandTapasya.unity")) throw new InvalidOperationException("Open Chapter 2: Akhand Tapasya.");
            if (GameObject.Find("Himalayan cliffside arena")) throw new InvalidOperationException("Cliffside already built; edit its geometry rather than duplicating it.");
            Directory.CreateDirectory("Artifacts/CliffsideArena");
            EditorSceneManager.SaveScene(scene);
            File.Copy(scene.path,"Artifacts/CliffsideArena/before-cliffside.unity",true);
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var forest = GameObject.Find("Sacred Forest Arena").transform;
            root = new GameObject("Himalayan cliffside arena").transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Build mountainside terraces");
            geometry = new GameObject("Cliff faces and connected combat terraces").transform;
            geometry.SetParent(root,false);
            dressing = new GameObject("Mountain trees, meadow and wildlife").transform;
            dressing.SetParent(root,false);
            rock = Material("Weathered Himalayan rock",new Color(.74f,.74f,.65f));
            rockDark = Material("Himalayan rock strata",new Color(.57f,.60f,.50f));
            earth = Material("Mountain trail earth",new Color(.9f,.84f,.69f));
            var soil = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Tapasya/Materials/Forest/Clearing soil.asset");
            foreach(var m in new[]{rock,rockDark,earth}) {m.mainTexture=soil;EditorUtility.SetDirty(m);}

            Terrace("Lower combat terrace",new Vector3(0,22,-18),23,12,0);
            Terrace("Middle combat terrace",new Vector3(-2,32,2),25,12,1);
            Terrace("Upper sacred terrace",new Vector3(-5,43,22),22,13,2);
            Trail("Eastern switchback - lower to middle",RouteOne,5.5f);
            Trail("Western switchback - middle to shrine",RouteTwo,5.5f);
            Mountain();

            // Preserve the existing bespoke tree, shrine and working fire/interaction setup.
            var shrine = GameObject.Find("Shiva shrine - Himalayan summit");
            shrine.transform.SetParent(root,true); shrine.transform.position=new Vector3(-6,43.08f,23.5f);
            // The imported sculpture's visible front is its local -Z axis.
            shrine.transform.rotation=Quaternion.LookRotation(shrine.transform.position-new Vector3(0,shrine.transform.position.y,-18));
            var banyan = forest.Cast<Transform>().First(t=>t.name.StartsWith("Ancient Banyan"));
            banyan.SetParent(root,true); banyan.position=new Vector3(-10,42.95f,30);
            var ritual = new GameObject("Havan kund and tapasya beside Shiva").transform;
            ritual.SetParent(root,false);
            foreach(var t in forest.Cast<Transform>().ToArray())
            {
                bool sacred = t.name.Contains("altar rim")||t.name=="Havan kund ash bed"||t.name=="Ritual firewood"
                    ||t.name=="Sacred havan flame"||t.name=="Fire glow"||t.name=="Tapasya interaction"
                    ||t.name.StartsWith("Kusha grass")||t.name=="Plain earthen water vessel"||t.name=="Clay pot neck"
                    ||t.name=="Dark vessel opening"||t.name=="Stacked samidha firewood"||t.name=="Invisible havan boundary";
                if(sacred) {t.SetParent(ritual,true);t.position+=new Vector3(-1,18.05f,21);}
                else if(t.name=="Natural boundary collider"||t.name=="Secluded clearing terrain"||t.name=="Nature pack dressing"
                    ||t.name.StartsWith("Climbable cliff")) t.gameObject.SetActive(false);
            }
            var torches=forest.Cast<Transform>().Where(t=>t.name=="Primitive standing torch").ToArray();
            var torchPoints=new[]{new Vector3(-15,22,-17),new Vector3(16,22,-22),new Vector3(-17,32,4),new Vector3(15,32,5)};
            for(int i=0;i<torches.Length;i++) {torches[i].SetParent(dressing,true);torches[i].position=torchPoints[i%4];}
            var additions=forest.Find("Forest additions");
            if(additions)
            {
                var animals=additions.GetComponentsInChildren<Animator>(true).Where(a=>a.name.StartsWith("Deer")).ToArray();
                var preservedWeather=additions.GetComponentInChildren<ForestWeatherCycle>(true);
                if(preservedWeather)preservedWeather.transform.SetParent(root,true);
                var points=new[]{new Vector3(-13,22.1f,-20),new Vector3(-15,22.1f,-23),new Vector3(11,32.1f,6),new Vector3(7,43.1f,27)};
                for(int i=0;i<animals.Length;i++){animals[i].transform.SetParent(dressing,true);animals[i].transform.position=points[i%4];}
                additions.gameObject.SetActive(false);
            }
            Dress();
            GroundGameplay();

            BakeNavigation(root.gameObject);
            var rules=root.gameObject.AddComponent<CliffsideArenaRules>();
            rules.player=GameObject.Find("PlayerArmature").transform;
            rules.returnPoint=new Vector3(0,22.2f,-24);
            rules.returnBelowY=-15;
            var map=UnityEngine.Object.FindFirstObjectByType<Tapasya.UI.LevelMinimap>();
            if(map){map.worldCenter=new Vector2(0,4);map.worldSize=94;EditorUtility.SetDirty(map);}
            var weather=UnityEngine.Object.FindFirstObjectByType<ForestWeatherCycle>();
            if(weather){weather.sunnyFogDensity=.0023f;weather.Preview(ForestWeatherCycle.Phase.Sunny);EditorUtility.SetDirty(weather);}
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            LevelMinimapSetup.BakeCurrent();
            Selection.activeGameObject=root.gameObject;
            if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(0,34,7),Quaternion.Euler(26,-30,0),74);
            Debug.Log("CLIFFSIDE_ARENA: three combat terraces, two switchbacks, open drops, upper banyan/Shiva/havan, wildlife, baked navigation.");
        }
        [MenuItem("Tools/Tapasya/Rebake Cliffside Navigation")]
        public static void RebakeNavigation()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode first.");
            var arena=GameObject.Find("Himalayan cliffside arena");
            if(!arena)throw new InvalidOperationException("Open the cliffside arena.");
            BakeNavigation(arena);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(arena.scene);EditorSceneManager.SaveScene(arena.scene);
        }
        static void BakeNavigation(GameObject arena)
        {
            foreach(var old in arena.GetComponentsInChildren<NavMeshSurface>())
            {old.RemoveData();UnityEngine.Object.DestroyImmediate(old);}
            var surface=arena.AddComponent<NavMeshSurface>();
            surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize=true;surface.voxelSize=.09f;
            var sources=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(arena.transform,~0,NavMeshCollectGeometry.PhysicsColliders,0,
                new List<NavMeshBuildMarkup>(),sources);
            var settings=NavMesh.GetSettingsByID(0);settings.agentRadius=.45f;settings.agentHeight=1.8f;
            settings.agentClimb=.2f;settings.agentSlope=40;settings.overrideVoxelSize=true;settings.voxelSize=.09f;
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,
                new Bounds(new Vector3(0,25,30),new Vector3(145,150,180)),Vector3.zero,Quaternion.identity);
            if(!data)throw new Exception("Navigation bake failed.");
            AssetDatabase.CreateAsset(data,Folder+"/Cliffside navigation.asset");
            surface.navMeshData=data;surface.AddData();EditorUtility.SetDirty(surface);
        }
        static Material Material(string name,Color color)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.color=color;m.SetFloat("_Smoothness",0);
            AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");return m;
        }
        static GameObject MeshObject(string name,List<Vector3> vertices,List<Vector2> uv,List<int>[] triangles,Material[] materials)
        {
            var mesh=new Mesh {name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=triangles.Length;
            for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");
            var go=new GameObject(name);go.transform.SetParent(geometry,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;
            go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
        }
        static void Terrace(string name,Vector3 center,float rx,float rz,int seed)
        {
            const int count=80;
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=Enumerable.Range(0,3).Select(_=>new List<int>()).ToArray();
            // Shared concentric top rings form a broad, subtly worn fighting surface.
            for(int ring=0;ring<8;ring++)for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count,r=ring/7f;
                float edge=1+.045f*Mathf.Sin(a*5+seed)+.025f*Mathf.Cos(a*9+seed*2);
                float x=Mathf.Cos(a)*rx*r*edge,z=Mathf.Sin(a)*rz*r*edge;
                float h=ring==0?0:.10f*Mathf.Sin(x*.4f)*Mathf.Sin(z*.3f)*r;
                v.Add(center+new Vector3(x,h,z));uv.Add(new Vector2(x/(rx*2)+.5f,z/(rz*2)+.5f));
                if(ring<7){int n=ring*count+i,next=ring*count+(i+1)%count;tris[0].AddRange(new[]{n,next,n+count,next,next+count,n+count});}
            }
            // Solid, fractured cliff faces run into the mountain foot rather than floating.
            for(int ring=0;ring<4;ring++)for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count;
                float edge=1+.045f*Mathf.Sin(a*5+seed)+.025f*Mathf.Cos(a*9+seed*2);
                float widen=ring==0?1:1+ring*.08f+.025f*Mathf.Sin(a*7+ring);
                float y=ring==0?center.y+.10f*Mathf.Sin(Mathf.Cos(a)*rx*.4f)*Mathf.Sin(Mathf.Sin(a)*rz*.3f):ring==1?center.y-2.2f:ring==2?center.y-8:-28;
                v.Add(new Vector3(center.x+Mathf.Cos(a)*rx*edge*widen,y,center.z+Mathf.Sin(a)*rz*edge*widen));
                uv.Add(new Vector2(a*3,y*.09f));
                if(ring<3){int n=8*count+ring*count+i,next=8*count+ring*count+(i+1)%count;tris[1+ring%2].AddRange(new[]{n,next,n+count,next,next+count,n+count});}
            }
            var texture=new Texture2D(512,512,TextureFormat.RGB24,true);var pixels=new Color[512*512];
            for(int z=0;z<512;z++)for(int x=0;x<512;x++)
            {
                float u=x/511f-.5f,w=z/511f-.5f,r=Mathf.Sqrt(u*u+w*w)*2;
                float noise=Mathf.PerlinNoise(x*.032f+seed*8,z*.032f);
                float dirt=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,.96f,r+(noise-.5f)*.2f));
                var soil=Color.Lerp(new Color(.30f,.24f,.14f),new Color(.55f,.44f,.28f),noise);
                var grass=Color.Lerp(new Color(.18f,.25f,.085f),new Color(.35f,.41f,.17f),noise);
                pixels[z*512+x]=Color.Lerp(grass,soil,dirt);
            }
            texture.SetPixels(pixels);texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;texture.anisoLevel=8;
            AssetDatabase.CreateAsset(texture,Folder+"/"+name+" surface.asset");
            var top=Material(name+" earth and grass",Color.white);top.mainTexture=texture;EditorUtility.SetDirty(top);
            MeshObject(name,v,uv,tris,new[]{top,rock,rockDark});
        }
        static void Trail(string name,Vector3[] route,float width)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var top=new List<int>();var sides=new List<int>();
            var samples=new List<Vector3>();
            for(int segment=0;segment<route.Length-1;segment++)
            {int n=Mathf.CeilToInt(Vector3.Distance(route[segment],route[segment+1]));for(int i=0;i<n;i++)samples.Add(Vector3.Lerp(route[segment],route[segment+1],i/(float)n));}
            samples.Add(route.Last());
            for(int i=0;i<samples.Count;i++)
            {
                var delta=samples[Mathf.Min(samples.Count-1,i+1)]-samples[Mathf.Max(0,i-1)];delta.y=0;
                var right=Vector3.Cross(Vector3.up,delta.normalized)*width*.5f;
                foreach(var p in new[]{samples[i]-right,samples[i]+right}){v.Add(p+Vector3.up*.035f);uv.Add(new Vector2(i*.16f,v.Count%2));}
                if(i<samples.Count-1){int n=i*2;top.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});}
            }
            int offset=v.Count;
            for(int i=0;i<samples.Count;i++)foreach(int side in new[]{0,1}){var p=v[i*2+side];p.y=-28;v.Add(p);uv.Add(new Vector2(i*.16f,0));}
            for(int i=0;i<samples.Count-1;i++){int n=i*2;sides.AddRange(new[]{n,n+offset,n+2,n+2,n+offset,n+2+offset,n+1,n+3,n+1+offset,n+3,n+3+offset,n+1+offset});}
            MeshObject(name,v,uv,new[]{top,sides},new[]{earth,rockDark});
        }
        static float MountainHeight(float x,float z)
        {
            float mass=Mathf.Exp(-Mathf.Pow(x/58,4));
            return -28+(66+49*(1-Mathf.Exp(-(z-28)/24)))*mass+
                (Mathf.PerlinNoise(x*.07f+32,z*.065f)-.5f)*5*mass;
        }
        static void Mountain()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var a=new List<int>();var b=new List<int>();const int nx=87,nz=53;
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
            {
                float px=-65+x*1.5f,pz=28+z*1.5f;v.Add(new Vector3(px,MountainHeight(px,pz),pz));uv.Add(new Vector2(px*.05f,pz*.05f));
                if(x<nx-1&&z<nz-1){int i=z*nx+x;var t=z%5==0?b:a;t.AddRange(new[]{i,i+nx,i+1,i+1,i+nx,i+nx+1});}
            }
            MeshObject("Mountain spine behind the sacred banyan",v,uv,new[]{a,b},new[]{rockDark,rock});
        }
        static GameObject Prefab(string query)
        {
            var path=AssetDatabase.FindAssets(query+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p)==query);
            return path==null?null:AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        static void Plant(string name,Vector3 position,float scale,float angle)
        {
            var source=Prefab(name);if(!source)return;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(source);go.transform.SetParent(dressing,false);go.transform.position=position;
            go.transform.localRotation=Quaternion.Euler(0,angle,0);go.transform.localScale*=scale;
        }
        static void Dress()
        {
            // Trees gather against the mountain, leaving exposed fronts and clear switchbacks.
            for(int i=0;i<30;i++)
            {
                float x=-43+(i%10)*9+2*Mathf.Sin(i*2.4f),z=35+(i/10)*12;
                if(z<40&&x>-23&&x<9)continue;
                Plant(i%3==0?"UNS_Spruce_02":"URP_Tree_"+(i%3+1),new Vector3(x,MountainHeight(x,z)-.15f,z),i%3==0?1.6f:.9f,i*137);
            }
            var trees=new[]{new Vector3(-17,22,-18),new Vector3(14,22,-14),new Vector3(-17,32,8),new Vector3(13,32,9),new Vector3(10,43,29)};
            for(int i=0;i<trees.Length;i++)Plant("URP_Tree_"+(i%3+1),trees[i],.85f,i*79);
            var terraces=new[]{new Vector3(0,22,-18),new Vector3(-2,32,2),new Vector3(-5,43,22)};
            for(int level=0;level<3;level++)for(int i=0;i<34;i++)
            {
                float a=i*2.39996f,r=.76f+.12f*Mathf.Sin(i*4.7f);
                var p=terraces[level]+new Vector3(Mathf.Cos(a)*(level==1?25:22)*r,.05f,Mathf.Sin(a)*11*r);
                if(level==2&&p.z>27)continue;
                Plant(i%8==0?"UNS_Bush":"UNS_Grass",p,i%8==0?.6f:1.05f,i*137);
            }
            // Fractured boulders at the mountain/tree join ground the banyan roots in rock.
            for(int i=0;i<7;i++)
                Plant("UNS_Rock_Cliff_0"+(i%5+1),new Vector3(-21+i*6,39,31+Mathf.Sin(i)*1.5f),.8f,i*53);
        }
        static void GroundGameplay()
        {
            var player=GameObject.Find("PlayerArmature");player.transform.position=new Vector3(0,22.15f,-24);player.transform.rotation=Quaternion.identity;
            var waves=UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            var points=new[]{new Vector3(-8,22.2f,-19),new Vector3(8,22.2f,-17),new Vector3(-9,32.2f,1),new Vector3(7,32.2f,3),new Vector3(-11,43.2f,19),new Vector3(6,43.2f,20)};
            foreach(var wave in waves.waves)if(wave.positions!=null)for(int i=0;i<wave.positions.Length;i++)wave.positions[i]=points[i%points.Length];
            EditorUtility.SetDirty(waves);
            var props=GameObject.Find("Throwable props");if(props){int i=0;foreach(Transform t in props.transform){int tier=i%3;float y=tier==0?22:tier==1?32:43;float z=tier==0?-18:tier==1?2:21; t.position=new Vector3(i%2==0?-12:12,y+.08f,z+(i/3%3-1)*3);i++;}}
            var stones=GameObject.Find("Arena playable stones");if(stones)stones.SetActive(false);
            var markers=GameObject.Find("Enemy spawn markers (Editor Only)");if(markers){int i=0;foreach(Transform t in markers.transform)t.position=points[i++%points.Length];}
            var start=GameObject.Find("Starting point");if(start)start.transform.position=player.transform.position;
        }
    }
}

