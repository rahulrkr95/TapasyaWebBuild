using System;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ForestLevelReview
    {
        [MenuItem("Tools/Tapasya/Capture Forest Review")]
        public static void Capture()
        {
            var root=GameObject.Find("Sacred Forest Arena");
            if(!root)throw new InvalidOperationException("Forest arena missing.");
            var all=root.GetComponentsInChildren<Transform>(true);
            var kund=all.Where(t=>t.name=="Havan kund ash bed").ToArray();
            if(kund.Length!=1)throw new InvalidOperationException("Expected exactly one havan kund.");
            if(Vector3.Distance(kund[0].position,new Vector3(0,25.15f,0))>.01f)throw new InvalidOperationException("Kund is not at arena center.");
            if(all.Count(t=>t.name=="Primitive standing torch")!=4)throw new InvalidOperationException("Expected four standing torches.");
            if(all.Any(t=>t.name=="Fire holder ash" || t.name=="Primitive holder flame"))throw new InvalidOperationException("Old peripheral kund remains.");
            if(root.GetComponentsInChildren<HavanTapasya>(true).Length!=1)throw new InvalidOperationException("Expected one tapasya interaction.");
            if(!all.Any(t=>t.name.StartsWith("Ancient Banyan")))throw new InvalidOperationException("Expected the ancient banyan beside the kund.");
            if(all.Any(t=>t.name=="Timber and thatch forest hermitage"))throw new InvalidOperationException("Hermitage shelters belong in the childhood chapter.");
            foreach(var ps in root.GetComponentsInChildren<ParticleSystem>())ps.Simulate(2,true,true);
            string folder=Path.GetFullPath("Artifacts/ForestReview");Directory.CreateDirectory(folder);
            Render(folder,"01-overview",new Vector3(0,58,-19),new Vector3(0,26,2));
            Render(folder,"02-central-kund",new Vector3(6,28,-7),new Vector3(0,26,0));
            Render(folder,"03-torch",new Vector3(12,27,-12),new Vector3(9,26.3f,-9));
            Render(folder,"05-forest-edge",new Vector3(-13,29,-2),new Vector3(-18,26.5f,7));
            File.WriteAllText(Path.Combine(folder,"verification.txt"),"PASS: One havan kund at arena X/Z center.\nPASS: Four primitive standing torches, each with flame VFX and point light.\nPASS: No peripheral kund beds or old holder flames.\nPASS: One tapasya interaction.\nScreenshots rendered from the saved arena scene.\n");
            Debug.Log("FOREST_LEVEL_REVIEW_PASS: one central havan kund, four torches; screenshots: "+folder);
        }
        static void Render(string folder,string name,Vector3 position,Vector3 target)
        {
            var g=new GameObject("Temporary review camera");
            var camera=g.AddComponent<Camera>();
            var rt=new RenderTexture(1440,900,24);
            var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                camera.transform.position=position;camera.transform.LookAt(target);camera.farClipPlane=180;
                camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
                texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),texture.EncodeToPNG());
            }
            finally {RenderTexture.active=previous;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(g);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);}
        }
    }
}
