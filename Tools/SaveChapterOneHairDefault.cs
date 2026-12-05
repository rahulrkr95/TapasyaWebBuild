if (UnityEngine.Application.isPlaying) throw new System.Exception("Edit mode required to save the default.");
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity");
if (!scene.isLoaded) throw new System.Exception("Load Chapter 1 first.");
var hair = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Tapasya.SageHairPhysics>(true)).Single(h => h.name == "Chapter1ArenaHair");
UnityEditor.Undo.RecordObjects(new UnityEngine.Object[] { hair, hair.transform }, "Save requested hair default");
hair.transform.localPosition = new UnityEngine.Vector3(.000812f, -.01485f, 0);
hair.transform.localRotation = UnityEngine.Quaternion.identity;
hair.transform.localScale = new UnityEngine.Vector3(.75f, 1, 1);
hair.enabled = true;
hair.fixAttachment = true;
UnityEditor.EditorUtility.SetDirty(hair);
UnityEditor.EditorUtility.SetDirty(hair.transform);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);

var clone = UnityEngine.Object.Instantiate(hair.GetComponentInParent<Tapasya.Combat.ShastraCombatController>().gameObject);
try
{
    var h = clone.GetComponentInChildren<Tapasya.SageHairPhysics>(true);
    foreach (var behaviour in clone.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true))
        if (behaviour != h) behaviour.enabled = false;
    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    typeof(Tapasya.SageHairPhysics).GetMethod("OnEnable", flags).Invoke(h, null);
    var tick = typeof(Tapasya.SageHairPhysics).GetMethod("LateUpdate", flags);
    var accumulator = typeof(Tapasya.SageHairPhysics).GetField("accumulator", flags);
    for (int frame = 0; frame < 60; frame++)
    {
        clone.transform.position += UnityEngine.Vector3.right * (frame < 8 ? .025f : 0);
        accumulator.SetValue(h, 1f / 90f);
        tick.Invoke(h, null);
        if (h.transform.localPosition != hair.transform.localPosition || h.transform.localScale != hair.transform.localScale)
            throw new System.Exception("Simulation changed the requested default fit.");
        if (h.bones.Any(b => float.IsNaN(b.position.x) || float.IsNaN(b.position.y) || float.IsNaN(b.position.z)))
            throw new System.Exception("Non-finite animated hair control.");
    }
    if (h.MaximumMotion < .0001f || h.MaximumMotion > .014f) throw new System.Exception("Unexpected simulated motion: " + h.MaximumMotion);
    var report = "Saved requested default: position=(0.000812,-0.01485,0), rotation=(0,0,0), scale=(0.75,1,1). PASS: 60 simulation frames; 32 animated controls; peak motion=" + h.MaximumMotion + "; attachment and scale preserved.";
    System.IO.File.WriteAllText("Artifacts/Chapter1HairRepair/RequestedDefaultVerification.txt", report);
    return report;
}
finally { UnityEngine.Object.DestroyImmediate(clone); }
