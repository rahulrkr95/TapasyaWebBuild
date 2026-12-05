void Configure(UnityEngine.GameObject root)
{
    var animator = root.GetComponentInChildren<UnityEngine.Animator>();
    var hair = root.GetComponentsInChildren<Tapasya.SageHairPhysics>(true).Single();
    var chest = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Chest);
    var spine = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Spine);
    var upper = animator.GetBoneTransform(UnityEngine.HumanBodyBones.UpperChest);
    if (!upper) upper = chest;
    var left = animator.GetBoneTransform(UnityEngine.HumanBodyBones.LeftUpperArm);
    var right = animator.GetBoneTransform(UnityEngine.HumanBodyBones.RightUpperArm);
    var head = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Head);
    if (!chest || !spine || !left || !right || !head) throw new System.Exception("Missing humanoid body bones");
    var up = (head.position - chest.position).normalized;
    var side = (right.position - left.position).normalized;
    var forward = UnityEngine.Vector3.Cross(side, up).normalized;
    if (UnityEngine.Vector3.Dot(forward, root.transform.forward) < 0) forward = -forward;
    float size = UnityEngine.Vector3.Distance(left.position, right.position) / .36f;
    var list = new System.Collections.Generic.List<Tapasya.SageHairPhysics.BodyCapsule>();
    void Add(string name, UnityEngine.Transform bone, UnityEngine.Vector3 a, UnityEngine.Vector3 b, float radius)
    {
        var s = bone.lossyScale;
        float scale = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z));
        list.Add(new Tapasya.SageHairPhysics.BodyCapsule { name = name, bone = bone,
            start = bone.InverseTransformPoint(a), end = bone.InverseTransformPoint(b), radius = radius * size / scale });
    }
    var top = (left.position + right.position) * .5f - up * (.055f * size);
    Add("Chest", chest, spine.position + forward * (.025f * size), top + forward * (.025f * size), .135f);
    Add("Upper back", upper, chest.position - forward * (.045f * size), top - forward * (.045f * size), .135f);
    Add("Left shoulder", left, left.position + side * (.07f * size), left.position - side * (.065f * size), .085f);
    Add("Right shoulder", right, right.position - side * (.07f * size), right.position + side * (.065f * size), .085f);
    hair.bodyColliders = list.ToArray();
    hair.head = head; hair.chest = chest;
    hair.preserveAnchoredVertices = true;
    hair.fixAttachment = true;
    var p = hair.transform.localPosition; p.z = -.025f; hair.transform.localPosition = p;
    UnityEditor.EditorUtility.SetDirty(hair);
    UnityEditor.EditorUtility.SetDirty(hair.transform);
}
if (UnityEngine.Application.isPlaying) throw new System.Exception("Edit mode required");
var path = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
var prefab = UnityEditor.PrefabUtility.LoadPrefabContents(path);
try { Configure(prefab); UnityEditor.PrefabUtility.SaveAsPrefabAsset(prefab, path); }
finally { UnityEditor.PrefabUtility.UnloadPrefabContents(prefab); }
foreach (var hair in UnityEngine.Object.FindObjectsByType<Tapasya.SageHairPhysics>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)
    .Where(h => h.name == "ArenaPlayerHair" && h.gameObject.scene.path.EndsWith("ForestArena.unity")))
{
    Configure(hair.GetComponentInParent<UnityEngine.Animator>().gameObject);
    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(hair);
    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(hair.transform);
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hair.gameObject.scene);
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(hair.gameObject.scene);
}
return "Saved four bone-attached body capsules and fixed attachment at local Z -0.025 in prefab and arena.";
