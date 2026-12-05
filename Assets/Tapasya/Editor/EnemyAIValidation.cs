using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class EnemyAIValidation
    {
        static EnemyAIValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Tapasya.EnemyValidation", false)) return;
                SessionState.SetBool("Tapasya.EnemyValidation", false);
                EditorApplication.delayCall += () =>
                {
                    try { Run(); } catch (Exception error) { Debug.LogException(error); }
                    finally { EditorApplication.delayCall += () => EditorApplication.isPlaying = false; }
                };
            };
        }
        [MenuItem("Tools/Tapasya/Run Enemy AI Smoke Check")]
        public static void Automatic()
        {
            Check(!Application.isPlaying, "Exit Play mode first.");
            SessionState.SetBool("Tapasya.EnemyValidation", true);
            EditorApplication.isPlaying = true;
        }
        private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        [MenuItem("Tools/Tapasya/Validate Enemy AI in Play Mode")]
        public static void Run()
        {
            Check(Application.isPlaying, "Enter Play mode in EnemyArena first.");
            var enemies = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            Check(enemies.Length == 3, "Expected three enemies.");
            var ai = enemies[0]; var player = ai.target;
            foreach (var enemy in enemies) enemy.enabled = false;
            player.GetComponent<CombatInput>().enabled = false;
            player.Health.RestoreFullHealth(); player.Interrupt();
            var health = ai.GetComponent<CombatHealth>(); health.RestoreFullHealth();
            ai.enabled = true;
            ai.animationBridge.animator.SetFloat("Speed", 0);
            ai.animationBridge.animator.Update(0);
            var motor = ai.GetComponent<CharacterController>(); motor.enabled = false;
            ai.transform.position = player.transform.position + player.transform.forward * 1.3f;
            ai.transform.rotation = Quaternion.LookRotation(-player.transform.forward); motor.enabled = true;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Action<string, object> set = (name, value) => typeof(EnemyAI).GetField(name, flags).SetValue(ai, value);
            Action think = () => typeof(EnemyAI).GetMethod("Think", flags).Invoke(ai, null);
            Action strike = () =>
            {
                ai.animationBridge.animator.Update(0);
                for (int step = 0; step < 12 && ai.CurrentState == EnemyAI.State.Attack; step++)
                {
                    ai.animationBridge.animator.Update(.05f);
                    typeof(EnemyAI).GetMethod("LateUpdate", flags).Invoke(ai, null);
                }
            };
            think(); Check(ai.CurrentState == EnemyAI.State.Attack, "Enemy did not attack in range.");
            float before = player.Health.Current; strike(); Check(player.Health.Current < before, "Animated attack caused no damage.");
            float after = player.Health.Current; strike(); Check(player.Health.Current == after, "Attack damaged twice.");
            ai.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1));
            Check(ai.CurrentState == EnemyAI.State.Hit, "Hit did not interrupt attack.");
            set("recoverUntil", 0f); think();
            player.Health.RestoreFullHealth(); player.Interrupt();
            player.SetBlockHeld(false); player.SetBlockHeld(true);
            strike(); Check(ai.CurrentState == EnemyAI.State.Hit && player.Health.Current == player.Health.maximum, "Parry failed to stagger enemy.");
            player.SetBlockHeld(false); player.Interrupt();
            set("recoverUntil", 0f); think();
            typeof(ShastraCombatController).GetField("parryReadyAt", flags).SetValue(player, Time.time + 10);
            player.SetBlockHeld(true);
            strike(); Check(Mathf.Approximately(player.Health.Current, player.Health.maximum - ai.damage * player.blockedDamageFraction), "Directional block did not reduce damage.");
            player.SetBlockHeld(false); player.Interrupt(); player.Health.RestoreFullHealth();
            set("recoverUntil", 0f); think();
            typeof(ShastraCombatController).GetField("active", flags).SetValue(player, player.dodge);
            typeof(ShastraCombatController).GetField("isDodge", flags).SetValue(player, true);
            typeof(ShastraCombatController).GetField("progress", flags).SetValue(player, (player.dodge.invulnerableStart + player.dodge.invulnerableEnd) * .5f);
            strike(); Check(player.Health.Current == player.Health.maximum, "Enemy attack bypassed dodge invulnerability.");
            player.Interrupt();
            ai.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 999));
            Check(ai.CurrentState == EnemyAI.State.Dead && !ai.enabled && !motor.enabled, "Dead enemy remained active.");
            Debug.Log("Enemy AI validation passed: three enemies, attack, one hit per swing, hit interruption, parry stagger, block mitigation, dodge invulnerability, death shutdown. Restart Play mode after validation.");
        }
    }
}
