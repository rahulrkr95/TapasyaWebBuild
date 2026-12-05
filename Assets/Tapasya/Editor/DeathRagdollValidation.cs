using System;
using UnityEditor;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class DeathRagdollValidation
    {
        private static double finishAt;
        private static DeathRagdoll[] ragdolls;
        static DeathRagdollValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Tapasya.RagdollValidation", false)) return;
                SessionState.SetBool("Tapasya.RagdollValidation", false);
                EditorApplication.delayCall += Validate;
            };
        }
        [MenuItem("Tools/Tapasya/Run Death Ragdoll Smoke Check")]
        public static void Run()
        {
            EnemyCollapseValidation.Run();
        }
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        private static void Validate()
        {
            try
            {
                var enemies = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Check(enemies.Length > 0, "Open an arena scene first.");
                foreach (var enemy in enemies)
                {
                    enemy.gameObject.SetActive(true);
                    var ragdoll = enemy.GetComponent<DeathRagdoll>();
                    Check(ragdoll && ragdoll.BodyCount == 11 && !ragdoll.IsRagdoll, enemy.name + ": missing living ragdoll rig.");
                    foreach (var body in enemy.GetComponentsInChildren<Rigidbody>()) Check(body.isKinematic, "Living limb is dynamic.");
                    var rotation = enemy.transform.rotation;
                    enemy.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(null, enemy.transform.position + enemy.transform.forward, 99999));
                    Check(ragdoll.IsRagdoll && !enemy.enabled && !enemy.GetComponent<CharacterController>().enabled, "Enemy death did not stop locomotion.");
                    Check(Quaternion.Angle(rotation, enemy.transform.rotation) < .01f, "Death rotated the root instead of ragdolling.");
                }
                var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
                Check(player, "Missing arena player.");
                player.SetBlockHeld(false);
                player.Interrupt();
                player.ReceiveDamage(new DamageInfo(null, player.transform.position + player.transform.forward, 99999, true));
                Check(player.GetComponent<DeathRagdoll>().IsRagdoll && !player.enabled && !player.GetComponent<CharacterController>().enabled && !player.GetComponent<StarterAssets.ThirdPersonController>().enabled, "Player death did not stop locomotion.");
                ragdolls = UnityEngine.Object.FindObjectsByType<DeathRagdoll>(FindObjectsSortMode.None);
                finishAt = EditorApplication.timeSinceStartup + 2;
                EditorApplication.update += Finish;
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.isPlaying = false; }
        }
        private static void Finish()
        {
            if (EditorApplication.timeSinceStartup < finishAt) return;
            EditorApplication.update -= Finish;
            try
            {
                foreach (var ragdoll in ragdolls)
                {
                    Check(ragdoll && ragdoll.IsRagdoll, "Ragdoll disappeared.");
                    foreach (var body in ragdoll.GetComponentsInChildren<Rigidbody>())
                    {
                        Check(!body.isKinematic && body.GetComponent<Collider>().enabled, "Dead limb physics disabled.");
                        Check(float.IsFinite(body.position.y) && body.position.y > -1 && body.linearVelocity.magnitude < 30, "Ragdoll physics unstable or fell through arena.");
                    }
                }
                Debug.Log("Death ragdoll validation passed: " + ragdolls.Length + " characters, 11 articulated bodies each, living physics disabled, lethal receiver damage activates physics, movement and animation shutdown, stable arena collisions.");
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { EditorApplication.isPlaying = false; }
        }
    }
}
