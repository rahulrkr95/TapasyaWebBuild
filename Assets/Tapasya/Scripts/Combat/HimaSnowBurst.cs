using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    public sealed class HimaSnowBurst : MonoBehaviour
    {
        public const float Radius = 5, FrostRadius = 9, FreezeSeconds = 5, ExpansionSeconds = .65f;
        public static int FreezeCount { get; private set; }
#if UNITY_EDITOR
        internal static event System.Action<Vector3, float, float> DebugDamageArea;
#endif
        readonly HashSet<EnemyAI> affected = new HashSet<EnemyAI>();
        readonly Dictionary<Material, Material> particleMaterials = new Dictionary<Material, Material>();
        const float WindFadeSeconds = .3f;
        const int WindStreakCount = 32;
        const int WindSegments = 8;
        Transform wind;
        Mesh windMesh;
        Material windMaterial;
        Color32[] windColors;
        Color32[] fadedWindColors;
        internal static AstraVisualLibrary Visuals => Resources.Load<AstraVisualLibrary>("AstraVisuals");
        ShastraCombatController owner;
        float age;
        bool expanded;
        static Material snowMaterial;
        const string PoolKey = "Himastra frost impact";
        ParticleSystem frostPulses;
        internal static bool CanReserve => !ArenaWarmup.Current || ArenaWarmup.Current.HasSpace(PoolKey);
        internal static GameObject Reserve() => ArenaWarmup.Current?.Rent(PoolKey, Vector3.zero, Quaternion.identity);

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena) =>
            arena.WarmPool(PoolKey, 12, () => Build().gameObject);

        static HimaSnowBurst Build()
        {
            var effect = new GameObject(PoolKey).AddComponent<HimaSnowBurst>();
            effect.frostPulses = effect.BuildFrostPulses();
            return effect;
        }
        public static void Release(ShastraCombatController caster)
        {
            if (caster) ReleaseAt(caster, caster.transform.position + Vector3.up);
        }

        public static void ReleaseAt(ShastraCombatController caster, Vector3 impact) => ReleaseAt(caster, impact, null);

        internal static void ReleaseAt(ShastraCombatController caster, Vector3 impact, GameObject reservation)
        {
            if (!caster || caster.Health.IsDead)
            {
                if (reservation) ArenaWarmup.Release(reservation);
                return;
            }
            var arena = ArenaWarmup.Current;
            var go = reservation ? reservation : arena?.Rent(PoolKey, impact, Quaternion.identity);
            if (!go)
            {
                go = Build().gameObject;
                SceneManager.MoveGameObjectToScene(go, caster.gameObject.scene);
            }
            go.transform.position = impact;
            var effect = go.GetComponent<HimaSnowBurst>();
            effect.owner = caster;
            effect.age = 0;
            effect.expanded = false;
            effect.affected.Clear();
            go.SetActive(true);
            effect.PlayBurst();
            var pulse = effect.frostPulses;
            pulse.transform.position = AstraGroundEffect.GroundPoint(impact + Vector3.up, out var ground)
                ? ground + Vector3.up * .12f : impact;
            pulse.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pulse.Play();
        }

        void PlayBurst()
        {
            var visuals = Visuals;
            if (visuals && AstraSpellVfx.Impact(visuals.himaBurstSpell, transform.position)) return;
            if (ArenaWarmup.Current) return;
            PlayWind(visuals && visuals.himaParticleShader ? visuals.himaParticleShader : null);
            Snow(transform, false);
            if (!visuals || !visuals.himaBurst || !visuals.himaParticleShader)
                return;

            var staging = new GameObject("Ice burst layers");
            staging.transform.SetParent(transform, false);
            staging.transform.localPosition = Vector3.down * .86f;
            staging.SetActive(false);
            var prefab = Instantiate(visuals.himaBurst, staging.transform, false);
            prefab.transform.localPosition = Vector3.zero;
            prefab.transform.localRotation = Quaternion.identity;
            var audio = prefab.GetComponent<AudioSource>();
            if (audio)
            {
                audio.loop = false;
                audio.spatialBlend = 1;
                audio.volume = .55f * Tapasya.Audio.GameAudio.EffectsVolume;
            }

            var emitters = new List<ParticleSystem>();
            foreach (var ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                var subEmitters = ps.subEmitters;
                subEmitters.enabled = false;
                var emission = ps.emission;
                emission.enabled = false;
                renderer.enabled = false;

                bool ring = ps.name == "Ef_IceGlowCircles01" || ps.name == "Ef_IceGlowCircles02";
                bool mist = ps.name == "FrostSmokeHoriz01";
                bool shards = ps.name == "Ef_FrostFlakesA1_02";
                bool flash = ps.name == "Ef_IceGlowBig02";
                if (!(ring || mist || shards || flash) || !renderer.sharedMaterial) continue;

                var source = renderer.sharedMaterial;
                if (!particleMaterials.TryGetValue(source, out var material))
                {
                    material = new Material(visuals.himaParticleShader)
                    {
                        mainTexture = source.mainTexture
                    };
                    material.SetFloat("_DstBlend", mist || shards ? 10 : 1);
                    particleMaterials.Add(source, material);
                }
                renderer.sharedMaterial = material;
                renderer.enabled = true;
                renderer.renderMode = ring ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
                renderer.alignment = ParticleSystemRenderSpace.View;
                renderer.pivot = Vector3.zero;
                renderer.maxParticleSize = 1;
                ps.transform.localRotation = Quaternion.Inverse(ps.transform.parent.rotation) * staging.transform.rotation;
                ps.transform.position = staging.transform.position + Vector3.up * (ring ? .06f : mist ? .22f : .65f);

                main.duration = .12f;
                main.startDelay = ps.name == "Ef_IceGlowCircles02" ? .09f : 0f;
                main.startLifetime = ring ? ExpansionSeconds : mist ? 1.25f : shards ? .8f : .3f;
                main.startSpeed = ring || flash ? 0 : mist ? 3.2f : 7.2f;
                main.startSize3D = false;
                main.startRotation3D = false;
                main.startSize = ring ? Radius * 2 : mist ? 1.35f : shards ? .24f : 3.2f;
                main.startColor = mist ? new Color(.46f, .76f, .93f, .31f) : new Color(.56f, .87f, 1, .85f);
                main.gravityModifier = 0;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var shape = ps.shape;
                shape.enabled = mist || shards;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.rotation = new Vector3(90, 0, 0);
                shape.position = Vector3.zero;
                shape.scale = Vector3.one;
                shape.radius = .2f;
                shape.arc = 360;
                shape.alignToDirection = false;

                var velocity = ps.velocityOverLifetime;
                velocity.enabled = false;
                var limit = ps.limitVelocityOverLifetime;
                limit.enabled = false;
                var noise = ps.noise;
                noise.enabled = false;
                var sheets = ps.textureSheetAnimation;
                sheets.enabled = false;
                var size = ps.sizeOverLifetime;
                size.separateAxes = false;
                size.enabled = ring || mist;
                size.size = new ParticleSystem.MinMaxCurve(1, ring
                    ? AnimationCurve.Linear(0, .04f, 1, 1)
                    : AnimationCurve.Linear(0, .45f, 1, 1.75f));
                var color = ps.colorOverLifetime;
                color.enabled = true;
                var fade = new Gradient();
                fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.5f, .82f, 1), 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(.65f, .55f), new GradientAlphaKey(0, 1) });
                color.color = fade;

                emission.enabled = true;
                emission.rateOverTime = 0;
                emission.rateOverDistance = 0;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)(mist ? 20 : shards ? 64 : 1)) });
                emitters.Add(ps);
            }
            staging.SetActive(true);
            foreach (var ps in emitters) ps.Play(false);
        }

        void PlayWind(Shader shader)
        {
            var layer = new GameObject("Snow Burst wind front");
            wind = layer.transform;
            wind.SetParent(transform, false);
            wind.localPosition = Vector3.down * .8f;

            var vertices = new Vector3[WindStreakCount * (WindSegments + 1) * 3];
            windColors = new Color32[vertices.Length];
            fadedWindColors = new Color32[vertices.Length];
            var triangles = new int[WindStreakCount * WindSegments * 12];
            int triangle = 0;
            for (int streak = 0; streak < WindStreakCount; streak++)
            {
                float heading = streak * 2 * Mathf.PI / WindStreakCount;
                bool mist = streak % 2 == 0;
                float sweep = mist ? .46f : .32f + .04f * (streak % 5);
                for (int segment = 0; segment <= WindSegments; segment++)
                {
                    float t = (float)segment / WindSegments;
                    float angle = heading + t * sweep;
                    var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    float width = Mathf.Sin(t * Mathf.PI);
                    float center = Mathf.Lerp(mist ? .52f : .73f, mist ? .91f : 1f, t);
                    float halfWidth = width * (mist ? .12f : .033f);
                    int index = (streak * (WindSegments + 1) + segment) * 3;
                    var height = Vector3.up * (mist ? .015f : .035f + .03f * width);
                    vertices[index] = radial * (center - halfWidth) + height;
                    vertices[index + 1] = radial * center + height;
                    vertices[index + 2] = radial * (center + halfWidth) + height;
                    windColors[index] = windColors[index + 2] = new Color32(98, 184, 237, 0);
                    windColors[index + 1] = mist
                        ? new Color32(135, 208, 237, (byte)(80 * width))
                        : new Color32(209, 243, 255, (byte)(245 * width));
                    if (segment == WindSegments) continue;
                    for (int edge = 0; edge < 2; edge++)
                    {
                        int current = index + edge;
                        triangles[triangle++] = current;
                        triangles[triangle++] = current + 3;
                        triangles[triangle++] = current + 1;
                        triangles[triangle++] = current + 1;
                        triangles[triangle++] = current + 3;
                        triangles[triangle++] = current + 4;
                    }
                }
            }

            windMesh = new Mesh { name = "Snow Burst wind streaks" };
            windMesh.MarkDynamic();
            windMesh.vertices = vertices;
            windMesh.uv = new Vector2[vertices.Length];
            windMesh.colors32 = windColors;
            windMesh.triangles = triangles;
            layer.AddComponent<MeshFilter>().sharedMesh = windMesh;
            shader = shader ? shader : Shader.Find("Tapasya/Hima Particles");
            if (shader)
            {
                windMaterial = new Material(shader);
                windMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = windMaterial ? windMaterial : MysticCastVfx.Material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            UpdateWind();
        }

        void UpdateWind()
        {
            if (!wind || !wind.gameObject.activeSelf) return;
            float radius = Radius * Mathf.Clamp01(age / ExpansionSeconds);
            wind.localScale = new Vector3(Mathf.Max(.15f, radius), 1, Mathf.Max(.15f, radius));
            if (age <= ExpansionSeconds) return;
            float opacity = 1 - Mathf.Clamp01((age - ExpansionSeconds) / WindFadeSeconds);
            if (opacity <= 0)
            {
                wind.gameObject.SetActive(false);
                return;
            }
            for (int i = 0; i < windColors.Length; i++)
            {
                fadedWindColors[i] = windColors[i];
                fadedWindColors[i].a = (byte)(windColors[i].a * opacity);
            }
            windMesh.colors32 = fadedWindColors;
        }

        ParticleSystem BuildFrostPulses()
        {
            var layer = new GameObject("Pulsing frost snowflakes");
            layer.transform.SetParent(transform, false);
            var particles = layer.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = FreezeSeconds;
            main.startLifetime = .85f;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.2f, .5f);
            main.startColor = new Color(.65f, .88f, 1f, .7f);
            main.maxParticles = 144;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = FrostRadius;
            shape.radiusThickness = (FrostRadius - Radius) / FrostRadius;
            shape.rotation = new Vector3(90, 0, 0);

            var emission = particles.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 72, 5, 1f) });
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                new Keyframe(0, 0), new Keyframe(.35f, 1), new Keyframe(1, 0)));

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = SnowMaterial;
            return particles;
        }

        void OnDestroy()
        {
            foreach (var material in particleMaterials.Values) Destroy(material);
            if (windMesh) Destroy(windMesh);
            if (windMaterial) Destroy(windMaterial);
        }
        void Update()
        {
            if (!owner || owner.Health.IsDead) { ArenaWarmup.Release(gameObject); return; }
            age += Time.deltaTime;
            if (age >= FreezeSeconds + ExpansionSeconds) { ArenaWarmup.Release(gameObject); return; }
            UpdateWind();
            if (expanded) return;
            // The frost spreads outward from the arrow impact.
            float radius = FrostRadius * Mathf.Clamp01(age / ExpansionSeconds);
#if UNITY_EDITOR
            DebugDamageArea?.Invoke(transform.position, Mathf.Min(radius, Radius), 25);
#endif
            foreach (var collider in Physics.OverlapSphere(transform.position, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var enemy = collider.GetComponentInParent<EnemyAI>();
                if (!enemy || !enemy.isActiveAndEnabled || enemy.Health.IsDead || affected.Contains(enemy)) continue;
                Vector3 point = collider.ClosestPoint(transform.position), delta = point - transform.position;
                bool blocked = false;
                foreach (var hit in Physics.RaycastAll(transform.position, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(owner.transform) && !hit.collider.GetComponentInParent<CombatHealth>()) { blocked = true; break; }
                if (blocked) continue;
                affected.Add(enemy);
                if (delta.sqrMagnitude > Radius * Radius)
                {
                    enemy.ApplyHimaFrost(FreezeSeconds);
                    continue;
                }

                var receiver = enemy.GetComponent<EnemyDamageReceiver>();
                if (receiver) receiver.ReceiveDamage(new DamageInfo(owner.gameObject, transform.position, 25, styleId: "Himastra"));
                if (!enemy.Health.IsDead) { enemy.Freeze(FreezeSeconds); FreezeCount++; }
            }
            expanded = age >= ExpansionSeconds;
        }
        public static GameObject FrozenMist(Transform enemy, float seconds)
        {
            var go = new GameObject("Hima frozen snow"); go.transform.SetParent(enemy, false);
            go.transform.localPosition = Vector3.up;
            Snow(go.transform, true); Destroy(go, seconds); return go;
        }
        static void Snow(Transform parent, bool frozen)
        {
            var go = new GameObject(frozen ? "Frost flakes" : "Expanding snowflakes");
            go.transform.SetParent(parent, false);
            if (!frozen) go.transform.localPosition = Vector3.down * .72f;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = frozen; main.duration = frozen ? 5 : .12f;
            main.startLifetime = frozen ? .8f : ExpansionSeconds;
            main.startSpeed = frozen ? .12f : Radius / ExpansionSeconds;
            main.startSize = new ParticleSystem.MinMaxCurve(frozen ? .06f : .12f, frozen ? .14f : .27f);
            main.startColor = new Color(.65f, .9f, 1, .9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = frozen ? 60 : 96;
            main.gravityModifier = -.015f;
            var shape = ps.shape;
            shape.shapeType = frozen ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Circle;
            shape.radius = frozen ? .6f : .15f;
            if (!frozen) shape.rotation = new Vector3(90, 0, 0);
            var emission = ps.emission; emission.rateOverTime = frozen ? 35 : 0;
            if (!frozen) emission.SetBursts(new[] { new ParticleSystem.Burst(0, 96) });
            var color = ps.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.3f,.7f,1), 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .08f), new GradientAlphaKey(0, 1) }); color.color = gradient;
            var rotation = ps.rotationOverLifetime; rotation.enabled = true; rotation.z = 1.8f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = SnowMaterial;
            ps.Play();
        }
        static Material SnowMaterial
        {
            get
            {
                if (snowMaterial) return snowMaterial;
                snowMaterial = new Material(MysticCastVfx.Material) { name = "Hima snowflake material" };
                var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Hima snowflake", wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f, dy = (y - 15.5f) / 15.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float arm = Mathf.Abs(Mathf.Sin(Mathf.Atan2(dy, dx) * 3)) * r;
                    float alpha = Mathf.Clamp01((.065f - arm) * 30) * Mathf.Clamp01((1 - r) * 5);
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
                texture.Apply(false, true); snowMaterial.SetTexture("_BaseMap", texture);
                return snowMaterial;
            }
        }
    }
}
