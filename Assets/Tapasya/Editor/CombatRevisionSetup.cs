using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class CombatRevisionSetup
    {
        static void Move(string from, string to)
        {
            if (!AssetDatabase.LoadMainAssetAtPath(from)) return;
            string error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }
        static void Trim(ShastraCombatController player)
        {
            player.attackCombos = (player.attackCombos ?? Array.Empty<ShastraCombatController.AttackCombo>()).Where(ShastraCombatController.IsAllowedCombo).ToArray();
            EditorUtility.SetDirty(player);
        }
        public static string Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first");
            const string oldPath = "Assets/Animations/Player/Combat/Axe/Heavy Melee.fbx";
            const string newPath = "Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Neutral.fbx";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var combat = controller.layers[0].stateMachine.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            var oldClip = ShastraAnimationSetup.Clip(AssetDatabase.LoadMainAssetAtPath(oldPath) ? oldPath : "Assets/AnimationArchive/Unused/Player/Combat/Legacy/Heavy Melee.fbx");
            var overrides = AssetDatabase.FindAssets("t:AnimatorOverrideController").Select(g => AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c.runtimeAnimatorController == controller).ToArray();
            var saved = overrides.ToDictionary(c => c, c => { var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>(); c.GetOverrides(list); return list; });
            Move("Assets/AnimationArchive/Armed Base Heavy.fbx", newPath);
            var importer = (ModelImporter)AssetImporter.GetAtPath(newPath);
            SharedPlayerAvatarSetup.Configure(importer);
            importer.importCameras = importer.importLights = false;
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            foreach (var clip in clips) { clip.name = "AxeHeavy"; clip.loopTime = clip.loopPose = false; clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true; clip.keepOriginalOrientation = clip.keepOriginalPositionXZ = clip.keepOriginalPositionY = true; }
            importer.clipAnimations = clips; importer.SaveAndReimport();
            var replacement = ShastraAnimationSetup.Clip(newPath);
            if (!replacement || !replacement.humanMotion) throw new InvalidOperationException("Replacement heavy must be humanoid");
            foreach (var child in combat.states) if (child.state.motion == oldClip) { child.state.motion = replacement; EditorUtility.SetDirty(child.state); }
            foreach (var pair in saved) { pair.Key.ApplyOverrides(pair.Value.Select(p => new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(p.Key == oldClip ? replacement : p.Key, p.Value)).ToList()); EditorUtility.SetDirty(pair.Key); }
            Move(oldPath, "Assets/AnimationArchive/Unused/Player/Combat/Legacy/Heavy Melee.fbx");
            Move("Assets/Animations/Player/Combat/Axe/ArmedCounter.fbx", "Assets/Animations/Player/Combat/Parashu/Axe_3_swing_Combo.fbx");
            foreach (string guid in AssetDatabase.FindAssets("t:CombatStyle", new[] { "Assets/Resources" }))
            {
                var style = AssetDatabase.LoadAssetAtPath<CombatStyle>(AssetDatabase.GUIDToAssetPath(guid));
                if (!(style.attackCombos ?? Array.Empty<ShastraCombatController.AttackCombo>()).Any(c => !ShastraCombatController.IsAllowedCombo(c))) continue;
                string archive = "Assets/AnimationArchive/" + style.name + "LegacyCombos.asset";
                if (!AssetDatabase.LoadMainAssetAtPath(archive)) AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(style), archive);
                style.attackCombos = style.attackCombos.Where(ShastraCombatController.IsAllowedCombo).ToArray(); EditorUtility.SetDirty(style);
            }
            foreach (string name in new[] { "Judgment", "RisingWrath", "ThunderReturn", "SlashAdvance" }) Move("Assets/Tapasya/Combat/" + name + ".asset", "Assets/Tapasya/Combat/Legacy/" + name + ".asset");
            foreach (var player in UnityEngine.Object.FindObjectsByType<ShastraCombatController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { Trim(player); PrefabUtility.RecordPrefabInstancePropertyModifications(player); }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Tapasya" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset.GetComponentInChildren<ShastraCombatController>(true)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try { foreach (var player in root.GetComponentsInChildren<ShastraCombatController>(true)) Trim(player); PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var layers = controller.layers; layers[0].iKPass = true; controller.layers = layers;
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            EditorSceneManager.SaveOpenScenes();
            return "Heavy replaced; previous clip and long combos archived; counter moved; short combos retained; IK enabled.";
        }
    }
}
