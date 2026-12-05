var p=UnityEngine.GameObject.Find("PlayerArmature");var clone=UnityEngine.Object.Instantiate(p);clone.transform.SetPositionAndRotation(UnityEngine.Vector3.zero,UnityEngine.Quaternion.identity);foreach(var t in clone.GetComponentsInChildren<UnityEngine.Transform>(true))t.gameObject.layer=31;
var camObj=new UnityEngine.GameObject("FitCamera");var cam=camObj.AddComponent<UnityEngine.Camera>();cam.cullingMask=1<<31;cam.clearFlags=UnityEngine.CameraClearFlags.SolidColor;cam.backgroundColor=new UnityEngine.Color(.18f,.18f,.18f);cam.orthographic=true;cam.nearClipPlane=.01f;cam.farClipPlane=20;
try{foreach(var view in new[]{"Front","Side"}){var center=new UnityEngine.Vector3(0,1f,0);cam.nearClipPlane=view=="Top"?3.94f:.01f;cam.orthographicSize=1.08f;var dir=view=="Top"?UnityEngine.Vector3.up:view=="Side"?UnityEngine.Vector3.right:UnityEngine.Vector3.forward;cam.transform.position=center+dir*4;cam.transform.LookAt(center,view=="Top"?UnityEngine.Vector3.forward:UnityEngine.Vector3.up);var rt=new UnityEngine.RenderTexture(900,900,24);cam.targetTexture=rt;cam.Render();var prev=UnityEngine.RenderTexture.active;UnityEngine.RenderTexture.active=rt;var tex=new UnityEngine.Texture2D(900,900,UnityEngine.TextureFormat.RGB24,false);tex.ReadPixels(new UnityEngine.Rect(0,0,900,900),0,0);tex.Apply();System.IO.File.WriteAllBytes("Screenshots/ArenaVerifiedBeads"+view+".png",tex.EncodeToPNG());UnityEngine.RenderTexture.active=prev;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}}finally{UnityEngine.Object.DestroyImmediate(clone);UnityEngine.Object.DestroyImmediate(camObj);}return "Captured";






