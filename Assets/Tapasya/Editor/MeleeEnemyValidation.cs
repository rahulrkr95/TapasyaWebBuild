using System;
using System.Reflection;
using Tapasya.Combat;
using UnityEngine;
using UnityEditor;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class MeleeEnemyValidation
    {
        static MeleeEnemyValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Tapasya.MeleeCheck", false)) return;
                SessionState.SetBool("Tapasya.MeleeCheck", false);
                EditorApplication.delayCall += () =>
                {
                    try { Run(); SessionState.SetString("Tapasya.MeleeResult", "PASS: all five enemy clips delivered one hit, reacted to damage and stopped on death."); }
                    catch (Exception error) { SessionState.SetString("Tapasya.MeleeResult", "FAIL: " + error); Debug.LogException(error); }
                    finally { EditorApplication.isPlaying = false; }
                };
            };
        }
        [MenuItem("Tools/Tapasya/Validate Melee Enemy Variants")]
        public static void Automatic()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            SessionState.SetString("Tapasya.MeleeResult", "Running"); SessionState.SetBool("Tapasya.MeleeCheck", true); EditorApplication.isPlaying = true;
        }
        static void Check(bool pass, string message) { if (!pass) throw new InvalidOperationException(message); }
        [MenuItem("Tools/Tapasya/Check Melee Variants In Play Mode")]
        public static void Run()
        {
            Check(Application.isPlaying, "Enter Play mode first.");
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            if (waves) waves.enabled = false;
            var all = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var enemies = new EnemyAI[MeleeEnemySetup.Names.Length];
            for (int i = 0; i < enemies.Length; i++)
            {
                string name = MeleeEnemySetup.Names[i];
                enemies[i] = Array.Find(all, candidate => candidate.name.StartsWith(name));
                Check(enemies[i], "Missing enemy variant: " + name);
            }
            var player = enemies[0].target; player.GetComponent<CombatInput>().enabled = false;
            foreach (var ai in all) ai.enabled = false;
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var ai in enemies)
            {
                player.Interrupt(); player.Health.RestoreFullHealth();
                ai.gameObject.SetActive(true); ai.enabled = true;
                var motor = ai.GetComponent<CharacterController>(); motor.enabled = false;
                ai.transform.position = player.transform.position + player.transform.forward * Mathf.Min(1, ai.attackRange * .8f);
                ai.transform.rotation = Quaternion.LookRotation(-player.transform.forward); motor.enabled = true;
                var animator = ai.GetComponent<Animator>(); animator.SetFloat("Speed", 0); animator.Update(0);
                Check(animator.isHuman && ai.attack && ai.animationBridge, "Invalid variant: " + ai.name);
                Check(ai.GetComponentsInChildren<MeshRenderer>().Length == (ai.name.StartsWith("BareFist") ? 0 : 1), "Unexpected or duplicate weapon: " + ai.name);
                typeof(EnemyAI).GetMethod("Think", flags).Invoke(ai, null); animator.Update(0);
                Check(ai.CurrentState == EnemyAI.State.Attack, "Attack not started: " + ai.name);
                Check(animator.GetCurrentAnimatorClipInfo(0)[0].clip.name.StartsWith("HumanM@"), "Package clip not playing: " + ai.name);
                for (int step = 0; step < 120 && ai.CurrentState == EnemyAI.State.Attack; step++)
                { animator.Update(.025f); typeof(EnemyAI).GetMethod("LateUpdate", flags).Invoke(ai, null); }
                Check(Mathf.Approximately(player.Health.Current, player.Health.maximum - ai.damage), "Wrong damage or duplicated strike: " + ai.name);
                ai.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1));
                Check(ai.CurrentState == EnemyAI.State.Hit, "Missing hit reaction: " + ai.name);
                ai.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 999));
                Check(ai.CurrentState == EnemyAI.State.Dead && !ai.enabled && !motor.enabled, "Death shutdown failed: " + ai.name);
                Debug.Log("Melee enemy validated: " + ai.name);
            }
        }
    }
}
