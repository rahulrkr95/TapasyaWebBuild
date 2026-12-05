using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Tapasya.Editor
{
    public static class DeluxeAnimalSetup
    {
        const string Folder = "Assets/Tapasya/Enemies/DeluxeAnimals";
        [MenuItem("Tools/Tapasya/Apply Deluxe Boar And Bear")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != MeleeEnemySetup.ScenePath) throw new InvalidOperationException("Open arena first");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Tapasya/Enemies", "DeluxeAnimals");
            var boar = Build("Boar", "Wild_boar_prefab", "WildBoar", 1.05f, 65, 10);
            var bear = Build("Bear", "Brown_bear_prefab", "Bear", 1.55f, 110, 16);
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            for (int w = 0; w < waves.waves.Length; w++)
            {
                var wave = waves.waves[w];
                var swordsman = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab").GetComponent<EnemyAI>();
                for (int i=0;i<wave.prefabs.Length;i++) {
                    var p=wave.prefabs[i]; if(!p) continue;
                    if ((p.name=="Bear" && w<3) || (p.name=="PolearmSentinel" && w<3) || (p.name=="GreatswordBrute" && w<4) || (p.name=="WarhammerCrusher" && w<5)) wave.prefabs[i]=swordsman;
                }
                for (int i = 0; i < wave.prefabs.Length; i++)
                    if (wave.prefabs[i] && wave.prefabs[i].name == "Tiger") wave.prefabs[i] = boar;
                if (w >= 3 && !wave.prefabs.Contains(bear))
                {
                    int slot = Array.FindLastIndex(wave.prefabs, p => p && p != boar);
                    if (slot >= 0) wave.prefabs[slot] = bear;
                }
                // Move spawns into the open clearing; forest-edge spawns were difficult to approach.
                for (int i = 0; i < wave.positions.Length; i++)
                {
                    float angle = 2 * Mathf.PI * i / wave.positions.Length;
                    wave.positions[i] = new Vector3(Mathf.Cos(angle) * 6, 25.12f, Mathf.Sin(angle) * 6);
                }
            }
            EditorUtility.SetDirty(waves);
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var controllers = waves.waves.SelectMany(w=>w.prefabs).Where(p=>p).Select(p=>p.GetComponent<CharacterController>()).Append(player.GetComponent<CharacterController>()).Distinct().ToArray();
            foreach (var c in controllers)
            {
                c.detectCollisions = true; c.enableOverlapRecovery = true;
                foreach (var other in controllers) Physics.IgnoreLayerCollision(c.gameObject.layer, other.gameObject.layer, false);
                EditorUtility.SetDirty(c);
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("Deluxe animals applied: Boar in all waves; Bear from wave 4; open-clearing spawn ring.");
        }
        static AnimationClip Clip(string species, string action)
        {
            return AssetDatabase.LoadAllAssetsAtPath(AnimationAssetPaths.Resolve("Assets/Animal pack deluxe/Animations/" + species + "_" + action + ".fbx")).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        }
        static EnemyAI Build(string name, string source, string species, float height, float hp, float damage)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Animal pack deluxe/Prefabs/"+source+".prefab"));
            try
            {
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = name;
                foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true).Reverse()) UnityEngine.Object.DestroyImmediate(b);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var b in go.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(b);
                var animator = go.GetComponent<Animator>();
                var idle = Clip(species, "Idle"); idle.SampleAnimation(go, 0);
                var renderers = go.GetComponentsInChildren<SkinnedMeshRenderer>();
                Bounds bounds = renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                go.transform.localScale *= height / bounds.size.y;
                bounds = renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                // Keep feet on the controller origin without moving the root used by AI.
                foreach(Transform child in go.transform) child.position -= Vector3.up * bounds.min.y;
                string controllerPath = Folder+"/"+name+".controller";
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
                    var tree = new BlendTree { name=name+" locomotion", blendParameter="Speed", useAutomaticThresholds=false };
                    AssetDatabase.AddObjectToAsset(tree, controller); tree.AddChild(idle,0); tree.AddChild(Clip(species,"Run"),2);
                    locomotion.motion=tree; root.defaultState=locomotion;
                    var combat=root.AddStateMachine("Combat");
                    var attack=combat.AddState("Attack"); attack.motion=Clip(species,"Attack");
                    var exit=attack.AddTransition(locomotion); exit.hasExitTime=true; exit.exitTime=1; exit.duration=.1f;
                    combat.AddState("Stagger").motion=idle;
                }
                animator.runtimeAnimatorController=controller; animator.applyRootMotion=false; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                float scale=go.transform.localScale.x;
                var motor=go.AddComponent<CharacterController>();
                motor.height=height/scale; motor.radius=(name=="Bear"?.62f:.44f)/scale;
                motor.center=new Vector3(0,height*.5f/scale,0); motor.skinWidth=.025f/scale; motor.stepOffset=0;
                go.AddComponent<CombatHealth>().maximum=hp;
                go.AddComponent<EnemyDamageReceiver>();
                var bridge=go.AddComponent<CombatAnimatorBridge>(); bridge.animator=animator;
                var ai=go.AddComponent<EnemyAI>(); ai.animationBridge=bridge; ai.damage=damage;
                ai.moveSpeed=name=="Bear"?1.7f:2.1f; ai.attackRange=name=="Bear"?1.65f:1.4f; ai.detectionRange=30; ai.loseRange=40; ai.hitTiming=.55f; ai.cooldown=1.5f;
                string path=Folder+"/"+name+"Attack.asset";
                var move=AssetDatabase.LoadAssetAtPath<CombatMove>(path);
                if(!move) {move=ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move,path);}
                move.stateName="Base Layer.Combat.Attack"; move.damage=damage; move.hitStart=.55f; move.hitEnd=.65f; move.knockbackDistance=.35f; ai.attack=move; EditorUtility.SetDirty(move);
                var visuals=go.AddComponent<TigerEnemyVisuals>(); visuals.rig=go.transform.GetChild(0);
                foreach(var r in renderers) r.updateWhenOffscreen=true;
                return PrefabUtility.SaveAsPrefabAsset(go,Folder+"/"+name+".prefab").GetComponent<EnemyAI>();
            }
            finally {UnityEngine.Object.DestroyImmediate(go);}
        }
    }
}



