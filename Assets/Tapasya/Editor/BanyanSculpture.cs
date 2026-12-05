using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static partial class ForestArenaSetup
    {
        const string BanyanFolder="Assets/Tapasya/Materials/Forest/BanyanGeometry";
        static int banyanMeshIndex;

        [MenuItem("Tools/Tapasya/Improve Arena Banyan")]
        public static void ImproveBanyan()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode first.");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=MeleeEnemySetup.ScenePath)
                throw new InvalidOperationException("Open the arena first.");
            root=GameObject.Find("Sacred Forest Arena").transform;
            random=new System.Random(108);
            bark=Mat("Ancient banyan bark",new Color(.34f,.27f,.18f));
            foreach(var old in root.Cast<Transform>().Where(t=>t.name.StartsWith("Ancient Banyan")).ToArray())
                Undo.DestroyObjectImmediate(old.gameObject);
            Banyan();
            var tree=root.Cast<Transform>().First(t=>t.name.StartsWith("Ancient Banyan"));
            tree.localPosition=new Vector3(7,ClearingHeight(7,10),10);
            tree.localScale=Vector3.one*1.25f;
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(tree.gameObject.scene);EditorSceneManager.SaveScene(tree.gameObject.scene);
            Debug.Log("BANYAN_SCULPTURE_PASS: tapered curved branches, fluted trunk, spreading roots and layered canopy saved.");
        }

        static void SculptedBanyan()
        {
            if(!AssetDatabase.IsValidFolder(BanyanFolder))AssetDatabase.CreateFolder("Assets/Tapasya/Materials/Forest","BanyanGeometry");
            banyanMeshIndex=0;
            var tree=new GameObject("Ancient Banyan • sculpted trunk and spreading crown").transform;
            tree.SetParent(root,false);tree.localPosition=new Vector3(0,0,5);
            var previous=root;root=tree;
            // One continuous fluted bole, with fused strands following its irregular contour.
            Tube("Fluted ancient trunk",new[]{new Vector3(0,-.12f,0),new Vector3(.12f,1.5f,.08f),new Vector3(-.18f,3.2f,.13f),new Vector3(.15f,5,.22f),new Vector3(.5f,6.7f,.1f)},new[]{1.45f,1.15f,1.02f,.83f,.48f},bark,true,32);
            for(int i=0;i<11;i++)
            {
                float a=i*Mathf.PI*2/11;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Tube("Fused winding trunk strand",new[]{d*1.25f,d*.98f+Vector3.up*1.8f,d*.85f+new Vector3(-.1f,3.6f,.1f),d*.62f+new Vector3(.15f,5.4f,.2f)},new[]{.28f,.25f,.19f,.08f},bark,false,10);
                float length=R(3.1f,5.1f);
                Tube("Spreading buttress root",new[]{d*.62f+Vector3.up*1.7f,d*1.55f+Vector3.up*.62f,d*(length*.7f)+Vector3.up*.16f,d*length+new Vector3(.2f,.02f,.15f)},new[]{.43f,.34f,.19f,.018f},bark,true,12);
            }
            for(int i=0;i<9;i++)
            {
                float a=i*Mathf.PI*2/9+R(-.12f,.12f);var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-d.z,0,d.x);
                float length=R(6.6f,8.8f),height=R(6.7f,8.1f);
                var end=d*length+Vector3.up*height;
                Tube("Curving spreading scaffold branch",new[]{d*.4f+Vector3.up*R(3.5f,4.7f),d*2.2f+Vector3.up*5.8f,d*4.8f+side*.35f+Vector3.up*(height-.35f),end},new[]{.64f,.49f,.3f,.06f},bark,false,14);
                for(int j=-1;j<=1;j+=2)
                {
                    var tip=end+d*R(.6f,1.4f)+side*j*R(1.2f,2.1f)+Vector3.up*R(.3f,1);
                    Tube("Forked canopy branch",new[]{d*4.2f+Vector3.up*(height-.5f),end*.8f+side*j*.8f+Vector3.up*1.6f,tip},new[]{.24f,.14f,.025f},bark,false,10);
                    Crown(tip+Vector3.up*.3f,R(1.35f,1.75f));
                }
                Crown(end+Vector3.up*.7f,R(1.65f,2));
                Crown(d*4.8f+Vector3.up*(height+.5f),R(1.85f,2.2f));
                if(i%2==0)Crown(d*2.6f+Vector3.up*7.9f,1.95f);
                // A few rooted columns support the crown, rather than a uniform curtain.
                if(i%2==0)
                {
                    var p=d*R(4,5.8f)+side*R(-.4f,.4f);
                    Tube("Established aerial prop root",new[]{p+Vector3.up*(height-.5f),p+side*.23f+Vector3.up*3.3f,p+side*.12f+Vector3.up*.35f,p+side*.32f},new[]{.13f,.18f,.27f,.35f},bark,true,10);
                    for(int j=0;j<3;j++)
                    {var e=p+new Vector3(R(-.8f,.8f),.015f,R(-.8f,.8f));Tube("Prop root toe",new[]{p+Vector3.up*.4f,e},new[]{.17f,.012f},bark,false,8);}
                }
                for(int j=0;j<3;j++)
                {
                    var top=d*R(3.5f,7.2f)+side*R(-.65f,.65f)+Vector3.up*(height-.3f);
                    var bottom=new Vector3(top.x+R(-.3f,.3f),R(.7f,4.5f),top.z+R(-.25f,.25f));
                    Tube("Tapering hanging aerial root",new[]{top,Vector3.Lerp(top,bottom,.45f)+side*.1f,bottom},new[]{.065f,.038f,.008f},bark,false,7);
                }
            }
            Crown(new Vector3(0,8.3f,0),2.1f);
            Crown(new Vector3(-2,8.7f,1),1.7f);
            Crown(new Vector3(2,8.5f,-1),1.7f);
            root=previous;
        }

        static void Crown(Vector3 p,float scale)
        {
            Nature("UNS_Bush",p,scale);
            var crown=root.GetChild(root.childCount-1);
            crown.name="Banyan layered foliage";
            var s=crown.localScale;crown.localScale=new Vector3(s.x*1.28f,s.y*.68f,s.z*1.18f);
            foreach(var c in crown.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
        }

        // Smooth rings along curved, tapering limbs remove the cut-cylinder ends visible from below.
        static void Tube(string name,Vector3[] points,float[] radii,Material material,bool solid,int sides)
        {
            const int subdivisions=5;
            int rings=(points.Length-1)*subdivisions+1;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int ring=0;ring<rings;ring++)
            {
                float f=ring/(float)subdivisions;int segment=Mathf.Min((int)f,points.Length-2);float t=f-segment;
                var p0=points[Mathf.Max(0,segment-1)];var p1=points[segment];var p2=points[segment+1];var p3=points[Mathf.Min(points.Length-1,segment+2)];
                var center=.5f*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t);
                var axis=(p2-p1).normalized;var right=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized;var forward=Vector3.Cross(axis,right).normalized;
                float radius=Mathf.Lerp(radii[segment],radii[segment+1],t);
                for(int side=0;side<=sides;side++)
                {
                    float a=side*Mathf.PI*2/sides;float flute=1+.09f*Mathf.Sin(a*7+ring*.12f)+.035f*Mathf.Sin(a*13);
                    vertices.Add(center+(right*Mathf.Cos(a)+forward*Mathf.Sin(a))*radius*flute);uv.Add(new Vector2(side/(float)sides,ring*.22f));
                    if(ring>0&&side<sides){int n=ring*(sides+1)+side;triangles.AddRange(new[]{n,n-sides-1,n+1,n+1,n-sides-1,n-sides});}
                }
            }
            string path=BanyanFolder+"/Banyan limb "+(banyanMeshIndex++).ToString("D3")+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
            mesh.name=System.IO.Path.GetFileNameWithoutExtension(path);mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var g=new GameObject(name);g.transform.SetParent(root,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;
            if(solid)g.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
}
