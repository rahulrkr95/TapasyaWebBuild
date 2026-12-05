using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class CombatImpactValidation
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        static CombatImpactValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CombatImpactValidation", false)) return;
                SessionState.SetBool("CombatImpactValidation", false);
                EditorApplication.delayCall += () =>
                {
                    try { Run(); }
                    catch (Exception e) { Directory.CreateDirectory("Artifacts/CombatImpactReview"); File.WriteAllText("Artifacts/CombatImpactReview/validation.txt", "FAIL: " + e); Debug.LogException(e); }
                    finally { EditorApplication.isPlaying = false; }
                };
            };
        }
        public static void Begin() { SessionState.SetBool("CombatImpactValidation", true); EditorApplication.isPlaying = true; }
        static void Set(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
        static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        public static void Run()
        {
            var random = UnityEngine.Random.state;
            UnityEngine.Random.InitState(82741);
            try
            {
                foreach (var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
                foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) e.enabled = false;
                var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
                player.GetComponent<CombatInput>().enabled = false;
                var enemy = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(0))).GetComponent<EnemyAI>();
                enemy.enabled = false; enemy.target = player;
                var motor = enemy.GetComponent<CharacterController>(); motor.enabled = false;
                enemy.transform.SetPositionAndRotation(player.transform.position + player.transform.forward, Quaternion.LookRotation(-player.transform.forward)); motor.enabled = true;
                Action<bool> guard = armed =>
                {
                    player.Interrupt(); player.SetBlockHeld(false);
                    Set(player, "guardBrokenUntil", 0f); Set(player, "impactUntil", 0f); Set(player, "damageProtectedUntil", 0f);
                    Set(player, "nextEnemyAttackAt", 0f); Set(player, "parryReadyAt", armed ? 0f : Time.time + 100);
                    player.Devotion.Add(10000);
                    player.GetComponent<StarterAssets.ThirdPersonController>().Grounded = true; player.Health.RestoreFullHealth(); player.SetBlockHeld(true); player.animationBridge.animator.Play(player.animationBridge.blockState, 0, .2f); player.animationBridge.animator.Update(0);
                    Check(player.animationBridge.IsBlockPoseReady, "Guard pose not ready");
                };
                int breaks = 0;
                for (int i = 0; i < 1000; i++)
                {
                    guard(false);
                    var result = player.ReceiveDamage(new DamageInfo(enemy.gameObject, enemy.transform.position, 20, heavyAttack: true));
                    Check(result == DamageResult.Blocked, "Heavy bypassed guard");
                    if (player.IsGuardBroken) breaks++;
                }
                Check(breaks > 430 && breaks < 570, "Heavy guard-break distribution: " + breaks);
                guard(false); player.ReceiveDamage(new DamageInfo(enemy.gameObject, enemy.transform.position, 40, classifyByDamage: false));
                Check(!player.IsGuardBroken, "High damage light broke guard");
                Check((float)typeof(ShastraCombatController).GetField("pushRemaining", Flags).GetValue(player) > 0, "Block had no knockback");
                guard(true);
                Check(player.ReceiveDamage(new DamageInfo(enemy.gameObject, enemy.transform.position, 20, heavyAttack: true, guardBreakChance: 1)) == DamageResult.Parried, "Heavy broke a perfect counter");
                Check(player.ReceiveDamage(new DamageInfo(enemy.gameObject, enemy.transform.position, 20, heavyAttack: true, guardBreakChance: 1)) == DamageResult.Ignored, "Counter protection failed");
                typeof(ShastraCombatController).GetMethod("EndParryProtection", Flags)?.Invoke(player, null);
                Set(player, "<IsParryCounterProtected>k__BackingField", false);
                int heavies = 0;
                var think = typeof(EnemyAI).GetMethod("Think", Flags);
                for (int i = 0; i < 500; i++)
                {
                    player.Interrupt(); player.SetBlockHeld(false); Set(player, "nextEnemyAttackAt", 0f);
                    Set(enemy, "<CurrentState>k__BackingField", EnemyAI.State.Idle); Set(enemy, "recoverUntil", 0f);
                    think.Invoke(enemy, null);
                    Check(enemy.CurrentState == EnemyAI.State.Attack, "Enemy failed to commit");
                    if (enemy.CommittedHeavy) heavies++;
                    bool choice = enemy.CommittedHeavy;
                    player.SetBlockHeld(true);
                    Check(enemy.CommittedHeavy == choice, "Guard changed a committed attack");
                }
                Check(heavies > 65 && heavies < 135, "Heavy attack distribution: " + heavies);
                guard(false); Set(enemy, "<CurrentState>k__BackingField", EnemyAI.State.Idle); Set(enemy, "recoverUntil", 0f);
                think.Invoke(enemy, null); Check(enemy.CommittedHeavy, "Enemy did not react to guard at commitment");
                Check(enemy.heavyAttack && enemy.heavyAttack.stateName != enemy.attack.stateName, "Missing distinct heavy animation");
                string report = $"PASS: {breaks}/1000 heavy blocks broken; {heavies}/500 normal attacks heavy. Guard sampled at commitment; fixed through windup. Light blocks push without breaking; heavies parryable; counters protected. Distinct heavy animation assigned.";
                Directory.CreateDirectory("Artifacts/CombatImpactReview"); File.WriteAllText("Artifacts/CombatImpactReview/validation.txt", report); Debug.Log(report);
            }
            finally { UnityEngine.Random.state = random; }
        }
    }
}
