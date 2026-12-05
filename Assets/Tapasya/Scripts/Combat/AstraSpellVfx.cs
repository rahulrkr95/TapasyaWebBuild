using System.Collections.Generic;
using RealSpellsDemo;
using UnityEngine;

namespace Tapasya.Combat
{
    internal static class AstraSpellVfx
    {
        private const float BowReleaseScale = .75f;

        static readonly Dictionary<(SpellDefinition, SpellPhaseKind, float, bool, float), SpellDefinition> definitions = new();
        static readonly Dictionary<(SpellDefinition, SpellPhaseKind, float, bool, float), SpellDefinition> arenaDefinitions = new();
        static readonly Dictionary<SpellDefinition, (int capacity, int peak, int misses)> arenaUsage = new();
        static readonly HashSet<SpellLayer> generatedMaterialLayers = new();

        internal static System.Collections.IEnumerable WarmArena(AstraVisualLibrary visuals, int enemies)
        {
            var arrow = ArrowImpactVisuals.Library;
            var entries = new (SpellDefinition source, SpellPhaseKind phase, float scale, bool ground, float duration, int count)[]
            {
                (visuals.agniImpactSpell, SpellPhaseKind.Impact, 1, false, 0, 6),
                (visuals.himaBurstSpell, SpellPhaseKind.Impact, 1, false, 0, 6),
                (visuals.himaFrozenSpell, SpellPhaseKind.Loop, 1, false, 0, Mathf.Max(1, enemies)),
                (visuals.bhargavaLandingSpell, SpellPhaseKind.Impact, 1, false, 0, 8),
                (visuals.bhookampPoundSpell, SpellPhaseKind.Impact, 1, false, 0, 8),
                (visuals.divineImpactSpell, SpellPhaseKind.Impact, 1, false, 0, 8),
                (visuals.divineImpactSpell, SpellPhaseKind.Impact, 1.5f, false, 0, 6),
                (visuals.nagapashaBindSpell, SpellPhaseKind.Cast, 1, false, 0, 8),
                (visuals.bhookampGroundFireSpell, SpellPhaseKind.Impact, 1, true, 0, 6),
                (arrow ? arrow.frost : null, SpellPhaseKind.Impact, .65f, false, 0, 8),
                (arrow ? arrow.poison : null, SpellPhaseKind.Impact, ArrowElementImpact.Radius / 5.5f, false, 1.5f, 8),
                (arrow ? arrow.shadow : null, SpellPhaseKind.Impact, .65f, false, 0, 8),
                (arrow ? arrow.neutralRelease : null, SpellPhaseKind.Cast, BowReleaseScale, false, 0, 3),
                (arrow ? arrow.fireRelease : null, SpellPhaseKind.Cast, BowReleaseScale, false, 0, 3),
                (arrow ? arrow.frost : null, SpellPhaseKind.Cast, BowReleaseScale, false, 0, 3),
                (arrow ? arrow.poison : null, SpellPhaseKind.Cast, BowReleaseScale, false, 0, 3),
                (arrow ? arrow.shadow : null, SpellPhaseKind.Cast, BowReleaseScale, false, 0, 3),
                (arrow ? arrow.lightningRelease : null, SpellPhaseKind.Cast, BowReleaseScale, false, 0, 3)
            };
            foreach (var entry in entries)
            {
                var key = (entry.source, entry.phase, entry.scale, entry.ground, entry.duration);
                var definition = GetDefinition(arenaDefinitions, key);
                if (!definition) continue;
                arenaUsage.Add(definition, (entry.count, 0, 0));
                foreach (var layer in definition.AllLayers())
                    if (!layer.Value.material) generatedMaterialLayers.Add(layer.Value);
                var prepared = new List<SpellPlayer>(entry.count);
                try
                {
                    for (int i = 0; i < entry.count; i++)
                    {
                        prepared.Add(SpellPool.Get(definition));
                        if ((i + 1) % 2 == 0) yield return null;
                    }
                }
                finally { foreach (var player in prepared) SpellPool.Release(player); }
            }
        }

        internal static void ReleaseArena()
        {
            foreach (var definition in arenaDefinitions.Values)
            {
                SpellPool.Remove(definition);
                if (Debug.isDebugBuild && arenaUsage.TryGetValue(definition, out var usage))
                    Debug.Log($"Arena spell {definition.id}: peak {usage.peak}/{usage.capacity}, misses {usage.misses}");
                Object.Destroy(definition);
            }
            foreach (var layer in generatedMaterialLayers)
                if (layer.material) Object.Destroy(layer.material);
            generatedMaterialLayers.Clear();
            arenaUsage.Clear();
            arenaDefinitions.Clear();
        }

        internal static bool Impact(SpellDefinition source, Vector3 point, float scale = 1,
            SpellPhaseKind phase = SpellPhaseKind.Impact, float duration = 0)
        {
            var player = GetPlayer(source, phase, scale, duration: duration);
            if (!player)
                return ArenaWarmup.Current && arenaDefinitions.ContainsKey((source, phase, scale, false, duration));
            player.Cast(point, point);
            return true;
        }

