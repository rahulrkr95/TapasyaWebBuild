System.IO.Directory.CreateDirectory("Artifacts/ArenaRiver");
var shots=new[]{new {name="river-overview",p=new UnityEngine.Vector3(40,100,-40),target=new UnityEngine.Vector3(12,23,4)},new {name="river-player",p=new UnityEngine.Vector3(29,27,5),target=new UnityEngine.Vector3(39,25,6)},new {name="waterfall",p=new UnityEngine.Vector3(39,15,-36),target=new UnityEngine.Vector3(39,15,-19)}};
foreach(var shot in shots)
{
    var go=new UnityEngine.GameObject("River review camera");var camera=go.AddComponent<UnityEngine.Camera>();camera.CopyFrom(UnityEngine.Camera.main);
    go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    var rt=new UnityEngine.RenderTexture(1400,900,24);var tex=new UnityEngine.Texture2D(1400,900,UnityEngine.TextureFormat.RGB24,false);var previous=UnityEngine.RenderTexture.active;
    try {camera.transform.position=shot.p;camera.transform.LookAt(shot.target);camera.fieldOfView=58;camera.farClipPlane=500;camera.targetTexture=rt;camera.Render();UnityEngine.RenderTexture.active=rt;tex.ReadPixels(new UnityEngine.Rect(0,0,1400,900),0,0);tex.Apply();System.IO.File.WriteAllBytes("Artifacts/ArenaRiver/"+shot.name+".png",tex.EncodeToPNG());}
    finally {UnityEngine.RenderTexture.active=previous;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
}
return "Captured overview, player view, waterfall";
