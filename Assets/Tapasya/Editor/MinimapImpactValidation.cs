using System;
using System.IO;
using Tapasya.Combat;
using Tapasya.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class MinimapImpactValidation
    {
        static double readyAt;
        static int stage, frame;
        static EnemyAI victim;
        static Vector3 hitPosition;
        static string report, folder;
        static MinimapImpactValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("MinimapImpactValidation", false)) return;
                SessionState.SetBool("MinimapImpactValidation", false);
                stage = 0; readyAt = EditorApplication.timeSinceStartup + 2;
                frame = 0;
                folder = "Artifacts/MinimapImpactReview/" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                Directory.CreateDirectory(folder); report = "";
                EditorApplication.update += Tick;
            };
        }
        public static void Begin()
        {
            SessionState.SetBool("MinimapImpactValidation", true);
            Application.runInBackground = true;
            EditorApplication.isPlaying = true;
        }
        static void Check(bool value, string text)
        {
            if (!value) throw new Exception(text);
            report += "PASS: " + text + "\n";
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup < readyAt) return;
            if (stage == 0 && Time.frameCount < 5) return;
            try
            {
                if (stage == 0)
                {
                    Check(Time.frameCount > frame + 2, "Player loop advances");
                    var map = UnityEngine.Object.FindFirstObjectByType<LevelMinimap>();
                    Check(map && map.overview && map.player, "Baked minimap and player reference exist");
                    var element = map.GetComponent<UIDocument>().rootVisualElement.Q("mapOverview");
                    Check(element != null && element.worldBound.width > 0 && element.worldBound.height > 0, "Minimap renders with nonzero bounds");
                    Check(Screen.width > 0 && element.worldBound.x >= 0, "Minimap is within the game panel");
                    Check(UnityEngine.Object.FindObjectsByType<LevelMapMarker>(FindObjectsSortMode.None).Length >= 2, "Editable place labels exist");
                    var center = map.MapPosition(new Vector3(map.worldCenter.x, 0, map.worldCenter.y));
                    Check(Vector2.Distance(center, Vector2.one * .5f) < .001f, "World center maps to minimap center");
                    var north = map.MapPosition(new Vector3(map.worldCenter.x, 0, map.worldCenter.y + map.worldSize * .25f));
                    Check(north.y < center.y, "North maps upward");
                    foreach (var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
                    foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
                    var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
                    player.GetComponent<CombatInput>().enabled = false;
                    victim = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(0))).GetComponent<EnemyAI>();
                    var motor = victim.GetComponent<CharacterController>(); motor.enabled = false;
                    victim.transform.SetPositionAndRotation(player.transform.position + player.transform.forward * 2, Quaternion.LookRotation(-player.transform.forward)); motor.enabled = true;
                    victim.target = player;
                    var receiver = victim.GetComponent<EnemyDamageReceiver>();
                    int count = HeavyImpact.ImpactCount;
                    receiver.ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1, classifyByDamage: false));
                    Check(HeavyImpact.ImpactCount == count && Time.timeScale == 1, "Light hit does not trigger heavy hold");
                    receiver.ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1, heavyAttack: true));
                    Check(HeavyImpact.ImpactCount == count + 1 && Time.timeScale < .05f, "Confirmed heavy hit starts impact hold");
                    Check(victim.CurrentState == EnemyAI.State.KnockedDown, "Surviving enemy falls on heavy contact");
                    hitPosition = victim.transform.position;
                    receiver.ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1, heavyAttack: true));
                    Check(HeavyImpact.ImpactCount == count + 1, "Same-frame heavy contacts share one hold");
                    readyAt = EditorApplication.timeSinceStartup + .7; stage++;
                }
                else if (stage == 1)
                {
                    Check(Mathf.Approximately(Time.timeScale, 1), "Impact hold restores normal game speed");
                    Check(Vector3.Distance(hitPosition, victim.transform.position) > .8f, "Heavy knockdown carries enemy away from impact");
                    var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
                    victim.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 10000, heavyAttack: true));
                    Check(victim.GetComponent<DeathRagdoll>().IsRagdoll, "Lethal heavy contact activates ragdoll");
                    int count = HeavyImpact.ImpactCount;
                    Check(victim.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1, heavyAttack: true)) == DamageResult.Ignored, "Dead targets ignore further hits");
                    Check(HeavyImpact.ImpactCount == count, "Ignored contact adds no impact hold");
                    readyAt = EditorApplication.timeSinceStartup + .4; stage++;
                }
                else if (stage == 2)
                {
                    HeavyImpact.Connect();
                    UnityEngine.Object.FindFirstObjectByType<GameplayMenuController>().Pause();
                    readyAt = EditorApplication.timeSinceStartup + .2; stage++;
                }
                else if (stage == 3)
                {
                    Check(Time.timeScale == 0, "Impact expiry preserves menu pause");
                    UnityEngine.Object.FindFirstObjectByType<GameplayMenuController>().Resume();
                    Check(Mathf.Approximately(Time.timeScale, 1), "Menu resume restores normal speed when paused during impact");
                    ScreenCapture.CaptureScreenshot(folder + "/gameplay.png");
                    File.WriteAllText(folder + "/validation.txt", report);
                    readyAt = EditorApplication.timeSinceStartup + .5; stage++;
                }
                else { EditorApplication.update -= Tick; EditorApplication.isPlaying = false; }
            }
            catch (Exception e)
            {
                Time.timeScale = 1;
                File.WriteAllText(folder + "/validation.txt", report + "FAIL: " + e);
                Debug.LogException(e); EditorApplication.update -= Tick; EditorApplication.isPlaying = false;
            }
        }
    }
}
