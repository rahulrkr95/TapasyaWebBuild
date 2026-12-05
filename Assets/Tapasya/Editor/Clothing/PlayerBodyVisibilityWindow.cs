using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Editor
{
    public sealed class PlayerBodyVisibilityWindow : EditorWindow
    {
        const string OriginalPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Models/Armature.fbx";
        const string ParshuramPath = "Assets/3DModels/parshuram/parshuran_base_model.fbx";
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] Mesh coveredBody;
        Button toggle;
        Label status;
        ObjectField bodyField;

        [MenuItem("Tools/Tapasya/Player Body Visibility")]
        static void Open() => GetWindow<PlayerBodyVisibilityWindow>("Player Body Visibility");

        void OnEnable() => Undo.undoRedoPerformed += Refresh;
        void OnDisable() => Undo.undoRedoPerformed -= Refresh;

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.style.paddingLeft = root.style.paddingRight = 10;
            root.style.paddingTop = 10;
            root.Add(new HelpBox("Hide hips and upper legs beneath the dhoti, or restore the original body. Exit Play mode before editing. Save the scene or prefab to keep changes. Clothing and animation bones stay intact.", HelpBoxMessageType.Info));
            var field = new ObjectField("Player body") { objectType = typeof(SkinnedMeshRenderer), allowSceneObjects = true, value = body };
            bodyField = field;
            field.RegisterValueChangedCallback(e => SetBody(e.newValue as SkinnedMeshRenderer));
            root.Add(field);
            root.Add(new Button(() =>
            {
                var selected = Selection.activeGameObject;
                var player = selected ? selected.GetComponentInParent<Animator>() : null;
                var source = player ? player.gameObject : selected;
                if (!source)
                {
                    var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
                    source = stage ? stage.prefabContentsRoot : GameObject.Find("PlayerArmature");
                }
                if (source && !player) { var child = source.GetComponentInChildren<Animator>(); if (child) source = child.gameObject; }
                var found = source ? source.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == "Parshuram Body" || r.name == "Armature_Mesh") : null;
                field.value = found;
            }) { text = "Use Selected Player / Find Main Player" });
            status = new Label();
            root.Add(status);
            toggle = new Button(SwitchVisibility);
            root.Add(toggle);
            root.schedule.Execute(Refresh).Every(250);
            Refresh();
        }

        Mesh FullBody => !body ? null : AssetDatabase.LoadAllAssetsAtPath(body.name == "Parshuram Body" ? ParshuramPath : OriginalPath)
            .OfType<Mesh>().FirstOrDefault(m => body.sharedMesh && m.vertexCount == body.sharedMesh.vertexCount && m.bindposes.Length == body.bones.Length);

        void SetBody(SkinnedMeshRenderer value)
        {
            if (body != value) coveredBody = null;
            body = value;
            Refresh();
        }

        void Refresh()
        {
            if (toggle == null) return;
            if (!body)
            {
                var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
                var source = stage ? stage.prefabContentsRoot : GameObject.Find("PlayerArmature");
                body = source ? source.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .FirstOrDefault(r => r.name == "Parshuram Body" || r.name == "Armature_Mesh") : null;
            }
            bodyField?.SetValueWithoutNotify(body);
            var full = FullBody;
            coveredBody = full && body.sharedMesh != full ? body.sharedMesh : null;
            bool visible = body && body.sharedMesh == full;
            status.text = !body ? "Select the player, then click Find Main Player." : !full ? "Choose the player's body renderer; no matching original body was found." : visible ? "Hips and upper legs: visible" : "Hips and upper legs: hidden";
            toggle.text = visible ? "Hide Body Under Dhoti" : "Show Full Hips and Legs";
            toggle.SetEnabled(body && body.sharedMesh && full && !EditorApplication.isPlayingOrWillChangePlaymode);
        }

        void SwitchVisibility()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Refresh();
            if (!body || !body.sharedMesh || !FullBody) return;
            Mesh replacement;
            try { replacement = body.sharedMesh == FullBody ? CreateCoveredBody(FullBody) : FullBody; }
            catch (System.Exception error) { status.text = error.Message; Debug.LogException(error); return; }
            if (replacement.vertexCount != body.sharedMesh.vertexCount)
            {
                Debug.LogError("Body topology does not match the original player mesh.", body);
                return;
            }
            Undo.RecordObject(body, "Toggle player body visibility");
            body.sharedMesh = replacement;
            if (PrefabUtility.IsPartOfPrefabInstance(body)) PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            EditorUtility.SetDirty(body);
            if (body.gameObject.scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(body.gameObject.scene);
            SceneView.RepaintAll();
            Refresh();
        }

        Mesh CreateCoveredBody(Mesh full)
        {
            var animator = body.GetComponentInParent<Animator>();
            var dhoti = animator ? animator.GetComponentInChildren<DhotiBodyCollision>(true) : null;
            if (!dhoti || !animator.isHuman) throw new System.InvalidOperationException("Select a humanoid player with a dhoti.");
            var garment = dhoti.GetComponent<SkinnedMeshRenderer>().sharedMesh;
            if (!garment) throw new System.InvalidOperationException("The dhoti has no mesh.");
            var root = animator.transform;
            var bodyMatrix = root.worldToLocalMatrix * body.transform.localToWorldMatrix;
            var clothMatrix = root.worldToLocalMatrix * dhoti.transform.localToWorldMatrix;
            var clothPoints = garment.vertices.Select(p => clothMatrix.MultiplyPoint3x4(p)).ToArray();
            float top = clothPoints.Max(p => p.y) - .008f;
            float bottom = clothPoints.Min(p => p.y) + .03f;
            foreach (var bone in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
            {
                int index = System.Array.IndexOf(body.bones, animator.GetBoneTransform(bone));
                if (index >= 0) bottom = Mathf.Max(bottom, bodyMatrix.MultiplyPoint3x4(full.bindposes[index].inverse.MultiplyPoint3x4(Vector3.zero)).y + .025f);
            }
            var coveredBones = new System.Collections.Generic.HashSet<int>();
            foreach (var bone in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.LeftUpperLeg,
                HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
            {
                int index = System.Array.IndexOf(body.bones, animator.GetBoneTransform(bone));
                if (index >= 0) coveredBones.Add(index);
            }
            float halfWidth = clothPoints.Max(p => Mathf.Abs(p.x)) + .02f;
            var vertices = full.vertices;
            var weights = full.boneWeights;
            var covered = new bool[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = bodyMatrix.MultiplyPoint3x4(vertices[i]);
                var w = weights[i];
                float influence = (coveredBones.Contains(w.boneIndex0) ? w.weight0 : 0f)
                    + (coveredBones.Contains(w.boneIndex1) ? w.weight1 : 0f)
                    + (coveredBones.Contains(w.boneIndex2) ? w.weight2 : 0f)
                    + (coveredBones.Contains(w.boneIndex3) ? w.weight3 : 0f);
                covered[i] = p.y < top && p.y > bottom && Mathf.Abs(p.x) < halfWidth && influence > .5f;
            }
            var mask = Instantiate(full);
            mask.name = full.name + " (Hips and Upper Legs Hidden)";
            int removed = 0;
            for (int sub = 0; sub < full.subMeshCount; sub++)
            {
                var tris = full.GetTriangles(sub);
                var kept = new System.Collections.Generic.List<int>();
                for (int i = 0; i < tris.Length; i += 3)
                {
                    if (covered[tris[i]] && covered[tris[i + 1]] && covered[tris[i + 2]]) { removed++; continue; }
                    kept.Add(tris[i]); kept.Add(tris[i + 1]); kept.Add(tris[i + 2]);
                }
                mask.SetTriangles(kept, sub);
            }
            if (removed == 0) { DestroyImmediate(mask); throw new System.InvalidOperationException("No covered triangles found; body unchanged."); }
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(full, out string guid, out long id);
            string path = "Assets/3DModels/SageDhoti/BodyCovered_" + guid + "_" + id + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved)
            {
                Undo.RecordObject(saved, "Update covered body mesh");
                EditorUtility.CopySerialized(mask, saved);
                DestroyImmediate(mask);
                EditorUtility.SetDirty(saved);
            }
            else { AssetDatabase.CreateAsset(mask, path); saved = mask; }
            AssetDatabase.SaveAssets();
            return saved;
        }
    }
}

