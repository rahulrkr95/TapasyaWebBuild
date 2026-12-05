using System;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class AxeHeavyForwardInPlaceSetup
    {
        public const string SourcePath = "Assets/AnimationArchive/Unused/Player/Combat/Axe/Source/Axe_Heavy_Forward_Source.fbx";
        public const string ClipPath = "Assets/AnimationArchive/Unused/Player/Combat/Parashu/Axe_Heavy_Forward_InPlace.anim";
        const string ControllerPath = "Assets/Animations/Player/ShastraCombat.controller";

        [MenuItem("Tools/Tapasya/Make Forward Heavy In Place")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before editing the clip.");
            var source = AssetDatabase.LoadAllAssetsAtPath(SourcePath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            bool created = !clip;
            if (created)
            {
                clip = UnityEngine.Object.Instantiate(source); clip.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(clip, ClipPath);
            }
            // Existing clips are authored assets: preserve their keys, duration and settings.
            if (created) clip.name = "Axe_Heavy_Forward_InPlace";
            int flattened = 0;
            foreach (var binding in created ? AnimationUtility.GetCurveBindings(clip) : Array.Empty<EditorCurveBinding>())
            {
                if (binding.type != typeof(Animator) || binding.path != "" ||
                    (binding.propertyName != "RootT.x" && binding.propertyName != "RootT.z")) continue;
                var original = AnimationUtility.GetEditorCurve(source, binding);
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, source.length, original.Evaluate(0)));
                flattened++;
            }
            if (created && flattened != 2) throw new InvalidOperationException("Expected both humanoid horizontal root curves.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            foreach (var state in AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<AnimatorState>())
                if (state.motion == source || state.name == "AxeHeavyForward") { state.motion = clip; EditorUtility.SetDirty(state); }
            foreach (string path in new[] { "Assets/Tapasya/Combat/Moves/Advancing heavy.asset", "Assets/Tapasya/Combat/SlashAdvance.asset" })
            {
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>(path);
                move.inPlace = true; EditorUtility.SetDirty(move);
            }
            if (created) EditorUtility.SetDirty(clip);
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            Validate();
            Debug.Log("AXE HEAVY FORWARD IN PLACE PASS: saved clip connected and validated; existing animation edits preserved.");
        }

        public static void Validate()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (!clip || !clip.humanMotion || clip.length <= 0) throw new InvalidOperationException("Invalid saved in-place clip.");
            int horizontalCurves = 0;
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                bool horizontal = binding.type == typeof(Animator) && binding.path == "" && (binding.propertyName == "RootT.x" || binding.propertyName == "RootT.z");
                if (!horizontal) continue;
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                float expected = curve.Evaluate(0);
                for (int i = 0; i <= 220; i++)
                {
                    float t = clip.length * i / 220;
                    if (Mathf.Abs(curve.Evaluate(t) - expected) > .00001f) throw new InvalidOperationException("Horizontal motion in saved clip: " + binding.propertyName);
                }
                horizontalCurves++;
            }
            if (horizontalCurves != 2) throw new InvalidOperationException("Expected both humanoid horizontal root curves.");
            var scene = EditorSceneManager.NewPreviewScene();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var animator = actor.GetComponent<Animator>(); animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            try
            {
                animator.Rebind();
                Vector3 first = Vector3.zero; float drift = 0;
                for (int i = 0; i <= 110; i++)
                {
                    animator.SetBool("CombatActive", true); animator.Play("Base Layer.Combat.AxeHeavyForward", 0, Mathf.Min(.9999f, i / 110f)); animator.Update(0);
                    Vector3 body = animator.bodyPosition; body.y = 0;
                    if (i == 0) first = body;
                    drift = Mathf.Max(drift, Vector3.Distance(first, body));
                }
                if (drift > .005f) throw new InvalidOperationException("Horizontal body drift remains: " + drift);
                Directory.CreateDirectory("Artifacts/AxeHeavyForwardInPlaceReview");
                File.WriteAllText("Artifacts/AxeHeavyForwardInPlaceReview/clip-validation.txt", $"PASS: saved authored clip validated; horizontal curves constant over 221 samples; current duration {clip.length:F3}s; evaluated humanoid horizontal drift {drift:F6}m over 111 poses.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
