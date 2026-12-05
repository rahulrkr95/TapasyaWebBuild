using System;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ParryProtectionValidation
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Set(object o, string field, object v) => o.GetType().GetField(field, Flags).SetValue(o, v);
        static void Call(object o, string method, params object[] args) => o.GetType().GetMethod(method, Flags).Invoke(o, args);
        static int checks;
        public static string LastResult { get; private set; }
        static void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
        [MenuItem("Tools/Tapasya/Validate Parry Protection In Play Mode")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new Exception("Enter Play mode first");
            var p = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var motor = p.GetComponent<CharacterController>();
            var aiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(0));
            var a = UnityEngine.Object.Instantiate(aiPrefab).GetComponent<EnemyAI>();
            var b = UnityEngine.Object.Instantiate(aiPrefab).GetComponent<EnemyAI>();
            var extra = p.gameObject.AddComponent<BoxCollider>(); extra.isTrigger = true;
            var disabled = p.gameObject.AddComponent<SphereCollider>(); disabled.enabled = false;
            var savedCounter = p.counter; var savedAlternative = p.counterAlternative;
            var extraCounterField = typeof(ShastraCombatController).GetField("additionalAxeCounter", Flags);
            var savedExtraCounter = extraCounterField.GetValue(p);
            extraCounterField.SetValue(p, null);
            var savedWeaponStyle = p.weaponStyle; var savedUnarmedStyle = p.unarmedStyle;
            var testStyle = p.CurrentStyle ? UnityEngine.Object.Instantiate(p.CurrentStyle) : null;
            if (testStyle) { if (p.IsUnarmed) p.unarmedStyle = testStyle; else p.weaponStyle = testStyle; }
            var first = testStyle ? testStyle.counter : p.counter;
            var second = testStyle ? testStyle.counterAlternative : p.counterAlternative;
            var originalPos = p.transform.position; var originalRot = p.transform.rotation;
            var originalMotor = motor.detectCollisions;
            checks = 0;
            try
            {
                p.Health.RestoreFullHealth();
                foreach(var move in new[]{first, second})
                {
                    Check(move, "Counter move missing");
                    p.Interrupt(); p.SetBlockHeld(false);
                    p.counter = move; p.counterAlternative = null;
                    if (testStyle) { testStyle.counter = move; testStyle.counterAlternative = null; }
                    a.ResetForSpawn(); b.ResetForSpawn(); a.target = b.target = p;
                    a.transform.position = originalPos - p.transform.forward * 1.2f;
                    b.transform.position = originalPos + p.transform.forward * 1.2f;
                    a.transform.rotation = Quaternion.LookRotation(p.transform.position - a.transform.position);
                    b.transform.rotation = Quaternion.LookRotation(p.transform.position - b.transform.position);
                    Set(p,"nextEnemyAttackAt",0f); Set(p,"damageProtectedUntil",0f); Set(p,"parryReadyAt",0f); Set(p,"impactUntil",0f); Set(p,"guardBrokenUntil",0f);
                    p.Devotion.Add(10000);
                    var targeting = p.GetComponent<CombatTargeting>();
                    Check(targeting && targeting.FocusTarget(b.Health), "Could not aim at the other enemy");
                    p.SetBlockHeld(true);
                    var animator = p.animationBridge.animator;
                    animator.Update(0); animator.Update(.14f); animator.Update(.02f);
                    Check(p.animationBridge.IsBlockPoseReady,"Guard pose missing");
                    Call(b,"Think"); Check(b.CurrentState == EnemyAI.State.Attack,"Second enemy did not start attack");
                    float hp = p.Health.Current;
                    Check(p.ReceiveDamage(new DamageInfo(a.gameObject,a.transform.position,10)) == DamageResult.Parried,"Strike did not parry");
                    Check(targeting.Target == a.Health && Vector3.Angle(p.transform.forward, a.transform.position - p.transform.position) < 1,
                        "Rear parry did not switch aim and face the attacker");
                    Check(p.IsParryCounterProtected && !motor.detectCollisions && motor.enabled,"Motor protection missing");
                    motor.Move(Vector3.down * .5f);
                    Check(p.transform.position.y > originalPos.y - .2f,"Protection disabled floor collision");
                    Check(!extra.enabled && !disabled.enabled,"Body colliders not suppressed");
                    Check(b.CurrentState != EnemyAI.State.Attack,"Existing enemy attack not cancelled");
                    Call(b,"Think"); Call(b,"LateUpdate");
                    Check(b.CurrentState != EnemyAI.State.Attack,"Enemy restarted attack during protection");
                    Check(p.ReceiveDamage(new DamageInfo(b.gameObject,b.transform.position,50,true)) == DamageResult.Ignored && p.Health.Current == hp,"Follow-up damage bypassed protection");
                    Check(!p.RequestLight() && !p.RequestHeavy() && !p.RequestDodge(),"Input interrupted parry");
                    p.SetBlockHeld(false); Set(p,"counterReadyAt",Time.time-.01f); Call(p,"LateUpdate");
                    Check(p.ActiveMoveName == move.name && p.IsParryCounterProtected,"Counter lost protection");
                    Check(targeting.Target == a.Health, "Counter targeted the previously aimed enemy");
                    Check(!p.RequestLight() && !p.RequestHeavy() && !p.RequestDodge(),"Input interrupted counter");
                    Call(p,"AdvanceProgress",1f);
                    Check(!p.IsBusy && !p.IsParryCounterProtected,"Completion did not release protection");
                    Check((float)typeof(ShastraCombatController).GetField("nextEnemyAttackAt",Flags).GetValue(p) >= Time.time+p.postCounterRecovery-.01f,"Recovery did not start at counter completion");
                    Check(motor.detectCollisions == originalMotor && extra.enabled && !disabled.enabled,"Collider states not restored");
                    Set(b,"recoverUntil",0f); Call(b,"Think");
                    Check(b.CurrentState != EnemyAI.State.Attack,"Enemy bypassed post-counter recovery");
                    Set(p,"nextEnemyAttackAt",Time.time+p.postCounterRecovery-.01f); Call(b,"Think");
                    Check(b.CurrentState != EnemyAI.State.Attack,"Enemy attacked during recovery");
                    Set(p,"nextEnemyAttackAt",Time.time-.01f); Call(b,"Think");
                    Check(b.CurrentState == EnemyAI.State.Attack,"Enemy did not resume after recovery");
                }
                Call(p,"BeginParryProtection"); p.Interrupt();
                Check(!p.IsParryCounterProtected && extra.enabled && motor.detectCollisions == originalMotor,"Interrupt leaked protection");
                Call(p,"BeginParryProtection"); p.enabled = false;
                Check(!p.IsParryCounterProtected && extra.enabled && !disabled.enabled,"Disable leaked protection"); p.enabled = true;
                // Destroying the parried attacker must not leave permanent immunity.
                Call(p,"BeginParryProtection"); Set(p,"pendingCounterTarget",a.Health);
                UnityEngine.Object.DestroyImmediate(a.gameObject); a = null;
                Set(p,"counterReadyAt",Time.time-.01f); Call(p,"LateUpdate");
                Check(!p.IsParryCounterProtected && extra.enabled,"Destroyed attacker leaked protection");
                LastResult = "PASS: parry protection " + checks + " checks; both counters, concurrent attacks, damage immunity, floor collision, input lock, completion, interrupt, disable, destroyed target and state restoration.";
                Debug.Log(LastResult);
            }
            finally
            {
                p.enabled = true; p.Interrupt(); p.SetBlockHeld(false); p.counter = savedCounter; p.counterAlternative = savedAlternative;
                extraCounterField.SetValue(p, savedExtraCounter);
                p.weaponStyle = savedWeaponStyle; p.unarmedStyle = savedUnarmedStyle;
                if (testStyle) UnityEngine.Object.DestroyImmediate(testStyle);
                p.Health.RestoreFullHealth(); p.transform.SetPositionAndRotation(originalPos,originalRot);
                if(a) UnityEngine.Object.DestroyImmediate(a.gameObject);
                if(b) UnityEngine.Object.DestroyImmediate(b.gameObject);
                UnityEngine.Object.DestroyImmediate(extra); UnityEngine.Object.DestroyImmediate(disabled);
            }
        }
    }
}
