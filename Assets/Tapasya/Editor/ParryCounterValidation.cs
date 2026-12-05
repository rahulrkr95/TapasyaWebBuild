using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class ParryCounterValidation
    {
        private static int checks;
        public static int LastCheckCount => checks;
        private static void Check(bool ok, string message)
        { if (!ok) throw new InvalidOperationException(message); checks++; }
        private static void Set(object o, string name, object value)
        { o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value); }
        private static object Get(object o, string name)
        { return o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o); }
        private static void Call(object o, string name, params object[] args)
        { o.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(o, args); }
        private static void ReadyGuard(ShastraCombatController player)
        {
            var animator = player.animationBridge.animator;
            animator.Update(0); animator.Update(.14f); animator.Update(.02f);
            Check(player.animationBridge.IsBlockPoseReady, "Block animation did not reach the guard pose");
        }

        [MenuItem("Tools/Tapasya/Validate Parry Counter in Play Mode")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter the combat arena in Play mode.");
            checks = 0;
            var p = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            if (!p || p.Health.IsDead) throw new InvalidOperationException("A living combat player is required.");
            var targeting = p.GetComponent<CombatTargeting>();
            var enemies = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            GameObject a = null, b = null;
            var position = p.transform.position; var rotation = p.transform.rotation;
            float healthBefore = p.Health.Current, timeScale = Time.timeScale;
            bool grounded = p.GetComponent<StarterAssets.ThirdPersonController>().Grounded;
            var randomState = UnityEngine.Random.state;
            try
            {
                foreach (var e in enemies) e.gameObject.SetActive(false);
                a = new GameObject("Transient parry attacker");
                a.transform.position = position + p.transform.forward * 1.2f;
                var ai = a.AddComponent<EnemyAI>(); ai.enabled = false;
                b = new GameObject("Transient next enemy");
                b.transform.position = position + p.transform.right * 3;
                var bi = b.AddComponent<EnemyAI>(); bi.enabled = false;
                var ah = ai.Health; var bh = bi.Health;
                p.Health.RestoreFullHealth(); p.Interrupt(); p.SetBlockHeld(false);
                p.GetComponent<StarterAssets.ThirdPersonController>().Grounded = true;
                Set(p, "readyAt", 0f); Set(p, "parryReadyAt", 0f);
                Check(targeting.FocusTarget(ah), "Could not focus attacker");
                var sparks = p.GetComponent<BlockImpactEffects>();
                int beforePress = sparks.BurstCount;
                p.SetBlockHeld(true);
                Check(sparks.BurstCount == beforePress, "Block press produced sparks without impact");
                Check(p.ReceiveDamage(new DamageInfo(a, a.transform.position, 20)) == DamageResult.Hit, "Block protected before the guard animation played");
                p.Health.RestoreFullHealth(); p.SetBlockHeld(false);
                UnityEngine.Random.InitState(3127);
                bool sawKick = false, sawJab = false;
                for (int trial = 0; trial < 16; trial++)
                {
                    p.Interrupt(); p.SetBlockHeld(false); Set(p, "readyAt", 0f); Set(p, "parryReadyAt", 0f);
                    ah.RestoreFullHealth(); Set(ai, "knockbackRemaining", 0f);
                    a.transform.position = position + p.transform.forward * 1.2f;
                    targeting.FocusTarget(ah); p.SetBlockHeld(true); ReadyGuard(p);
                    int bursts = sparks.BurstCount;
                    Check(p.ReceiveDamage(new DamageInfo(a, a.transform.position, 20)) == DamageResult.Parried, "Perfect block did not parry");
                    Check(p.Health.Current == p.Health.maximum, "Parry dealt damage");
                    Check(sparks.BurstCount == bursts + 1 && Vector3.Distance(sparks.LastContact, p.hitbox.WorldCenter) < .001f, "Parry spark was not on blocking weapon");
                    Call(ai, "Stagger", ai.parryRecovery);
                    p.SetBlockHeld(false);
                    Call(p, "LateUpdate");
                    Check(!p.IsBusy && p.IsBlocking && p.animationBridge.IsBlockPoseReady, "Counter skipped block impact pose");
                    Check(!p.RequestLight() && !p.RequestHeavy() && !p.RequestDodge(), "Input bypassed committed parry");
                    Set(p, "counterReadyAt", Time.time - .01f); Call(p, "LateUpdate");
                    var expected = p.ActiveMoveName == p.counter.name ? p.counter : p.counterAlternative;
                    Check(p.IsBusy && expected && p.ActiveMoveName == expected.name, "Random counter selected an invalid move");
                    sawKick |= expected == p.counter; sawJab |= expected == p.counterAlternative;
                    Check(!p.IsBlocking && targeting.Target == ah, "Counter did not leave guard and face attacker");
                    p.animationBridge.animator.Update(0);
                    a.transform.position = p.hitbox.WorldCenter; p.hitbox.TrackPose(); Physics.SyncTransforms();
                    Call(p, "AdvanceProgress", expected.hitEnd + .01f);
                    float heavyDamage = Mathf.Max(40f, expected.damage * 1.5f);
                    Check(Mathf.Approximately(ah.Current, ah.maximum - heavyDamage), "Counter did not deal one heavy hit");
                    Check(Mathf.Approximately((float)Get(ai, "knockbackRemaining"), Mathf.Max(2.4f, expected.knockbackDistance)), "Counter did not throw enemy back");
                    Check(ai.CurrentState == EnemyAI.State.KnockedDown && !ah.IsDead, "Surviving enemy did not fall after counter");
                    Check((float)Get(ai, "recoverUntil") >= Time.time + ai.parryRecovery - .01f, "Counter shortened parry stagger");
                    if (expected.useBodyHitbox)
                    {
                        var foot = p.animationBridge.animator.GetBoneTransform(expected.hitBone);
                        Check(Vector3.Distance(p.hitbox.WorldCenter, foot.position + foot.rotation * expected.bodyHitCenter) < .001f, "Kick hitbox detached from foot");
                    }
                    Call(p, "AdvanceProgress", expected.comboStart);
                    Check(p.ActiveMoveName == expected.name, "Counter chained a second animation");
                    Call(p, "AdvanceProgress", 1f); Check(!p.IsBusy, "Counter did not finish");
                }
                Check(sawKick && sawJab, "Random counters did not cover both alternatives");
                p.Interrupt(); p.SetBlockHeld(false);
                a.transform.position = position + p.transform.forward * 1.2f;
                Set(p, "readyAt", 0f); Set(p, "parryReadyAt", 0f);
                p.SetBlockHeld(true); Set(p, "blockStarted", Time.time - p.parryWindow - .01f);
                ReadyGuard(p);
                int blockBursts = sparks.BurstCount;
                Check(p.ReceiveDamage(new DamageInfo(a, a.transform.position, 20)) == DamageResult.Blocked, "Late block incorrectly parried");
                Check(sparks.BurstCount == blockBursts + 1, "Ordinary block did not emit a spark");
                Check(Get(p, "pendingCounterTarget") == null, "Late block queued counter");
                Check(p.ReceiveDamage(new DamageInfo(a, position - p.transform.forward * 2, 20)) == DamageResult.Hit, "Rear attack blocked");
                p.SetBlockHeld(false); Set(p, "readyAt", 0f); Set(p, "parryReadyAt", 0f); p.SetBlockHeld(true);
                ReadyGuard(p);
                Check(p.ReceiveDamage(new DamageInfo(a, a.transform.position, 20, true)) == DamageResult.Hit, "Unblockable parried");
                p.Interrupt(); p.SetBlockHeld(false); targeting.FocusTarget(ah);
                ah.ApplyDamage(1000);
                Check(targeting.Target == bh, "Death did not immediately acquire next target");
                Vector3 direction = bh.transform.position - position; direction.y = 0;
                Check(Vector3.Angle(p.transform.forward, direction) < .1f, "Death did not immediately face next target");
                bh.ApplyDamage(1000);
                Check(targeting.Target == null, "Last enemy death left a dead target");
                Debug.Log("Parry/counter validation passed: " + checks + " checks.");
            }
            finally
            {
                p.Interrupt(); p.SetBlockHeld(false); p.Health.RestoreFullHealth();
                p.Health.ApplyDamage(p.Health.maximum - healthBefore);
                p.GetComponent<StarterAssets.ThirdPersonController>().Grounded = grounded;
                p.transform.SetPositionAndRotation(position, rotation);
                if (a) UnityEngine.Object.DestroyImmediate(a);
                if (b) UnityEngine.Object.DestroyImmediate(b);
                foreach (var e in enemies) if (e) e.gameObject.SetActive(true);
                Time.timeScale = timeScale;
                UnityEngine.Random.state = randomState;
            }
        }
    }
}
