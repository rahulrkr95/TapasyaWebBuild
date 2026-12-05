using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    // World-space, temporary effects. Rocks have no colliders: they cannot trap
    // characters or leave navigation obstacles after the spell has ended.
    public sealed class AstraGroundEffect : MonoBehaviour
    {
#if UNITY_EDITOR
        public static event System.Action<Vector3, float, float> DebugDamageArea;
#endif
        struct Rock { public Transform transform; public Vector3 start, end; public float depth, firstRise; }
        readonly List<Rock> rocks = new List<Rock>();
        readonly HashSet<CombatHealth> victims = new HashSet<CombatHealth>();
        ShastraCombatController owner;
        AstraVisualLibrary library;
        float age, nextTick, radius, burnDuration;
        float poundProgress = 1;
        bool waitingForPound;
        ParticleSystem[] fire;
        RealSpellsDemo.SpellPlayer spellFire;
        bool fireStopped;
        const string RockKey = "Astra eruption rock";
        const string ExplosionKey = "Astra explosion particles";
        const string FlameKey = "Astra flame burst";
        const string FieldKey = "Astra ground effect";
        const string GroundFireKey = "Astra ground fire particles";
        readonly List<GameObject> attachedVisuals = new();
        readonly ParticleSystem[] spriteVariants = new ParticleSystem[3];
        internal static bool CanReserve => !ArenaWarmup.Current || ArenaWarmup.Current.HasSpace(FieldKey);
        internal static GameObject Reserve() => ArenaWarmup.Current?.Rent(FieldKey, Vector3.zero, Quaternion.identity);

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena, AstraVisualLibrary visuals, int enemies)
        {
            foreach (var step in arena.WarmPool(FieldKey, 24, () => BuildField(visuals, true).gameObject)) yield return step;
            if (visuals.boulder)
                foreach (var step in arena.WarmPool(RockKey, 44 + enemies, () => BuildVisual(visuals.boulder))) yield return step;
            if (visuals.fireExplosion)
                foreach (var step in arena.WarmPool(ExplosionKey, 12, () => BuildVisual(visuals.fireExplosion))) yield return step;
            if (visuals.fireBurst)
                foreach (var step in arena.WarmPool(FlameKey, 8, () => BuildVisual(visuals.fireBurst))) yield return step;
            if (visuals.groundFire)
                foreach (var step in arena.WarmPool(GroundFireKey, 8, () => BuildVisual(visuals.groundFire))) yield return step;
        }
        public bool IsBurning => burnDuration > 0 && age < burnDuration;
        public static int PoundCount { get; private set; }
        public static int ExplosionCount { get; private set; }
        public static int BurnTickCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCounters() { PoundCount = ExplosionCount = BurnTickCount = 0; }

        public static bool GroundPoint(Vector3 position, out Vector3 ground) =>
            GroundPoint(position, out ground, 2, 5);

        internal static bool GroundPoint(Vector3 position, out Vector3 ground, float startHeight, float rayLength)
        {
            ground = position;
            float closest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(position + Vector3.up * startHeight, Vector3.down, rayLength,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y < .55f || hit.collider.GetComponentInParent<CombatHealth>() || hit.distance >= closest) continue;
                closest = hit.distance; ground = hit.point;
            }
            return !float.IsPositiveInfinity(closest);
        }

        public static AstraGroundEffect Pound(ShastraCombatController caster, AstraVisualLibrary visuals, int strike, bool final,
            float power = 1, AstraGroundEffect effect = null, bool continueCast = false) =>
            Pound(caster, visuals, strike, final, power, effect, continueCast, null);

        internal static AstraGroundEffect Pound(ShastraCombatController caster, AstraVisualLibrary visuals, int strike, bool final,
            float power, AstraGroundEffect effect, bool continueCast, GameObject reservation)
        {
            if (!caster || !visuals)
            {
                if (reservation) ArenaWarmup.Release(reservation);
                return effect;
            }
            bool firstImpact = !effect;
            if (!effect)
            {
                if (!GroundPoint(caster.transform.position, out var point))
                {
                    if (reservation) ArenaWarmup.Release(reservation);
                    return null;
                }
                effect = Create(caster, visuals, point, "Parvata ground eruption", reservation);
            }
            float strikeProgress = final ? 1 : strike / Mathf.Max(1f, visuals.groundStrikeTimes.Length - 1);
            effect.radius = Mathf.Lerp(visuals.bhookampFirstRadius, visuals.bhookampFinalRadius, strikeProgress);
            effect.CreatePoundRocks(firstImpact);
            for (int i = 0; i < effect.rocks.Count; i++)
            {
                var rock = effect.rocks[i];
                if (rock.transform) rock.start = rock.transform.position;
                effect.rocks[i] = rock;
            }
            effect.poundProgress = Mathf.Clamp01(strikeProgress);
            effect.age = 0;
            effect.waitingForPound = continueCast && !final;
            effect.BurstDamage((final ? 24 : 12) * power, final, final ? 11 : 9);
            if (final || !AstraSpellVfx.Impact(visuals.bhookampPoundSpell, effect.transform.position))
                effect.SpawnBurst(effect.radius * (final ? .46f : .36f), final);
            if (final) effect.BeginFire();
            caster.GetComponent<CombatCameraShake>()?.Hit(final);
            Tapasya.Audio.GameAudio.Play("HeavyHit", effect.transform.position, final ? .65f : .4f, pitch: .65f);
            PoundCount++;
            return effect;
        }

        public void FinishPounds()
        {
            if (!waitingForPound) return;
            waitingForPound = false;
            age = Mathf.Min(age, 1.1f);
        }

        public static void Explode(ShastraCombatController caster, AstraVisualLibrary visuals, Vector3 point, float power = 1) =>
            Explode(caster, visuals, point, power, null);

        internal static void Explode(ShastraCombatController caster, AstraVisualLibrary visuals, Vector3 point, float power,
            GameObject reservation)
        {
            if (!caster || !visuals) return;
            var effect = Create(caster, visuals, point, "Agneyastra impact explosion", reservation);
            effect.radius = visuals.agniExplosionRadius * Mathf.Sqrt(power);
            if (!AstraSpellVfx.Impact(visuals.agniImpactSpell, point)) effect.SpawnBurst(1.5f);
            else if (effect.IsIsometric) effect.FireSprites(false, true)?.Emit(24);
            effect.BurstDamage(visuals.agniDamage * power, true, detonateBurns: true);
            caster.GetComponent<CombatCameraShake>()?.Hit(true);
            Tapasya.Audio.GameAudio.Play("HeavyHit", point, .7f, pitch: .7f);
            ExplosionCount++;
        }

        public static void Crater(ShastraCombatController attacker, Vector3 point, float radius)
        {
            var visuals = Resources.Load<AstraVisualLibrary>("AstraVisuals");
            if (visuals)
            {
                var effect = Create(attacker, visuals, point, "Parashu impact crater", cosmetic: true);
                if (effect)
                {
                    const int rimSegments = 12;
                    for (int i = 0; i < rimSegments; i++)
                    {
                        float angle = i * (2 * Mathf.PI / rimSegments);
                        var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        var rim = point + direction * radius * Random.Range(.54f, .66f);
                        if (GroundPoint(rim, out var surface) && Mathf.Abs(surface.y - point.y) < .65f)
                            effect.AddRock(surface, Random.Range(.65f, .95f), -.08f, .55f);
                    }
                    effect.SpawnBurst(.7f, false);
                }
            }
            attacker.GetComponent<CombatCameraShake>()?.Hit(true);
            Tapasya.Audio.GameAudio.Play("HeavyHit", point, .65f, pitch: .65f);
        }

        static AstraGroundEffect Create(ShastraCombatController caster, AstraVisualLibrary visuals, Vector3 point, string name,
            GameObject reservation = null, bool cosmetic = false)
        {
            var go = reservation ? reservation : ArenaWarmup.Current?.Rent(FieldKey, point, Quaternion.identity);
            if (!go)
            {
                if (cosmetic && ArenaWarmup.Current) return null;
                go = BuildField(visuals, false).gameObject;
                SceneManager.MoveGameObjectToScene(go, caster.gameObject.scene);
            }
            go.name = name;
            go.transform.position = point;
            var effect = go.GetComponent<AstraGroundEffect>();
            effect.owner = caster; effect.library = visuals;
            effect.age = effect.nextTick = effect.radius = effect.burnDuration = 0;
            effect.poundProgress = 1;
            effect.waitingForPound = effect.fireStopped = false;
            effect.fire = null;
            effect.victims.Clear();
            go.SetActive(true);
            return effect;
        }

        static AstraGroundEffect BuildField(AstraVisualLibrary visuals, bool prebuild)
        {
            var effect = new GameObject(FieldKey).AddComponent<AstraGroundEffect>();
            effect.library = visuals;
            if (prebuild && visuals.fireSpriteMaterial)
            {
                effect.spriteVariants[0] = effect.BuildFireSprites(false, false);
                effect.spriteVariants[1] = effect.BuildFireSprites(false, true);
                effect.spriteVariants[2] = effect.BuildFireSprites(true, true);
            }
            return effect;
        }

        void CreatePoundRocks(bool firstImpact)
        {
            if (!library.boulder) return;

            const int rockCount = 8;
            float angleStep = 2 * Mathf.PI / rockCount;
            for (int i = 0; i < rockCount; i++)
            {
                float angle = i * angleStep;
                var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var position = transform.position + direction * (radius * .75f);
                if (GroundPoint(position, out var ground) && Mathf.Abs(ground.y - transform.position.y) < .65f)
                    AddRock(ground, Random.Range(.9f, 1.25f), .12f, 1.1f);
            }

            if (!firstImpact) return;
            victims.Clear();
            foreach (var collider in Physics.OverlapSphere(transform.position, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var receiver=collider.GetComponentInParent<EnemyDamageReceiver>();
                if(!receiver||!receiver.isActiveAndEnabled)continue;
                var health=receiver.GetComponent<CombatHealth>();
                if(!health||health.IsDead||!victims.Add(health)||!Exposed(health))continue;
                // Snapshot the victim's feet before the impact applies knockback.
                if (!GroundPoint(health.transform.position, out var ground)) continue;
                AddRock(ground, Random.Range(1.3f, 1.9f), .12f, 1.1f);
            }
        }

        void AddRock(Vector3 ground, float size, float height, float rise)
        {
            if (!library.boulder) return;
            var rock = RentVisual(RockKey, library.boulder);
            if (!rock) return;
            rock.transform.rotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0, 360f), Random.Range(-20f, 20f));
            var renderers = rock.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { ArenaWarmup.Release(rock); return; }
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            rock.transform.localScale *= size / Mathf.Max(.01f, bounds.size.magnitude);
            var end = ground + Vector3.up * height;
            var start = end - Vector3.up * rise;
            rock.transform.position = start;
            float top = float.NegativeInfinity;
            foreach (var renderer in renderers) top = Mathf.Max(top, renderer.bounds.max.y);
            float firstRise = Mathf.Clamp(ground.y + .12f - top, rise * .15f, rise * .85f);
            rocks.Add(new Rock { transform = rock.transform, start = start, end = end, depth = rise, firstRise = firstRise });
        }

        static void StripPhysics(GameObject go)
        {
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) { collider.enabled = false; Destroy(collider); }
            foreach (var body in go.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; Destroy(body); }
        }

        static GameObject BuildVisual(GameObject prefab)
        {
            var instance = Instantiate(prefab, ArenaWarmup.Current ? ArenaWarmup.Current.Storage : null);
            StripPhysics(instance);
            foreach (var system in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                if (main.stopAction == ParticleSystemStopAction.Destroy)
                    main.stopAction = ParticleSystemStopAction.None;
            }
            return instance;
        }

        GameObject RentVisual(string key, GameObject prefab, float lifetime = 0)
        {
            var arena = ArenaWarmup.Current;
            var item = arena ? arena.Rent(key, transform.position, Quaternion.identity, lifetime) : BuildVisual(prefab);
            if (!item) return null;
            item.transform.SetParent(transform, false);
            item.transform.SetLocalPositionAndRotation(prefab.transform.localPosition, prefab.transform.localRotation);
            item.transform.localScale = prefab.transform.localScale;
            item.SetActive(true);
            if (!arena && lifetime > 0) Destroy(item, lifetime);
            if (arena) attachedVisuals.Add(item);
            return item;
        }

        static void DisableParticleLights(ParticleSystem particles)
        {
            var lights = particles.lights;
            lights.enabled = false;
        }

        void SpawnBurst(float scale, bool fiery = true)
        {
            if (!library.fireExplosion) return;
            var burst = RentVisual(ExplosionKey, library.fireExplosion, 3);
            if (!burst) return;
            burst.transform.localPosition = Vector3.up * .12f;
            burst.transform.localScale *= scale;
            foreach (var ps in burst.GetComponentsInChildren<ParticleSystem>())
            {
                DisableParticleLights(ps);
                var main = ps.main; main.loop = false;
                main.startColor = fiery ? new Color(1, .35f, .035f, .5f) : new Color(.55f, .4f, .25f, .4f);
                // Keep the ground ring, sparks and dust, rather than the demo's
                // long-lived enclosing sphere and lightning meshes.
                if (ps.gameObject == burst || ps.name.Contains("Lighting"))
                    ps.GetComponent<ParticleSystemRenderer>().enabled = false;
            }
            if (fiery && library.fireBurst)
            {
                var flame = RentVisual(FlameKey, library.fireBurst, 2);
                if (!flame) return;
                flame.transform.localPosition = Vector3.up * .2f;
                flame.transform.localScale *= scale * .65f;
                foreach (var ps in flame.GetComponentsInChildren<ParticleSystem>())
                {
                    DisableParticleLights(ps);
                    ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = ps.main; main.loop = false; main.duration = .45f; main.startDelay = 0;
                    ps.Simulate(.2f, false, true); ps.Play(false);
                }
            }
            if (fiery)
            {
                var flame = FireSprites(false);
                if (flame) flame.Emit(36);
            }
        }

        bool IsIsometric => owner.GetComponent<StarterAssets.ThirdPersonController>()?.FixedViewHeading.HasValue == true;

        internal static void AddRainFire(ShastraCombatController caster, AstraVisualLibrary visuals, Vector3 point)
        {
            if (!caster || !visuals.fireSpriteMaterial ||
                caster.GetComponent<StarterAssets.ThirdPersonController>()?.FixedViewHeading.HasValue != true) return;
            var effect = Create(caster, visuals, point, "Bhargavastra landing flames", cosmetic: true);
            if (effect) effect.FireSprites(false, true)?.Emit(24);
        }

        ParticleSystem FireSprites(bool sustained, bool isometric = false)
        {
            if (!library.fireSpriteMaterial) return null;
            int index = sustained ? 2 : isometric ? 1 : 0;
            var system = spriteVariants[index];
            if (!system) system = spriteVariants[index] = BuildFireSprites(sustained, isometric);
            if (sustained)
            {
                var shape = system.shape;
                shape.radius = radius * .8f;
                system.Play();
            }
            return system;
        }

        ParticleSystem BuildFireSprites(bool sustained, bool isometric)
        {
            if (!library.fireSpriteMaterial) return null;
            var go = new GameObject(sustained ? "Ground flame sprites" : "Explosion flame sprites");
            go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * .2f;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = sustained; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 128;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .75f);
            main.startSize = new ParticleSystem.MinMaxCurve(sustained ? .6f : .9f, sustained ? 1.15f : 1.8f);
            if (isometric)
            {
                go.transform.localPosition = Vector3.up * .45f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.6f, 1.05f);
                main.startSizeMultiplier *= 1.25f;
            }
            main.startSpeed = sustained ? 0 : 4;
            main.startColor = new Color(2.5f, 1.2f, .15f, 1);
            var emission = ps.emission; emission.rateOverTime = sustained ? 65 : 0;
            var shape = ps.shape; shape.enabled = true;
            shape.shapeType = sustained ? ParticleSystemShapeType.Circle : ParticleSystemShapeType.Sphere;
            shape.radius = sustained ? radius * .8f : .3f; shape.radiusThickness = 1;
            if (sustained) shape.rotation = new Vector3(90, 0, 0);
            var velocity = ps.velocityOverLifetime; velocity.enabled = sustained;
            velocity.space = ParticleSystemSimulationSpace.World; velocity.y = 1;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .15f));
            var color = ps.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1, .3f, .015f), 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .08f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.sharedMaterial = library.fireSpriteMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        void BeginFire()
        {
            fireStopped = false;
            burnDuration = library.groundFireDuration;
            nextTick = .5f;
            spellFire = AstraSpellVfx.GroundFire(library.bhookampGroundFireSpell, transform.position, radius);
            if (spellFire)
            {
                if (IsIsometric)
                {
                    var flames = FireSprites(true, true);
                    if (flames) fire = new[] { flames };
                }
                return;
            }
            if (!library.groundFire) return;
            var go = RentVisual(GroundFireKey, library.groundFire);
            if (!go) return;
            go.transform.localPosition = Vector3.up * .03f;
            go.transform.localScale *= radius;
            fire = go.GetComponentsInChildren<ParticleSystem>();
            // The prefab's loop is controlled here; particles can fade after damage stops.
            foreach (var ps in fire)
            {
                DisableParticleLights(ps);
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.loop = true; main.startDelay = 0;
                if (ps.name == "Fire Quad")
                {
                    main.startLifetime = .8f;
                    var emission = ps.emission; emission.rateOverTime = 2;
                }
                ps.Simulate(.6f, false, true); ps.Play(false);
            }
            foreach (var audio in go.GetComponentsInChildren<AudioSource>())
                audio.volume *= Tapasya.Audio.GameAudio.EffectsVolume;
            FireSprites(true);
            fire = GetComponentsInChildren<ParticleSystem>();
        }

        bool Exposed(CombatHealth health)
        {
            Vector3 destination = health.transform.position + Vector3.up * .5f;
            Vector3 start = transform.position + Vector3.up * .35f;
            foreach (var hit in Physics.RaycastAll(start, (destination - start).normalized,
                         Vector3.Distance(start, destination), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.GetComponentInParent<CombatHealth>()) return false;
            return true;
        }

        void BurstDamage(float amount, bool heavy, float launchSpeed = 0, bool detonateBurns = false)
        {
            victims.Clear();
            var detonations = detonateBurns ? new List<Vector3>() : null;
#if UNITY_EDITOR
            DebugDamageArea?.Invoke(transform.position, radius, amount);
#endif
            foreach (var collider in Physics.OverlapCapsule(transform.position, transform.position + Vector3.up * (launchSpeed > 0 ? 6 : 0), radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var receiver = collider.GetComponentInParent<EnemyDamageReceiver>();
                if (!receiver || !receiver.isActiveAndEnabled) continue;
                var health = receiver.GetComponent<CombatHealth>();
                if (!health || health.IsDead || !victims.Add(health) || !Exposed(health)) continue;
                if (detonateBurns && receiver.ConsumeBurn())
                    detonations.Add(collider.bounds.center);
                receiver.ReceiveDamage(new DamageInfo(owner.gameObject, transform.position, amount,
                    heavyAttack: heavy, classifyByDamage: false, launchSpeed: launchSpeed, styleId: launchSpeed > 0 ? "Parvatastra eruption" : "Agneyastra explosion"));
            }
            if (detonations != null)
                foreach (var point in detonations)
                    ArrowElementImpact.Detonate(owner.gameObject, point, amount * .5f);
        }

        void Burn()
        {
            victims.Clear();
#if UNITY_EDITOR
            DebugDamageArea?.Invoke(transform.position + Vector3.up * .3f, radius, library.groundFireDamagePerSecond * .5f);
#endif
            foreach (var collider in Physics.OverlapSphere(transform.position + Vector3.up * .3f, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var receiver = collider.GetComponentInParent<EnemyDamageReceiver>();
                if (!receiver || !receiver.isActiveAndEnabled) continue;
                var health = receiver.GetComponent<CombatHealth>();
                if (!health || health.IsDead || !victims.Add(health) ||
                    Mathf.Abs(health.transform.position.y - transform.position.y) > 1.4f || !Exposed(health)) continue;
                // Damage over time does not repeatedly knock enemies back or restart hit-stop.
                float damage = library.groundFireDamagePerSecond * .5f;
                if (health.Current <= damage) receiver.ReceiveDamage(new DamageInfo(owner.gameObject, transform.position, damage, classifyByDamage: false, styleId: "Parvatastra embers"));
                else health.ApplyDamage(damage);
            }
            BurnTickCount++;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (!owner || owner.Health.IsDead) { Finish(); return; }
            if (!owner.isActiveAndEnabled) FinishPounds();
            foreach (var rock in rocks)
            {
                float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .18f));
                float sink = waitingForPound ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((age - 1.1f) / .65f));
                var buried = rock.end - Vector3.up * rock.depth;
                var target = buried + Vector3.up * Mathf.Lerp(rock.firstRise, rock.depth, poundProgress);
                if (rock.transform) rock.transform.position = Vector3.Lerp(Vector3.Lerp(rock.start, target, rise), buried, sink);
            }
            // Drain elapsed ticks once each; low frame rates cannot duplicate damage.
            while (burnDuration > 0 && nextTick <= burnDuration && age >= nextTick)
            { Burn(); nextTick += .5f; }
            if (burnDuration > 0 && age >= burnDuration && !fireStopped)
            {
                fireStopped = true;
                StopSpellFire();
                if (fire != null) foreach (var ps in fire) if (ps) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                foreach (var audio in GetComponentsInChildren<AudioSource>()) audio.Stop();
            }
            if (!waitingForPound && age >= Mathf.Max(3, burnDuration + 2)) Finish();
        }

        void Finish()
        {
            StopSpellFire();
            foreach (var item in attachedVisuals)
                if (item && item.transform.parent == transform) ArenaWarmup.Release(item);
            attachedVisuals.Clear();
            rocks.Clear();
            foreach (var system in spriteVariants)
                if (system) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ArenaWarmup.Release(gameObject);
        }

        void OnDestroy() => StopSpellFire();

        void StopSpellFire()
        {
            if (spellFire) spellFire.StopLoop();
            spellFire = null;
        }
    }
}