        internal static void BowRelease(ArrowElement element, Vector3 origin)
        {
            if (element == ArrowElement.Fire)
            {
                ArrowElementImpact.PlayChargedContact(origin, Vector3.up, ArrowElementImpact.Ember, .7f);
                return;
            }
            if (element == ArrowElement.Radiance)
            {
                MysticCastVfx.Burst(origin, Vector3.up, .55f, .22f, ArrowElementImpact.Radiant);
                return;
            }
            var visuals = ArrowImpactVisuals.Library;
            if (visuals) Impact(visuals.ReleaseSpell(element), origin, BowReleaseScale, SpellPhaseKind.Cast);
        }

        internal static SpellPlayer FollowStatus(SpellDefinition source, Transform target)
        {
            var player = GetPlayer(source, SpellPhaseKind.Loop, 1);
            if (player) player.Cast(target.position, target.position, targetTransform: target);
            return player;
        }

        internal static SpellPlayer GroundFire(SpellDefinition source, Vector3 point, float radius)
        {
            var player = GetPlayer(source, SpellPhaseKind.Impact, 1, groundFire: true);
            if (!player) return null;
            // The meteor originally scatters particles in a sphere. Keep the fire on the ground.
            foreach (var particles in player.GetComponentsInChildren<ParticleSystem>(true))
            {
                var shape = particles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.rotation = new Vector3(90, 0, 0);
                shape.radius = radius * .85f;
            }
            player.Cast(point, point);
            return player;
        }

        static SpellPlayer GetPlayer(SpellDefinition source, SpellPhaseKind phase, float scale, bool groundFire = false,
            float duration = 0)
        {
            var key = (source, phase, scale, groundFire, duration);
            SpellPlayer player;
            if (ArenaWarmup.Current)
            {
                if (!arenaDefinitions.TryGetValue(key, out var prepared)) return null;
                player = SpellPool.TryGetPrewarmed(prepared);
                if (Debug.isDebugBuild && arenaUsage.TryGetValue(prepared, out var usage))
                {
                    if (player) usage.peak = Mathf.Max(usage.peak, usage.capacity - SpellPool.IdleCount(prepared));
                    else if (++usage.misses == 1) Debug.LogWarning($"Arena spell pool exhausted: {prepared.id}");
                    arenaUsage[prepared] = usage;
                }
            }
            else
            {
                var definition = GetDefinition(definitions, key);
                player = definition ? SpellPool.Get(definition) : null;
            }
            if (player) player.playAudio = false;
            return player;
        }

        static SpellDefinition GetDefinition(
            Dictionary<(SpellDefinition, SpellPhaseKind, float, bool, float), SpellDefinition> cache,
            (SpellDefinition source, SpellPhaseKind phase, float scale, bool groundFire, float duration) key)
        {
            var (source, phase, scale, groundFire, duration) = key;
            if (!source || !source.GetPhase(phase).present) return null;
            if (!cache.TryGetValue(key, out var visual) || !visual)
            {
                // Keep the authored layers and sheets, and let Tapasya supply timing and contact.
                visual = Object.Instantiate(source);
                visual.prefab = null;
                visual.feel = null;
                visual.projectile = new SpellProjectileSettings();
                var selected = visual.GetPhase(phase);
                if (duration > 0) selected.duration = duration;
                if (groundFire)
                {
                    selected.layers.RemoveAll(layer => layer.name != "ground_fires" && layer.name != "burning");
                    if (selected.layers.Count == 0)
                    {
                        Object.Destroy(visual);
                        return null;
                    }
                    foreach (var layer in selected.layers)
                    {
                        layer.anchor = SpellAnchor.Caster;
                        layer.offset = Vector3.up * .08f;
                        layer.onFloor = false;
                        layer.spawn.mode = SpellSpawnMode.Rate;
                        layer.spawn.duration = -1;
                        layer.spawn.rate = layer.name == "ground_fires" ? 36 : 14;
                    }
                }
                selected.sounds.Clear();
                selected.shake = new SpellShake();
                visual.cast = new SpellPhase { duration = 0 };
                visual.travel = new SpellPhase();
                visual.telegraph = new SpellPhase();
                visual.impact = new SpellPhase();
                visual.loop = new SpellPhase();
                if (phase == SpellPhaseKind.Loop || groundFire)
                {
                    selected.duration = -1;
                    selected.startAtRelease = false;
                    visual.loop = selected;
                }
                else visual.impact = selected;

                if (scale != 1)
                {
                    foreach (var layer in selected.layers)
                    {
                        layer.size = new SpellRange(layer.size.min * scale, layer.size.max * scale);
                        layer.offset *= scale;
                        layer.spawn.radius *= scale;
                    }
                }
                cache[key] = visual;
            }
            return visual;
        }
    }
}
