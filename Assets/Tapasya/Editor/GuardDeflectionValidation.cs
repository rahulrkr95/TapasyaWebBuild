using System;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class GuardDeflectionValidation
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Flags).SetValue(target, value);
        private static void Call(object target, string method, params object[] values) => target.GetType().GetMethod(method, Flags).Invoke(target, values);
        private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
        public static string LastResult { get; private set; }
        [MenuItem("Tools/Tapasya/Verify Guard Deflection And Group Parry")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(0));
            var a = UnityEngine.Object.Instantiate(prefab).GetComponent<EnemyAI>();
            var b = UnityEngine.Object.Instantiate(prefab).GetComponent<EnemyAI>();
            var originalPosition = player.transform.position;
            var originalRotation = player.transform.rotation;
            var movement = player.GetComponent<StarterAssets.ThirdPersonController>();
            bool grounded = movement.Grounded;
            try
            {
                a.gameObject.SetActive(true); b.gameObject.SetActive(true);
                a.ResetForSpawn(); b.ResetForSpawn();
                a.target = b.target = player;
                a.transform.position = player.transform.position + player.transform.forward * 1.2f;
                b.transform.position = player.transform.position + player.transform.forward * 1.5f;
                a.transform.rotation = b.transform.rotation = Quaternion.LookRotation(-player.transform.forward);
                movement.Grounded = true;
                player.Health.RestoreFullHealth();
                PrepareBlock(player, false);
                float hp = player.Health.Current;
                Call(a, "Think");
                Check(a.CurrentState == EnemyAI.State.Attack, "Enemy did not start normal attack");
                var animator = a.GetComponent<Animator>();
                animator.Update(0); animator.Update(.4f);
                Call(a, "LateUpdate");
                Check(a.CurrentState == EnemyAI.State.Hit, "Blocked normal strike did not recoil attacker");
                Check(player.IsBlocking && player.Health.Current == hp, "Normal deflection damaged player or lowered guard");

                PrepareBlock(player, true);
                hp = player.Health.Current;
                var outcome = player.ReceiveDamage(new DamageInfo(a.gameObject, a.transform.position, 20, true));
                Check(outcome == DamageResult.Blocked && player.IsGuardBroken && !player.IsBlocking,
                    "Heavy strike did not break raised guard");
                Check(player.Health.Current == hp - 20 && !player.IsParryCounterProtected, "Heavy strike was parried or damage missing");

                a.ResetForSpawn(); b.ResetForSpawn();
                PrepareBlock(player, true);
                Call(b, "Think");
                Check(b.CurrentState == EnemyAI.State.Attack, "Second enemy did not begin attack");
                outcome = player.ReceiveDamage(new DamageInfo(a.gameObject, a.transform.position, 10));
                Check(outcome == DamageResult.Parried && player.IsParryCounterProtected, "Timed parry did not protect player");
                Check(b.CurrentState != EnemyAI.State.Attack, "Other enemy kept attacking during parry");
                Call(b, "Think"); Call(b, "LateUpdate");
                Check(b.CurrentState != EnemyAI.State.Attack, "Other enemy restarted attack during parry");
                player.SetBlockHeld(false);
                Set(player, "counterReadyAt", Time.time - 1);
                Call(player, "LateUpdate");
                Check(player.IsBusy && player.IsParryCounterProtected, "Automatic counter did not retain protection");
                Call(b, "Think"); Call(b, "LateUpdate");
                Check(b.CurrentState != EnemyAI.State.Attack, "Other enemy attacked during counter");
                player.Interrupt();
                Set(b, "recoverUntil", 0f); Call(b, "Think");
                Check(b.CurrentState == EnemyAI.State.Attack, "Other enemy did not resume after counter");

                // Use the actual overlap-query damage path for heavy, including a lethal hit.
                a.ResetForSpawn();
                var volume = new GameObject("Heavy hit validation");
                try
                {
                    volume.transform.position = a.transform.position + Vector3.up * .9f;
                    var hitbox = volume.AddComponent<WeaponHitbox>();
                    hitbox.center = Vector3.zero; hitbox.halfExtents = Vector3.one * .4f;
                    Physics.SyncTransforms();
                    float before = a.Health.Current;
                    hitbox.BeginSwing(player.gameObject, player.heavy); hitbox.Sample();
                    Check(a.Health.Current == before - player.heavy.damage && a.CurrentState == EnemyAI.State.KnockedDown,
                        "Actual heavy hit query did not knock enemy down");
                    a.Health.ApplyDamage(a.Health.Current - 1);
                    hitbox.BeginSwing(player.gameObject, player.heavy); hitbox.Sample();
                    Check(a.Health.IsDead && a.GetComponent<DeathRagdoll>().IsRagdoll, "Lethal heavy did not ragdoll");
                    var hips = a.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).GetComponent<Rigidbody>();
                    Check(hips.linearVelocity.magnitude > 1, "Lethal heavy did not throw ragdoll");
                }
                finally { UnityEngine.Object.DestroyImmediate(volume); }
                LastResult = "PASS: normal guard deflects with attacker hit animation and zero health damage; heavy breaks guard; other enemies wait through parry and counter then resume; actual heavy hitbox knocks down and lethal heavy throws ragdoll.";
                Debug.Log(LastResult);
            }
            catch (Exception error) { LastResult = "FAIL: " + error; Debug.LogError(LastResult); throw; }
            finally
            {
                player.Interrupt(); player.SetBlockHeld(false); player.Health.RestoreFullHealth();
                Set(player, "guardBrokenUntil", 0f); Set(player, "impactUntil", 0f);
                player.Devotion.Add(10000);
                movement.Grounded = grounded;
                player.transform.SetPositionAndRotation(originalPosition, originalRotation);
                UnityEngine.Object.DestroyImmediate(a.gameObject); UnityEngine.Object.DestroyImmediate(b.gameObject);
            }
        }
        private static void PrepareBlock(ShastraCombatController player, bool timed)
        {
            player.Interrupt(); player.SetBlockHeld(false);
            Set(player, "guardBrokenUntil", 0f); Set(player, "impactUntil", 0f);
            player.Devotion.Add(10000);
            Set(player, "parryReadyAt", 0f);
            player.SetBlockHeld(true);
            var animator = player.animationBridge.animator;
            animator.Update(0); animator.Update(.14f); animator.Update(.02f);
            if (!timed) Set(player, "parryArmed", false);
            Check(player.animationBridge.IsBlockPoseReady, "Guard pose not ready");
        }
    }
}
