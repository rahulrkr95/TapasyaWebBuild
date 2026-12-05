if (UnityEngine.Application.isPlaying) throw new System.Exception("Run outside Play mode.");
var material = UnityEngine.Resources.Load<UnityEngine.Material>("Archery/ArrowEmbers");
var texture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Textures/Human_Spell_Flame_Texture.tga");
if (!material || !texture) throw new System.Exception("Missing fire-arrow material or flame sprite.");
material.SetTexture("_BaseMap", texture);
UnityEditor.EditorUtility.SetDirty(material);
UnityEditor.AssetDatabase.SaveAssetIfDirty(material);
int count = 0;
bool Configure(UnityEngine.GameObject root)
{
    bool changed = false;
    foreach (var particles in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        if (particles.name != "Arrow embers") continue;
        bool flying = particles.GetComponentInParent<Tapasya.Combat.ArrowProjectile>(true);
        Tapasya.Combat.ArrowProjectile.ConfigureFlame(particles, !flying);
        UnityEditor.EditorUtility.SetDirty(particles);
        var renderer = particles.GetComponent<UnityEngine.ParticleSystemRenderer>();
        UnityEditor.EditorUtility.SetDirty(renderer);
        if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(particles))
        {
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(particles);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        count++; changed = true;
    }
    return changed;
}
foreach (var path in new[] { "Assets/Tapasya/Resources/Archery/ArrowPool.prefab", "Assets/Tapasya/Prefabs/ShastraPlayer.prefab" })
{
    var prefab = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try { if (Configure(prefab)) UnityEditor.PrefabUtility.SaveAsPrefabAsset(prefab, path); }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(prefab); }
}
foreach (var path in new[] { "Assets/Tapasya/Scenes/ForestArena.unity", "Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity" })
{
    var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
    bool opened = !scene.isLoaded;
    if (opened) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
    bool changed = false;
    foreach (var root in scene.GetRootGameObjects())
        foreach (var bow in root.GetComponentsInChildren<Tapasya.Combat.BowCombat>(true)) changed |= Configure(bow.gameObject);
    if (changed) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); }
    if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
}
return "Saved visible flame sprites, startup bursts and steady emission on " + count + " arrow flame emitters in prefabs, Arena and Chapter 1.";
