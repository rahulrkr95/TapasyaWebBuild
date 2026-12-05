var p=UnityEngine.GameObject.Find("PlayerArmature").transform;
var layers=p.GetComponentsInChildren<UnityEngine.Transform>(true).ToDictionary(tr=>tr,tr=>tr.gameObject.layer);
var cg=new UnityEngine.GameObject("RuntimeVisualCheckCamera");var lg=new UnityEngine.GameObject("RuntimeVisualCheckLight");
try{
foreach(var tr in layers.Keys)tr.gameObject.layer=31;
var light=lg.AddComponent<UnityEngine.Light>();light.type=UnityEngine.LightType.Directional;light.intensity=2;light.cullingMask=1<<31;lg.transform.rotation=UnityEngine.Quaternion.Euler(35,150,0);
var c=cg.AddComponent<UnityEngine.Camera>();c.cullingMask=1<<31;c.clearFlags=UnityEngine.CameraClearFlags.SolidColor;c.backgroundColor=new UnityEngine.Color(.1f,.12f,.16f);c.orthographic=true;c.orthographicSize=1.2f;c.nearClipPlane=.05f;c.farClipPlane=20;c.transform.position=p.position+p.forward*4+UnityEngine.Vector3.up*1.1f;c.transform.LookAt(p.position+UnityEngine.Vector3.up*.95f);
var rt=new UnityEngine.RenderTexture(1000,1000,24);c.targetTexture=rt;c.Render();var old=UnityEngine.RenderTexture.active;UnityEngine.RenderTexture.active=rt;var tex=new UnityEngine.Texture2D(1000,1000,UnityEngine.TextureFormat.RGB24,false);tex.ReadPixels(new UnityEngine.Rect(0,0,1000,1000),0,0);tex.Apply();System.IO.File.WriteAllBytes("Screenshots/Parshuram_PlayMode_Verified.png",tex.EncodeToPNG());UnityEngine.RenderTexture.active=old;c.targetTexture=null;UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
return "frame="+UnityEngine.Time.frameCount+" state="+p.GetComponent<UnityEngine.Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;
}finally{foreach(var kv in layers)kv.Key.gameObject.layer=kv.Value;UnityEngine.Object.Destroy(cg);UnityEngine.Object.Destroy(lg);}
