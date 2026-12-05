using System;
using UnityEngine;
using UnityEngine.Events;

namespace Tapasya.Combat
{
    public enum DamageResult { Ignored, Hit, Blocked, Parried }
    public readonly struct DamageInfo
    {
        public readonly GameObject source;
        public readonly Vector3 origin, pushDirection;
        public readonly float amount;
        public readonly bool unblockable;
        public readonly bool classifyByDamage; public readonly bool heavyAttack; public readonly float guardBreakChance; public bool IsHeavy => heavyAttack || unblockable || (classifyByDamage && amount >= 30);
        public float HitPushDistance => Mathf.Max(IsHeavy ? .8f : .25f, float.IsNaN(knockbackDistance) || float.IsInfinity(knockbackDistance) ? 0 : knockbackDistance);
        public readonly float knockbackDistance, knockbackDuration;
        public readonly float knockdownDuration;
        public readonly float launchSpeed, airSuspension;
        public readonly string styleId;
        public readonly ArrowElement arrowElement;
        public readonly CombatMove meleeMove;
        public readonly bool aerialAttack, skipImpactSlowMotion;
        public DamageInfo(GameObject source, Vector3 origin, float amount, bool unblockable = false, float knockbackDistance = 0, float knockbackDuration = .2f, float knockdownDuration = 0, bool heavyAttack = false, float guardBreakChance = .5f, bool classifyByDamage = true, float launchSpeed = 0, bool aerialAttack = false, float airSuspension = .32f, string styleId = null, Vector3 pushDirection = default, bool skipImpactSlowMotion = false, CombatMove meleeMove = null, ArrowElement arrowElement = ArrowElement.None)
        { this.arrowElement = arrowElement; this.meleeMove = meleeMove; this.skipImpactSlowMotion = skipImpactSlowMotion; this.pushDirection = pushDirection; this.styleId = styleId; this.source = source; this.origin = origin; this.amount = amount; this.unblockable = unblockable; this.knockbackDistance = knockbackDistance; this.knockbackDuration = knockbackDuration; this.knockdownDuration = knockdownDuration; this.classifyByDamage = classifyByDamage; this.heavyAttack = heavyAttack; this.guardBreakChance = Mathf.Clamp01(guardBreakChance); this.launchSpeed = launchSpeed; this.aerialAttack = aerialAttack; this.airSuspension = airSuspension; }
    }
    public interface IDamageReceiver { DamageResult ReceiveDamage(DamageInfo info); }

    public sealed class CombatHealth : MonoBehaviour
    {
        [Min(1)] public float maximum = 100;
        public UnityEvent onDeath = new UnityEvent();
        public UnityEvent<float> onHealthChanged = new UnityEvent<float>();
        public float Current { get; private set; }
        public bool IsDead => Current <= 0;
        public event Action Died;
        private void Awake() { Current = maximum; }
        public void ApplyDamage(float amount)
        {
            if (IsDead || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            Current = Mathf.Max(0, Current - amount);
            onHealthChanged.Invoke(Current);
            if (IsDead) { Died?.Invoke(); onDeath.Invoke(); }
        }
        public void RestoreFullHealth() { Current = maximum; onHealthChanged.Invoke(Current); }
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            Current = Mathf.Min(maximum, Current + amount);
            onHealthChanged.Invoke(Current);
        }
        public void SetMaximum(float value)
        {
            float previous = maximum;
            maximum = Mathf.Max(1, value);
            if (!IsDead) Current = Mathf.Clamp(Current + maximum - previous, 0, maximum);
            onHealthChanged.Invoke(Current);
        }
    }
}
