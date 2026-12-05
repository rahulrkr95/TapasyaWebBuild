using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class GiantArenaSetup
    {
        private const string Pack = "Assets/Kevin Iglesias/Characters/Humanoid Giant/";
        private const string Root = "Assets/Tapasya/Enemies/";
        private const string PrefabPath = Root + "ArenaGiant.prefab";
        private const string SlamAnimation = "Assets/Animations/Enemies/Humanoid/Male/Combat/2H/HumanM@Attack2H03.fbx";

        [MenuItem("Tools/Tapasya/Configure Arena Giants")]
        public static void Configure()
        {
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (Application.isPlaying || active.isDirty)
                throw new InvalidOperationException("Save the active scene and exit Play Mode first.");
            var scene = active.path == MeleeEnemySetup.ScenePath ? active : EditorSceneManager.OpenScene(MeleeEnemySetup.ScenePath);
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            if (!waves || waves.waves.Length != 10)
                throw new InvalidOperationException("Expected the ten-wave Forest Arena controller.");
            AssignEncounters(waves, BuildPrefab());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Forest Arena could not be saved.");
            Debug.Log("Configured Forest Arena giant encounters for waves 5 and 10.");
        }

        internal static void AssignEncounters(EnemyWaveController waves, EnemyAI giant)
        {
            waves.bossEncounters = new[]
            {
                Encounter(5, "Arena Giant", waves.waves[4], giant, 0),
                Encounter(10, "Twin Giants", waves.waves[9], giant, 0, 3)
            };
        }

        internal static EnemyAI LoadPrefab() => AssetDatabase.LoadAssetAtPath<EnemyAI>(PrefabPath);

        private static EnemyWaveController.BossEncounter Encounter(int waveNumber, string name, EnemyWaveController.Wave source, EnemyAI giant, params int[] slots)
        {
            var center = source.positions.Aggregate(Vector3.zero, (sum, position) => sum + position) / source.positions.Length;
            var positions = slots.Select(slot => source.positions[slot]).ToArray();
            return new EnemyWaveController.BossEncounter
            {
                waveNumber = waveNumber,
                phase = new EnemyWaveController.Wave
                {
                    name = name,
                    prefab = giant,
                    positions = positions,
                    rotations = positions.Select(position => Quaternion.LookRotation(center - position)).ToArray(),
                    groupSize = positions.Length
                }
            };
        }

        private static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(Pack + "Animations/" + path + ".fbx")
            .OfType<AnimationClip>().First(clip => !clip.name.StartsWith("__preview__"));

        private static EnemyAI BuildPrefab()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "Models/GiantDummy.fbx");
            if (!model || !model.GetComponent<Animator>() || !model.GetComponent<Animator>().avatar.isHuman)
                throw new InvalidOperationException("The giant model needs its imported humanoid avatar.");

            const string controllerPath = Root + "ArenaGiant.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                controller.AddParameter("MotionSpeed", AnimatorControllerParameterType.Float);
                controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
                controller.AddParameter("CombatActive", AnimatorControllerParameterType.Bool);
                var layer = controller.layers[0].stateMachine;
                var locomotion = layer.AddState("Idle Walk Run Blend");
                layer.defaultState = locomotion;
                var motion = new BlendTree { name = "Giant Locomotion", blendParameter = "Speed", useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(motion, controller);
                motion.AddChild(Clip("Giant@Idle01"), 0);
                motion.AddChild(Clip("Movement/Walk/Giant@Walk01 - Forward"), 2);
                motion.AddChild(Clip("Movement/Run/Giant@Run01 - Forward"), 5);
                locomotion.motion = motion;
                locomotion.speedParameter = "MotionSpeed";
                locomotion.speedParameterActive = true;
                var combat = layer.AddStateMachine("Combat");
                var attack = combat.AddState("Light1");
                attack.motion = Clip("Combat/Giant@UnarmedAttack01");
                var resume = attack.AddTransition(locomotion);
                resume.hasExitTime = false;
                resume.duration = .1f;
                resume.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
                var slam = combat.AddState("Slam");
                slam.motion = AssetDatabase.LoadAllAssetsAtPath(SlamAnimation).OfType<AnimationClip>()
                    .First(clip => !clip.name.StartsWith("__preview__"));
                var slamEnd = slam.AddTransition(locomotion);
                slamEnd.hasExitTime = false;
                slamEnd.duration = .1f;
                slamEnd.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
                var stagger = combat.AddState("Stagger");
                stagger.motion = Clip("Combat/Giant@Damage01");
                var staggerEnd = stagger.AddTransition(locomotion);
                staggerEnd.hasExitTime = true;
                staggerEnd.exitTime = .95f;
                staggerEnd.duration = .1f;
            }

            var heavy = AssetDatabase.LoadAssetAtPath<CombatMove>(Root + "ArenaGiantSlam.asset");
            if (!heavy) throw new InvalidOperationException("The arena giant slam move is missing.");

            const string attackPath = Root + "ArenaGiantPunch.asset";
            var punch = AssetDatabase.LoadAssetAtPath<CombatMove>(attackPath);
            if (!punch)
            {
                punch = ScriptableObject.CreateInstance<CombatMove>();
                punch.stateName = "Base Layer.Combat.Light1";
                punch.playbackSpeed = 1;
                punch.hitStart = .47f;
                punch.hitEnd = .56f;
                punch.knockbackDistance = 1.2f;
                punch.knockbackDuration = .25f;
                AssetDatabase.CreateAsset(punch, attackPath);
            }

            const string materialPath = Root + "Materials/ArenaGiant.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>(Pack + "Demo Scene/Materials/GiantDummy.mat");
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap", source.mainTexture);
                material.SetFloat("_Smoothness", .25f);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            var instance = UnityEngine.Object.Instantiate(model);
            try
            {
                instance.name = "Arena Giant";
                var animator = instance.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                var renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                }
                instance.transform.localScale *= 3.6f / bounds.size.y;
                var motor = instance.AddComponent<CharacterController>();
                var scale = instance.transform.localScale.y;
                motor.height = 3.6f / scale;
                motor.center = Vector3.up * motor.height * .5f;
                motor.radius = .65f / scale;
                motor.skinWidth = .06f / scale;
                instance.AddComponent<CombatHealth>().maximum = 360;
                instance.AddComponent<EnemyDamageReceiver>();
                var bridge = instance.AddComponent<CombatAnimatorBridge>();
                bridge.animator = animator;
                var enemy = instance.AddComponent<EnemyAI>();
                enemy.animationBridge = bridge;
                enemy.attack = punch;
                enemy.heavyAttack = heavy;
                enemy.heavyAttackProbability = .45f;
                enemy.heavyGuardBreakChance = 0;
                enemy.hitTiming = punch.hitStart;
                enemy.damage = 28;
                enemy.moveSpeed = 2.3f;
                enemy.turnSpeed = 210;
                enemy.attackRange = 2.65f;
                enemy.detectionRange = 45;
                enemy.loseRange = 60;
                enemy.cooldown = 1.8f;
                enemy.minimumAttackWindup = .8f;
                enemy.obstacleLookAhead = 2;
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
                AssetDatabase.SaveAssets();
                return prefab.GetComponent<EnemyAI>();
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
