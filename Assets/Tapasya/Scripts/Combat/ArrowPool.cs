using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    // Slots, visuals and effects are authored in the prefab, never expanded during play.
    public sealed class ArrowPool : MonoBehaviour
    {
        public ArrowProjectile[] arrows;
        [SerializeField, Min(.1f)] private float rainMinRadius = 2;
        [SerializeField, Min(.1f)] private float rainMaxRadius = 5;
        public int Capacity => arrows == null ? 0 : arrows.Length;
        public int ActiveCount
        {
            get
            {
                int count = 0;
                if (arrows != null) foreach (var arrow in arrows) if (arrow && arrow.IsFlying) count++;
                return count;
            }
        }

        public bool TryLaunch(GameObject owner, Vector3 position, Quaternion rotation, float speed, float damage, bool fire, bool splitVolley = false, bool piercing = false, float maxDistance = 120, Vector3? ballisticTarget = null, bool rainSeed = false, CombatHealth rainFollowTarget = null, EnemyAI bindTarget = null, RainEllipse? rainArea = null, BowArrowFinisher finisher = BowArrowFinisher.None, Vector3? strikePoint = null, System.Action<Vector3> rainLanded = null, Light chargeLight = null, ArrowElement element = ArrowElement.None, float elementCharge = 0, GameObject astraTip = null, GameObject impactReservation = null)
        {
            if (!isActiveAndEnabled || arrows == null) return false;
            foreach (var arrow in arrows)
            {
                if (!arrow || arrow.IsFlying || arrow.gameObject.activeSelf) continue;
                arrow.SetPool(this);
                arrow.transform.SetParent(null, true);
                arrow.transform.SetPositionAndRotation(position, rotation);
                arrow.SetChargeLight(chargeLight);
                arrow.Launch(owner, speed, damage, fire, splitVolley, piercing, maxDistance, bindTarget, finisher, strikePoint);
                arrow.ImpactReservation = impactReservation;
                if (astraTip) arrow.AttachAstraTip(astraTip);
                arrow.SetElement(element, elementCharge);
                if (ballisticTarget.HasValue) arrow.ConfigureBallistic(ballisticTarget.Value, rainSeed, rainFollowTarget, rainArea, rainLanded);
                return true;
            }
            // A full pool skips the shot instead of allocating or stealing a live arrow.
            return false;
        }

        private void Awake()
        {
            if (arrows == null) return;
            foreach (var arrow in arrows) if (arrow) arrow.SetPool(this);
        }

        public const int RainArrowCount = 28;
        public void BeginRain(GameObject owner, Vector3 origin, Vector3 target, CombatHealth followTarget, float damage, System.Action<Vector3> firstLanding = null)
        {
            if (!isActiveAndEnabled || !owner) return;
            var health = owner.GetComponent<CombatHealth>();
            if (health && health.IsDead) return;
            float fallTime = ArrowProjectile.RainFallTime(origin, target);
            target = ArrowProjectile.PredictRainTarget(followTarget, target, fallTime);
            // Recalculate after changes in the predicted target height.
            fallTime = ArrowProjectile.RainFallTime(origin, target);
            target = ArrowProjectile.PredictRainTarget(followTarget, target, fallTime);
            var area = FitRainEllipse(owner, target, followTarget, fallTime);
            var visuals = HimaSnowBurst.Visuals;
            bool playedLanding = false;
            void PlayFirstLanding(Vector3 point)
            {
                if (playedLanding) return;
                playedLanding = true;
                firstLanding?.Invoke(point);
                if (!visuals) return;
                AstraSpellVfx.Impact(visuals.bhargavaLandingSpell, point);
                if (owner && owner.TryGetComponent<ShastraCombatController>(out var caster))
                    AstraGroundEffect.AddRainFire(caster, visuals, point);
            }
            System.Action<Vector3> onLand = PlayFirstLanding;
            for (int i = 0; i < RainArrowCount; i++)
            {
                float angle = i * 2.399963f;
                float radius = Mathf.Sqrt(i / (float)(RainArrowCount - 1));
                Vector3 landing = area.Point(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                if (!TryLaunch(owner, origin, Quaternion.LookRotation(landing - origin), 30, damage, true,
                    ballisticTarget: landing, rainArea: area, rainLanded: onLand)) break;
            }
        }

        private RainEllipse FitRainEllipse(GameObject owner, Vector3 center, CombatHealth followTarget, float fallTime)
        {
            float minRadius = Mathf.Max(.1f, rainMinRadius);
            float maxRadius = Mathf.Max(minRadius, rainMaxRadius);
            var seen = new HashSet<CombatHealth>();
            var offsets = new List<Vector2>();
            Vector3 currentTarget = followTarget ? followTarget.transform.position : center;
            Vector3 searchCenter = (currentTarget + center) * .5f;
            float searchRadius = maxRadius + Vector3.Distance(searchCenter, center);
            float xx = 0, xz = 0, zz = 0;
            foreach (var collider in Physics.OverlapSphere(searchCenter, searchRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = collider.GetComponentInParent<CombatHealth>();
                if (!enemy || enemy == followTarget || enemy.IsDead || !enemy.isActiveAndEnabled ||
                    enemy.transform.IsChildOf(owner.transform) || !seen.Add(enemy) ||
                    enemy.GetComponent<IDamageReceiver>() == null) continue;

                Vector3 delta = ArrowProjectile.PredictRainMotion(enemy, fallTime) - center;
                var offset = new Vector2(delta.x, delta.z);
                if (offset.sqrMagnitude > maxRadius * maxRadius || Mathf.Abs(delta.y) > maxRadius) continue;
                offsets.Add(offset);
                xx += offset.x * offset.x;
                xz += offset.x * offset.y;
                zz += offset.y * offset.y;
            }

            // Find the direction with the greatest spread about the aimed center.
            float angle = .5f * Mathf.Atan2(2 * xz, xx - zz);
            var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var across = new Vector2(-axis.y, axis.x);
            float alongRadius = minRadius, acrossRadius = minRadius;
            // Give larger groups extra room, proportional to their spread on each axis.
            float padding = 1 + .25f * offsets.Count / (offsets.Count + 3f);
            foreach (var offset in offsets)
            {
                alongRadius = Mathf.Max(alongRadius, Mathf.Abs(Vector2.Dot(offset, axis)) * padding);
                acrossRadius = Mathf.Max(acrossRadius, Mathf.Abs(Vector2.Dot(offset, across)) * padding);
            }

            // Points near both axis limits can still lie outside the ellipse.
            float fit = 1;
            foreach (var offset in offsets)
            {
                float along = Vector2.Dot(offset, axis) / alongRadius;
                float side = Vector2.Dot(offset, across) / acrossRadius;
                fit = Mathf.Max(fit, along * along + side * side);
            }
            fit = Mathf.Sqrt(fit);
            return new RainEllipse(center, axis, Mathf.Min(maxRadius, alongRadius * fit),
                Mathf.Min(maxRadius, acrossRadius * fit));
        }

        public readonly struct RainEllipse
        {
            private readonly Vector3 center;
            private readonly Vector2 axis;
            private readonly Vector2 crossAxis;
            private readonly float alongRadius;
            private readonly float acrossRadius;

            internal RainEllipse(Vector3 center, Vector2 axis, float alongRadius, float acrossRadius)
            {
                this.center = center;
                this.axis = axis;
                crossAxis = new Vector2(-axis.y, axis.x);
                this.alongRadius = alongRadius;
                this.acrossRadius = acrossRadius;
            }

            internal Vector3 Point(float along, float across)
            {
                Vector2 offset = axis * (along * alongRadius) + crossAxis * (across * acrossRadius);
                return center + new Vector3(offset.x, 0, offset.y);
            }

            internal bool Contains(Vector3 point)
            {
                var offset = new Vector2(point.x - center.x, point.z - center.z);
                float along = Vector2.Dot(offset, axis) / alongRadius;
                float across = Vector2.Dot(offset, crossAxis) / acrossRadius;
                return along * along + across * across <= 1.0001f;
            }
        }

        private void OnDisable()
        {
            if (arrows == null) return;
            foreach (var arrow in arrows) if (arrow && arrow.IsFlying) arrow.ReturnToPool();
        }
    }
}
