using UnityEngine;

namespace Tapasya.Combat
{
    // One focused strike, rather than a barrage or an area-damage effect.
    public sealed class PashupatastraAbility : MonoBehaviour
    {
        public const int Index = 7;
        public const float Damage = 150, Range = 25, Cooldown = 20, ReleaseProgress = .5f;
        const float StrikeRadius = .4f;
#if UNITY_EDITOR
        internal static event System.Action<Vector3, Vector3, float, float> DebugSweep;
#endif
        public float CooldownRemaining => Mathf.Max(0, readyAt - Time.time);
        float readyAt;
        ShastraCombatController owner;
        PashupataVfx invocation;

        static PashupatastraAbility Get(ShastraCombatController caster)
        {
            var ability = caster.GetComponent<PashupatastraAbility>();
            if (!ability) ability = caster.gameObject.AddComponent<PashupatastraAbility>();
            ability.owner = caster;
            return ability;
        }
        public static bool CanInvoke(ShastraCombatController caster) => Get(caster).CooldownRemaining <= 0;
        internal static void WarmArena(ShastraCombatController caster) => Get(caster);

        public static void BeginInvocation(ShastraCombatController caster)
        {
            var ability = Get(caster);
            ability.ClearInvocation();
            ability.invocation = PashupataVfx.Begin(caster);
        }

        internal void UpdateInvocation(float progress)
        {
            if (invocation) invocation.Windup(progress);
        }

        public static void Release(ShastraCombatController caster)
        {
            if (!caster || caster.Health.IsDead || !caster.IsUnarmed) return;
            var ability = Get(caster);
            if (ability.CooldownRemaining > 0) return;
            ability.readyAt = Time.time + Cooldown;
            Vector3? hands = ability.invocation ? ability.invocation.HandCenter : null;
            ability.ClearInvocation();
            var origin = caster.transform.position + Vector3.up * 1.2f;
            var direction = caster.transform.forward;
            var target = caster.GetComponent<CombatTargeting>()?.Target;
            if (target && !target.IsDead)
            {
                var collider = target.GetComponent<Collider>();
                var point = collider ? collider.bounds.center : target.transform.position + Vector3.up;
                if (Vector3.Dot(point - origin, direction) > 0) direction = (point - origin).normalized;
            }
            var end = origin + direction * Range;
            Vector3 normal = Vector3.up;
            var hits = Physics.SphereCastAll(origin, StrikeRadius, direction, Range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
#if UNITY_EDITOR
            float reach = Range;
#endif
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(caster.transform)) continue;
#if UNITY_EDITOR
                reach = hit.distance;
#endif
                end = hit.point;
                var receiver = hit.collider.GetComponentInParent<IDamageReceiver>();
                if (receiver == null) normal = hit.normal;
                if (receiver != null)
                    receiver.ReceiveDamage(new DamageInfo(caster.gameObject, origin, Damage,
                        unblockable: true, knockbackDistance: 2.5f, heavyAttack: true,
                        styleId: "Pashupatastra"));
                break; // A wall or the first enemy ends the strike.
            }
#if UNITY_EDITOR
            DebugSweep?.Invoke(origin, origin + direction * reach, StrikeRadius, Damage);
#endif
            PashupataVfx.Release(caster, hands ?? origin, end, normal);
            caster.GetComponent<CombatCameraShake>()?.Hit(true);
        }
        void Update()
        {
            if (invocation && (!owner || owner.Health.IsDead || owner.ActiveMoveName != "Invoke Pashupatastra"))
                ClearInvocation();
        }
        void OnDisable() => ClearInvocation();
        void ClearInvocation()
        {
            if (invocation) ArenaWarmup.Release(invocation.gameObject);
            invocation = null;
        }
    }
}
