// Run through Tools/ChapterUnity.ps1 in Edit mode after Chapter 1 is loaded.
if (UnityEngine.Application.isPlaying) throw new System.Exception("Edit mode required.");
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity");
if (!scene.isLoaded) throw new System.Exception("Load Chapter 1 first.");
var old = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Tapasya.SageHairPhysics>(true)).Single();
var template = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab").GetComponentInChildren<Tapasya.SageHairPhysics>(true);
var backup = "Artifacts/Chapter1HairRepair";
System.IO.Directory.CreateDirectory(backup);
var textures = new[] {
    "Assets/3DModels/new hair/ArenaPlayerHair_BaseColor.png",
    "Assets/3DModels/Chapter1_parsuram_young/Chapter1_parsuram_Hair_BaseMap.png",
    "Assets/3DModels/Chapter1_parsuram_young/Chapter1_parsuram_Hair_MainTex.png"
};
foreach (var path in textures)
{
    var copy = backup + "/" + System.IO.Path.GetFileName(path);
    if (!System.IO.File.Exists(copy)) System.IO.File.Copy(path, copy);
    var image = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
    try
    {
        if (!UnityEngine.ImageConversion.LoadImage(image, System.IO.File.ReadAllBytes(path))) throw new System.Exception("Cannot decode " + path);
        var pixels = image.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            var p = pixels[i];
            byte value = (byte)UnityEngine.Mathf.RoundToInt(.2126f * p.r + .7152f * p.g + .0722f * p.b);
            pixels[i] = new UnityEngine.Color32(value, value, value, p.a);
        }
        image.SetPixels32(pixels); image.Apply();
        System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
    }
    finally { UnityEngine.Object.DestroyImmediate(image); }
    UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
}
if (old.name != "Chapter1ArenaHair")
{
    // The original fitted SageWavyBun asset envelope, recorded before replacement.
    var bounds = new UnityEngine.Bounds(new UnityEngine.Vector3(.00075651705f, -.03500001f, .022990882f),
        new UnityEngine.Vector3(.31094182f, .50400006f, .2565828f));
    var sourceBounds = template.GetComponent<UnityEngine.SkinnedMeshRenderer>().sharedMesh.bounds;
    UnityEditor.Undo.RegisterFullObjectHierarchyUndo(old.transform.parent.gameObject, "Match Chapter 1 to Arena hair");
    var copy = UnityEngine.Object.Instantiate(template.gameObject, old.transform.parent, false);
    copy.name = "Chapter1ArenaHair";
    var hair = copy.GetComponent<Tapasya.SageHairPhysics>();
    // Keep the child's fitted head-space envelope, using Arena's mesh, UVs and 32 controls.
    var scale = UnityEngine.Vector3.Scale(old.transform.localScale, new UnityEngine.Vector3(
        bounds.size.x / sourceBounds.size.x, bounds.size.y / sourceBounds.size.y, bounds.size.z / sourceBounds.size.z));
    if (scale.x < .1f || scale.y < .1f || scale.z < .1f) throw new System.Exception("Invalid hair fit scale.");
    copy.transform.localRotation = old.transform.localRotation;
    copy.transform.localScale = scale;
    copy.transform.localPosition = old.transform.localPosition + old.transform.localRotation *
        (UnityEngine.Vector3.Scale(old.transform.localScale, bounds.center) - UnityEngine.Vector3.Scale(scale, sourceBounds.center));
    var attachment = copy.transform.localPosition;
    attachment.z = -.025f; // Arena's rearward attachment covers the back of the child's scalp.
    copy.transform.localPosition = attachment;
    hair.head = old.head; hair.chest = old.chest;
    hair.bodyColliders = (Tapasya.SageHairPhysics.BodyCapsule[])old.bodyColliders.Clone();
    hair.headCenter = old.headCenter; hair.headRadii = old.headRadii;
    hair.surfaceClearance = old.surfaceClearance;
    // SageHairPhysics uses translation-only skin matrices. Bake the fit into a
    // dedicated mesh so nonuniform Transform scale cannot distort that space.
    var renderer = hair.GetComponent<UnityEngine.SkinnedMeshRenderer>();
    var mesh = UnityEngine.Object.Instantiate(renderer.sharedMesh);
    mesh.name = "Chapter1ArenaHair_Fitted";
    mesh.vertices = mesh.vertices.Select(v => UnityEngine.Vector3.Scale(v, scale)).ToArray();
    for (int i = 0; i < hair.bones.Length; i++)
    {
        hair.restPositions[i] = UnityEngine.Vector3.Scale(hair.restPositions[i], scale);
        hair.bones[i].localPosition = hair.restPositions[i];
        hair.bones[i].localRotation = UnityEngine.Quaternion.identity;
    }
    copy.transform.localScale = UnityEngine.Vector3.one;
    mesh.bindposes = renderer.bones.Select(b => b.worldToLocalMatrix * copy.transform.localToWorldMatrix).ToArray();
    mesh.RecalculateBounds(); mesh.RecalculateNormals(); mesh.RecalculateTangents();
    UnityEditor.AssetDatabase.CreateAsset(mesh, "Assets/3DModels/Chapter1_parsuram_young/Chapter1ArenaHair_Fitted.asset");
    renderer.sharedMesh = mesh;
    renderer.localBounds = new UnityEngine.Bounds(mesh.bounds.center, mesh.bounds.size + UnityEngine.Vector3.one * .12f);
    UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
    UnityEditor.EditorUtility.SetDirty(hair);
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
}
UnityEditor.AssetDatabase.SaveAssets();
var final = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Tapasya.SageHairPhysics>(true)).Single();
// User-approved Inspector default (15 November 2026). Keep the simulation active.
final.transform.localPosition = new UnityEngine.Vector3(.000812f, -.01485f, 0);
final.transform.localRotation = UnityEngine.Quaternion.identity;
final.transform.localScale = new UnityEngine.Vector3(.75f, 1, 1);
final.enabled = true;
final.fixAttachment = true;
UnityEditor.EditorUtility.SetDirty(final);
UnityEditor.EditorUtility.SetDirty(final.transform);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
var report = "Saved Chapter 1 Arena mesh/material/UVs and " + final.bones.Length + " controls; child-fitted attachment and four body capsules; saturation exactly zero in all three player hair albedo textures.";
System.IO.File.WriteAllText(backup + "/Applied.txt", report);
return report;
