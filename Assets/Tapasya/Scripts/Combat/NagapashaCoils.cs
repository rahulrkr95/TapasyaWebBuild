using UnityEngine;
using UnityEngine.Rendering;

namespace Tapasya.Combat
{
    public sealed class NagapashaCoils : MonoBehaviour
    {
        internal static readonly Color Color = new Color(.38f, 1f, .48f, .95f);
        private const int Points = 48;
        private const float StandardEnemyHeight = 1.8f;
        private static Material glow;
        internal static Material Glow
        {
            get
            {
                if (!glow) glow = Resources.Load<Material>("Archery/NagapashaGlow");
                return glow ? glow : MysticCastVfx.Material;
            }
        }
        private LineRenderer[] ribbons;
        private Vector3[][] paths;
        private LineRenderer seal;
        private ParticleSystem sparks;
        private float formedAt;
        private float dissolveAt = -1;
        private const string PoolKey = "Nagapasha coils";

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena, int enemies)
        {
            var prefab = Resources.Load<GameObject>("Archery/NagapashaCoils");
            if (!prefab) yield break;
            foreach (var step in arena.WarmPool(PoolKey, enemies + 4, () => BuildInstance(prefab).gameObject))
                yield return step;
        }

        internal static NagapashaCoils Create(CharacterController target)
        {
            NagapashaCoils effect;
            var arena = ArenaWarmup.Current;
            if (arena)
            {
                var rental = arena.Rent(PoolKey, target.transform.position, target.transform.rotation);
                if (!rental) return null;
                effect = rental.GetComponent<NagapashaCoils>();
            }
            else
            {
                var prefab = Resources.Load<GameObject>("Archery/NagapashaCoils");
                if (!prefab) return null;
                effect = BuildInstance(prefab);
            }
            effect.transform.SetParent(target.transform, false);
            effect.transform.SetLocalPositionAndRotation(target.center, Quaternion.identity);
            effect.gameObject.SetActive(true);
            effect.Play(target.radius, target.height);
            return effect;
        }

        private static NagapashaCoils BuildInstance(GameObject prefab)
        {
            var effect = Instantiate(prefab).GetComponent<NagapashaCoils>();
            effect.Build();
            return effect;
        }

        private void Build()
        {
            ribbons = new LineRenderer[2];
            paths = new Vector3[ribbons.Length][];
            for (int ribbon = 0; ribbon < ribbons.Length; ribbon++)
            {
                var strand = new GameObject("Spectral serpent ribbon");
                strand.transform.SetParent(transform, false);
                var line = ribbons[ribbon] = strand.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.sharedMaterial = Glow;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = 0;
                line.numCapVertices = 4;
                line.widthCurve = new AnimationCurve(new Keyframe(0, .05f), new Keyframe(.16f, .65f),
                    new Keyframe(.82f, .8f), new Keyframe(.95f, 1.3f), new Keyframe(1, .15f));
                line.startColor = new Color(.15f, .56f, .28f, .45f);
                line.endColor = Color;
                paths[ribbon] = new Vector3[Points];
            }

            var ground = new GameObject("Nagapasha ground seal");
            ground.transform.SetParent(transform, false);
            seal = ground.AddComponent<LineRenderer>();
            seal.useWorldSpace = false;
            seal.sharedMaterial = Glow;
            seal.shadowCastingMode = ShadowCastingMode.Off;
            seal.receiveShadows = false;
            seal.loop = true;
            seal.widthMultiplier = .065f;
            seal.positionCount = Points;

            var impact = new GameObject("Nagapasha impact sparks");
            impact.transform.SetParent(ground.transform, false);
            sparks = impact.AddComponent<ParticleSystem>();
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = .35f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .58f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.26f, .9f, .42f), new Color(.88f, 1, .49f));
            main.gravityModifier = .32f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.rotation = new Vector3(-90, 0, 0);
            shape.angle = 48;
            var emission = sparks.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 42) });
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = Glow;
        }

        private void Play(float radius, float height)
        {
            formedAt = Time.time;
            dissolveAt = -1;
            float localSize = Mathf.Max(1f, height / StandardEnemyHeight);
            float worldSize = Mathf.Max(1f, transform.TransformVector(Vector3.up * height).magnitude / StandardEnemyHeight);
            for (int ribbon = 0; ribbon < ribbons.Length; ribbon++)
            {
                var line = ribbons[ribbon];
                line.positionCount = 0;
                line.widthMultiplier = Mathf.Clamp(radius / localSize * .38f, .08f, .22f) * worldSize;
                var path = paths[ribbon];
                for (int i = 0; i < path.Length; i++)
                {
                    float t = i / (float)(Points - 1);
                    float angle = t * Mathf.PI * 4.6f + ribbon * Mathf.PI;
                    float headFlare = Mathf.SmoothStep(0, .22f, Mathf.InverseLerp(.83f, 1, t));
                    float wrapRadius = radius + (.14f + headFlare) * localSize;
                    path[i] = new Vector3(Mathf.Cos(angle) * wrapRadius,
                        (t - .5f) * height * .75f, Mathf.Sin(angle) * wrapRadius);
                }
            }
            seal.transform.localPosition = Vector3.down * (height * .5f - .08f * localSize);
            seal.widthMultiplier = .065f * worldSize;
            for (int i = 0; i < Points; i++)
            {
                float angle = i * 2 * Mathf.PI / Points;
                float sealRadius = (radius + .45f * localSize) * (i % 6 == 0 ? 1.12f : 1);
                seal.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * sealRadius);
            }
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.7f * worldSize, 4.2f * worldSize);
            main.startSize = new ParticleSystem.MinMaxCurve(.045f * worldSize, .12f * worldSize);
            var shape = sparks.shape;
            shape.radius = radius * .85f;
            sparks.Play(false);
            enabled = true;
            Update();
        }

        internal void Dissolve()
        {
            if (ArenaWarmup.Current) transform.SetParent(ArenaWarmup.Current.transform, true);
            dissolveAt = Time.time;
            enabled = true;
        }

        private void Awake() => enabled = false;

        private void Update()
        {
            float age = Time.time - formedAt;
            float opacity = dissolveAt < 0 ? 1 : 1 - Mathf.Clamp01((Time.time - dissolveAt) / .24f);
            float reveal = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .34f));
            float pulse = .88f + Mathf.Sin(age * 7) * .12f;
            for (int i = 0; i < ribbons.Length; i++)
            {
                var line = ribbons[i];
                int visible = Mathf.Clamp(Mathf.CeilToInt(reveal * Points), 2, Points);
                if (line.positionCount != visible)
                {
                    line.positionCount = visible;
                    for (int point = 0; point < visible; point++) line.SetPosition(point, paths[i][point]);
                }
                var start = line.startColor;
                var end = line.endColor;
                start.a = .45f * opacity;
                end.a = Color.a * opacity * pulse;
                line.startColor = start;
                line.endColor = end;
            }
            seal.transform.localScale = Vector3.one * Mathf.Lerp(.45f, 1.12f, reveal);
            var sealColor = Color;
            sealColor.a = Mathf.Lerp(.85f, .38f, Mathf.Clamp01(age * 2)) * pulse * opacity;
            seal.startColor = seal.endColor = sealColor;
            if (opacity <= 0) ArenaWarmup.Release(gameObject);
        }
    }
}
