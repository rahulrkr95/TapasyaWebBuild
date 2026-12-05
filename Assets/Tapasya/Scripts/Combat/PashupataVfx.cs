using Tapasya.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    internal sealed class PashupataVfx : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, .59f, .16f);
        static readonly Color WhiteGold = new Color(1f, .94f, .72f);
        LineRenderer[] rings;
        LineRenderer[] sparks;
        LineRenderer shaft, streak;
        Transform caster, leftHand, rightHand;
        Vector3 start, end, normal, waveCenter;
        float age, flight;
        bool released, impacted;
        const string InvocationKey = "Pashupatastra invocation";
        const string StrikeKey = "Pashupatastra strike";

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena)
        {
            foreach (var step in arena.WarmPool(InvocationKey, 1, () => Build(InvocationKey).gameObject)) yield return step;
            foreach (var step in arena.WarmPool(StrikeKey, 2, () => Build(StrikeKey).gameObject)) yield return step;
        }

        internal Vector3 HandCenter => leftHand && rightHand
            ? (leftHand.position + rightHand.position) * .5f
            : caster.position + Vector3.up * 1.25f + caster.forward * .55f;

        static PashupataVfx Create(ShastraCombatController owner, string name)
        {
            var arena = ArenaWarmup.Current;
            var root = arena ? arena.Rent(name, Vector3.zero, Quaternion.identity) : Build(name).gameObject;
            if (!root) return null;
            if (!arena) SceneManager.MoveGameObjectToScene(root, owner.gameObject.scene);
            var fx = root.GetComponent<PashupataVfx>();
            fx.caster = owner.transform;
            fx.leftHand = fx.rightHand = null;
            fx.age = 0;
            fx.released = fx.impacted = false;
            return fx;
        }

        static PashupataVfx Build(string name)
        {
            var fx = new GameObject(name).AddComponent<PashupataVfx>();
            if (name == InvocationKey)
            {
                fx.rings = new[] { fx.Line("Outer sigil", 65), fx.Line("Inner sigil", 65),
                    fx.Line("Sigil star", 13), fx.Line("Hand orbit", 49), fx.Line("Crossing orbit", 49) };
                fx.sparks = fx.MakeSparks(28, "Rising motes");
            }
            else
            {
                fx.streak = fx.Line("Divine arrow streak", 2);
                fx.shaft = fx.Line("Impact light shaft", 2);
                fx.rings = new[] { fx.Line("Impact shockwave", 65), fx.Line("Impact outer wave", 65) };
                fx.sparks = fx.MakeSparks(36, "Impact dust and sparks");
            }
            return fx;
        }

        internal static PashupataVfx Begin(ShastraCombatController owner)
        {
            var fx = Create(owner, InvocationKey);
            if (!fx) return null;
            var animator = owner.GetComponent<CombatAnimatorBridge>()?.animator;
            if (animator && animator.isHuman)
            {
                fx.leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                fx.rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
            fx.start = owner.transform.position + Vector3.up * .06f;
            GameAudio.Play("HeavyHit", fx.start, .26f, pitch: .55f);
            fx.Windup(0);
            fx.gameObject.SetActive(true);
            return fx;
        }

        internal void Windup(float progress)
        {
            float t = Mathf.Clamp01(progress);
            float peak = Mathf.SmoothStep(0, 1, t);
            float gather = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1f, t));
            Vector3 hands = HandCenter;
            Ring(rings[0], start, Quaternion.identity, 2.35f, t * 8f, t * 2f, .055f, Gold, peak);
            Ring(rings[1], start, Quaternion.identity, 1.82f, -t * 6f, t * -2f, .04f, WhiteGold, peak);
            Ring(rings[2], start, Quaternion.identity, 2.05f, t * 7f, .52f, .055f, Gold, peak, true);
            Ring(rings[3], hands, Quaternion.Euler(25, t * 250f, 65), Mathf.Lerp(1.35f, .12f, gather),
                6f, t * 12f, .105f, WhiteGold, peak);
            Ring(rings[4], hands, Quaternion.Euler(100, -t * 220f, -30), Mathf.Lerp(1.05f, .08f, gather),
                5f, -t * 10f, .08f, Gold, peak);
            for (int i = 0; i < sparks.Length; i++)
            {
                float phase = Mathf.Repeat(i * .618f + t * (i < 14 ? .7f : 1.6f), 1);
                Vector3 outward = Radial(i * 2.4f + t * 1.8f);
                bool dust = i < 14;
                Vector3 point = start + outward * Mathf.Lerp(dust ? 2.15f : 1.8f, dust ? 2.6f : .8f, phase)
                    + Vector3.up * phase * (dust ? .42f : 2.6f);
                if (!dust) point = Vector3.Lerp(point, hands, gather);
                Segment(sparks[i], point, point - Vector3.up * (dust ? .045f : .18f),
                    dust ? .105f : .045f, dust ? Gold : WhiteGold,
                    peak * Mathf.Sin(phase * Mathf.PI) * (dust ? .24f : .85f));
            }
        }

        internal static void Release(ShastraCombatController owner, Vector3 start, Vector3 end, Vector3 normal)
        {
            var fx = Create(owner, StrikeKey);
            if (!fx) return;
            fx.released = true;
            fx.start = start;
            fx.end = end;
            fx.normal = normal;
            fx.waveCenter = end;
            if (normal == Vector3.up)
            {
                float closest = 5f;
                foreach (var hit in Physics.RaycastAll(end + Vector3.up * .15f, Vector3.down, closest,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance >= closest || hit.transform.IsChildOf(owner.transform) ||
                        hit.collider.GetComponentInParent<CombatHealth>()) continue;
                    closest = hit.distance;
                    fx.waveCenter = hit.point;
                    fx.normal = hit.normal;
                }
            }
            fx.flight = Mathf.Clamp(Vector3.Distance(start, end) * .0048f, .025f, .12f);
            fx.shaft.enabled = fx.streak.enabled = false;
            foreach (var ring in fx.rings) ring.enabled = false;
            foreach (var spark in fx.sparks) spark.enabled = false;
            fx.gameObject.SetActive(true);
            MysticCastVfx.Burst(start, owner.transform.forward, 1.3f, .22f);
            GameAudio.Play("Swing", start, .8f, pitch: 1.2f);
        }

        void Update()
        {
            if (!released || Time.deltaTime <= 0) return;
            age += Time.deltaTime;
            float travel = Mathf.Clamp01(age / flight);
            Vector3 tip = Vector3.Lerp(start, end, travel);
            Segment(streak, tip, Vector3.Lerp(start, end, Mathf.Max(0, travel - .45f)), .21f,
                WhiteGold, 1f - Mathf.Clamp01((age - flight) / .13f));
            if (age < flight) return;
            if (!impacted)
            {
                impacted = true;
                var visuals = HimaSnowBurst.Visuals;
                if (visuals && AstraSpellVfx.Impact(visuals.divineImpactSpell, waveCenter, 1.5f))
                    shaft.enabled = false;
                GameAudio.Play("HeavyHit", end, .95f, pitch: .52f);
            }
            float elapsed = age - flight;
            float fade = 1f - Mathf.Clamp01(elapsed / .85f);
            float flash = 1f - Mathf.Clamp01(elapsed / .26f);
            Segment(shaft, end, end + Vector3.up * Mathf.Lerp(3f, 8f, flash), .85f * flash, WhiteGold, flash);
            var surface = Quaternion.FromToRotation(Vector3.up, normal);
            Ring(rings[0], waveCenter + normal * .06f, surface, .3f + elapsed * 8f, 6.28319f, 0, .18f * fade, Gold, fade);
            Ring(rings[1], waveCenter + normal * .08f, surface, .25f + elapsed * 5.5f, 6.28319f, 0, .095f * fade, WhiteGold, fade);
            for (int i = 0; i < sparks.Length; i++)
            {
                bool dust = i >= 22;
                float speed = 2f + i % 7 * .55f;
                Vector3 outward = surface * Radial(i * 2.4f);
                Vector3 point = (dust ? waveCenter : end) + outward * elapsed * speed
                    + normal * (dust ? .08f + elapsed * .35f : Mathf.Max(.07f, elapsed * (3f + i % 4) - 4f * elapsed * elapsed));
                Segment(sparks[i], point, point - outward * (dust ? .35f : .19f),
                    fade * (dust ? .27f : .068f), dust ? Gold : WhiteGold, fade * (dust ? .22f : .9f));
            }
            if (fade <= 0) ArenaWarmup.Release(gameObject);
        }

        LineRenderer[] MakeSparks(int count, string name)
        {
            var result = new LineRenderer[count];
            for (int i = 0; i < count; i++) result[i] = Line(name, 2);
            return result;
        }

        LineRenderer Line(string name, int count)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = MysticCastVfx.Material;
            line.positionCount = count;
            line.numCapVertices = 2;
            line.enabled = false;
            return line;
        }

        static Vector3 Radial(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        static void Ring(LineRenderer line, Vector3 center, Quaternion plane, float radius,
            float arc, float offset, float width, Color tint, float alpha, bool star = false)
        {
            line.enabled = alpha > 0;
            tint.a = alpha;
            line.startColor = line.endColor = tint;
            line.startWidth = line.endWidth = width;
            for (int i = 0; i < line.positionCount; i++)
            {
                float distance = star && i % 2 == 1 ? radius * .72f : radius;
                line.SetPosition(i, center + plane * Radial(offset + arc * i / (line.positionCount - 1f)) * distance);
            }
        }

        static void Segment(LineRenderer line, Vector3 head, Vector3 tail, float width, Color tint, float alpha)
        {
            line.enabled = alpha > 0;
            tint.a = alpha;
            line.startColor = tint;
            tint.a = 0;
            line.endColor = tint;
            line.startWidth = width;
            line.endWidth = width * .25f;
            line.SetPosition(0, head);
            line.SetPosition(1, tail);
        }
    }
}
