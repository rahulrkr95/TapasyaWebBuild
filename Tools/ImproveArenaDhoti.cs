if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Exit Play mode first");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.name != "ForestArena") throw new System.Exception("Open Arena first");
var r = UnityEngine.Object.FindObjectsByType<UnityEngine.SkinnedMeshRenderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None).First(x => x.name == "SageDhoti");
const string path = "Assets/Tapasya/Combat/ArenaCharacter/MobileSageDhoti.asset";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path)) throw new System.Exception("Already applied; restore original before rerunning");
var original = r.sharedMesh;
var mesh = UnityEngine.Object.Instantiate(original);
mesh.name = "MobileSageDhoti";
var bones = r.bones.ToList();
var bindposes = mesh.bindposes.ToList();
var folds = new UnityEngine.Transform[3];
for (int i=0; i<3; i++)
{
    var go = new UnityEngine.GameObject(new[] {"DhotiFoldCenter", "DhotiFoldLeft", "DhotiFoldRight"}[i]);
    UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Add Arena dhoti fold");
    go.transform.SetParent(bones[0], false);
    folds[i] = go.transform;
    bones.Add(go.transform);
    bindposes.Add(bindposes[0]);
}
var vertices = mesh.vertices;
var weights = mesh.boneWeights;
var bounds = mesh.bounds;
for (int i=0; i<vertices.Length; i++)
{
    var v = vertices[i];
    float down = UnityEngine.Mathf.InverseLerp(bounds.max.y, bounds.min.y, v.y);
    float hanging = UnityEngine.Mathf.SmoothStep(0f, 1f, UnityEngine.Mathf.InverseLerp(.18f, .85f, down));
    float center = UnityEngine.Mathf.Exp(-UnityEngine.Mathf.Pow((v.x-bounds.center.x) / .085f, 2f));
    var old = weights[i];
    var influence = new float[8];
    influence[old.boneIndex0] += old.weight0;
    influence[old.boneIndex1] += old.weight1;
    influence[old.boneIndex2] += old.weight2;
    influence[old.boneIndex3] += old.weight3;
    // Preserve authored side weights; soften only the center's opposing-leg stretch.
    for (int j=1; j<5; j++)
    {
        float transfer = influence[j] * center * hanging * .35f;
        influence[j] -= transfer;
        influence[0] += transfer;
    }
    int fold = center > .45f ? 5 : (v.x < bounds.center.x ? 6 : 7);
    float swayWeight = influence[0] * hanging * .65f;
    influence[0] -= swayWeight;
    influence[fold] += swayWeight;
    var order = Enumerable.Range(0, 8).OrderByDescending(j=>influence[j]).Take(4).ToArray();
    float sum = order.Sum(j=>influence[j]);
    int remaining = 16;
    for (int j=1; j<4; j++)
    {
        int units = UnityEngine.Mathf.Min(remaining, UnityEngine.Mathf.RoundToInt(influence[order[j]] / sum * 16f));
        influence[order[j]] = units / 16f;
        remaining -= units;
    }
    influence[order[0]] = remaining / 16f;
    sum = 1f;
    weights[i] = new UnityEngine.BoneWeight {boneIndex0=order[0],weight0=influence[order[0]]/sum,
        boneIndex1=order[1],weight1=influence[order[1]]/sum,boneIndex2=order[2],weight2=influence[order[2]]/sum,
        boneIndex3=order[3],weight3=influence[order[3]]/sum};
}
mesh.boneWeights = weights;
mesh.bindposes = bindposes.ToArray();
UnityEditor.AssetDatabase.CreateAsset(mesh, path);
UnityEditor.Undo.RecordObject(r, "Improve Arena dhoti");
r.sharedMesh = mesh;
r.bones = bones.ToArray();
r.quality = UnityEngine.SkinQuality.Bone4;
r.localBounds = new UnityEngine.Bounds(bounds.center, bounds.size + UnityEngine.Vector3.one * .16f);
var sway = UnityEditor.Undo.AddComponent<Tapasya.DhotiMobileSway>(r.gameObject);
sway.garment = r;
sway.motionRoot = r.GetComponentInParent<UnityEngine.Animator>().transform;
sway.folds = folds;
var collision = UnityEditor.Undo.AddComponent<Tapasya.DhotiBodyCollision>(r.gameObject);
collision.enabled = false;
collision.sourceMesh = mesh;
collision.animator = r.GetComponentInParent<UnityEngine.Animator>();
collision.useMobileBudget = true;
collision.collisionPasses = 2;
collision.collisionUpdatesPerSecond = 30;
collision.thighRadius = .09f;
collision.shinRadius = .07f;
collision.clearance = .006f;
collision.hipRadii = new UnityEngine.Vector2(.14f, .11f);
collision.maximumBodyCorrection = .015f;
collision.enabled = true;
UnityEditor.EditorUtility.SetDirty(sway);
UnityEditor.EditorUtility.SetDirty(collision);
r.sharedMesh = mesh;
UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(r);
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
collision.enabled = false;
collision.enabled = true;
return new {original=UnityEditor.AssetDatabase.GetAssetPath(original), mesh=path, vertices=mesh.vertexCount, bones=bones.Count};
