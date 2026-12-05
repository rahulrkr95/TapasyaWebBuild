using UnityEngine;
namespace Tapasya.Combat
{
    // Short-lived, bounded presentation effects; damage remains owned by AstraSphere.
    public sealed class MysticCastVfx : MonoBehaviour
    {
        static Material glow, spellCore;
        internal static readonly Color SpellPurple = new Color(.72f, .24f, 1f);
        Color ringColor;
        float age, lifetime;
        Vector3 initialScale;
        LineRenderer ring;
        LineRenderer[] windRibbons;
        float windRadius;
        bool windRelease;
        const string RingKey = "Arcane shock ring";
        const string WindKey = "Vayavyastra wind vortex";

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena)
        {
            foreach (var step in arena.WarmPool(RingKey, ArrowPool.RainArrowCount + 12, () => BuildRing().gameObject)) yield return step;
            foreach (var step in arena.WarmPool(WindKey, 4, () => BuildWind().gameObject)) yield return step;
        }

        public static void WindGust(Vector3 point, Vector3 heading, float radius, bool bowRelease = false)
        {
            var forward = heading.sqrMagnitude > .01f ? heading.normalized : Vector3.forward;
            var rotation = Quaternion.LookRotation(forward);
            var root = ArenaWarmup.Current ? ArenaWarmup.Current.Rent(WindKey, point, rotation) : BuildWind().gameObject;
            if (!root) return;
            root.transform.SetPositionAndRotation(point, rotation);
            var effect = root.GetComponent<MysticCastVfx>();
            effect.age = 0;
            effect.lifetime = bowRelease ? .32f : .64f;
            effect.windRadius = radius;
            effect.windRelease = bowRelease;
            effect.UpdateWind(0);
            root.SetActive(true);
        }

        static MysticCastVfx BuildWind()
        {
            var root = new GameObject(WindKey);
            var effect = root.AddComponent<MysticCastVfx>();
            effect.windRibbons = new LineRenderer[12];
            for (int i = 0; i < effect.windRibbons.Length; i++)
            {
                var ribbon = new GameObject(i < 7 ? "Spiraling gust" : "Low wind streak");
                ribbon.transform.SetParent(root.transform, false);
                var line = ribbon.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.sharedMaterial = Material;
                line.positionCount = 24;
                line.widthCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                line.numCapVertices = 3;
                effect.windRibbons[i] = line;
            }
            return effect;
        }

        void UpdateWind(float time)
        {
            float fade = 1f - Mathf.SmoothStep(0, 1, time);
            float expansion = 1f - (1f - time) * (1f - time);
            for (int i = 0; i < windRibbons.Length; i++)
            {
                var line = windRibbons[i];
                bool stream = i >= 7;
                var color = stream ? new Color(.38f, .84f, .77f) : Color.Lerp(new Color(.33f, .94f, .8f), Color.white, i % 3 / 2f);
                color.a = fade * (stream ? .6f : .92f);
                line.startColor = color;
                color.a = 0;
                line.endColor = color;
                line.widthMultiplier = windRadius * fade * (stream ? .026f : .047f);
                for (int j = 0; j < line.positionCount; j++)
                {
                    float along = j / (line.positionCount - 1f);
                    float angle = i * 2.4f + time * 8f - along * (stream ? .55f : 2.6f);
                    float spread = windRadius * (.10f + expansion * (windRelease ? .23f : .62f)) * (1f - along * .52f);
                    float travel = windRadius * (expansion * (windRelease ? 1.45f : .92f) - along * (stream ? .77f : .48f));
                    float x = Mathf.Cos(angle) * spread;
                    float y = Mathf.Sin(angle) * spread * (windRelease ? 1f : .75f);
                    line.SetPosition(j, new Vector3(x, y, travel));
                }
            }
        }
        public static void Burst(Vector3 position, Vector3 normal, float radius, float duration, Color? color = null)
        {
            var rotation = Quaternion.FromToRotation(Vector3.forward, normal);
            var go = ArenaWarmup.Current
                ? ArenaWarmup.Current.Rent(RingKey, position, rotation)
                : BuildRing().gameObject;
            if (!go) return;
            go.transform.SetPositionAndRotation(position, rotation);
            var effect = go.GetComponent<MysticCastVfx>();
            effect.age = 0;
            effect.lifetime = duration;
            effect.ringColor = color ?? new Color(.35f, .8f, 1f);
            effect.initialScale = Vector3.one * radius;
            effect.ring.startColor = effect.ring.endColor = effect.ringColor;
            go.transform.localScale = effect.initialScale * .25f;
            go.SetActive(true);
        }
        private static MysticCastVfx BuildRing()
        {
            var go = new GameObject(RingKey);
            var effect = go.AddComponent<MysticCastVfx>();
            var line = go.AddComponent<LineRenderer>(); effect.ring = line;
            line.useWorldSpace = false; line.loop = true; line.positionCount = 64;
            line.widthMultiplier = .045f; line.sharedMaterial = Material;
            for (int i = 0; i < 64; i++)
            { float a = i * Mathf.PI * 2 / 64; line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0)); }
            return effect;
        }
        public static Material Material
        {
            get
            {
                if (!glow)
                {
                    glow = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                    glow.SetColor("_BaseColor", Color.white);
                    glow.SetFloat("_Surface", 1); glow.SetFloat("_Blend", 2);
                    glow.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    glow.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    glow.SetFloat("_ZWrite", 0); glow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glow.renderQueue = 3000;
                }
                return glow;
            }
        }
        public static void Projectile(GameObject go)
        {
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Material; trail.time = .18f; trail.minVertexDistance = .08f;
            trail.startWidth = .18f; trail.endWidth = 0;
            trail.startColor = new Color(.72f, .24f, 1f, .95f);
            trail.endColor = new Color(.52f, .08f, .95f, 0f);
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Spell core"; core.transform.SetParent(go.transform, false); core.transform.localScale = Vector3.one * .16f;
            var collider = core.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            if (!spellCore)
            {
                spellCore = new Material(Material) { name = "Purple spell glow" };
                spellCore.SetColor("_BaseColor", new Color(2.3f, .65f, 3.6f, 1f));
            }
            core.GetComponent<Renderer>().sharedMaterial = spellCore;
        }
        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / lifetime);
            if (windRibbons != null)
            {
                UpdateWind(t);
                if (age >= lifetime) ArenaWarmup.Release(gameObject);
                return;
            }
            transform.localScale = initialScale * Mathf.Lerp(.25f, 1.4f, t);
            ringColor.a = 1 - t;
            ring.startColor = ring.endColor = ringColor;
            ring.widthMultiplier = Mathf.Lerp(.065f, .005f, t);
            if (age >= lifetime) ArenaWarmup.Release(gameObject);
        }
    }
}
