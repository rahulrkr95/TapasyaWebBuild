using System;
using System.Linq;
using Tapasya.Combat;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Tapasya.Editor
{
    public static class MeleeEnemySetup
    {
        public const string ScenePath = "Assets/Tapasya/Scenes/ForestArena.unity";
        const string Root = "Assets/Tapasya/Enemies";
        const string Package = "Assets/Kevin Iglesias/Human Animations/";
        const string Combat = Package + "Animations/Male/Combat/";
        const string Weapons = Package + "Unity Demo Scenes/Human Melee Animations/Prefabs/Weapons/";
        public static readonly string[] Names = { "Swordsman", "GreatswordBrute", "PolearmSentinel", "WarhammerCrusher", "BareFistBrawler" };
        static readonly string[] Attacks = { "1H/HumanM@Attack1H01_R", "2H/HumanM@Attack2H01", "Polearm/HumanM@AttackPolearm01", "2H/HumanM@Attack2H04", "Unarmed/HumanM@AttackPunch01_R" };
        static readonly string[] Idles = { "1H/HumanM@CombatIdle1H01", "2H/HumanM@CombatIdle2H01", "Polearm/HumanM@CombatIdlePolearm01", "2H/HumanM@CombatIdle2H01", "HumanM@CombatIdle01" };
        static readonly string[] WeaponNames = { "Human_Sword", "Human_Greatsword", "Human_Polearm", "Human_Warhammer", null };
        static readonly Color[] Colors = { new Color(.2f,.45f,.95f), new Color(.65f,.25f,.85f), new Color(.1f,.7f,.35f), new Color(.9f,.45f,.08f), new Color(.9f,.75f,.15f) };
        static readonly float[] Damages = { 12, 24, 16, 30, 7 }, Ranges = { 1.7f, 2.1f, 2.7f, 2, 1.3f }, Cooldowns = { 1, 1.9f, 1.45f, 2.3f, 1.2f }, Speeds = { 1.35f, .95f, 1.1f, .85f, 1.6f }, Health = { 70, 110, 85, 130, 55 };
        public static string PrefabPath(int i) => Root + "/" + Names[i] + ".prefab";
        static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(AnimationAssetPaths.Resolve(path + ".fbx")).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        static void Folder(string parent, string name) { if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name); }

        [MenuItem("Tools/Tapasya/Create Melee Enemy Variants")]
        public static void Create()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene first.");
            Folder("Assets/Tapasya", "Enemies"); Folder(Root, "Materials");
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Package + "Unity Demo Scenes/Human Melee Animations/Prefabs/Characters/HumanM_Dummy_Red.prefab");
            if (!basePrefab) throw new InvalidOperationException("Human Melee package character is missing.");
            for (int i = 0; i < Names.Length; i++)
            {
                var go = UnityEngine.Object.Instantiate(basePrefab); go.name = Names[i];
                try
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    var animator = go.GetComponent<Animator>();
                    animator.applyRootMotion = false;
                    var motor = go.AddComponent<CharacterController>();
                    motor.height = 1.8f; motor.center = new Vector3(0, .9f, 0); motor.radius = .3f; motor.skinWidth = .04f;
                    go.AddComponent<CombatHealth>(); go.AddComponent<EnemyDamageReceiver>();
                    var bridge = go.AddComponent<CombatAnimatorBridge>(); bridge.animator = animator;
                    var enemyAI = go.AddComponent<EnemyAI>(); enemyAI.animationBridge = bridge;
                    string controllerPath = Root + "/" + Names[i] + ".overrideController";
                    var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(controllerPath);
                    if (!controller)
                    {
                        controller = new AnimatorOverrideController(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ShastraAnimationSetup.ControllerPath));
                        AssetDatabase.CreateAsset(controller, controllerPath);
                    }
                    controller["Axe_Light_01"] = Clip(Combat + Attacks[i]);
                    controller["Idle"] = Clip(Combat + Idles[i]);
                    controller["Axe_Block"] = Clip(Combat + "HumanM@CombatDamage01");
                    EditorUtility.SetDirty(controller); animator.runtimeAnimatorController = controller;
                    var mount = go.GetComponent<HandWeaponMount>();
                    if (mount && mount.grip) for (int n = mount.grip.childCount - 1; n >= 0; n--) UnityEngine.Object.DestroyImmediate(mount.grip.GetChild(n).gameObject);
                    if (i == 4) { if (mount) UnityEngine.Object.DestroyImmediate(mount); }
                    else
                    {
                        if (!mount) mount = go.AddComponent<HandWeaponMount>();
                        if (!mount.grip)
                        {
                            mount.grip = new GameObject("EnemyWeaponGrip").transform;
                            mount.grip.SetParent(animator.GetBoneTransform(HumanBodyBones.RightHand), false);
                        }
                        var weapon = AssetDatabase.LoadAssetAtPath<GameObject>(Weapons + WeaponNames[i] + ".prefab");
                        if (!weapon) throw new InvalidOperationException("Weapon missing: " + WeaponNames[i]);
                        mount.weaponPrefab = weapon;
                        // Copy the package's weapon socket relative to its humanoid right hand.
                        var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Package + "Unity Demo Scenes/Human Melee Animations/Prefabs/Characters/HumanM_Dummy_Red - Greatsword.prefab");
                        var hand = reference.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
                        var socket = reference.GetComponentsInChildren<Transform>(true).First(t => t.name == "B-handProp.R");
                        mount.localPosition = hand.InverseTransformPoint(socket.position);
                        mount.localEulerAngles = (Quaternion.Inverse(hand.rotation) * socket.rotation).eulerAngles;
                        mount.grip.localPosition = mount.localPosition; mount.grip.localEulerAngles = mount.localEulerAngles;
                        var visual = (GameObject)PrefabUtility.InstantiatePrefab(weapon, mount.grip);
                        visual.transform.localPosition = Vector3.zero; visual.transform.localRotation = Quaternion.identity;
                        foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
                        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                        {
                            var materials = renderer.sharedMaterials;
                            for (int slot = 0; slot < materials.Length; slot++) materials[slot] = WeaponMaterial(materials[slot]);
                            renderer.sharedMaterials = materials;
                        }
                        // Equip reuses the populated grip and caches finger poses at spawn.
                    }
                    foreach (var renderer in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        var materials = renderer.sharedMaterials;
                        for (int slot = 0; slot < materials.Length; slot++)
                        {
                            string path = Root + "/Materials/Human_" + Names[i] + "_" + slot + ".mat";
                            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                            if (!material)
                            {
                                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                                material.SetTexture("_BaseMap", materials[slot].mainTexture);
                                material.SetFloat("_Smoothness", .3f);
                                AssetDatabase.CreateAsset(material, path);
                            }
                            material.SetColor("_BaseColor", Colors[i]); material.enableInstancing = true; EditorUtility.SetDirty(material); materials[slot] = material;
                        }
                        renderer.sharedMaterials = materials;
                    }
                    string movePath = Root + "/" + Names[i] + "Attack.asset";
                    var move = AssetDatabase.LoadAssetAtPath<CombatMove>(movePath);
                    if (!move) { move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, movePath); }
                    move.stateName = "Base Layer.Combat.Light1"; move.damage = Damages[i]; move.cooldown = Cooldowns[i]; move.playbackSpeed = i == 4 ? .65f : 1; move.hitStart = .4f; move.hitEnd = move.hitStart + .1f; move.unblockable = i == 1 || i == 3; EditorUtility.SetDirty(move);
                    // Scale the real clip so the visible windup offers a reliable reaction window.
                    move.playbackSpeed = Mathf.Min(move.playbackSpeed, Clip(Combat + Attacks[i]).length * move.hitStart / (move.unblockable ? 1.05f : .85f));
                    var ai = go.GetComponent<EnemyAI>(); ai.attack = move; ai.damage = Damages[i]; ai.attackRange = Ranges[i]; ai.cooldown = Cooldowns[i]; ai.moveSpeed = Speeds[i]; ai.hitTiming = move.hitStart; ai.target = null;
                    go.GetComponent<CombatHealth>().maximum = Health[i];
                    PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(i));
                }
                finally { UnityEngine.Object.DestroyImmediate(go); }
            }
            AssetDatabase.SaveAssets();
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("ForestArena scene is missing. Restore it before creating enemy variants.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var old in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            for (int i = 0; i < Names.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(i)), scene);
                instance.transform.position = player.transform.position + new Vector3((i - 2) * 4, 0, 9);
                instance.transform.rotation = Quaternion.Euler(0, 180, 0);
                instance.GetComponent<EnemyAI>().target = player;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform); PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<EnemyAI>());
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            EnemyWaveSetup.Configure();
            Debug.Log("Created five melee enemies: Swordsman, Greatsword Brute, Polearm Sentinel, Warhammer Crusher, Bare-Fist Brawler.");
        }
        static Material WeaponMaterial(Material source)
        {
            if (!source || source.shader.name.StartsWith("Universal Render Pipeline/")) return source;
            string path = Root + "/Materials/Weapon_" + source.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap", source.mainTexture); material.SetColor("_BaseColor", source.color);
                material.SetFloat("_Metallic", .45f); material.SetFloat("_Smoothness", .35f); material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }
    }
}
