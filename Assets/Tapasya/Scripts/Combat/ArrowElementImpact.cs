using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    public enum ArrowElement { None, Fire, Frost, Poison, Shadow, Radiance }

    internal sealed class ArrowElementImpact : MonoBehaviour
    {
        internal const float Radius = 1.4f;
        private const int TickCount = 3;
        private const float TickInterval = .5f;
        private const float EffectDuration = TickCount * TickInterval;
        private const string ArcKey = "Fire arrow spread";
        internal static readonly Color Ember = new Color(1f, .27f, .04f);
        internal static readonly Color Radiant = new Color(1f, .85f, .52f);
#if UNITY_EDITOR
        internal static event System.Action<ArrowElement> DebugFollowUp;
#endif
        private const string FieldKey = "Elemental arrow damage field";
        private const string ContactKey = "Charged arrow contact";
        private const float ContactLifetime = .4f;

        internal static IEnumerable WarmArena(ArenaWarmup arena)
        {
            foreach (var step in arena.WarmPool(ArcKey, 8, () => BuildArc().gameObject)) yield return step;
            foreach (var step in arena.WarmPool(FieldKey, 20, () => BuildField().gameObject)) yield return step;
            foreach (var step in arena.WarmPool(ContactKey, 8, BuildChargedContact)) yield return step;
        }

        internal static void PlayChargedContact(Vector3 point, Vector3 normal, Color tint, float strength)
        {
            point += normal * .035f;
            var flash = Color.Lerp(tint, Color.white, .45f);
            MysticCastVfx.Burst(point, normal, Mathf.Lerp(.36f, .66f, strength), .18f, flash);

            var arena = ArenaWarmup.Current;
            var rotation = Quaternion.FromToRotation(Vector3.forward, normal);
            var effect = arena ? arena.Rent(ContactKey, point, rotation, ContactLifetime) : BuildChargedContact();
            if (!effect) return;
            effect.transform.SetPositionAndRotation(point, rotation);
            var sparks = effect.GetComponent<ParticleSystem>();
            var main = sparks.main;
            main.startColor = new ParticleSystem.MinMaxGradient(tint, flash);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, Mathf.Lerp(3.2f, 5.4f, strength));
            effect.SetActive(true);
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            sparks.Play();
            if (!arena) Destroy(effect, ContactLifetime);
        }

        private static GameObject BuildChargedContact()
        {
            var effect = new GameObject(ContactKey);
            effect.SetActive(false);
            var sparks = effect.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.duration = .1f;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.13f, .3f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .065f);
            main.maxParticles = 24;
            var emission = sparks.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)24) });
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 42f;
            shape.radius = .035f;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Archery/ArrowEmbers");
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .12f;
            return effect;
        }

        private readonly struct Target
        {
            public readonly EnemyDamageReceiver Receiver;
            public readonly Vector3 Center;
            public readonly float DistanceSquared;
            private readonly CombatHealth health;
            private readonly EnemyAI brain;
            private readonly uint spawnVersion;

            public Target(EnemyDamageReceiver receiver, Vector3 center, float distanceSquared)
            {
                Receiver = receiver;
                Center = center;
                DistanceSquared = distanceSquared;
                health = receiver.GetComponent<CombatHealth>();
                brain = receiver.GetComponent<EnemyAI>();
                spawnVersion = brain ? brain.SpawnVersion : 0;
            }

            public bool Alive => Receiver && Receiver.isActiveAndEnabled && health && !health.IsDead &&
                (!brain || spawnVersion == brain.SpawnVersion);
        }

        internal static void Resolve(ArrowElement element, GameObject owner, Vector3 point,
            EnemyDamageReceiver primary, float damage)
        {
            if (!owner || !primary || primary.transform.IsChildOf(owner.transform) || damage <= 0) return;
            var visuals = ArrowImpactVisuals.Library;
            if (element == ArrowElement.Poison)
            {
                PlayImpact(element, visuals, point);
                var arena = ArenaWarmup.Current;
                var field = arena ? arena.Rent(FieldKey, point, Quaternion.identity) : BuildField().gameObject;
                if (!field)
                {
                    arena.StartCoroutine(Tick(null, owner, point, damage));
                    return;
                }
                field.name = "Arrow poison cloud";
                field.transform.position = point;
                field.SetActive(true);
                field.GetComponent<ArrowElementImpact>().StartCoroutine(Tick(field, owner, point, damage));
                return;
            }

            var targets = FindTargets(owner, point, primary);
            if (element == ArrowElement.Fire)
            {
                PlayChargedContact(point, Vector3.up, Ember, 1);
                foreach (var target in targets)
                {
                    if (!target.Alive) continue;
                    target.Receiver.Ignite(owner, damage);
                    if (target.Receiver != primary) DrawArc(point, target.Center);
                }
                return;
            }
            if (element == ArrowElement.Radiance)
            {
                MysticCastVfx.Burst(point, Vector3.up, Radius, .3f, Radiant);
                targets.Sort((left, right) => left.DistanceSquared.CompareTo(right.DistanceSquared));
                int nearby = 0;
                foreach (var target in targets)
                {
                    if (!target.Alive || !target.Receiver.TryGetComponent<EnemyAI>(out var enemy)) continue;
                    if (target.Receiver != primary && nearby++ >= 2) continue;
                    enemy.Blind();
                }
                return;
            }

            if (element == ArrowElement.Frost) PlayImpact(element, visuals, point);
            foreach (var target in targets)
                Hit(target, element, owner, point, damage);
        }

        private static IEnumerator Tick(GameObject field, GameObject owner, Vector3 point, float damage)
        {
            var interval = new WaitForSeconds(TickInterval);
            for (int i = 0; i < TickCount; i++)
            {
                yield return interval;
                if (!owner) break;
                foreach (var target in FindTargets(owner, point))
                    Hit(target, ArrowElement.Poison, owner, point, damage / TickCount);
            }
            if (field) ArenaWarmup.Release(field);
        }

        private static ArrowElementImpact BuildField() => new GameObject(FieldKey).AddComponent<ArrowElementImpact>();

        private static List<Target> FindTargets(GameObject owner, Vector3 point, EnemyDamageReceiver primary = null)
        {
            var nearest = new Dictionary<EnemyDamageReceiver, Target>();
            if (primary && !primary.transform.IsChildOf(owner.transform))
                nearest.Add(primary, new Target(primary, point, 0));
            foreach (var collider in Physics.OverlapSphere(point, Radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var receiver = collider.GetComponentInParent<EnemyDamageReceiver>();
                if (!receiver || receiver.transform.IsChildOf(owner.transform)) continue;
                float distance = (collider.ClosestPoint(point) - point).sqrMagnitude;
                if (nearest.TryGetValue(receiver, out var previous) && previous.DistanceSquared <= distance) continue;
                var candidate = new Target(receiver, collider.bounds.center, distance);
                if (candidate.Alive) nearest[receiver] = candidate;
            }
            return new List<Target>(nearest.Values);
        }

        private static void Hit(Target target, ArrowElement element, GameObject owner, Vector3 point, float damage)
        {
            if (!owner || !target.Alive) return;
            var result = target.Receiver.ReceiveDamage(new DamageInfo(owner, point, damage, classifyByDamage: false,
                skipImpactSlowMotion: true, arrowElement: element));
            if (element == ArrowElement.Frost && result == DamageResult.Hit && target.Alive)
                target.Receiver.GetComponent<EnemyAI>()?.Freeze(EffectDuration);
        }

        internal static void Detonate(GameObject owner, Vector3 point, float damage)
        {
#if UNITY_EDITOR
            DebugFollowUp?.Invoke(ArrowElement.Fire);
#endif
            MysticCastVfx.Burst(point, Vector3.up, .65f, .15f, new Color(1f, .95f, .7f));
            MysticCastVfx.Burst(point, Vector3.up, Radius, .45f, Ember);
            PlayChargedContact(point, Vector3.up, Ember, 1);
            Tapasya.Audio.GameAudio.Play("HeavyHit", point, .75f, pitch: .72f);
            foreach (var target in FindTargets(owner, point))
                Hit(target, ArrowElement.Fire, owner, point, damage);
        }

        internal static void Shatter(GameObject owner, Vector3 point, EnemyDamageReceiver primary)
        {
#if UNITY_EDITOR
            DebugFollowUp?.Invoke(ArrowElement.Frost);
#endif
            var ice = new Color(.55f, .9f, 1f);
            MysticCastVfx.Burst(point + Vector3.up * .2f, Vector3.up, Radius, .35f, ice);
            PlayChargedContact(point + Vector3.up * .4f, Vector3.up, ice, 1);
            foreach (var target in FindTargets(owner, point, primary))
                if (target.Receiver != primary && target.Alive &&
                    target.Receiver.TryGetComponent<EnemyAI>(out var enemy))
                    enemy.ApplyGroundedStagger(point, .25f, .15f, .4f);
        }

        internal static GameObject StatusGlow(Transform parent, Vector3 localPosition, Color color, float size)
        {
            var glow = new GameObject("Element status glow");
            glow.SetActive(false);
            glow.transform.SetParent(parent, false);
            glow.transform.localPosition = localPosition;
            var particles = glow.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.startColor = color;
            main.startSize = size;
            main.startSpeed = 0;
            main.startLifetime = .3f;
            main.maxParticles = 6;
            var shape = particles.shape;
            shape.enabled = false;
            var emission = particles.emission;
            emission.rateOverTime = 14;
            glow.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("Archery/ArrowEmbers");
            glow.SetActive(true);
            return glow;
        }

        private static void PlayImpact(ArrowElement element, ArrowImpactVisuals visuals, Vector3 point)
        {
            bool played = visuals && (element switch
            {
                ArrowElement.Frost => AstraSpellVfx.Impact(visuals.frost, point, .65f),
                ArrowElement.Poison => AstraSpellVfx.Impact(visuals.poison, point, Radius / 5.5f,
                    duration: EffectDuration),
                ArrowElement.Shadow => AstraSpellVfx.Impact(visuals.shadow, point, .65f),
                _ => false
            });
            if (!played) MysticCastVfx.Burst(point, Vector3.up, Radius, .25f);
        }

        private static void DrawArc(Vector3 start, Vector3 end)
        {
            var arena = ArenaWarmup.Current;
            var item = arena ? arena.Rent(ArcKey, start, Quaternion.identity, .16f) : BuildArc().gameObject;
            if (!item) return;
            var arc = item.GetComponent<LineRenderer>();
            for (int i = 0; i < arc.positionCount; i++)
            {
                float progress = i / (float)(arc.positionCount - 1);
                arc.SetPosition(i, Vector3.Lerp(start, end, progress) +
                    Vector3.up * (Mathf.Sin(progress * Mathf.PI) * .35f));
            }
            item.SetActive(true);
            if (!arena) Destroy(item, .16f);
        }

        private static LineRenderer BuildArc()
        {
            var arc = new GameObject(ArcKey).AddComponent<LineRenderer>();
            arc.sharedMaterial = MysticCastVfx.Material;
            arc.startColor = new Color(1, .8f, .25f);
            arc.endColor = Ember;
            arc.widthMultiplier = .045f;
            arc.positionCount = 5;
            return arc;
        }
    }
}
