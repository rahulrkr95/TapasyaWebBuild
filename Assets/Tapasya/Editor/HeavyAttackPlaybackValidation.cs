using System;
using Tapasya.Combat;
using UnityEngine;
using UnityEditor;

namespace Tapasya.Editor
{
    public static class HeavyAttackPlaybackValidation
    {
        private static ShastraCombatController player;
        private static EnemyAI enemy;
        private static Vector3 startPosition;
        private static float startTime;
        private static int startFrame;
        private static double startedAt;
        private static bool sawHeavy;
        [MenuItem("Tools/Tapasya/Validate Heavy Playback In Play Mode")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode in a fresh arena first.");
            player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            enemy = UnityEngine.Object.FindFirstObjectByType<EnemyAI>();
            if (!player || !enemy) throw new InvalidOperationException("Player/enemy missing.");
            player.Health.RestoreFullHealth(); player.Interrupt(); player.SetBlockHeld(false);
            // Keep the test free of interruptions while preserving real enemy movement.
            var activeEnemies = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            for (int i = 0; i < activeEnemies.Length; i++)
            {
                var motor = activeEnemies[i].GetComponent<CharacterController>(); motor.enabled = false;
                float angle = i * Mathf.PI * 2 / activeEnemies.Length;
                activeEnemies[i].transform.position = player.transform.position + new Vector3(Mathf.Sin(angle) * 10, 0, Mathf.Cos(angle) * 10);
                motor.enabled = true;
            }
            startPosition = enemy.transform.position; startTime = Time.time; startFrame = Time.frameCount;
            startedAt = EditorApplication.timeSinceStartup; sawHeavy = false;
            player.GetComponent<CombatInput>().TouchHeavy();
            SessionState.SetString("Tapasya.HeavyResult", "Running");
            EditorApplication.update -= Observe; EditorApplication.update += Observe;
        }
        private static void Observe()
        {
            if (!Application.isPlaying || !player || !enemy) { Finish("FAIL: playback stopped before test completion."); return; }
            if (player.ActiveMoveName == "Heavy") sawHeavy = true;
            if (EditorApplication.isPaused || Time.timeScale <= 0) { Finish("FAIL: heavy attack paused simulation."); return; }
            if (sawHeavy && !player.IsBusy && Time.time - startTime > .3f)
            {
                Finish(player.ActionProgress >= player.weaponStyle.heavy.CompletionProgress - .01f && Time.frameCount > startFrame + 5 && Vector3.Distance(startPosition, enemy.transform.position) > .05f
                    ? "PASS: Heavy HUD request completed in normal frames while an enemy kept moving; no simulation pause."
                    : "FAIL: enemy movement/frame progression stopped during heavy attack.");
                return;
            }
            if (EditorApplication.timeSinceStartup - startedAt > 8) Finish("FAIL: heavy playback did not complete within eight seconds.");
        }
        private static void Finish(string message)
        {
            EditorApplication.update -= Observe; SessionState.SetString("Tapasya.HeavyResult", message);
            if (message.StartsWith("PASS")) Debug.Log(message); else Debug.LogError(message);
        }
    }
}
