using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Tapasya.Editor
{
    public static class CombatPolishSetup
    {
        static AnimationClip Clip(string suffix) => AssetDatabase.FindAssets("t:Model").Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)).SelectMany(AssetDatabase.LoadAllAssetsAtPath)
            .OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first");
            foreach (string name in new[] { "Boar", "Bear" })
            {
                string species = name == "Boar" ? "WildBoar" : "Bear";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Tapasya/Enemies/DeluxeAnimals/" + name + ".controller");
                var root = controller.layers[0].stateMachine;
                var locomotion = root.states.First(s => s.state.name == "Idle Walk Run Blend").state;
                var tree = (BlendTree)locomotion.motion;
                tree.children = new[] {
                    new ChildMotion { motion=Clip(species+"_Idle.fbx"), threshold=0, timeScale=1 },
                    new ChildMotion { motion=Clip(species+"_Walk.fbx"), threshold=name=="Bear"?1.7f:2.1f, timeScale=1 },
                    new ChildMotion { motion=Clip(species+"_Run.fbx"), threshold=4.5f, timeScale=1 }};
                tree.useAutomaticThresholds=false;
                var combat = root.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
                var death = combat.states.FirstOrDefault(s => s.state.name=="Death").state;
                if (!death) death=combat.AddState("Death");
                death.motion=Clip(species+"_Die.fbx");
                EditorUtility.SetDirty(tree); EditorUtility.SetDirty(controller);
            }
            var archer = BuildArcher();
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            if (waves && waves.waves.Length>0)
            {
                ConfigureArcherProgression(waves, archer);
                var bear=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/DeluxeAnimals/Bear.prefab").GetComponent<EnemyAI>();
                for(int w=2;w<waves.waves.Length;w++)
                {
                    var wave=waves.waves[w]; if(wave.prefabs==null) continue;
                    // Preserve animal/heavy introductions while replacing one common melee slot.
                    if(w>=3 && wave.prefabs.Length>0 && wave.prefabs[wave.prefabs.Length-1]==archer) wave.prefabs[wave.prefabs.Length-1]=bear;
                    int slot=Array.FindIndex(wave.prefabs,p=>p && p.name=="Swordsman");
                    if(slot>=0 && !wave.prefabs.Contains(archer)) wave.prefabs[slot]=archer;
                }
                EditorUtility.SetDirty(waves);
                EditorSceneManager.MarkSceneDirty(waves.gameObject.scene);
                EditorSceneManager.SaveScene(waves.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Combat polish: animal walk/death states and archers after the swordsman wave configured.");
        }
        public static void ConfigureArcherProgression(EnemyWaveController waves, EnemyAI archer)
        {
            // Archers are a later difficulty step: finish the opening and swordsman waves first.
            var brawler=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/BareFistBrawler.prefab").GetComponent<EnemyAI>();
            var swordsman=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab").GetComponent<EnemyAI>();
            for(int w=0;w<Math.Min(2,waves.waves.Length);w++)
            {
                var wave=waves.waves[w]; if(wave.prefabs==null) continue;
                for(int slot=0;slot<wave.prefabs.Length;slot++)
                    if(wave.prefabs[slot]==archer) wave.prefabs[slot]=w==0 ? brawler : swordsman;
            }
        }
        static EnemyAI BuildArcher()
        {
            const string path="Assets/Tapasya/Enemies/Archer.prefab";
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Archer Animations/Prefabs/HumanM_Archer.prefab");
            var go=UnityEngine.Object.Instantiate(source); go.name="Archer";
            try
            {
                if(PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                foreach(var script in go.GetComponentsInChildren<MonoBehaviour>(true).Reverse()) UnityEngine.Object.DestroyImmediate(script);
                foreach(var collider in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
                // The package exposes separate held and sheathed bow visuals.
                foreach(var t in go.GetComponentsInChildren<Transform>(true))
                { if(t.name.Contains("BowSheathed")) t.gameObject.SetActive(false); else if(t.name=="HumanArcher_Bow") t.gameObject.SetActive(true); }
                var animator=go.GetComponent<Animator>();
                const string controllerPath="Assets/Tapasya/Enemies/Archer.overrideController";
                var controller=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(controllerPath);
                if(!controller) { controller=new AnimatorOverrideController(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ShastraAnimationSetup.ControllerPath)); AssetDatabase.CreateAsset(controller,controllerPath); }
                controller["AxeLight"]=Clip("HumanM@BowShot01 - Release.fbx");
                controller["Idle"]=Clip("HumanM@BowShot01 - Hold.fbx");
                animator.runtimeAnimatorController=controller; animator.applyRootMotion=false;
                var motor=go.AddComponent<CharacterController>(); motor.height=1.8f; motor.center=Vector3.up*.9f; motor.radius=.3f;
                go.AddComponent<CombatHealth>().maximum=40; go.AddComponent<EnemyDamageReceiver>();
                var bridge=go.AddComponent<CombatAnimatorBridge>(); bridge.animator=animator;
                var enemy=go.AddComponent<EnemyAI>(); enemy.animationBridge=bridge;
                enemy.attack=AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Enemies/SwordsmanAttack.asset");
                enemy.rangedAttack=true; enemy.arrowPoolPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Resources/Archery/ArrowPool.prefab").GetComponent<ArrowPool>();
                enemy.damage=6; enemy.attackRange=9; enemy.detectionRange=25; enemy.loseRange=35; enemy.cooldown=2.5f;
                enemy.heavyAttackProbability=0; enemy.minimumAttackWindup=1.2f; enemy.hitTiming=.55f; enemy.moveSpeed=1.4f;
                EditorUtility.SetDirty(controller);
                return PrefabUtility.SaveAsPrefabAsset(go,path).GetComponent<EnemyAI>();
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
