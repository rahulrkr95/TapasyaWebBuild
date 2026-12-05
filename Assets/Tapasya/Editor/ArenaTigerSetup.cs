using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ArenaTigerSetup
    {
        public const string PrefabPath = "Assets/Tapasya/Resources/Tiger.prefab";
        const string Folder = "Assets/Tapasya/Enemies/TigerAssets";
        const string Model = "Assets/ithappy/Animals_FREE/Prefabs/Tiger_001.prefab";

        [MenuItem("Tools/Tapasya/Add Arena Tiger And Stones")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != MeleeEnemySetup.ScenePath) throw new InvalidOperationException("Open the Arena first.");
            var tiger = BuildTiger();
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            Undo.RecordObject(waves, "Add tiger to arena waves");
            // Preserve existing counts and timings. Introduce it after the first brawler.
            for (int i = 0; i < waves.waves.Length; i++)
            {
                var wave = waves.waves[i];
                if (wave.prefabs == null) continue;
                int slot = i == 0 ? 1 : Array.FindIndex(wave.prefabs, e => e && e.name == "BareFistBrawler");
                if (slot >= 0 && slot < wave.prefabs.Length) wave.prefabs[slot] = tiger;
            }
            EditorUtility.SetDirty(waves);
            PlaceStones();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static EnemyAI BuildTiger()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Tapasya/Enemies", "TigerAssets");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            try
            {
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = "Tiger";
                // Input requires CreatureMover, so remove the dependent component first.
                foreach (var behaviour in go.GetComponents<MonoBehaviour>().Reverse()) UnityEngine.Object.DestroyImmediate(behaviour);
                var animator = go.GetComponent<Animator>();
                var idle = Clip("idle"); var run = Clip("run");
                var bite = CreateBite(go, idle);
                string controllerPath = Folder + "/TigerCombat.controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (!controller)
                {
                    controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                    controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                    controller.AddParameter("MotionSpeed", AnimatorControllerParameterType.Float);
                    controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
                    controller.AddParameter("CombatActive", AnimatorControllerParameterType.Bool);
                    var root = controller.layers[0].stateMachine;
                    var locomotion = root.AddState("Idle Walk Run Blend");
                    var tree = new BlendTree { name = "Tiger locomotion", blendParameter = "Speed", useAutomaticThresholds = false };
                    AssetDatabase.AddObjectToAsset(tree, controller);
                    tree.AddChild(idle, 0); tree.AddChild(run, 2); locomotion.motion = tree;
                    root.defaultState = locomotion;
                    var combat = root.AddStateMachine("Combat");
                    var attack = combat.AddState("Bite"); attack.motion = bite;
                    var exit = attack.AddTransition(locomotion); exit.hasExitTime = true; exit.exitTime = 1; exit.duration = .1f;
                    var stagger = combat.AddState("Stagger"); stagger.motion = idle;
                }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var motor = go.GetComponent<CharacterController>();
                motor.height = 1.2f; motor.radius = .48f; motor.center = new Vector3(0, .65f, .05f);
                motor.stepOffset = .25f; motor.skinWidth = .04f;
                var health = go.AddComponent<CombatHealth>(); health.maximum = 65;
                go.AddComponent<EnemyDamageReceiver>();
                var bridge = go.AddComponent<CombatAnimatorBridge>(); bridge.animator = animator;
                var ai = go.AddComponent<EnemyAI>(); ai.animationBridge = bridge;
                ai.damage = 10; ai.moveSpeed = 1.9f; ai.attackRange = 1.9f; ai.cooldown = 1.35f;
                ai.minimumAttackWindup = .85f; ai.hitTiming = .6f; ai.detectionRange = 30; ai.loseRange = 40;
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>(Folder + "/TigerBite.asset");
                if (!move) { move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, Folder + "/TigerBite.asset"); }
                move.stateName = "Base Layer.Combat.Bite"; move.damage = 10; move.hitStart = .6f; move.hitEnd = .7f;
                move.knockbackDistance = .35f; ai.attack = move; EditorUtility.SetDirty(move);
                var visuals = go.AddComponent<TigerEnemyVisuals>();
                visuals.rig = go.GetComponentsInChildren<Transform>().First(t => t.name == "Tiger_001_rig");
                foreach (var renderer in go.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.updateWhenOffscreen = true;
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
                return prefab.GetComponent<EnemyAI>();
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/ithappy/Animals_FREE/Meshes/Tiger_001.fbx")
            .OfType<AnimationClip>().First(c => c.name == "Tiger_001_" + name);

        static AnimationClip CreateBite(GameObject model, AnimationClip idle)
        {
            string path = "Assets/Animations/Enemies/Animals/Tiger/TigerBite.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path); if (existing) return existing;
            var clip = new AnimationClip { name = "Tiger Bite", frameRate = 30 };
            var bones = model.GetComponentsInChildren<Transform>().Where(t => t != model.transform).ToArray();
            var curves = bones.Select(t => Enumerable.Range(0, 7).Select(_ => new AnimationCurve()).ToArray()).ToArray();
            for (int frame = 0; frame <= 42; frame++)
            {
                float time = frame / 30f, phase = time / 1.4f;
                idle.SampleAnimation(model, 0);
                float windup = Mathf.Sin(Mathf.Clamp01(phase / .5f) * Mathf.PI * .5f);
                float bite = phase < .5f ? 0 : Mathf.Sin(Mathf.Clamp01((phase - .5f) / .5f) * Mathf.PI);
                foreach (var bone in bones)
                {
                    if (bone.name == "spine.010") bone.localRotation *= Quaternion.Euler(-12 * windup + 26 * bite, 0, 0);
                    if (bone.name == "jaw") bone.localRotation *= Quaternion.Euler(phase < .6f ? 26 * windup : 26 * (1 - Mathf.Clamp01((phase - .6f) / .12f)), 0, 0);
                    if (bone.name == "spine.007") bone.localPosition += new Vector3(0, -.06f * windup, .22f * bite);
                }
                for (int i = 0; i < bones.Length; i++)
                {
                    var p = bones[i].localPosition; var q = bones[i].localRotation;
                    float[] values = { p.x, p.y, p.z, q.x, q.y, q.z, q.w };
                    for (int n = 0; n < 7; n++) curves[i][n].AddKey(time, values[n]);
                }
            }
            string[] properties = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int i = 0; i < bones.Length; i++)
                for (int n = 0; n < 7; n++)
                    clip.SetCurve(AnimationUtility.CalculateTransformPath(bones[i], model.transform), typeof(Transform), properties[n], curves[i][n]);
            clip.EnsureQuaternionContinuity(); AssetDatabase.CreateAsset(clip, path);
            idle.SampleAnimation(model, 0);
            return clip;
        }

        static void PlaceStones()
        {
            const string groupName = "Arena playable stones";
            var root = GameObject.Find(groupName);
            if (root && root.transform.childCount > 0) return;
            if (!root) root = new GameObject(groupName);
            Undo.RegisterCreatedObjectUndo(root, "Place arena stones");
            Vector2[] sites = { new Vector2(-5,-8), new Vector2(5,-6), new Vector2(-8,-2), new Vector2(7,2), new Vector2(-6,5), new Vector2(5,7), new Vector2(-11,-7), new Vector2(10,-9), new Vector2(-10,9), new Vector2(10,10), new Vector2(-3,10), new Vector2(12,0) };
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            var excluded = waves.waves.SelectMany(w => w.positions).Append(player.transform.position).ToArray();
            Physics.SyncTransforms();
            for (int i = 0; i < sites.Length; i++)
            {
                var pos = new Vector3(sites[i].x, 25, sites[i].y);
                if (excluded.Any(p => new Vector2(p.x - pos.x, p.z - pos.z).sqrMagnitude < 4)) continue;
                var hits = Physics.RaycastAll(pos + Vector3.up * 10, Vector3.down, 20, ~0, QueryTriggerInteraction.Ignore);
                var ground = hits.Where(h => h.collider.name.IndexOf("clearing", StringComparison.OrdinalIgnoreCase) >= 0 || h.collider.name.Contains("ground") || h.collider.name.Contains("Floor"))
                    .OrderByDescending(h => h.point.y).FirstOrDefault();
                if (!ground.collider) continue;
                string assetName = "UNS_Standard_Rock_0" + (i % 5 + 1);
                string path = AssetDatabase.FindAssets(assetName + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("/" + assetName + ".prefab"));
                var rock = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                rock.name = "Playable stone " + (i + 1); rock.transform.SetParent(root.transform);
                rock.transform.rotation = Quaternion.Euler(0, i * 137.5f, 0);
                var renderers = rock.GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                float width = i % 3 == 0 ? 1.2f : .7f;
                rock.transform.localScale *= width / Mathf.Max(bounds.size.x, bounds.size.z);
                bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                rock.transform.position += ground.point - new Vector3(bounds.center.x, bounds.min.y + .05f, bounds.center.z);
                foreach (var filter in rock.GetComponentsInChildren<MeshFilter>())
                    if (filter.sharedMesh && !filter.GetComponent<Collider>()) filter.gameObject.AddComponent<MeshCollider>();
                foreach (var t in rock.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
            }
        }
    }
}
