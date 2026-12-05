using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ShastraAnimationSetup
    {
        public const string ControllerPath = "Assets/Animations/Player/ShastraCombat.controller";
        public const string WeaponPath = "Assets/Tapasya/Weapons/Parashu/BattleAxe.prefab";
        public static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(AnimationAssetPaths.Resolve(path)).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        [MenuItem("Tools/Tapasya/Integrate Imported Combat Animations")]
        public static void Install()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            if (!player) throw new InvalidOperationException("Open ForestArena first.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller)
            {
                if (!AssetDatabase.CopyAsset("Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller", ControllerPath)) throw new InvalidOperationException("Cannot copy locomotion controller.");
                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            }
            foreach (var name in new[] { "CombatActive", "CombatBlock" })
                if (!controller.parameters.Any(p => p.name == name)) controller.AddParameter(name, AnimatorControllerParameterType.Bool);
            var root = controller.layers[0].stateMachine;
            var combat = root.stateMachines.FirstOrDefault(s => s.stateMachine.name == "Combat").stateMachine;
            if (!combat) combat = root.AddStateMachine("Combat", new Vector3(600, 0));
            var paths = new[] { "Axe/Light Melle", "Axe/Light Melle", "Axe/Light Melle", "Axe/Heavy Melee", "Dodge/Standing Dodge Forward", "Defense/Axe_Block" };
            var names = new[] { "Light1", "Light2", "Light3", "Heavy", "Dodge", "Block" };
            for (int i = 0; i < names.Length; i++)
            {
                var state = combat.states.FirstOrDefault(s => s.state.name == names[i]).state;
                if (!state) state = combat.AddState(names[i], new Vector3(250, i * 65));
                state.motion = Clip("Assets/Animations/Player/Combat/" + paths[i] + ".fbx");
                state.speed = 1f;
                if (state.transitions.Length == 0)
                {
                    var exit = state.AddTransition(root.defaultState); exit.hasExitTime = false; exit.duration = .08f; exit.hasFixedDuration = true;
                    exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
                    exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatBlock");
                }
            }
            var block = combat.states.First(s => s.state.name == "Block").state;
            if (!root.anyStateTransitions.Any(t => t.destinationState == block))
            {
                var enter = root.AddAnyStateTransition(block); enter.hasExitTime = false; enter.duration = .1f; enter.hasFixedDuration = true; enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0, "CombatBlock"); enter.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
            }
            var animator = player.GetComponent<Animator>(); Undo.RecordObject(animator, "Assign combat controller"); animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
            EquipRealAxe(player.gameObject);
            var starts = new[] { .27f, .35f, .50f }; var ends = new[] { .46f, .67f, .82f };
            for (int i = 0; i < 3; i++) { player.lightCombo[i].hitStart = starts[i]; player.lightCombo[i].hitEnd = ends[i]; EditorUtility.SetDirty(player.lightCombo[i]); }
            player.heavy.hitStart = .25f; player.heavy.hitEnd = .43f; EditorUtility.SetDirty(player.heavy);
            EditorUtility.SetDirty(controller); PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            PrefabUtility.SaveAsPrefabAssetAndConnect(player.gameObject, "Assets/Tapasya/Prefabs/ShastraPlayer.prefab", InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(player.gameObject.scene); EditorSceneManager.SaveScene(player.gameObject.scene);
            Debug.Log("Imported Humanoid combat clips, locomotion controller copy and real battle axe configured.");
        }
        public static void EquipRealAxe(GameObject player)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPath);
            if (!weapon)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Snake3D/Battle Axe/Prefabs/axe.prefab");
                if (!source) throw new InvalidOperationException("Imported battle axe prefab missing.");
                var root = new GameObject("Battle Axe");
                try
                {
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
                    // Source shaft runs along Y, from -.36 to +.58m. Put the lower grip at the hand.
                    visual.transform.localPosition = new Vector3(0, .20f, 0);
                    var original = visual.GetComponent<Renderer>().sharedMaterial;
                    var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "BattleAxeURP" };
                    material.SetTexture("_BaseMap", original.mainTexture); material.SetColor("_BaseColor", original.color);
                    if (original.HasProperty("_BumpMap")) { material.SetTexture("_BumpMap", original.GetTexture("_BumpMap")); material.EnableKeyword("_NORMALMAP"); }
                    material.SetFloat("_Metallic", .65f); material.SetFloat("_Smoothness", .4f);
                    AssetDatabase.CreateAsset(material, "Assets/Tapasya/Weapons/Parashu/BattleAxeURP.mat");
                    visual.GetComponent<Renderer>().sharedMaterial = material;
                    foreach (var collider in root.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
                    weapon = PrefabUtility.SaveAsPrefabAsset(root, WeaponPath);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            var mount = player.GetComponent<HandWeaponMount>();
            if (!mount || !mount.grip) { ParashuSetup.Equip(player); mount = player.GetComponent<HandWeaponMount>(); }
            Undo.RecordObject(mount, "Equip real battle axe"); mount.weaponPrefab = weapon;
            mount.localPosition = new Vector3(.035f, -.085f, 0);
            mount.localEulerAngles = new Vector3(90, 180, 0);
            Undo.RecordObject(mount.grip, "Align axe with palm");
            mount.grip.localPosition = mount.localPosition;
            mount.grip.localRotation = Quaternion.Euler(mount.localEulerAngles);
            PrefabUtility.RecordPrefabInstancePropertyModifications(mount.grip);
            for (int i = mount.grip.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(mount.grip.GetChild(i).gameObject);
            var equipped = (GameObject)PrefabUtility.InstantiatePrefab(weapon, mount.grip); equipped.transform.localPosition = Vector3.zero; equipped.transform.localRotation = Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(equipped, "Equip battle axe"); EditorUtility.SetDirty(mount); PrefabUtility.RecordPrefabInstancePropertyModifications(mount);
            var hitbox = player.GetComponent<WeaponHitbox>();
            Undo.RecordObject(hitbox, "Attach blade damage volume"); hitbox.volumeRoot = equipped.transform;
            hitbox.center = new Vector3(.08f, .64f, 0); hitbox.halfExtents = new Vector3(.23f, .18f, .1f);
            EditorUtility.SetDirty(hitbox); PrefabUtility.RecordPrefabInstancePropertyModifications(hitbox);
        }
    }
}
