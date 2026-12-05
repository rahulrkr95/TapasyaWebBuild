using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class PlayerAttackAnimationSetup
    {
        public const string Folder = "Assets/Animations/Player/Combat/Axe";
        private static readonly string[] Files = {
            "Light Melle", "Light Melle - Forward", "Light Melee - Back", "Light Melee - Left", "Light Melee - Right",
            "Armed Base Heavy", "Heavy Melee - Front", "Heavy Melee - Back", "Heavy Melee - Left", "Heavy Melee - Right", "ArmedCounter"
        };
        private static readonly string[] States = {
            "AxeLight", "AxeLightForward", "AxeLightBack", "AxeLightLeft", "AxeLightRight",
            "AxeHeavy", "AxeHeavyForward", "AxeHeavyBack", "AxeHeavyLeft", "AxeHeavyRight", "AxeCounter"
        };
        [MenuItem("Tools/Tapasya/Use New Player Axe Attacks")]
        public static string Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Animations/Player/Combat", "Axe");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var root = controller.layers[0].stateMachine;
            var combat = root.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            var previous = combat.states.Where(s => s.state.motion is AnimationClip).ToDictionary(s => s.state.name, s => (AnimationClip)s.state.motion);
            var overrides = AssetDatabase.FindAssets("t:AnimatorOverrideController").Select(g => AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c.runtimeAnimatorController == controller).ToArray();
            var saved = overrides.ToDictionary(c => c, c => { var list = new List<KeyValuePair<AnimationClip, AnimationClip>>(); c.GetOverrides(list); return list; });
            var clips = new AnimationClip[Files.Length];
            for (int i = 0; i < Files.Length; i++)
            {
                string path = AnimationPath(Files[i]);
                string source = "Assets/AnimationArchive/" + Files[i] + ".fbx";
                if (!AssetDatabase.LoadMainAssetAtPath(path))
                {
                    string error = AssetDatabase.MoveAsset(source, path);
                    if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                }
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                SharedPlayerAvatarSetup.Configure(importer);
                importer.importCameras = importer.importLights = false;
                var settings = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
                foreach (var clip in settings)
                {
                    clip.name = States[i]; clip.loopTime = clip.loopPose = false;
                    clip.lockRootRotation = clip.lockRootPositionXZ = clip.lockRootHeightY = true;
                    clip.keepOriginalOrientation = true; clip.keepOriginalPositionXZ = true; clip.keepOriginalPositionY = true;
                }
                importer.clipAnimations = settings; importer.SaveAndReimport();
                clips[i] = ShastraAnimationSetup.Clip(path);
                var avatar = importer.sourceAvatar;
                if (!avatar || !avatar.isHuman || !avatar.isValid) throw new InvalidOperationException("Invalid humanoid: " + path);
                SetState(combat, root, States[i], clips[i]);
            }
            // Directional lights share the original neutral clip; right mirrors left.
            SetState(combat, root, "AxeLightRight", clips[0]);
            combat.states.First(s => s.state.name == "AxeLightRight").state.mirror = true;
            // Normal Light1-3 use this state after the input remapping below.
            SetState(combat, root, "AxeLightLeft", ShastraAnimationSetup.Clip(
                "Assets/Animations/Player/Combat/Parashu/Axe_Light_Neutral.fbx"));
            var replacement = new Dictionary<AnimationClip, AnimationClip>();
            foreach (var name in new[] { "Light1", "Light2", "Light3" }) Replace(combat, root, previous, replacement, name, clips[0]);
            Replace(combat, root, previous, replacement, "Heavy", clips[5]);
            SetState(combat, root, "CounterKick", ShastraAnimationSetup.Clip(CounterAnimationSetup.KickPath));
            SetState(combat, root, "CounterJab", ShastraAnimationSetup.Clip(CounterAnimationSetup.JabPath));
            combat.states.First(s => s.state.name == "CounterKick").state.speed = 1f;
            combat.states.First(s => s.state.name == "CounterJab").state.speed = 1f;
            Replace(combat, root, previous, replacement, "SlashAdvance", clips[6]);
            var legacyLight = AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
            if (legacyLight) replacement[legacyLight] = clips[0];
            foreach (var pair in saved)
            {
                var remapped = new Dictionary<AnimationClip, AnimationClip>();
                foreach (var entry in pair.Value)
                    if (entry.Value) remapped[replacement.TryGetValue(entry.Key, out var clip) ? clip : entry.Key] = entry.Value;
                var serialized = new SerializedObject(pair.Key);
                serialized.FindProperty("m_Controller").objectReferenceValue = controller;
                var entries = serialized.FindProperty("m_Clips"); entries.arraySize = remapped.Count;
                int index = 0;
                foreach (var entry in remapped)
                {
                    var item = entries.GetArrayElementAtIndex(index++);
                    item.FindPropertyRelative("m_OriginalClip").objectReferenceValue = entry.Key;
                    item.FindPropertyRelative("m_OverrideClip").objectReferenceValue = entry.Value;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pair.Key);
            }
            string[] moveNames = { "Light1", "Advancing light", "Retreating light", "Left sweeping light", "Right sweeping light", "Heavy", "Advancing heavy", "Guarded heavy", "Left heavy sweep", "Right heavy sweep" };
            // Input assignments: swap the back attacks and forward light / axe counter.
            int[] moveStates = { 3, 10, 7, 0, 4, 5, 6, 2, 8, 9 };
            for (int i = 0; i < moveNames.Length; i++) ConfigureMove("Assets/Tapasya/Combat/Moves/" + moveNames[i] + ".asset", States[moveStates[i]]);
            ConfigureMove("Assets/Tapasya/Combat/Moves/Light2.asset", States[3]);
            ConfigureMove("Assets/Tapasya/Combat/Moves/Light3.asset", States[3]);
            const string counterPath = "Assets/Resources/CombatStyles/AxeCounter.asset";
            var axeCounter = AssetDatabase.LoadAssetAtPath<CombatMove>(counterPath);
            if (!axeCounter) { axeCounter = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(axeCounter, counterPath); }
            axeCounter.damage = 24; axeCounter.knockbackDistance = 1.65f; axeCounter.knockdownDuration = 1.8f;
            ConfigureMove(counterPath, States[1]);
            ConfigureMove("Assets/Tapasya/Combat/SlashAdvance.asset", States[6]);
            AxeHeavyForwardInPlaceSetup.Apply();
            RpgLightCombatSetup.Apply();
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            var candidates = replacement.Keys.Select(AssetDatabase.GetAssetPath).Distinct().ToArray();
            var removed = RemoveUnreferenced(candidates);
            return "Installed 11 humanoid player axe clips; preserved " + overrides.Length + " enemy overrides; deleted " + removed.Length + " unused replaced FBX files: " + string.Join(", ", removed);
        }
        private static string AnimationPath(string originalName)
        {
            switch (originalName)
            {
                case "Armed Base Heavy": return "Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Neutral.fbx";
                case "Light Melee - Back": return "Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Backward.fbx";
                case "Heavy Melee - Left": return "Assets/AnimationArchive/Unused/Player/Combat/Parashu/Axe_Heavy_Left.fbx";
                case "Heavy Melee - Right": return "Assets/AnimationArchive/Unused/Player/Combat/Parashu/Axe_Heavy_Right.fbx";
                case "Heavy Melee - Back": return "Assets/Animations/Player/Combat/Parashu/Axe_360_jump_pound.fbx";
                case "ArmedCounter": return "Assets/Animations/Player/Combat/Parashu/Axe_3_swing_Combo.fbx";
                case "Light Melle - Forward": return "Assets/Animations/Player/Combat/Parashu/Rising Cleave.fbx";
                case "Light Melle": return "Assets/Animations/Player/Combat/Parashu/Axe_Light_Legacy.fbx";
                case "Light Melee - Left": return "Assets/AnimationArchive/Unused/Player/Combat/Axe/Legacy/Axe_Light_Left_Legacy.fbx";
                case "Light Melee - Right": return "Assets/AnimationArchive/Unused/Player/Combat/Axe/Legacy/Axe_Light_Right_Legacy.fbx";
                case "Heavy Melee - Front": return "Assets/AnimationArchive/Unused/Player/Combat/Axe/Source/Axe_Heavy_Forward_Source.fbx";
                default: throw new InvalidOperationException("Unknown axe animation: " + originalName);
            }
        }
        private static void SetState(AnimatorStateMachine combat, AnimatorStateMachine root, string name, AnimationClip clip)
        {
            var state = combat.states.FirstOrDefault(s => s.state.name == name).state;
            if (!state) state = combat.AddState(name);
            state.motion = clip; state.speed = 1; state.mirror = false; EditorUtility.SetDirty(state);
            if (state.transitions.Length == 0)
            {
                var exit = state.AddTransition(root.defaultState); exit.hasExitTime = false; exit.hasFixedDuration = true; exit.duration = .08f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive"); exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatBlock");
            }
        }
        private static void Replace(AnimatorStateMachine combat, AnimatorStateMachine root, Dictionary<string, AnimationClip> previous, Dictionary<AnimationClip, AnimationClip> map, string name, AnimationClip clip)
        {
            if (previous.TryGetValue(name, out var old) && old && old != clip) map[old] = clip;
            SetState(combat, root, name, clip);
        }
        private static void ConfigureMove(string path, string state)
        {
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(path);
            if (!move) throw new InvalidOperationException("Missing move " + path);
            move.stateName = "Base Layer.Combat." + state; move.playbackSpeed = 1;
            move.useBodyHitbox = false; move.dualAxes = false;
            // Forward-heavy timing belongs to the saved, manually edited clip.
            if (state != "AxeHeavyForward") { move.hitStart = .25f; move.hitEnd = .65f; }
            EditorUtility.SetDirty(move);
        }
        private static string[] RemoveUnreferenced(string[] candidates)
        {
            var used = new HashSet<string>();
            var paths = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p) && !candidates.Contains(p)).ToArray();
            foreach (string path in paths)
                foreach (string dependency in AssetDatabase.GetDependencies(path, false))
                    if (candidates.Contains(dependency)) used.Add(dependency);
            var removed = candidates.Where(p => p.StartsWith("Assets/Animations/Player/Combat/") && !p.StartsWith(Folder + "/") && !used.Contains(p)).ToArray();
            Directory.CreateDirectory("Artifacts/AnimationReview");
            File.WriteAllLines("Artifacts/AnimationReview/replaced-animation-cleanup.txt", candidates.Select(p => (used.Contains(p) ? "KEPT (referenced): " : "UNUSED: ") + p));
            foreach (string path in removed) if (!AssetDatabase.DeleteAsset(path)) throw new InvalidOperationException("Could not delete " + path);
            AssetDatabase.SaveAssets(); return removed;
        }
    }
}
