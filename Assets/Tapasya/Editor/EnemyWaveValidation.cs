using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Tapasya.Combat;
namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class EnemyWaveValidation
    {
        static EnemyWaveValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Tapasya.GroupWaveCheck", false)) return;
                SessionState.SetBool("Tapasya.GroupWaveCheck", false);
                EditorApplication.delayCall += Run;
            };
        }
        private static EnemyWaveController controller;
        private static int expectedWave, completed, poolCount;
        private static bool expectedBossPhase;
        private static int killedInWave;
        private static string startingLocation;
        private static double deadline;
        public static void RunBatch()
        {
            EditorSceneManager.OpenScene(MeleeEnemySetup.ScenePath);
            SessionState.SetBool("Tapasya.GroupWaveCheck", true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Tools/Tapasya/Validate Arena Waves In Play Mode")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            controller = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            Check(controller && controller.CurrentWaveIndex <= 0, "Start from a fresh arena run.");
            expectedWave = completed = 0;
            expectedBossPhase = false;
            killedInWave = 0;
            poolCount = -1;
            startingLocation = null;
            controller.onArenaCleared.AddListener(Cleared);
            deadline = EditorApplication.timeSinceStartup + 240;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            SessionState.SetString("Tapasya.WaveResult", "RUNNING");
        }
        private static void Cleared() { completed++; }
        private static void Tick()
        {
            try
            {
                Check(Application.isPlaying && controller, "Play mode ended during validation.");
                Check(EditorApplication.timeSinceStartup < deadline, "Wave progression timed out.");
                if (!controller.IsReady) return;
                startingLocation ??= controller.LocationName;
                if (poolCount < 0)
                    poolCount = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                if (controller.IsEndless && controller.CurrentWaveIndex == controller.waves.Length)
                {
                    Check(expectedWave == controller.waves.Length && controller.LocationName != startingLocation &&
                        !controller.IsBossPhase && controller.BossHealth.Count == 0, "Incorrect transfer after the twin fight.");
                    Complete("PASS: Endless Arena cleared ten regular waves, the solo giant and both twins before transferring.");
                    return;
                }
                if (controller.IsComplete)
                {
                    Check(expectedWave == controller.waves.Length && completed == 1 && controller.RemainingEnemies == 0, "Incorrect completion.");
                    Complete("PASS: Fixed Arena cleared all regular waves and both giant encounters.");
                    return;
                }
                if (controller.CurrentWaveIndex != expectedWave || controller.IsBossPhase != expectedBossPhase) return;
                var wave = controller.ActivePhase;
                int count = wave.UsesPrefabs ? wave.positions.Length : wave.enemies.Length;
                if (expectedBossPhase)
                {
                    Check(count == (expectedWave == 4 ? 1 : 2) && controller.BossHealth.Count == count, "Wrong giant count.");
                    Check(controller.LocationName == startingLocation, "Transferred before the boss encounter.");
                    foreach (var enemy in wave.enemies)
                        Check(enemy.heavyAttack && enemy.heavyAttack.groundImpactRadius > 0 &&
                            enemy.GetComponent<Animator>().HasState(0, Animator.StringToHash(enemy.heavyAttack.stateName)),
                            "Giant is missing its slam move or animator state.");
                }
                Check(wave.enemies.Length == count, "Incorrect mixed wave allocation.");
                if (wave.UsesPrefabs)
                    for (int i = 0; i < count; i++)
                        Check(wave.enemies[i].GetComponent<Animator>().runtimeAnimatorController == wave.PrefabAt(i).GetComponent<Animator>().runtimeAnimatorController,
                            "Wrong enemy archetype at wave " + (expectedWave + 1) + " slot " + i);
                Check(controller.RemainingEnemies == count - killedInWave, "Wrong remaining count including queued enemies.");
                var active = new System.Collections.Generic.List<EnemyAI>();
                foreach (var enemy in wave.enemies)
                {
                    if (enemy.Health.IsDead || !enemy.gameObject.activeInHierarchy) continue;
                    active.Add(enemy);
                    Check(enemy.enabled && enemy.Health.Current == enemy.Health.maximum, "Incomplete spawn reset.");
                    enemy.target = null;
                    Check(!enemy.GetComponent<DeathRagdoll>().IsRagdoll, "Spawned with active ragdoll.");
                }
                if (active.Count == 0) return;
                Check(active.Count <= Mathf.Max(1, wave.groupSize > 0 ? wave.groupSize : controller.groupSize), "Spawned too many enemies in a group.");
                if (expectedBossPhase) Check(active.Count == count, "Giants did not spawn together.");
                foreach (var enemy in active) { enemy.Health.ApplyDamage(10000); enemy.Health.ApplyDamage(1); killedInWave++; }
                if (killedInWave == count)
                {
                    bool needsBoss = expectedWave == 4 || expectedWave == 9;
                    if (!needsBoss || expectedBossPhase) expectedWave++;
                    expectedBossPhase = needsBoss && !expectedBossPhase;
                    killedInWave = 0;
                }
            }
            catch (Exception error)
            {
                SessionState.SetString("Tapasya.WaveResult", "FAIL: " + error.Message);
                Debug.LogException(error);
                Stop();
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
        private static void Complete(string result)
        {
            Check(poolCount == UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Enemies allocated during combat.");
            SessionState.SetString("Tapasya.WaveResult", result);
            Debug.Log(result);
            Stop();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        private static void Stop() { EditorApplication.update -= Tick; if (controller) controller.onArenaCleared.RemoveListener(Cleared); }
        private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
