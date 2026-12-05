void Tune(Tapasya.SageHairPhysics hair)
{
    hair.damping = .45f;
    hair.stiffness = 550f;
    hair.maxDisplacement = .012f;
    hair.fixAttachment = true;
    hair.preserveAnchoredVertices = true;
    UnityEditor.EditorUtility.SetDirty(hair);
}
if (UnityEngine.Application.isPlaying) throw new System.Exception("Edit mode required");
var path = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
var prefab = UnityEditor.PrefabUtility.LoadPrefabContents(path);
try
{
    Tune(prefab.GetComponentInChildren<Tapasya.SageHairPhysics>(true));
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(prefab, path);
}
finally { UnityEditor.PrefabUtility.UnloadPrefabContents(prefab); }
foreach (var hair in UnityEngine.Object.FindObjectsByType<Tapasya.SageHairPhysics>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)
    .Where(h => h.name == "ArenaPlayerHair" && h.gameObject.scene.path.EndsWith("ForestArena.unity")))
{
    Tune(hair);
    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(hair);
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hair.gameObject.scene);
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(hair.gameObject.scene);
}
return "Saved stable hair tuning: damping 0.45, stiffness 550, loose motion 0.012; attachment and collisions preserved.";
