using System;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static class TempleCourtyardSetup
    {
        const string Folder = "Assets/Tapasya/Materials/Temple";
        static Transform root;
        static Material stone, dark, gold, cloth, glow;

        [MenuItem("Tools/Tapasya/Build Temple Courtyard")]
        public static void Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MeleeEnemySetup.ScenePath) throw new InvalidOperationException("Open the melee arena first.");
            var old = GameObject.Find("Temple Courtyard");
            if (old) Undo.DestroyObjectImmediate(old);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Tapasya/Materials", "Temple");
            stone = Mat("Warm sandstone", new Color(.57f,.43f,.29f));
            dark = Mat("Carved basalt", new Color(.19f,.23f,.24f));
            gold = Mat("Aged brass", new Color(.65f,.40f,.12f), .55f);
            cloth = Mat("Saffron banners", new Color(.76f,.20f,.055f));
            glow = Mat("Lamp embers", new Color(1,.47f,.08f));
            glow.EnableKeyword("_EMISSION"); glow.SetColor("_EmissionColor", new Color(2.6f,.8f,.12f)); EditorUtility.SetDirty(glow);
            root = new GameObject("Temple Courtyard").transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Build temple courtyard");
            root.position = new Vector3(0,25,0);
            var floor = GameObject.Find("Enemy Arena Floor");
            Undo.RecordObject(floor.GetComponent<Renderer>(),"Style arena floor");
            floor.GetComponent<Renderer>().sharedMaterial = dark;
            // A single collision surface avoids seams catching CharacterControllers.
            for (int x=-6;x<=6;x++) for(int z=-6;z<=6;z++)
                Box("Sandstone paving",new Vector3(x*2, .025f,z*2),new Vector3(1.96f,.05f,1.96f), ((x+z)%4==0)?dark:stone,false);
            for(int side=-1;side<=1;side+=2)
            {
                Box("West/east boundary",new Vector3(side*13.6f,1,0),new Vector3(.65f,2,28),stone,true);
                Box("North/south boundary left",new Vector3(-8,1,side*13.6f),new Vector3(12,2,.65f),stone,true);
                Box("North/south boundary right",new Vector3(8,1,side*13.6f),new Vector3(12,2,.65f),stone,true);
                Box("Sealed entrance",new Vector3(0,1.6f,side*13.65f),new Vector3(4,3.2f,.4f),dark,true);
                for(int x=-1;x<=1;x+=2)
                {
                    Pillar(new Vector3(x*2.8f,0,side*13.5f),4.8f);
                }
                Box("Gate lintel",new Vector3(0,4.65f,side*13.5f),new Vector3(7, .65f,1.3f),stone,false);
                Box("Gate brass frieze",new Vector3(0,4.62f,side*12.82f),new Vector3(5.8f,.16f,.08f),gold,false);
                foreach(float z in new[]{-10f,-5f,0f,5f,10f})
                {
                    Pillar(new Vector3(side*12.6f,0,z),3.8f);
                    if(z==-5 || z==5)
                    {
                        Box("Banner crossbar",new Vector3(side*11.9f,3.25f,z),new Vector3(1.5f,.10f,.10f),gold,false);
                        Box("Saffron hanging banner",new Vector3(side*11.9f,2.45f,z),new Vector3(1.05f,1.55f,.065f),cloth,false);
                        Box("Banner gold hem",new Vector3(side*11.9f,1.72f,z-.04f),new Vector3(1.05f,.10f,.025f),gold,false);
                    }
                }
                for(int x=-1;x<=1;x+=2) Lamp(new Vector3(x*4.2f,0,side*11.8f));
            }
            // Shrine is scenery beyond the north wall, inaccessible to combatants.
            for(int i=0;i<3;i++) Box("Shrine stepped plinth",new Vector3(0,.2f+i*.4f,18),new Vector3(9-i, .4f,7-i),stone,false);
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Pillar(new Vector3(x*2.7f,1.2f,18+z*1.8f),4.5f);
            Box("Sanctum",new Vector3(0,2.8f,19),new Vector3(3.2f,3.2f,2.5f),dark,false);
            Box("Sanctum doorway",new Vector3(0,2.4f,17.72f),new Vector3(1.5f,2.4f,.1f),gold,false);
            for(int i=0;i<5;i++) Box("Shrine tiered crown",new Vector3(0,5.8f+i*.55f,18),new Vector3(7-i*1.2f,.55f,5.5f-i*.9f),stone,false);
            Box("Shrine finial",new Vector3(0,8.8f,18),new Vector3(.3f,1,.3f),gold,false);
            // Cardinal entries make reinforcement locations readable, safely inside the walls.
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            var entries = new[]{new Vector3(-9, .1f,0),new Vector3(9,.1f,0),new Vector3(0,.1f,10),new Vector3(0,.1f,-10)};
            Undo.RecordObject(waves,"Align courtyard spawns");
            for(int w=0;w<waves.waves.Length;w++) for(int i=0;i<waves.waves[w].positions.Length;i++)
            {
                var p=entries[(w+i)%4]; p += ((i/4)%2==0 ? Vector3.left:Vector3.right)*.8f;
                waves.waves[w].positions[i]=root.position+p;
                waves.waves[w].rotations[i]=Quaternion.LookRotation(new Vector3(-p.x,0,-p.z));
            }
            EditorUtility.SetDirty(waves);
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional) { Undo.RecordObject(light,"Courtyard sunlight"); light.color=new Color(1,.88f,.71f); light.intensity=1.6f; light.transform.rotation=Quaternion.Euler(48,-35,0); }
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.43f,.47f,.54f);
            RenderSettings.fog=true; RenderSettings.fogColor=new Color(.52f,.57f,.61f); RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=45; RenderSettings.fogEndDistance=110;
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject=root.gameObject;
            Debug.Log("Temple courtyard built; ten wave compositions retained, spawns aligned to clear cardinal approaches.");
        }
        static Material Mat(string name,Color color,float metallic=0)
        {
            var path=Folder+"/"+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
            m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",.22f); m.SetFloat("_Metallic",metallic); m.enableInstancing=true; EditorUtility.SetDirty(m); return m;
        }
        static GameObject Box(string name,Vector3 p,Vector3 size,Material mat,bool solid)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=name; g.transform.SetParent(root,false); g.transform.localPosition=p; g.transform.localScale=size; g.GetComponent<Renderer>().sharedMaterial=mat;
            if(!solid) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); g.isStatic=true; return g;
        }
        static void Pillar(Vector3 p,float h)
        {
            Box("Pillar foot",p+Vector3.up*.2f,new Vector3(1.3f,.4f,1.3f),dark,false);
            Box("Sandstone pillar",p+Vector3.up*(h/2),new Vector3(.75f,h,.75f),stone,false);
            Box("Carved capital",p+Vector3.up*(h-.15f),new Vector3(1.35f,.4f,1.35f),dark,false);
            Box("Brass pillar band",p+Vector3.up*(h*.7f),new Vector3(.80f,.15f,.80f),gold,false);
        }
        static void Lamp(Vector3 p)
        {
            Box("Lamp pedestal",p+Vector3.up*.4f,new Vector3(.65f,.8f,.65f),dark,false);
            Box("Brass lamp bowl",p+Vector3.up*.85f,new Vector3(.85f,.15f,.85f),gold,false);
            Box("Glowing lamp",p+Vector3.up*.98f,new Vector3(.38f,.14f,.38f),glow,false);
        }
    }
}
