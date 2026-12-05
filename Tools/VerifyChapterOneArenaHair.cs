var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity");
var player = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Tapasya.Combat.ShastraCombatController>(true)).Single().gameObject;
var root = UnityEngine.Object.Instantiate(player);
var baked = new UnityEngine.Mesh();
var h = root.GetComponentInChildren<Tapasya.SageHairPhysics>(true);
var r = h.GetComponent<UnityEngine.SkinnedMeshRenderer>();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var source = r.sharedMesh;
UnityEngine.Mesh simulation = null;
try
{
    foreach (var behaviour in root.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true))
        if (behaviour != h) behaviour.enabled = false;
    typeof(Tapasya.SageHairPhysics).GetMethod("OnEnable", flags).Invoke(h, null);
    simulation = r.sharedMesh;
    if (simulation == source) throw new System.Exception("Hair surface simulation did not initialize");
    var local = h.transform.localPosition;
    var rotation = h.transform.localRotation;
    var scale = h.transform.localScale;
    float worstPenetration = 0, anchoredError = 0, skinError = 0;
    string worstDetail = "";
    var rest = source.vertices;
    var weights = source.boneWeights;
    int contacts = 0;
    var initialHeadRotation = h.head.localRotation;
    var shoulder = h.bodyColliders.Single(c => c.name == "Left shoulder").bone;
    var initialShoulderRotation = shoulder.localRotation;
    for (int frame = 0; frame < 12; frame++)
    {
        root.transform.position = UnityEngine.Vector3.right * (UnityEngine.Mathf.Sin(frame * .7f) * .08f);
        root.transform.rotation = UnityEngine.Quaternion.Euler(0, frame * 6, 0);
        h.head.localRotation = initialHeadRotation * UnityEngine.Quaternion.Euler(UnityEngine.Mathf.Sin(frame) * 20, 0, 0);
        shoulder.localRotation = initialShoulderRotation * UnityEngine.Quaternion.Euler(0, 0, UnityEngine.Mathf.Sin(frame) * 25);
        h.transform.localPosition = local + UnityEngine.Vector3.one * .01f;
        typeof(Tapasya.SageHairPhysics).GetField("accumulator", flags).SetValue(h, 1f / 60f);
        typeof(Tapasya.SageHairPhysics).GetMethod("LateUpdate", flags).Invoke(h, null);
        if (h.transform.localPosition != local || h.transform.localRotation != rotation || h.transform.localScale != scale)
            throw new System.Exception("Attachment moved");
        r.BakeMesh(baked);
        var vertices = baked.vertices;
        var corrected = simulation.vertices;
        var offsets = (UnityEngine.Vector3[])typeof(Tapasya.SageHairPhysics).GetField("offsets", flags).GetValue(h);
        foreach (var bone in h.bones)
            foreach (var c in h.bodyColliders)
            {
                var a = c.bone.TransformPoint(c.start); var b = c.bone.TransformPoint(c.end); var ab = b - a;
                float t = ab.sqrMagnitude > .000001f ? UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(bone.position - a, ab) / ab.sqrMagnitude) : 0;
                var s = c.bone.lossyScale;
                float radius = (c.radius + h.surfaceClearance) * UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z));
                if (radius - UnityEngine.Vector3.Distance(bone.position, a + ab * t) > .001f)
                    throw new System.Exception("Hair control penetrated " + c.name);
            }
        for (int i = 0; i < vertices.Length; i++)
        {
            if (weights[i].boneIndex0 == 0 && weights[i].weight0 >= .999f)
            {
                anchoredError = UnityEngine.Mathf.Max(anchoredError, UnityEngine.Vector3.Distance(rest[i], corrected[i]));
                continue;
            }
            var world = r.transform.TransformPoint(vertices[i]);
            var w = weights[i];
            var expected = corrected[i] + offsets[w.boneIndex0] * w.weight0 + offsets[w.boneIndex1] * w.weight1
                + offsets[w.boneIndex2] * w.weight2 + offsets[w.boneIndex3] * w.weight3;
            skinError = UnityEngine.Mathf.Max(skinError, UnityEngine.Vector3.Distance(expected, vertices[i]));
            foreach (var c in h.bodyColliders)
            {
                var a = c.bone.TransformPoint(c.start); var b = c.bone.TransformPoint(c.end); var ab = b - a;
                float t = ab.sqrMagnitude > .000001f ? UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(world - a, ab) / ab.sqrMagnitude) : 0;
                var s = c.bone.lossyScale;
                float radius = (c.radius + h.surfaceClearance) * UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z));
                float penetration = radius - UnityEngine.Vector3.Distance(world, a + ab * t);
                if (penetration > worstPenetration) { worstPenetration = penetration; worstDetail = " frame="+frame+" vertex="+i+" capsule="+c.name+" baked="+vertices[i].ToString("F5")+" expected="+expected.ToString("F5"); }
                if (penetration > -.001f) contacts++;
            }
        }
    }
    var report = "frames=12 capsules=" + h.bodyColliders.Length + " maxTorsoPenetration=" + worstPenetration
        + " anchoredVertexError=" + anchoredError + " contacts=" + contacts + " fixedLocalPosition=" + local.ToString("F6")+" skinError="+skinError+worstDetail;
    if (worstPenetration > .001f || anchoredError > .000001f) throw new System.Exception(report);
    System.IO.File.WriteAllText("Artifacts/Chapter1HairRepair/CollisionVerification.txt", report);
    return report;
}
finally
{
    r.sharedMesh = source;
    // Let OnDisable release the simulation instance once.
    UnityEngine.Object.DestroyImmediate(root);
    UnityEngine.Object.DestroyImmediate(baked);
}

