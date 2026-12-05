using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    public sealed class VarunaSurge : MonoBehaviour
    {
        const float ParticleDamageFraction = .2f;
        const float ParticleHitInterval = .35f;
        readonly Dictionary<IDamageReceiver, (float time, uint version)> nextHitTime = new();

#if UNITY_EDITOR
        internal static event System.Action<Vector3, float, float> DebugParticleHit;
#endif
        ParticleSystem effect;
        ShastraCombatController caster;
        float damage;
        float age;
        const string PoolKey = "Varunastra water surge";
        internal static bool CanRelease => !ArenaWarmup.Current || ArenaWarmup.Current.HasSpace(PoolKey);
        internal static GameObject Reserve() => ArenaWarmup.Current?.Rent(PoolKey, Vector3.zero, Quaternion.identity);

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena, AstraVisualLibrary visuals)
        {
            if (!visuals.varunaImpact) throw new System.InvalidOperationException("Arena requires the Varunastra impact.");
            return arena.WarmPool(PoolKey, 6, () => Build(visuals).gameObject);
        }

        public static void Release(ShastraCombatController caster, float charge = 0) => Release(caster, charge, null);

        internal static void Release(ShastraCombatController caster, float charge, GameObject reservation)
        {
            var library = Resources.Load<AstraVisualLibrary>("AstraVisuals");
            if (!caster || caster.Health.IsDead || !library || !library.varunaImpact)
            {
                if (reservation) ArenaWarmup.Release(reservation);
                return;
            }
            var direction = caster.transform.forward.normalized;
            var origin = caster.transform.position + Vector3.up * 1.15f;
            // Keep the emitter on the caster's side of nearby walls.
            float spawnDistance = 1.5f;
            foreach (var hit in Physics.RaycastAll(origin, direction, spawnDistance,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(caster.transform)) continue;
                if (hit.collider.GetComponentInParent<IDamageReceiver>() != null) continue;
                spawnDistance = Mathf.Min(spawnDistance, Mathf.Max(0, hit.distance - .05f));
            }

            var arena = ArenaWarmup.Current;
            var root = reservation ? reservation : arena
                ? arena.Rent(PoolKey, origin, Quaternion.LookRotation(direction)) : Build(library).gameObject;
            if (!root) return;
            if (!arena) SceneManager.MoveGameObjectToScene(root, caster.gameObject.scene);
            root.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            var surge = root.GetComponent<VarunaSurge>();
            surge.caster = caster;
            surge.damage = library.varunaDamage * (1 + Mathf.Clamp01(charge));
            surge.age = 0;
            surge.nextHitTime.Clear();
            var point = origin + direction * spawnDistance;
            if (AstraGroundEffect.GroundPoint(point, out var ground)) point = ground;
            surge.effect.transform.position = point;
            root.SetActive(true);
            surge.effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            surge.effect.Play(true);
        }

        static VarunaSurge Build(AstraVisualLibrary library)
        {
            var root = new GameObject(PoolKey);
            root.SetActive(false);
            var surge = root.AddComponent<VarunaSurge>();
            // Instantiate the complete source prefab at native scale and orientation.
            // Keep every child system, its timing, materials and emission settings.
            var impact = Instantiate(library.varunaImpact, root.transform);
            surge.effect = impact.GetComponent<ParticleSystem>();
            if (library.varunaDamage > 0)
            {
                foreach (var system in impact.GetComponentsInChildren<ParticleSystem>(true))
                {
                    switch (system.name)
                    {
                        case "stream_up":
                        case "stream_down":
                        case "splash_mesh":
                        case "splash_long":
                        case "splash_long_end":
                            system.gameObject.AddComponent<VarunaParticleContact>().Initialize(surge, system);
                            break;
                    }
                }
            }
            return surge;
        }

        internal void TryParticleHit(GameObject target, ParticleSystem system, List<ParticleCollisionEvent> contacts)
        {
            if (!caster) return;
            int contactCount = system.GetCollisionEvents(target, contacts);
            for (int i = 0; i < contactCount; i++)
            {
                var contact = contacts[i];
                var hit = contact.colliderComponent ? contact.colliderComponent.gameObject : target;
                if (hit.transform.IsChildOf(caster.transform)) continue;
                var receiver = hit.GetComponentInParent<IDamageReceiver>();
                if (receiver == null) continue;
                var enemy = hit.GetComponentInParent<EnemyAI>();
                uint version = enemy ? enemy.SpawnVersion : 0;
                bool repeat = nextHitTime.TryGetValue(receiver, out var next) && next.version == version;
                if (repeat && Time.time < next.time) continue;

                nextHitTime[receiver] = (Time.time + ParticleHitInterval, version);
                var rig = enemy && !repeat ? enemy.GetComponent<Animator>() : null;
                float amount = repeat ? damage * ParticleDamageFraction : damage;
                receiver.ReceiveDamage(new DamageInfo(caster.gameObject, transform.position,
                    amount, knockbackDistance: repeat ? 0 : 1.5f, knockdownDuration: rig && rig.isHuman ? 1.5f : 0,
                    classifyByDamage: false, skipImpactSlowMotion: repeat, styleId: "Varunastra"));
#if UNITY_EDITOR
                DebugParticleHit?.Invoke(contact.intersection, .1f, amount);
#endif
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age > .1f && (!effect || !effect.IsAlive(true))) ArenaWarmup.Release(gameObject);
        }
    }
}
