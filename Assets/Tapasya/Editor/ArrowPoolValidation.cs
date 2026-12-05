using System;
using System.Linq;
using System.Reflection;
using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ArrowPoolValidation
    {
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        static void Tick(ArrowProjectile arrow) => typeof(ArrowProjectile).GetMethod("Update", Private).Invoke(arrow, null);
        static void Set(ArrowProjectile arrow, string field, object value) => typeof(ArrowProjectile).GetField(field, Private).SetValue(arrow, value);

        public static string Run()
        {
            Require(Application.isPlaying, "Run in Play mode.");
            var bow = UnityEngine.Object.FindFirstObjectByType<BowCombat>();
            var pool = bow ? bow.ProjectilePool : null;
            Require(pool && pool.Capacity == 32 && pool.ActiveCount == 0, "Expected an idle authored pool of 32 arrows.");
            var source = new GameObject("Arrow pool validation owner");
            var target = new GameObject("Arrow pool validation target");
            Vector3 position = new Vector3(2000, 2000, 2000);
            Vector3 poolPosition = pool.transform.position;
            try
            {
                source.transform.position = position;
                source.AddComponent<BoxCollider>().size = Vector3.one * .05f;
                target.transform.position = position + Vector3.forward * .3f;
                target.AddComponent<BoxCollider>().size = Vector3.one * .1f;
                var health = target.AddComponent<CombatHealth>();
                Physics.SyncTransforms();
                var ids = pool.arrows.Select(a => a.GetInstanceID()).ToArray();
                int objectCount = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                for (int i = 0; i < pool.Capacity; i++)
                    Require(pool.TryLaunch(source, position, Quaternion.identity, 45, 24, i % 2 == 0), "Slot unavailable before capacity.");
                Require(pool.ActiveCount == 32, "Active count incorrect.");
                Require(!pool.TryLaunch(source, position, Quaternion.identity, 45, 24, false), "Full pool expanded.");
                foreach (var arrow in pool.arrows) arrow.ReturnToPool();
                for (int i = 0; i < 128; i++)
                {
                    Require(pool.TryLaunch(source, position, Quaternion.identity, 45, 24, i % 2 == 0), "Reuse failed.");
                    var arrow = pool.arrows[0];
                    var flame = arrow.GetComponentInChildren<ParticleSystem>(true);
                    Require(flame.gameObject.activeSelf == (i % 2 == 0), "Fire state leaked between uses.");
                    Require((bool)typeof(ArrowProjectile).GetField("firstStep", Private).GetValue(arrow), "First-sweep state was not reset.");
                    Require((float)typeof(ArrowProjectile).GetField("distance", Private).GetValue(arrow) == 0, "Distance was not reset.");
                    arrow.ReturnToPool();
                    Require(arrow.GetComponent<TrailRenderer>().positionCount == 0 && flame.particleCount == 0, "Effect state survived return.");
                }
                // The player's movement must not translate an arrow already in flight.
                pool.TryLaunch(source, position, Quaternion.identity, 45, 24, false);
                var first = pool.arrows[0];
                pool.transform.position += Vector3.right * 10;
                Require(Vector3.Distance(first.transform.position, position) < .001f, "Flying arrow follows player.");
                pool.transform.position = poolPosition;
                Tick(first);
                Require(!first.IsFlying && Mathf.Approximately(health.Current, 76), "Normal impact damage/return failed.");
                health.RestoreFullHealth();
                pool.TryLaunch(source, position, Quaternion.identity, 45, 24, true);
                Tick(first);
                Require(!first.IsFlying && Mathf.Approximately(health.Current, 64), "Fire impact damage/return failed.");
                target.SetActive(false);
                pool.TryLaunch(source, position, Quaternion.identity, 45, 24, false);
                Set(first, "expiresAt", Time.time - 1); Tick(first);
                Require(!first.IsFlying, "Expired arrow did not return.");
                pool.TryLaunch(source, position + Vector3.up * 10, Quaternion.identity, 45, 24, false);
                Set(first, "distance", 121f); Tick(first);
                Require(!first.IsFlying, "Out-of-range arrow did not return.");
                pool.TryLaunch(source, position, Quaternion.identity, 45, 24, true);
                pool.gameObject.SetActive(false);
                Require(pool.ActiveCount == 0 && !first.gameObject.activeSelf, "Pool disable did not reclaim arrows.");
                Require(!pool.TryLaunch(source, position, Quaternion.identity, 45, 24, false), "Disabled pool accepted a shot.");
                pool.gameObject.SetActive(true);
                Require(ids.SequenceEqual(pool.arrows.Select(a => a.GetInstanceID())), "Pool replaced projectile objects.");
                Require(objectCount == UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "Shot cycle created/destroyed GameObjects.");
                return "PASS: capacity/exhaustion, 128 alternating reuses, clean effects, independent flight, normal/fire damage, impact/timeout/range returns, disable cleanup, stable object count and IDs.";
            }
            finally
            {
                pool.transform.position = poolPosition;
                foreach (var arrow in pool.arrows) if (arrow) arrow.ReturnToPool();
                pool.gameObject.SetActive(true);
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
