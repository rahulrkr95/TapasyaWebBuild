using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class EnemyHeavyAttackSetup
    {
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var heavyMoves = AssetDatabase.FindAssets("t:CombatStyle").Select(g => AssetDatabase.LoadAssetAtPath<CombatStyle>(AssetDatabase.GUIDToAssetPath(g))).Where(s => s.heavy).Select(s => s.heavy).ToHashSet();
            foreach (string guid in AssetDatabase.FindAssets("t:CombatMove", new[] { "Assets/Tapasya/Combat", "Assets/Resources" }))
            {
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>(AssetDatabase.GUIDToAssetPath(guid));
                move.heavyAttack = heavyMoves.Contains(move) || (move.stateName?.Contains("Heavy") ?? false) || move.damage >= 30;
                EditorUtility.SetDirty(move);
            }
            string[] sources = { "1H/HumanM@Attack1H02_R", "2H/HumanM@Attack2H02", "Polearm/HumanM@AttackPolearm02", "2H/HumanM@Attack2H03", "Unarmed/HumanM@AttackPunch02_R" };
            for (int i = 0; i < MeleeEnemySetup.Names.Length; i++)
            {
                string source = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/" + sources[i] + ".fbx";
                var clip = AssetDatabase.LoadAllAssetsAtPath(AnimationAssetPaths.Resolve(source)).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
                var root = PrefabUtility.LoadPrefabContents(MeleeEnemySetup.PrefabPath(i));
                try
                {
                    var ai = root.GetComponent<EnemyAI>();
                    var controller = (AnimatorOverrideController)root.GetComponent<Animator>().runtimeAnimatorController;
                    var baseController = (AnimatorController)controller.runtimeAnimatorController;
                    var combat = baseController.layers[0].stateMachine.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
                    var state = combat.states.First(s => s.state.name == "Heavy").state;
                    var original = (AnimationClip)state.motion;
                    controller[original] = clip; EditorUtility.SetDirty(controller);
                    string path = "Assets/Tapasya/Enemies/" + MeleeEnemySetup.Names[i] + "HeavyAttack.asset";
                    var move = AssetDatabase.LoadAssetAtPath<CombatMove>(path);
                    if (!move) { move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, path); }
                    move.stateName = "Base Layer.Combat.Heavy"; move.playbackSpeed = 1; move.damage = ai.damage * 1.75f;
                    move.hitStart = ai.hitTiming; move.hitEnd = Mathf.Min(1, ai.hitTiming + .15f);
                    move.knockbackDistance = .8f; move.knockbackDuration = .3f; move.unblockable = false;
                    ai.heavyAttack = move; ai.heavyAttackProbability = .2f; ai.heavyGuardBreakChance = .5f;
                    EditorUtility.SetDirty(move); PrefabUtility.SaveAsPrefabAsset(root, MeleeEnemySetup.PrefabPath(i));
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            foreach (var ai in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
            {
                var prefab = PrefabUtility.GetCorrespondingObjectFromSource(ai);
                if (prefab) ai.heavyAttack = prefab.heavyAttack;
                else if (!ai.heavyAttack) ai.heavyAttack = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Enemies/SwordsmanHeavyAttack.asset");
                EditorUtility.SetDirty(ai);
            }
            Debug.Log("Enemy heavy animations configured for all five variants.");
        }
    }
}
