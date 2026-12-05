using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class ShastraSetup
    {
        public const string Root = "Assets/Tapasya";

        private static void Folders()
        {
            foreach (var path in new[] { "Input", "Combat/Moves", "Scenes", "Prefabs", "Animations/Combat/Light", "Animations/Combat/Heavy", "Animations/Combat/Dodge", "Animations/Combat/Defense" })
                Directory.CreateDirectory(Root + "/" + path);
            AssetDatabase.Refresh();
        }
        private static InputActionAsset InputAsset()
        {
            string path = Root + "/Input/Shastra.inputactions";
            var existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            if (existing) return existing;
            var source = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Starter Assets/Runtime/InputSystem/StarterAssets.inputactions");
            var asset = Object.Instantiate(source); asset.name = "Shastra";
            var map = asset.FindActionMap("Player", true);
            Add(map, "LightAttack", "<Keyboard>/j", "<Gamepad>/rightShoulder");
            Add(map, "HeavyAttack", "<Keyboard>/e", "<Gamepad>/rightTrigger");
            Add(map, "Dodge", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            Add(map, "Block", "<Keyboard>/k", "<Gamepad>/leftShoulder");
            File.WriteAllText(path, asset.ToJson()); Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        }
        private static void Add(InputActionMap map, string name, string keyboard, string gamepad)
        {
            var action = map.AddAction(name, InputActionType.Button);
            action.AddBinding(keyboard, groups: "KeyboardMouse"); action.AddBinding(gamepad, groups: "Gamepad");
        }
        private static CombatMove Move(string name, float damage)
        {
            string path = Root + "/Combat/Moves/" + name + ".asset";
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(path);
            if (move) return move;
            move = ScriptableObject.CreateInstance<CombatMove>(); move.stateName = "Base Layer.Combat." + name; move.damage = damage;
            if (name == "Heavy") { move.cooldown = .4f; move.hitStart = .4f; move.hitEnd = .6f; }
            if (name == "Dodge") move.cooldown = .35f;
            AssetDatabase.CreateAsset(move, path); return move;
        }
        private static T Ensure<T>(GameObject go) where T : Component
        { return go.GetComponent<T>() ?? Undo.AddComponent<T>(go); }
        public static void Install(GameObject go)
        {
            if (!go || !go.GetComponent<ThirdPersonController>() || !go.GetComponent<Animator>())
                throw new System.InvalidOperationException("Select the Humanoid Starter Assets player root.");
            Folders();
            var input = go.GetComponent<PlayerInput>(); Undo.RecordObject(input, "Assign Shastra input clone"); input.actions = InputAsset();
            var health = Ensure<CombatHealth>(go);
            var combat = Ensure<ShastraCombatController>(go);
            var bridge = Ensure<CombatAnimatorBridge>(go);
            var hitbox = Ensure<WeaponHitbox>(go);
            Ensure<StarterCombatMovementAdapter>(go); Ensure<CombatInput>(go);
            Undo.RecordObjects(new Object[] { combat, bridge, hitbox }, "Configure Shastra combat");
            bridge.animator = go.GetComponent<Animator>();
            combat.animationBridge = bridge; combat.hitbox = hitbox;
            combat.lightCombo = new[] { Move("Light1", 12), Move("Light2", 16), Move("Light3", 22) };
            combat.heavy = Move("Heavy", 35); combat.dodge = Move("Dodge", 0);
            bool wired = false;
            for (int i = 0; i < hitbox.onParried.GetPersistentEventCount(); i++)
                wired |= hitbox.onParried.GetPersistentTarget(i) == combat && hitbox.onParried.GetPersistentMethodName(i) == nameof(combat.Interrupt);
            if (!wired) UnityEditor.Events.UnityEventTools.AddPersistentListener(hitbox.onParried, combat.Interrupt);
            ParashuSetup.Equip(go);
            var integrated = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ShastraAnimationSetup.ControllerPath);
            if (integrated) { bridge.animator.runtimeAnimatorController = integrated; ShastraAnimationSetup.EquipRealAxe(go); }
            PrefabUtility.RecordPrefabInstancePropertyModifications(input);
            EditorUtility.SetDirty(combat); EditorUtility.SetDirty(bridge); EditorUtility.SetDirty(hitbox);
            EditorSceneManager.MarkSceneDirty(go.scene); AssetDatabase.SaveAssets();
        }
        [MenuItem("Tools/Tapasya/Install Shastra on Selected Player")]
        private static void InstallSelected() { Install(Selection.activeGameObject); }
    }
}
