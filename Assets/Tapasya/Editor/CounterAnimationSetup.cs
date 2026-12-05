using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class CounterAnimationSetup
    {
        public const string KickPath = "Assets/Animations/Player/Combat/Unarmed/Counter_Kick.fbx";
        public const string JabPath = "Assets/Animations/Player/Combat/Parashu/Counter_AxeJab.fbx";
        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            Folder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
        private static void Move(string source, string destination)
        {
            if (!AssetDatabase.LoadMainAssetAtPath(source)) return;
            string error = AssetDatabase.MoveAsset(source, destination);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }
        [MenuItem("Tools/Tapasya/Integrate Kick and Jab Counter")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            Folder("Assets/Animations/Player/Combat/Counter");
            Folder("Assets/Animations/Player/Locomotion");
            Move("Assets/Animations/Armature@Standing Melee Kick.fbx", KickPath);
            Move("Assets/Animations/Armature@Unarmed Walk Back.fbx", "Assets/Animations/Player/Locomotion/Walk_Backward.fbx");
            Move("Assets/Animations/Armature@Left Strafe Walking.fbx", "Assets/Animations/Player/Locomotion/Strafe_Left.fbx");
            Move("Assets/Animations/Armature@Right Strafe Walking.fbx", "Assets/Animations/Player/Locomotion/Strafe_Right.fbx");
            ConfigureClip(KickPath, "Counter Kick");
            ConfigureClip(JabPath, "Counter Axe Jab");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var root = controller.layers[0].stateMachine;
            var combat = root.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            State(combat, root, "CounterKick", ShastraAnimationSetup.Clip(KickPath), 1.8f);
            State(combat, root, "CounterJab", ShastraAnimationSetup.Clip(JabPath), 1f);
            var kick = MoveAsset("CounterKick", 12, .32f, .56f, .68f);
            kick.useBodyHitbox = true; kick.hitBone = HumanBodyBones.RightFoot;
            kick.bodyHitCenter = Vector3.zero; kick.bodyHitHalfExtents = new Vector3(.23f, .23f, .3f);
            kick.knockbackDistance = .85f; kick.knockbackDuration = .16f;
            kick.knockdownDuration = 1.8f;
            var jab = MoveAsset("CounterJab", 24, .36f, .5f, .8f);
            jab.playbackSpeed = 1.55f;
            jab.entryBlendDuration = .09f;
            jab.useBodyHitbox = false;
            jab.knockbackDistance = 1.65f; jab.knockbackDuration = .22f;
            jab.knockdownDuration = 1.8f;
            EditorUtility.SetDirty(kick); EditorUtility.SetDirty(jab);
            const string prefabPath = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Assign(prefab.GetComponent<ShastraCombatController>(), kick, jab);
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            foreach (var player in UnityEngine.Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None))
            {
                Undo.RecordObject(player, "Assign kick and jab counter"); Assign(player, kick, jab);
                PrefabUtility.RecordPrefabInstancePropertyModifications(player);
                EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
                EditorSceneManager.SaveScene(player.gameObject.scene);
            }
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            DefenseImpactSetup.Apply();
            Debug.Log("Counter configured: unarmed kick; armed axe counters. Animation GUIDs preserved.");
        }
        private static void Assign(ShastraCombatController player, CombatMove kick, CombatMove jab)
        {
            player.counter = jab; player.counterAlternative = null;
            if (player.weaponStyle)
            {
                player.weaponStyle.counter = jab; player.weaponStyle.counterAlternative = null;
                EditorUtility.SetDirty(player.weaponStyle);
            }
            if (player.unarmedStyle)
            {
                player.unarmedStyle.counter = kick; player.unarmedStyle.counterAlternative = null;
                EditorUtility.SetDirty(player.unarmedStyle);
            }
            EditorUtility.SetDirty(player);
        }
        public static void ApplyCounterRoles()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var kick = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Combat/CounterKick.asset");
            var jab = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Combat/CounterJab.asset");
            const string path = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assign(prefab.GetComponent<ShastraCombatController>(), kick, jab);
            PrefabUtility.SavePrefabAsset(prefab);
            foreach (var player in UnityEngine.Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None))
            {
                Assign(player, kick, jab);
                PrefabUtility.RecordPrefabInstancePropertyModifications(player);
                EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
                EditorSceneManager.SaveScene(player.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Counter roles: unarmed kick; armed axe jab. Rising cleave is the held axe attack.");
        }
        private static CombatMove MoveAsset(string name, float damage, float start, float end, float chain)
        {
            string path = "Assets/Tapasya/Combat/" + name + ".asset";
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(path);
            if (!move) { move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, path); }
            move.name = name; move.stateName = "Base Layer.Combat." + name;
            move.damage = damage; move.hitStart = start; move.hitEnd = end; move.comboStart = chain;
            move.cooldown = .2f; move.unblockable = false;
            return move;
        }
        private static void ConfigureClip(string path, string name)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = name; clip.loopTime = false; clip.loopPose = false;
                clip.lockRootRotation = true; clip.keepOriginalOrientation = true;
                clip.lockRootPositionXZ = true; clip.keepOriginalPositionXZ = true;
                clip.lockRootHeightY = true; clip.keepOriginalPositionY = true;
            }
            importer.clipAnimations = clips; importer.SaveAndReimport();
        }
        private static void State(AnimatorStateMachine combat, AnimatorStateMachine root, string name, AnimationClip clip, float speed)
        {
            var state = combat.states.FirstOrDefault(s => s.state.name == name).state;
            if (!state) state = combat.AddState(name);
            state.motion = clip; state.speed = speed;
            if (state.transitions.Length == 0)
            {
                var exit = state.AddTransition(root.defaultState);
                exit.hasExitTime = false; exit.hasFixedDuration = true; exit.duration = .08f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatBlock");
            }
        }
    }
}
