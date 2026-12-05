if (!UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Run in Play mode");
var d = UnityEngine.Object.FindFirstObjectByType<Tapasya.DhotiBodyCollision>();
var r = d.GetComponent<UnityEngine.SkinnedMeshRenderer>();
var sway = r.GetComponent<Tapasya.DhotiMobileSway>();
var a = d.animator;
var folder = "Artifacts/MobileDhotiReview";
System.IO.Directory.CreateDirectory(folder);
var rows = new System.Collections.Generic.List<string> {"clip,time,baselinePenetrations,skinnedOnlyPenetrations,improvedPenetrations,correctedVertices,correctionMs,maxCorrection"};
var original = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/Tapasya/Combat/ArenaCharacter/FittedSageDhoti.asset");
var baked = new UnityEngine.Mesh();
var camObject = new UnityEngine.GameObject("Temporary dhoti verification camera");
var cam = camObject.AddComponent<UnityEngine.Camera>();
cam.enabled=false; cam.fieldOfView=38f; cam.nearClipPlane=.1f; cam.farClipPlane=120f;
var rt = new UnityEngine.RenderTexture(960,960,24); rt.Create(); cam.targetTexture=rt;
var texture = new UnityEngine.Texture2D(960,960,UnityEngine.TextureFormat.RGB24,false);
bool oldBudget=d.useMobileBudget;
bool wasEnabled=a.enabled;
a.enabled=false; sway.enabled=false; d.useMobileBudget=true;
foreach(var enemy in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include,UnityEngine.FindObjectsSortMode.None))
    if(!enemy.transform.IsChildOf(a.transform) && enemy.GetComponentInParent<UnityEngine.Animator>()) enemy.enabled=false;
var method=typeof(Tapasya.DhotiBodyCollision).GetMethod("ResolveVertices");
int samples=0, worse=0, skinnedWorse=0; double totalMs=0;
try
{
    var clips=a.runtimeAnimatorController.animationClips.Distinct().Where(c=>new[]{"Idle","Walk_N","Run_N","JumpStart","InAir","Dodge_Roll","Atk_K_1","AxeHeavyBack","AxeHeavyLeft","AxeHeavyRight","Axe_Heavy_Forward_InPlace"}.Contains(c.name)).ToArray();
    foreach(var clip in clips)
    for(int n=1;n<=5;n++)
    {
        float t=clip.length*n/6f;
        clip.SampleAnimation(a.gameObject,t);
        var live=r.sharedMesh;
        r.sharedMesh=original;
        int baseline=d.CountLegPenetrations();
        r.sharedMesh=live;
        r.sharedMesh=d.sourceMesh;
        int skinnedOnly=d.CountLegPenetrations();
        if(skinnedOnly>baseline)skinnedWorse++;
        r.sharedMesh=live;
        // Same mobile pass count; disable only the update-rate/visibility gates for deterministic sampling.
        var watch=System.Diagnostics.Stopwatch.StartNew();
        method.Invoke(d,null);
        watch.Stop();
        int improved=d.CountLegPenetrations();
        if(improved>baseline)worse++;
        totalMs+=watch.Elapsed.TotalMilliseconds; samples++;
        rows.Add(clip.name+","+t+","+baseline+","+skinnedOnly+","+improved+","+d.CorrectedVertices+","+watch.Elapsed.TotalMilliseconds+","+d.MaximumCorrection);
        r.BakeMesh(baked);
        if(baked.vertices.Any(v=>float.IsNaN(v.x)||float.IsInfinity(v.x))) throw new System.Exception("Nonfinite vertex");
        if(n==3 && new[]{"Idle","Run_N","AxeHeavyBack","Atk_K_1"}.Contains(clip.name))
        {
            var center=r.transform.TransformPoint(baked.bounds.center);
            cam.transform.position=center+a.transform.forward*2.1f+a.transform.right*.9f+UnityEngine.Vector3.up*.35f;
            cam.transform.LookAt(center+UnityEngine.Vector3.up*.12f);
            cam.Render();
            var previous=UnityEngine.RenderTexture.active;
            UnityEngine.RenderTexture.active=rt;
            texture.ReadPixels(new UnityEngine.Rect(0,0,960,960),0,0); texture.Apply();
            UnityEngine.RenderTexture.active=previous;
            System.IO.File.WriteAllBytes(folder+"/"+clip.name+".png",texture.EncodeToPNG());
        }
    }
}
finally
{
    d.useMobileBudget=oldBudget; a.enabled=wasEnabled; sway.enabled=true;
    UnityEngine.Object.Destroy(camObject); rt.Release(); UnityEngine.Object.Destroy(rt);
    UnityEngine.Object.Destroy(texture); UnityEngine.Object.Destroy(baked);
}
System.IO.File.WriteAllLines(folder+"/poses.csv",rows);
return new {samples,worse,skinnedWorse,averageCollisionMs=totalMs/System.Math.Max(1,samples),frame=UnityEngine.Time.frameCount};
