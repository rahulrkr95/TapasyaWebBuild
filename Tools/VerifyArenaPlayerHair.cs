var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
var clone = UnityEngine.Object.Instantiate(prefab);
UnityEngine.Mesh simulation = null;
try
{
    var hair = clone.GetComponentsInChildren<UnityEngine.Transform>(true).Single(t => t.name == "ArenaPlayerHair");
    var renderer = hair.GetComponent<UnityEngine.SkinnedMeshRenderer>();
    var physics = hair.GetComponent<Tapasya.SageHairPhysics>();
    if (hair.GetComponents<UnityEngine.Renderer>().Length != 1 || hair.GetComponent<UnityEngine.MeshFilter>()) throw new System.Exception("Duplicate hair renderer.");
    if (clone.GetComponentsInChildren<UnityEngine.Transform>(true).Any(t => t.name == "SageWavyBun")) throw new System.Exception("Old hair remains.");
    var original = renderer.sharedMesh;
    var baked = new UnityEngine.Mesh();
    renderer.BakeMesh(baked);
    var expected = original.vertices;
    var actual = baked.vertices;
    float maxError = 0;
    for (int i = 0; i < expected.Length; i++) maxError = UnityEngine.Mathf.Max(maxError, UnityEngine.Vector3.Distance(expected[i], actual[i]));
    UnityEngine.Object.DestroyImmediate(baked);
    if (maxError > .0001f) throw new System.Exception("Binding altered the manual fit: " + maxError);
    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    typeof(Tapasya.SageHairPhysics).GetMethod("OnEnable", flags).Invoke(physics, null);
    simulation = renderer.sharedMesh;
    var accumulator = typeof(Tapasya.SageHairPhysics).GetField("accumulator", flags);
    var late = typeof(Tapasya.SageHairPhysics).GetMethod("LateUpdate", flags);
    var rootPosition = clone.transform.position;
    for (int frame = 0; frame < 90; frame++)
    {
        clone.transform.position = rootPosition + UnityEngine.Vector3.right * (UnityEngine.Mathf.Sin(frame * .15f) * .025f);
        accumulator.SetValue(physics, 1f / 60f);
        late.Invoke(physics, null);
    }
    if (physics.MaximumMotion < .0001f || float.IsNaN(physics.MaximumMotion)) throw new System.Exception("Hair simulation did not advance.");
    float anchoredError = 0;
    var posed = simulation.vertices;
    var weights = original.boneWeights;
    for (int i = 0; i < expected.Length; i++) if (weights[i].boneIndex0 == 0 && weights[i].weight0 >= .999f) anchoredError = UnityEngine.Mathf.Max(anchoredError, UnityEngine.Vector3.Distance(expected[i], posed[i]));
    if (anchoredError > .000001f) throw new System.Exception("Anchored scalp changed.");
    var report = "Single hair renderer: PASS\nOld hair absent: PASS\nManual fit max vertex error: " + maxError + "\nAnchored scalp error: " + anchoredError + "\nSimulation steps: 90\nMaximum lock motion: " + physics.MaximumMotion + "\nHair local position: " + hair.localPosition.ToString("F6");
    System.IO.File.WriteAllText("Artifacts/HairBindingVerification.txt", report);
    renderer.sharedMesh = original;
    return report;
}
finally
{
    if (simulation) UnityEngine.Object.DestroyImmediate(simulation);
    UnityEngine.Object.DestroyImmediate(clone);
}
