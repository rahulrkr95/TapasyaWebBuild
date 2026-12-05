using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Tapasya.Combat;
using StarterAssets;

namespace Tapasya.Editor
{
    // Run in the combat playground's Play mode. Transient targets are always cleaned up.
    // Timeline tests inject normalized clip progress; no test animation is shipped as an asset.
    public static class ShastraValidation
    {
        private static int checks;
        public static int LastCheckCount => checks;
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); checks++; }
        private static void Set(object target, string name, object value)
        { target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value); }
        private static void Call(object target, string name, params object[] args)
        { target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args); }
        [MenuItem("Tools/Tapasya/Validate Phase 1 in Play Mode")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Open ForestArena and enter Play mode.");
            checks = 0;
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            Check(player != null, "Configured combat player missing");
            var input = player.GetComponent<PlayerInput>();
            foreach (var name in new[] { "Move", "Look", "Jump", "Sprint", "LightAttack", "HeavyAttack", "Dodge", "Block" })
                Check(input.actions.FindAction("Player/" + name) != null, "Missing input " + name);
            Check(player.animationBridge.animator.isHuman, "Expected Humanoid player");
            var animator = player.animationBridge.animator;
            player.animationBridge.animator = null;
            try { Check(!player.RequestLight() && !player.RequestHeavy() && !player.RequestDodge(), "Missing Animator must not authorize combat"); }
            finally { player.animationBridge.animator = animator; }
            var target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var move = ScriptableObject.CreateInstance<CombatMove>();
            try
            {
                target.name = "Transient Shastra validation target";
                target.transform.position = player.hitbox.WorldCenter;
                var health = target.AddComponent<CombatHealth>(); var receiver = target.AddComponent<EnemyDamageReceiver>();
                var extra = target.AddComponent<BoxCollider>();
                Physics.SyncTransforms(); move.damage = 10;
                player.hitbox.BeginSwing(player.gameObject, move); player.hitbox.Sample(); player.hitbox.Sample();
                Check(Mathf.Approximately(health.Current, 90), "Multiple colliders or samples dealt duplicate damage");
                player.hitbox.EndSwing(); player.hitbox.Sample();
                Check(Mathf.Approximately(health.Current, 90), "Closed hitbox caused damage");
                player.hitbox.BeginSwing(player.gameObject, move); player.hitbox.Sample(); player.hitbox.EndSwing();
                Check(Mathf.Approximately(health.Current, 80), "New swing should hit same receiver again");
                health.RestoreFullHealth();
                Set(player, "active", move); Set(player, "isDodge", false); Set(player, "comboIndex", 0); Set(player, "progress", 0f);
                player.hitbox.BeginSwing(player.gameObject, move);
                Call(player, "AdvanceProgress", .1f);
                Check(Mathf.Approximately(health.Current, 100), "Damage before active window");
                Call(player, "AdvanceProgress", .7f);
                Check(Mathf.Approximately(health.Current, 90), "Low frame rate skipped damage window");
                Call(player, "AdvanceProgress", .9f);
                Check(Mathf.Approximately(health.Current, 90), "Damage after active window");
                Check(!player.RequestLight(), "Combo input accepted after window");
                Set(player, "progress", .6f); Check(player.RequestLight(), "Combo input rejected inside window");
                Set(player, "comboIndex", 2); Check(!player.RequestLight(), "Fourth combo attack accepted");
                Set(player, "queuedLight", false); Call(player, "AdvanceProgress", 1f);
                bool canAct = (bool)player.GetType().GetMethod("CanAct", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
                Check(!player.IsBusy && !canAct, "Recovery cooldown not enforced");
                Set(player, "readyAt", 0f);
                receiver.onHit.AddListener(player.Interrupt);
                Set(player, "active", move); Set(player, "progress", 0f); Set(player, "isDodge", false);
                player.hitbox.BeginSwing(player.gameObject, move); Call(player, "AdvanceProgress", 1f);
                Check(!player.IsBusy, "Damage callback interruption at end of attack failed");
                receiver.onHit.RemoveListener(player.Interrupt);
                Set(player, "readyAt", 0f);
                Set(player, "active", move); Set(player, "isDodge", true); Set(player, "progress", .3f);
                player.Health.RestoreFullHealth();
                var front = new DamageInfo(target, player.transform.position + player.transform.forward * 2, 20);
                Check(player.ReceiveDamage(front) == DamageResult.Ignored && player.Health.Current == 100, "Dodge invulnerability failed");
                Set(player, "progress", .9f);
                Check(player.ReceiveDamage(front) == DamageResult.Hit && player.Health.Current == 80, "Dodge remained invulnerable after window");
                Set(player, "readyAt", 0f); Set(player, "parryReadyAt", 0f);
                player.Health.RestoreFullHealth(); player.SetBlockHeld(false); player.SetBlockHeld(true);
                Check(player.ReceiveDamage(front) == DamageResult.Parried && player.Health.Current == 100, "Timed frontal parry failed");
                Check(player.ReceiveDamage(front) == DamageResult.Blocked && player.Health.Current == 97, "Parry was reusable or block reduction failed");
                player.SetBlockHeld(false); player.SetBlockHeld(true);
                Check(player.ReceiveDamage(front) == DamageResult.Blocked, "Block tapping bypassed parry cooldown");
                player.SetBlockHeld(false); Set(player, "parryReadyAt", 0f); player.SetBlockHeld(true);
                Set(player, "blockStarted", Time.time - player.parryWindow - .01f);
                Check(player.ReceiveDamage(front) == DamageResult.Blocked, "Expired parry window remained active");
                var behind = new DamageInfo(target, player.transform.position - player.transform.forward * 2, 20);
                Check(player.ReceiveDamage(behind) == DamageResult.Hit, "Rear attack incorrectly blocked");
                player.SetBlockHeld(false); player.SetBlockHeld(true);
                Check(player.ReceiveDamage(new DamageInfo(target, front.origin, 20, true)) == DamageResult.Hit, "Unblockable attack incorrectly blocked");
                player.Health.RestoreFullHealth(); player.Interrupt(); player.SetBlockHeld(false);
                var movement = player.GetComponent<ThirdPersonController>(); var inputs = player.GetComponent<StarterAssetsInputs>();
                var adapter = player.GetComponent<StarterCombatMovementAdapter>();
                float speed = movement.MoveSpeed; bool cameraLock = movement.LockCameraPosition;
                Vector2 previousMove = inputs.move; inputs.move = Vector2.one;
                player.SetBlockHeld(true); Call(adapter, "Update");
                Check(inputs.move == Vector2.zero && movement.MoveSpeed == 0, "Combat did not suppress locomotion");
                Call(adapter, "LateUpdate");
                Check(inputs.move == Vector2.one && movement.MoveSpeed == speed && movement.LockCameraPosition == cameraLock && movement.enabled, "Movement or camera settings not preserved");
                inputs.move = previousMove;
                int deaths = 0; health.onDeath.AddListener(() => deaths++);
                receiver.ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1000));
                receiver.ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 1000));
                Check(health.Current == 0 && deaths == 1, "Health clamp or single death notification failed");
                Debug.Log("Shastra Phase 1 validation passed: " + checks + " checks.");
            }
            finally
            {
                Call(player.GetComponent<StarterCombatMovementAdapter>(), "LateUpdate");
                player.Interrupt(); player.SetBlockHeld(false); player.Health.RestoreFullHealth();
                UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(move);
            }
        }
    }
}
