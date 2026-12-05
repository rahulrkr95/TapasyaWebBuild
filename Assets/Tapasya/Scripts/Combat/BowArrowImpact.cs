using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    public enum BowArrowFinisher { None, Vayavyastra, Vajra, Kalastambhanastra, Himastra }

    internal static class BowArrowImpact
    {
        private const float Radius = 4f;
#if UNITY_EDITOR
        internal static event System.Action<Vector3, float, float> DebugDamageArea;
#endif

        internal const string KalastambhanastraName = "Kālastambhanāstra";

        internal static Color Tint(BowArrowFinisher finisher) =>
            finisher == BowArrowFinisher.Himastra ? new Color(.55f, .85f, 1f) :
            finisher == BowArrowFinisher.Kalastambhanastra ? new Color(1f, .78f, .32f) :
            finisher == BowArrowFinisher.Vajra ? new Color(.65f, .65f, 1f) : new Color(.55f, 1f, .9f);

        internal static void Resolve(BowArrowFinisher finisher, GameObject owner, Vector3 point,
            Vector3 heading, float bowDamage, GameObject reservation = null)
        {
            if (!owner)
            {
                if (reservation) ArenaWarmup.Release(reservation);
                return;
            }
            if (finisher == BowArrowFinisher.Himastra)
            {
                HimaSnowBurst.ReleaseAt(owner.GetComponent<ShastraCombatController>(), point, reservation);
                return;
            }
            bool lightning = finisher == BowArrowFinisher.Vajra;
            float damage = bowDamage * (lightning ? 1.8f : 1.35f);
#if UNITY_EDITOR
            DebugDamageArea?.Invoke(point, Radius, damage);
#endif
            var targets = new HashSet<EnemyDamageReceiver>();
            foreach (var contact in Physics.OverlapSphere(point, Radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var target = contact.GetComponentInParent<EnemyDamageReceiver>();
                if (!target || !target.isActiveAndEnabled || targets.Contains(target)) continue;
                Vector3 center = contact.bounds.center;
                if (!HasClearPath(owner, point, center)) continue;
                targets.Add(target);
                Vector3 pushOrigin = target.transform.position - heading * 2f;
                var hit = new DamageInfo(owner, lightning ? point : pushOrigin, damage,
                    knockbackDistance: lightning ? 0 : 4f, knockbackDuration: .35f,
                    knockdownDuration: lightning ? 0 : 1.5f, classifyByDamage: false,
                    launchSpeed: lightning ? 10f : 0, styleId: finisher.ToString());
                if (target.ReceiveDamage(hit) == DamageResult.Hit && lightning)
                {
                    DrawLightning(center);
                    target.GetComponent<EnemyAI>()?.Blind();
                }
            }

            if (lightning) DrawLightning(point);
            else DrawWind(point, heading);
        }

        internal static void StopTime(Vector3 point, Vector3 normal, EnemyAI directTarget, bool landed)
        {
            var gold = Tint(BowArrowFinisher.Kalastambhanastra);
            MysticCastVfx.Burst(point + normal * .05f, normal, .85f, .28f, Color.Lerp(gold, Color.white, .45f));
            MysticCastVfx.Burst(point + Vector3.up * .12f, Vector3.up, Radius / 1.4f, .65f, gold);

            if (landed && directTarget) directTarget.ApplyKalastambhana(directHit: true);
            var nearby = new HashSet<EnemyAI>();
            foreach (var contact in Physics.OverlapSphere(point, Radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = contact.GetComponentInParent<EnemyAI>();
                if (!enemy || enemy == directTarget || !nearby.Add(enemy)) continue;
                enemy.ApplyKalastambhana(directHit: false);
            }
        }

        private static bool HasClearPath(GameObject owner, Vector3 point, Vector3 target)
        {
            Vector3 offset = target - point;
            foreach (var hit in Physics.RaycastAll(point, offset.normalized, offset.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(owner.transform) && !hit.collider.GetComponentInParent<CombatHealth>())
                    return false;
            return true;
        }

        private static void DrawWind(Vector3 point, Vector3 heading)
        {
            MysticCastVfx.WindGust(point, heading, Radius);
            var normal = heading.sqrMagnitude > .01f ? heading.normalized : Vector3.forward;
            MysticCastVfx.Burst(point - normal * .15f, normal, 1.6f, .29f, new Color(.64f, 1f, .95f));
            if (AstraGroundEffect.GroundPoint(point, out var ground))
                MysticCastVfx.Burst(ground + Vector3.up * .1f, Vector3.up, Radius * .7f, .55f,
                    new Color(.69f, .94f, .81f));
        }

        internal static void StrikeVajra(GameObject owner, Vector3 point, float bowDamage, HashSet<EnemyDamageReceiver> victims)
        {
            const float strikeRadius = 1.8f;
            float damage = bowDamage * 1.8f;
#if UNITY_EDITOR
            DebugDamageArea?.Invoke(point, strikeRadius, damage);
#endif
            DrawLightning(point);
            foreach (var contact in Physics.OverlapSphere(point, strikeRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var target = contact.GetComponentInParent<EnemyDamageReceiver>();
                if (!target || !target.isActiveAndEnabled || victims.Contains(target) ||
                    !HasClearPath(owner, point, contact.bounds.center)) continue;
                if (target.ReceiveDamage(new DamageInfo(owner, point, damage, classifyByDamage: false,
                    launchSpeed: 10f, styleId: nameof(BowArrowFinisher.Vajra))) == DamageResult.Hit)
                {
                    victims.Add(target);
                    target.GetComponent<EnemyAI>()?.Blind();
                }
            }
        }

        private const string BoltKey = "Vajra lightning";

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena) =>
            arena.WarmPool(BoltKey, 6, BuildBolt);

        private static void DrawLightning(Vector3 point)
        {
            var visuals = HimaSnowBurst.Visuals;
            if (visuals && AstraSpellVfx.Impact(visuals.divineImpactSpell, point)) return;

            var arena = ArenaWarmup.Current;
            var bolt = arena ? arena.Rent(BoltKey, point, Quaternion.identity, .2f) : BuildBolt();
            if (!bolt) return;
            var line = bolt.GetComponent<LineRenderer>();
            for (int i = 0; i < line.positionCount; i++)
            {
                float height = i / (float)(line.positionCount - 1);
                var offset = Vector3.zero;
                if (i > 0 && i < line.positionCount - 1)
                    offset = new Vector3(Mathf.Sin(i * 7f), 0, Mathf.Cos(i * 5f)) * .55f;
                line.SetPosition(i, point + Vector3.up * (height * 12f) + offset);
            }
            bolt.SetActive(true);
            if (!arena) Object.Destroy(bolt, .2f);
            MysticCastVfx.Burst(point, Vector3.up, 1.2f, .25f);
        }

        private static GameObject BuildBolt()
        {
            var line = new GameObject(BoltKey).AddComponent<LineRenderer>();
            line.sharedMaterial = MysticCastVfx.Material;
            line.startColor = Tint(BowArrowFinisher.Vajra);
            line.endColor = Color.white;
            line.startWidth = .09f;
            line.endWidth = .15f;
            line.positionCount = 9;
            return line.gameObject;
        }
    }
}
