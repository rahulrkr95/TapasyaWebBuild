// Execute through Unity's eval command. Preserve the artist's saved hair transform.
var prefabPath = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
var prefab = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
try
{
    var hair = prefab.GetComponentsInChildren<UnityEngine.Transform>(true).Single(t => t.name == "ArenaPlayerHair");
    var head = hair.parent;
    var filter = hair.GetComponent<UnityEngine.MeshFilter>();
    if (!filter) throw new System.Exception("Expected the manually fitted hair mesh.");
    var materials = hair.GetComponent<UnityEngine.MeshRenderer>().sharedMaterials;
    var mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
    mesh.name = "ArenaPlayerHair_Animated";
    var vertices = mesh.vertices;
    var headFromHair = head.worldToLocalMatrix * hair.localToWorldMatrix;
    var hairFromHead = headFromHair.inverse;
    const int sectors = 8, levels = 4;
    float bottom = vertices.Min(v => headFromHair.MultiplyPoint3x4(v).y);
    const float attachment = .015f;
    float step = (attachment - bottom) / levels;
    var rest = new UnityEngine.Vector3[sectors * levels];
    var bones = new UnityEngine.Transform[rest.Length + 1];
    bones[0] = hair;
    for (int s = 0; s < sectors; s++)
    {
        float angle = s * UnityEngine.Mathf.PI * 2 / sectors;
        for (int j = 0; j < levels; j++)
        {
            int k = s * levels + j;
            rest[k] = hairFromHead.MultiplyPoint3x4(new UnityEngine.Vector3(UnityEngine.Mathf.Cos(angle) * .12f, attachment - (j + 1) * step, UnityEngine.Mathf.Sin(angle) * .12f));
            bones[k + 1] = new UnityEngine.GameObject("HairLock_" + (s + 1) + "_" + (j + 1)).transform;
            bones[k + 1].SetParent(hair, false);
            bones[k + 1].localPosition = rest[k];
        }
    }
    var weights = new UnityEngine.BoneWeight[vertices.Length];
    for (int i = 0; i < vertices.Length; i++)
    {
        var v = headFromHair.MultiplyPoint3x4(vertices[i]);
        float level = UnityEngine.Mathf.Clamp((attachment - v.y) / step, 0, levels);
        int sector = (UnityEngine.Mathf.RoundToInt(UnityEngine.Mathf.Atan2(v.z, v.x) / (UnityEngine.Mathf.PI * 2 / sectors)) + sectors) % sectors;
        int lo = UnityEngine.Mathf.FloorToInt(level), hi = UnityEngine.Mathf.Min(lo + 1, levels);
        weights[i] = new UnityEngine.BoneWeight { boneIndex0 = lo == 0 ? 0 : 1 + sector * levels + lo - 1, boneIndex1 = hi == 0 ? 0 : 1 + sector * levels + hi - 1, weight0 = 1 - (level - lo), weight1 = level - lo };
    }
    mesh.boneWeights = weights;
    mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * hair.localToWorldMatrix).ToArray();
    var meshPath = "Assets/3DModels/new hair/ArenaPlayerHair_Animated.asset";
    if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath)) throw new System.Exception("Animated hair asset already exists; inspect before overwriting.");
    UnityEditor.AssetDatabase.CreateAsset(mesh, meshPath);
    UnityEngine.Object.DestroyImmediate(hair.GetComponent<UnityEngine.MeshRenderer>());
    UnityEngine.Object.DestroyImmediate(filter);
    var renderer = hair.gameObject.AddComponent<UnityEngine.SkinnedMeshRenderer>();
    renderer.sharedMesh = mesh;
    renderer.sharedMaterials = materials;
    renderer.bones = bones;
    renderer.rootBone = hair;
    renderer.localBounds = new UnityEngine.Bounds(mesh.bounds.center, mesh.bounds.size + UnityEngine.Vector3.one * .12f);
    var physics = hair.gameObject.AddComponent<Tapasya.SageHairPhysics>();
    physics.bones = bones.Skip(1).ToArray();
    physics.restPositions = rest;
    physics.head = head;
    physics.chest = prefab.GetComponentInChildren<UnityEngine.Animator>().GetBoneTransform(UnityEngine.HumanBodyBones.Chest);
    physics.preserveAnchoredVertices = true;
    physics.maxDisplacement = .025f;
    physics.damping = .25f;
    physics.stiffness = 120f;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
    UnityEditor.AssetDatabase.SaveAssets();
    return new { hair = hair.name, position = hair.localPosition.ToString("F6"), rotation = hair.localEulerAngles.ToString("F6"), scale = hair.localScale.ToString("F6"), renderers = hair.GetComponents<UnityEngine.Renderer>().Length, bones = bones.Length, vertices = mesh.vertexCount };
}
finally { UnityEditor.PrefabUtility.UnloadPrefabContents(prefab); }
