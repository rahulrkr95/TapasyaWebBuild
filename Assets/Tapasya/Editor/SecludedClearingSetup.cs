using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static partial class ForestArenaSetup
    {
        // Raised clearing: level interior, with the surrounding forest twelve metres below it.
        public static float ClearingHeight(float x, float z)
        {
            float r = new Vector2(x,z).magnitude;
            return -12f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(23,39,r));
        }

        [MenuItem("Tools/Tapasya/Build Secluded Circular Clearing")]
        public static void BuildClearing()
        {
            if(Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=MeleeEnemySetup.ScenePath) throw new InvalidOperationException("Open the arena scene first.");
            root=GameObject.Find("Sacred Forest Arena").transform;
            Undo.RegisterFullObjectHierarchyUndo(root.gameObject,"Reshape secluded clearing");
            random=new System.Random(108);
            earth=Mat("Secluded clearing earth",new Color(.43f,.32f,.19f));
            var dirtPath=AssetDatabase.FindAssets("UNS_Terrain_Dirt t:Texture2D").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            if(dirtPath!=null){earth.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dirtPath);earth.color=new Color(.72f,.61f,.43f);EditorUtility.SetDirty(earth);}
            bark=Mat("Banyan ridged bark",new Color(.24f,.19f,.12f));
            leaf=Mat("Banyan canopy",new Color(.12f,.25f,.065f));
            stone=Mat("Ritual rough stone",new Color(.28f,.26f,.20f));
            foreach(var t in root.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if(!t || t==root) continue;
                if(t.name=="Forest ground" || t.name=="Indian forest broadleaf" || t.name.StartsWith("UNS_")
                    || t.name=="Hidden forest boundary" || t.name.StartsWith("Ancient Banyan")
                    || t.name=="Secluded clearing terrain" || t.name=="Natural boundary collider")
                    Undo.DestroyObjectImmediate(t.gameObject);
            }
            var floor=GameObject.Find("Enemy Arena Floor");
            if(floor){Undo.RecordObject(floor,"Replace square floor");floor.SetActive(false);}
            BuildClearingGround();
            for(int i=0;i<100;i++)
            {
                float a=R(0,Mathf.PI*2),r=R(5,21);
                var p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                if(p.z<-8 && Mathf.Abs(p.x)<2)continue;
                p.y=ClearingHeight(p.x,p.z)+.01f;
                Nature(i%3==0?"UNS_Standard_Rock_01":"UNS_Grass",p,i%3==0?R(.035f,.13f):R(.2f,.48f));
            }
            // Overlapping boulders form an irregular circular perimeter; shrubs hide their joins.
            for(int i=0;i<64;i++)
            {
                float a=i*Mathf.PI*2/64, r=23+Mathf.Sin(a*5)*1.1f+R(-.6f,.6f);
                bool entry=Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,270))<7;
                var p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                p.y=ClearingHeight(p.x,p.z)-.45f;
                if(!entry) Nature("UNS_Standard_Rock_0"+(i%5+1),p,R(1.8f,2.8f));
                if(!entry) Nature("UNS_Bush",p+new Vector3(R(-1,1),.2f,R(-1,1)),R(1.3f,2.1f));
                // Continuous hidden collision follows the visual boulder/earth bank.
                var block=Shape("Natural boundary collider",PrimitiveType.Cube,
                    new Vector3(p.x,p.y+2,p.z),new Vector3(3.2f,5,3.2f),stone,true);
                block.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
                block.GetComponent<Renderer>().enabled=false;
            }
            for(int i=0;i<90;i++)
            {
                float a=i*2.39996f,r=i<42?R(25,32):R(32,55);
                var p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                p.y=ClearingHeight(p.x,p.z);
                Nature(i%4==0?"UNS_Spruce_02":"UNS_Spruce_01",p,R(.95f,1.25f));
            }
            for(int i=0;i<160;i++)
            {
                float a=R(0,Mathf.PI*2),r=R(18.5f,30);
                var p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                if(p.z<-19 && Mathf.Abs(p.x)<2.2f)continue;
                p.y=ClearingHeight(p.x,p.z);
                Nature(i%5==0?"UNS_Tiny_Rock_01":"UNS_Grass",p,R(.5f,1.2f));
            }
            Banyan();
            var banyan=root.Cast<Transform>().First(t=>t.name.StartsWith("Ancient Banyan"));
            banyan.localPosition=new Vector3(7,ClearingHeight(7,10),10);
            banyan.localScale=Vector3.one*1.25f;
            foreach(var t in root.Cast<Transform>().Where(t=>t.name=="Primitive standing torch"))
            {var p=t.localPosition;p.y=ClearingHeight(p.x,p.z);t.localPosition=p;}
            foreach(var a in root.GetComponentsInChildren<Animator>(true).Where(a=>a.name=="Deer_001"))
            {float angle=R(.2f,2.8f),r=R(29,33);var p=new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);p.y=ClearingHeight(p.x,p.z);a.transform.position=root.position+p;}
            foreach(var player in UnityEngine.Object.FindObjectsByType<Tapasya.Combat.ShastraCombatController>(FindObjectsSortMode.None))
            {Undo.RecordObject(player.transform,"Clearing entry");player.transform.position=root.position+new Vector3(0,ClearingHeight(0,-15)+.15f,-15);}
            var waves=UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.EnemyWaveController>();
            if(waves){Undo.RecordObject(waves,"Ground enemy spawns");foreach(var wave in waves.waves??Array.Empty<Tapasya.Combat.EnemyWaveController.Wave>())
                if(wave?.positions!=null)for(int i=0;i<wave.positions.Length;i++){var p=wave.positions[i];p.y=root.position.y+ClearingHeight(p.x,p.z)+.12f;wave.positions[i]=p;}EditorUtility.SetDirty(waves);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(root.position+Vector3.up*3,Quaternion.Euler(34,0,0),39);
            DressWithNaturePack();
            Debug.Log("SECLUDED_CLEARING_PASS: raised level clearing, central kund, ancient banyan and nature-pack forest enclosure.");
        }

        static void BuildClearingGround()
        {
            const string soilPath="Assets/Tapasya/Materials/Forest/Clearing soil.asset";
            var soil=AssetDatabase.LoadAssetAtPath<Texture2D>(soilPath);
            if(!soil){soil=new Texture2D(256,256,TextureFormat.RGB24,true);AssetDatabase.CreateAsset(soil,soilPath);}
            var pixels=new Color[256*256];
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
            {
                float noise=Mathf.PerlinNoise(x*.035f,y*.035f)*.55f+Mathf.PerlinNoise(x*.21f,y*.21f)*.3f+(float)random.NextDouble()*.15f;
                pixels[y*256+x]=Color.Lerp(new Color(.25f,.19f,.11f),new Color(.64f,.51f,.32f),noise);
            }
            soil.SetPixels(pixels);soil.Apply();soil.wrapMode=TextureWrapMode.Mirror;soil.anisoLevel=8;EditorUtility.SetDirty(soil);
            earth.mainTexture=soil;earth.color=Color.white;EditorUtility.SetDirty(earth);
            const int n=151;const float step=1;
            var vertices=new Vector3[n*n];var uv=new Vector2[n*n];var triangles=new int[(n-1)*(n-1)*6];
            int k=0;
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                int i=z*n+x;float px=(x-(n-1)*.5f)*step,pz=(z-(n-1)*.5f)*step;
                vertices[i]=new Vector3(px,ClearingHeight(px,pz),pz);uv[i]=new Vector2(px*.15f,pz*.15f);
                if(x<n-1&&z<n-1){triangles[k++]=i;triangles[k++]=i+n;triangles[k++]=i+1;triangles[k++]=i+1;triangles[k++]=i+n;triangles[k++]=i+n+1;}
            }
            const string path="Assets/Tapasya/Materials/Forest/Clearing terrain.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
            mesh.name="Clearing terrain";mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var g=new GameObject("Secluded clearing terrain");g.transform.SetParent(root,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=earth;g.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
}
