using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static partial class ForestArenaSetup
    {
        [MenuItem("Tools/Tapasya/Dress Arena With Nature Pack")]
        public static void DressWithNaturePack()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode first.");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=MeleeEnemySetup.ScenePath)
                throw new InvalidOperationException("Open the arena first.");
            var forest=GameObject.Find("Sacred Forest Arena").transform;
            Undo.RegisterFullObjectHierarchyUndo(forest.gameObject,"Dress arena with nature pack");
            foreach(var t in forest.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if(!t||t==forest)continue;
                // Leave the bespoke banyan, altar, weather and gameplay objects intact.
                bool insideBanyan=false;
                for(var p=t;p&&p!=forest;p=p.parent)if(p.name.StartsWith("Ancient Banyan")){insideBanyan=true;break;}
                if(insideBanyan)continue;
                if(t.name=="Indian forest broadleaf"||t.name=="Nature pack dressing"||t.name.StartsWith("UNS_"))
                    Undo.DestroyObjectImmediate(t.gameObject);
            }
            root=new GameObject("Nature pack dressing").transform;root.SetParent(forest,false);
            random=new System.Random(714);
            var grassSource=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.FindAssets("UNS_Grass t:Material").Select(AssetDatabase.GUIDToAssetPath).First());
            const string grassPath="Assets/Tapasya/Materials/Forest/Arena grass.mat";
            var grass=AssetDatabase.LoadAssetAtPath<Material>(grassPath);
            if(!grass){grass=new Material(grassSource);AssetDatabase.CreateAsset(grass,grassPath);}
            grass.color=new Color(.28f,.38f,.16f);EditorUtility.SetDirty(grass);
            // Dense mature trees above the plateau rim, then younger trees on the outer slope.
            for(int i=0;i<118;i++)
            {
                float a=i*2.399963f,r=i<46?R(24.5f,28.5f):R(30,55);
                var p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                if(p.z<-21&&Mathf.Abs(p.x)<3.5f)continue;
                if(i%5!=0 && AssetDatabase.IsValidFolder("Assets/Tree_Packs/URP_Tree_Pack/Prefabs"))
                {
                    int variant=1+(i%3);
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tree_Packs/URP_Tree_Pack/Prefabs/URP_Tree_"+variant+".prefab");
                    if(!prefab)throw new InvalidOperationException("Missing URP tree variant "+variant);
                    var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    tree.transform.SetParent(root,false);p.y=ClearingHeight(p.x,p.z)-.08f;tree.transform.localPosition=p;
                    tree.transform.localRotation=Quaternion.Euler(R(-2,2),R(0,360),R(-2,2));
                    float size=r>32?R(1.55f,1.85f):R(1.2f,1.65f);
                    tree.transform.localScale*=size;
                }
                else PlacePack(i%2==0?"UNS_Spruce_02":"UNS_Spruce_01",p,i%2==0?R(2.8f,3.6f):R(1.15f,1.5f));
            }
            // Varied rock groups break up the circular boundary instead of forming a repeated wall.
            for(int i=0;i<22;i++)
            {
                float a=i*Mathf.PI*2/22+R(-.065f,.065f),r=R(22.5f,25.5f);
                var p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                if(p.z<-20&&Mathf.Abs(p.x)<3.8f)continue;
                if(i%3==0)PlacePack("UNS_Rock_Cliff_0"+(i%5+1),p,R(.62f,.9f),-.7f);
                else PlacePack("UNS_Standard_Rock_0"+(i%5+1),p,R(1.15f,1.85f),-.3f);
                for(int j=0;j<3;j++)
                {
                    var offset=new Vector3(R(-2,2),0,R(-2,2));
                    PlacePack("UNS_Bush",p+offset,R(.7f,1.15f),-.05f);
                    if(j==0)PlacePack("UNS_Standard_Rock_0"+((i+2)%5+1),p+offset,R(.4f,.8f),-.1f);
                }
            }
            // Coherent grassy islands with dense overlapping centres and softer margins.
            for(int i=0;i<46;i++)
            {
                float a=R(0,Mathf.PI*2),r=i<36?R(17,24):R(11.5f,17);
                var center=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                if(center.z<-5&&Mathf.Abs(center.x)<3.5f)continue;
                float extent=R(1.4f,2.5f);
                var patch=new GameObject("Dense grass patch").transform;patch.SetParent(root,false);
                var dressing=root;root=patch;
                int count=R(0,1)>.5f?10:14;
                for(int j=0;j<count;j++)
                {
                    float angle=j*2.399963f,dist=extent*Mathf.Sqrt(j/(float)count);
                    var p=center+new Vector3(Mathf.Cos(angle)*dist,0,Mathf.Sin(angle)*dist*.72f);
                    PlacePack("UNS_Grass",p,R(.85f,1.25f));
                    if(j==2&&i%5==0)PlacePack("UNS_Flower",p,.8f);
                }
                root=dressing;
            }
            for(int i=0;i<12;i++)
            {
                float a=R(0,Mathf.PI*2),r=R(20,27);var p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                if(p.z<-19&&Mathf.Abs(p.x)<4)continue;
                PlacePack(i%3==0?"UNS_Log":i%3==1?"UNS_Stump":"UNS_Branch",p,R(.8f,1.15f));
                if(i%3==1)PlacePack("UNS_Mushroom_Patch",p+Vector3.right*.8f,.85f);
            }
            root=forest;
            foreach(var renderer in forest.Find("Nature pack dressing").GetComponentsInChildren<Renderer>())
                if(renderer.sharedMaterials.Any(m=>m==grassSource))
                {var materials=renderer.sharedMaterials;for(int i=0;i<materials.Length;i++)if(materials[i]==grassSource)materials[i]=grass;renderer.sharedMaterials=materials;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);}
            DensifyNatureForest();
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(forest.gameObject.scene);EditorSceneManager.SaveScene(forest.gameObject.scene);
            Debug.Log("NATURE_PACK_DRESSING_PASS: actual spruce prefabs, clustered rocks and shrubs, broad dense grass islands; raised level clearing and banyan preserved.");
        }

        static void PlacePack(string name,Vector3 p,float size,float sink=0)
        {
            p.y=ClearingHeight(p.x,p.z)+sink;
            Nature(name,p,size);
        }

        [MenuItem("Tools/Tapasya/Densify Arena Forest")]
        public static void DensifyNatureForest()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode first.");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=MeleeEnemySetup.ScenePath)
                throw new InvalidOperationException("Open the arena first.");
            var forest=GameObject.Find("Sacred Forest Arena").transform;
            var dressing=forest.Find("Nature pack dressing");
            if(!dressing)throw new InvalidOperationException("Nature-pack dressing is missing.");
            var old=dressing.Find("Dense conifer layers");if(old)Undo.DestroyObjectImmediate(old.gameObject);
            var previous=root;var previousRandom=random;
            root=new GameObject("Dense conifer layers").transform;root.SetParent(dressing,false);
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Densify forest");
            random=new System.Random(22108);
            for(int i=0;i<174;i++)
            {
                float a=i*2.399963f+R(-.12f,.12f);
                float radius=i<74?R(24.5f,32):R(32,58);
                var p=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                if(p.z<-21&&Mathf.Abs(p.x)<3.8f)continue;
                bool second=i%3==0;
                PlacePack(second?"UNS_Spruce_02":"UNS_Spruce_01",p,second?R(2.8f,3.6f):R(1.15f,1.55f),-.06f);
            }
            root=previous;random=previousRandom;
            EditorSceneManager.MarkSceneDirty(forest.gameObject.scene);EditorSceneManager.SaveScene(forest.gameObject.scene);
            Debug.Log("DENSE_FOREST_PASS: two overlapping layers of both nature-pack conifers added outside the open clearing.");
        }
    }
}
