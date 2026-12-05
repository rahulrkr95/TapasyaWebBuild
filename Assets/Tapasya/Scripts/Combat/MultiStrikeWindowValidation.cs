#if UNITY_EDITOR
using System;
using System.Reflection;
using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.Editor
{
    // Integration checks use real swept queries and real damage receivers.
    public static class MultiStrikeWindowValidation
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Set(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
        public static void Run(ShastraCombatController player)
        {
            var box = player.hitbox;
            var oldRoot = box.volumeRoot; var oldCenter = box.center; var oldHalf = box.halfExtents; var oldLayers = box.damageLayers;
            var root = new GameObject("Transient window validation volume");
            root.transform.position = player.transform.position + Vector3.up * 50;
            var target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var health = target.AddComponent<CombatHealth>(); var receiver = target.AddComponent<EnemyDamageReceiver>();
            var move = ScriptableObject.CreateInstance<CombatMove>();
            move.damage = 10; move.hitStart = .1f; move.hitEnd = .2f;
            move.additionalDamageWindows = new[] { new CombatMove.DamageWindow { start = .6f, end = .75f } };
            var advance = typeof(ShastraCombatController).GetMethod("AdvanceProgress", Flags);
            Action<float> tick = progress => advance.Invoke(player, new object[] { progress });
            Action begin = () =>
            {
                player.Interrupt(); health.RestoreFullHealth();
                Set(player, "active", move); Set(player, "isDodge", false); Set(player, "progress", 0f);
                box.BeginSwing(player.gameObject, move); box.TrackPose(); Physics.SyncTransforms();
            };
            Action<bool, string> check = (passed, message) => { if (!passed) throw new InvalidOperationException(message); };
            try
            {
                box.volumeRoot = root.transform; box.center = Vector3.zero; box.halfExtents = Vector3.one * .3f; box.damageLayers = ~0;
                target.transform.position = root.transform.position + Vector3.right * 10;
                begin(); tick(.3f);
                target.transform.position = root.transform.position; Physics.SyncTransforms();
                tick(.5f); check(health.Current == 100, "Damage leaked into the gap between strikes.");
                tick(.65f); check(health.Current == 90, "The late strike did not hit a newly entered target.");
                tick(.7f); check(health.Current == 90, "Repeated late-window samples duplicated damage.");
                tick(.9f); check(health.Current == 90, "Recovery duplicated damage.");
                begin(); tick(.9f); check(health.Current == 90, "A frame crossing both windows missed or duplicated damage.");
                begin(); receiver.onHit.AddListener(player.Interrupt); tick(.9f);
                check(!player.IsBusy && health.Current == 90, "A damage callback did not safely interrupt multi-window sampling.");
                receiver.onHit.RemoveListener(player.Interrupt);
                Debug.Log("MULTI STRIKE WINDOWS PASS: gap, late target, per-move deduplication, skipped frames and callback interruption.");
            }
            finally
            {
                player.Interrupt(); box.volumeRoot = oldRoot; box.center = oldCenter; box.halfExtents = oldHalf; box.damageLayers = oldLayers;
                UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(root); UnityEngine.Object.Destroy(move);
            }
        }
    }
}
#endif
