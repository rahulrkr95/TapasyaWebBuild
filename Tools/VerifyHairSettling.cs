var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
var root = UnityEngine.Object.Instantiate(prefab);
var h = root.GetComponentInChildren<Tapasya.SageHairPhysics>(true);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
try
{
    foreach (var b in root.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) if (b != h) b.enabled = false;
    typeof(Tapasya.SageHairPhysics).GetMethod("OnEnable", flags).Invoke(h, null);
    var tick = typeof(Tapasya.SageHairPhysics).GetMethod("LateUpdate", flags);
    var accumulator = typeof(Tapasya.SageHairPhysics).GetField("accumulator", flags);
    var initial = h.transform.localPosition;
    var last = h.bones.Select(b => b.position).ToArray();
    float settlingDrift = 0, peakDynamicSway = 0;
    var resolve = typeof(Tapasya.SageHairPhysics).GetMethod("ResolveSurface", flags);
    for (int frame = 0; frame < 60; frame++)
    {
        if (frame < 8) root.transform.position += UnityEngine.Vector3.right * .025f;
        accumulator.SetValue(h, 1f / 90f);
        tick.Invoke(h, null);
        for (int i = 0; i < h.bones.Length; i++)
        {
            var rest = (UnityEngine.Vector3)resolve.Invoke(h, new object[] { h.transform.TransformPoint(h.restPositions[i]) });
            peakDynamicSway = UnityEngine.Mathf.Max(peakDynamicSway, UnityEngine.Vector3.Distance(rest, h.bones[i].position));
            if (frame >= 55) settlingDrift = UnityEngine.Mathf.Max(settlingDrift, UnityEngine.Vector3.Distance(last[i], h.bones[i].position));
            last[i] = h.bones[i].position;
        }
    }
    if (h.transform.localPosition != initial || settlingDrift > .0005f || peakDynamicSway > .014f)
        throw new System.Exception("Hair did not settle: drift=" + settlingDrift + " sway=" + peakDynamicSway);
    var report = "PASS: 60 simulated frames; peak sway=" + peakDynamicSway + "; final drift=" + settlingDrift
        + "; local Z=" + initial.z + "; damping=" + h.damping + "; stiffness=" + h.stiffness;
    System.IO.File.WriteAllText("Artifacts/HairSettlingVerification.txt", report);
    return report;
}
finally { UnityEngine.Object.DestroyImmediate(root); }
