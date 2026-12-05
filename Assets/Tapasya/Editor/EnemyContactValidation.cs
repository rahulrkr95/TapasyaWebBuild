using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class EnemyContactValidation
    {
        public static int LastPoseChecks { get; private set; }
        public static int LastCorrections { get; private set; }
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        private static void Call(object target, string name)
        { target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null); }
        private static void Set(object target, string name, object value)
        { target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value); }
        [MenuItem("Tools/Tapasya/Validate Enemy Attack Hand Contact")]
        public static void Run()
        {
            Check(Application.isPlaying, "Enter Play mode first.");
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            player.Interrupt(); player.SetBlockHeld(false);
            LastPoseChecks = LastCorrections = 0;
            foreach (var name in MeleeEnemySetup.Names)
            {
                var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/" + name + ".prefab"));
                try
                {
                    var enemy = go.GetComponent<EnemyAI>(); enemy.enabled = false; enemy.target = player;
                    var motor = go.GetComponent<CharacterController>(); motor.enabled = false;
                    go.transform.position = player.transform.position + player.transform.forward * .95f;
                    go.transform.rotation = Quaternion.LookRotation(-player.transform.forward);
                    motor.enabled = true;
                    var animator = go.GetComponent<Animator>();
                    animator.Rebind(); animator.Update(0);
                    Check(enemy.animationBridge.TryPlay(enemy.attack, true, enemy.minimumAttackWindup, enemy.hitTiming), name + " could not play attack");
                    Set(enemy, "<CurrentState>k__BackingField", EnemyAI.State.Attack);
                    enemy.enabled = true; // Contact IK intentionally ignores disabled attackers.
                    for (int sample = 0; sample < 40; sample++)
                    {
                        animator.Update(.025f);
                        var contact = go.GetComponent<EnemyAttackContact>();
                        Call(contact, "LateUpdate");
                        var correctionMethod = typeof(EnemyAttackContact).GetMethod("WeaponCorrection", BindingFlags.Instance | BindingFlags.NonPublic);
                        object[] correctionArgs = { player.GetComponent<CharacterController>(), Vector3.zero };
                        float remaining = (float)correctionMethod.Invoke(contact, correctionArgs);
                        Check(remaining < .025f, name + " weapon penetrated player at sample " + sample + ": " + remaining);
                        var target = player.GetComponent<CharacterController>();
                        Vector3 center = target.transform.TransformPoint(target.center);
                        float radius = target.radius * Mathf.Max(target.transform.lossyScale.x, target.transform.lossyScale.z);
                        float segment = Mathf.Max(0, target.height * target.transform.lossyScale.y * .5f - radius);
                        foreach (var bone in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                        {
                            Vector3 hand = animator.GetBoneTransform(bone).position;
                            Vector3 closest = center + Vector3.up * Mathf.Clamp(hand.y - center.y, -segment, segment);
                            Check(Vector3.Distance(hand, closest) >= radius - .025f, name + " hand penetrated player at sample " + sample);
                            LastPoseChecks++;
                        }
                    }
                    LastCorrections += go.GetComponent<EnemyAttackContact>().CorrectionCount;
                    enemy.KnockDown(player.transform.position, .8f, .2f, 1.8f);
                    Check(enemy.CurrentState == EnemyAI.State.KnockedDown && !enemy.Health.IsDead, "Counter knockdown killed survivor");
                    animator.Update(.6f);
                    Set(enemy, "recoverUntil", Time.time - .1f); Call(enemy, "Update"); animator.Update(0);
                    Check(enemy.CurrentState == EnemyAI.State.GettingUp, "Fallen enemy did not enter recovery");
                    Set(enemy, "getUpProgress", 1f); Call(enemy, "Update");
                    Check(enemy.CurrentState == EnemyAI.State.Recover, "Survivor did not enter recovery after get-up");
                    Set(enemy, "recoverUntil", Time.time - .1f); Call(enemy, "Update");
                    Check(enemy.CurrentState == EnemyAI.State.Idle, "Survivor remained stuck after recovery");
                    enemy.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 10000, false, 1, .2f, 1.8f));
                    Check(enemy.Health.IsDead && enemy.CurrentState == EnemyAI.State.Dead, "Fatal counter did not stay dead");
                }
                finally { UnityEngine.Object.DestroyImmediate(go); }
            }
            Check(LastCorrections > 0, "Contact test did not exercise hand collision constraints");
            Debug.Log("Enemy attack contact passed: " + LastPoseChecks + " hand poses across five enemy types, with " + LastCorrections + " IK contact corrections; knockdown, recovery and fatal counter verified.");
        }
    }
}
