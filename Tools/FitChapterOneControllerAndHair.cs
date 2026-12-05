if (UnityEngine.Application.isPlaying) throw new System.Exception("Run in Edit mode.");
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity");
if (!scene.isLoaded) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
var player = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Tapasya.Combat.ShastraCombatController>(true)).Single();
var controller = player.GetComponent<UnityEngine.CharacterController>();
var movement = player.GetComponent<StarterAssets.ThirdPersonController>();
var hair = player.GetComponentInChildren<Tapasya.SageHairPhysics>(true);
var animator = player.GetComponentInChildren<UnityEngine.Animator>();
UnityEditor.Undo.RecordObjects(new UnityEngine.Object[] { controller, movement, hair }, "Fit Chapter 1 capsule and hair physics");
controller.height = 1.2f; controller.radius = .16f; controller.center = new UnityEngine.Vector3(0, .6f, 0);
controller.skinWidth = .015f; controller.stepOffset = .18f;
movement.GroundedRadius = .16f; movement.GroundedOffset = -.08f;
const string childStylePath = "Assets/Tapasya/Combat/Chapter1/UnarmedStyle.asset";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Tapasya/Combat/Chapter1"))
    UnityEditor.AssetDatabase.CreateFolder("Assets/Tapasya/Combat", "Chapter1");
var childStyle = UnityEditor.AssetDatabase.LoadAssetAtPath<Tapasya.Combat.CombatStyle>(childStylePath);
if (!childStyle)
{
    childStyle = UnityEngine.Object.Instantiate(UnityEngine.Resources.Load<Tapasya.Combat.CombatStyle>("CombatStyles/BareFists"));
    childStyle.name = "Chapter 1 Unarmed Style";
    UnityEditor.AssetDatabase.CreateAsset(childStyle, childStylePath);
}
childStyle.lungeReach = .6f;
player.unarmedStyle = childStyle;
UnityEditor.EditorUtility.SetDirty(childStyle);
UnityEditor.EditorUtility.SetDirty(player);
UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(player);
UnityEditor.AssetDatabase.SaveAssets();
hair.damping = .45f; hair.stiffness = 550; hair.maxDisplacement = .012f;
hair.preserveAnchoredVertices = true; hair.fixAttachment = true;
var head = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Head);
var chest = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Chest);
var spine = animator.GetBoneTransform(UnityEngine.HumanBodyBones.Spine);
var upper = animator.GetBoneTransform(UnityEngine.HumanBodyBones.UpperChest);
if (!upper) upper = chest;
var left = animator.GetBoneTransform(UnityEngine.HumanBodyBones.LeftUpperArm);
var right = animator.GetBoneTransform(UnityEngine.HumanBodyBones.RightUpperArm);
var up = (head.position - chest.position).normalized;
var side = (right.position - left.position).normalized;
var forward = UnityEngine.Vector3.Cross(side, up).normalized;
if (UnityEngine.Vector3.Dot(forward, player.transform.forward) < 0) forward = -forward;
float size = UnityEngine.Vector3.Distance(left.position, right.position) / .36f;
var colliders = new System.Collections.Generic.List<Tapasya.SageHairPhysics.BodyCapsule>();
void Capsule(string name, UnityEngine.Transform bone, UnityEngine.Vector3 a, UnityEngine.Vector3 b, float radius)
{
    var s = bone.lossyScale;
    float scale = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z));
    colliders.Add(new Tapasya.SageHairPhysics.BodyCapsule { name = name, bone = bone,
        start = bone.InverseTransformPoint(a), end = bone.InverseTransformPoint(b), radius = radius * size / scale });
}
var top = (left.position + right.position) * .5f - up * (.055f * size);
Capsule("Chest", chest, spine.position + forward * (.025f * size), top + forward * (.025f * size), .135f);
Capsule("Upper back", upper, chest.position - forward * (.045f * size), top - forward * (.045f * size), .135f);
Capsule("Left shoulder", left, left.position + side * (.07f * size), left.position - side * (.065f * size), .085f);
Capsule("Right shoulder", right, right.position - side * (.07f * size), right.position + side * (.065f * size), .085f);
hair.bodyColliders = colliders.ToArray(); hair.head = head; hair.chest = chest;
foreach (var component in new UnityEngine.Component[] { controller, movement, hair })
{
    UnityEditor.EditorUtility.SetDirty(component);
    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(component);
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "Saved Chapter 1: height 1.2, radius 0.16, centered at 0.6; ground probe fitted; Arena spring tuning and four child-fitted hair/body capsules. Hairstyle transform and mesh preserved.";
