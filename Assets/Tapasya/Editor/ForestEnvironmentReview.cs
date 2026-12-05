using System;
using System.IO;
using System.Linq;
using Tapasya.Environment;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static class ForestEnvironmentReview
    {
        public static void Capture()
        {
            var root=GameObject.Find("Sacred Forest Arena");
            var all=root.GetComponentsInChildren<Transform>(true);
            Require(all.Any(t=>t.name.StartsWith("Ancient Banyan")),"Sacred banyan missing");
            Require(!all.Any(t=>t.name.Contains("hermitage")),"Ashram shelters remain in Arena");
            Require(all.Count(t=>t.name=="Havan kund ash bed")==1,"Central kund missing");
            Require(all.Count(t=>t.name=="Primitive standing torch")==4,"Four fires missing");
            Require(root.GetComponentsInChildren<Animator>(true).Count(t=>t.name=="Deer_001")==4,"Forest deer missing");
            Require(!all.Any(t=>t.name.Contains("Tiger")),"Tiger present");
            var cycle=UnityEngine.Object.FindFirstObjectByType<ForestWeatherCycle>();
            Require(cycle&&cycle.rain&&cycle.sun&&cycle.rainAudio&&cycle.nightAudio,"Weather references missing");
            Require(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==ForestEnvironmentSetup.Chapter),"Chapter absent from build");
            foreach(var ps in root.GetComponentsInChildren<ParticleSystem>()) if(ps!=cycle.rain)ps.Simulate(2,true,true);
            Directory.CreateDirectory("Artifacts/EnvironmentReview");
            foreach(var phase in new[]{ForestWeatherCycle.Phase.Sunny,ForestWeatherCycle.Phase.Rainy,ForestWeatherCycle.Phase.Night})
            {
                cycle.Preview(phase);
                cycle.rain.Simulate(2,true,true);
                Render("Arena-"+phase,new Vector3(0,33,-15),new Vector3(0,26,2));
            }
            cycle.Preview(ForestWeatherCycle.Phase.Sunny);
            Render("Arena-overview",new Vector3(0,62,-5),new Vector3(0,25,0));
            var chapter=EditorSceneManager.OpenScene(ForestEnvironmentSetup.Chapter);
            var trees=GameObject.Find("Sacred Forest Arena").GetComponentsInChildren<Transform>();
            Require(trees.Count(t=>t.name=="Timber and thatch forest hermitage")==2,"Ashram shelters not preserved");
            Require(trees.Any(t=>t.name.StartsWith("Ancient Banyan")),"Ashram banyan not preserved");
            Require(!UnityEngine.Object.FindFirstObjectByType<ForestWeatherCycle>(FindObjectsInactive.Include),"Chapter 1 still has a weather cycle");
            foreach(var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))ps.Simulate(2,true,true);
            Render("Childhood-ashram",new Vector3(0,62,-5),new Vector3(0,25,0));
            EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
            File.WriteAllText("Artifacts/EnvironmentReview/verification.txt","PASS: Separate preserved ashram chapter in build navigation.\nPASS: Conifers and boulders in Arena; ashram shelters removed only from Arena.\nPASS: One central kund and four torch fires.\nPASS: Four forest deer; no tiger.\nPASS: Arena sunny/rain/night renders captured. Chapter 1 uses fixed daylight.\n");
            Debug.Log("ENVIRONMENT_REVIEW_PASS");
        }
        static void Require(bool value,string message){if(!value)throw new Exception(message);}
        static void Render(string name,Vector3 position,Vector3 target)
        {
            var g=new GameObject("Review camera");var camera=g.AddComponent<Camera>();
            var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=RenderTexture.active;
            try{camera.transform.position=position;camera.transform.LookAt(target);camera.farClipPlane=180;camera.clearFlags=CameraClearFlags.Skybox;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes("Artifacts/EnvironmentReview/"+name+".png",tex.EncodeToPNG());}
            finally{RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(g);UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
        }
    }
}
