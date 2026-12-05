var player = UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.ShastraCombatController>();
var paths = new[] { "HumanM@ThrowWeapon01_R", "HumanM@ThrowBoomerang01_R - Catch", "HumanM@ThrowBall01_R", "HumanM@ThrowBall01_R - Hold", "HumanM@ThrowBoomerang01_R - Wait" };
var folder = "Artifacts/ThrowAnimationIntegration"; System.IO.Directory.CreateDirectory(folder);
var cam = new UnityEngine.GameObject("Throw pose review").AddComponent<UnityEngine.Camera>(); cam.enabled=false; cam.fieldOfView=40;
var rt = new UnityEngine.RenderTexture(360,480,24); cam.targetTexture=rt;
var pixels = new UnityEngine.Texture2D(360,480,UnityEngine.TextureFormat.RGB24,false);
var results = new System.Collections.Generic.List<string>();
UnityEditor.AnimationMode.StartAnimationMode();
try {
foreach(var path in paths) {
var clip=System.Linq.Enumerable.First(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/Player/Interaction/Throws/"+path+".fbx").OfType<UnityEngine.AnimationClip>(), c=>!c.name.StartsWith("__"));
var sheet=new UnityEngine.Texture2D(360*5,480,UnityEngine.TextureFormat.RGB24,false);
for(int i=0;i<5;i++) { float t=.15f+i*.15f;
UnityEditor.AnimationMode.BeginSampling(); UnityEditor.AnimationMode.SampleAnimationClip(player.gameObject,clip,clip.length*t); UnityEditor.AnimationMode.EndSampling();
var center=player.transform.position+UnityEngine.Vector3.up*1.1f;
cam.transform.position=center+player.transform.forward*3.3f+player.transform.right*2.6f; cam.transform.LookAt(center); cam.Render();
var old=UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active=rt; pixels.ReadPixels(new UnityEngine.Rect(0,0,360,480),0,0); pixels.Apply(); UnityEngine.RenderTexture.active=old;
sheet.SetPixels(i*360,0,360,480,pixels.GetPixels());
}
sheet.Apply(); var output=folder+"/"+System.IO.Path.GetFileName(path)+".png"; System.IO.File.WriteAllBytes(output,sheet.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(sheet);
results.Add(clip.name+" length="+clip.length+" humanoid="+clip.humanMotion);
}
} finally { UnityEditor.AnimationMode.StopAnimationMode(); UnityEngine.Object.DestroyImmediate(cam.gameObject); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(pixels); }
return results;
