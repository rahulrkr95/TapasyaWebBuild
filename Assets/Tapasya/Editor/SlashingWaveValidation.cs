using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class SlashingWaveValidation
    {
        const string BatchKey = "Tapasya.SlashingWaveValidation.Batch";
        static SlashingWaveValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(BatchKey, false))
                    EditorApplication.delayCall += CompleteBatch;
            };
        }
        public static void RunBatch()
        {
            SessionState.SetBool(BatchKey, true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }
        static void CompleteBatch()
        {
            SessionState.SetBool(BatchKey, false);
            try
            {
                string report = Run();
                Directory.CreateDirectory("Artifacts/SlashingWave");
                File.WriteAllText("Artifacts/SlashingWave/validation.txt", report);
                Debug.Log(report);
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        public static string Run()
        {
            Require(Application.isPlaying, "Run in Play mode.");
            var source = new GameObject("Slash validation owner");
            var target = new GameObject("Slash validation target");
            var wall = new GameObject("Slash validation wall");
            var move = ScriptableObject.CreateInstance<CombatMove>();
            var origin = new Vector3(2000, 2000, 2000);
            try
            {
                source.transform.position = origin;
                source.AddComponent<BoxCollider>();
                var settings = new SlashingWave.Settings { spawnOffset = Vector3.zero };
                var wave = SlashingWave.Spawn(source, settings);
                Require(wave.Speed == 6 && wave.MaximumDistance == 4 && wave.Damage == 8, "Default preset values incorrect.");
                source.transform.rotation = Quaternion.Euler(0, 90, 0);
                wave.Advance(.1f);
                Require(Mathf.Abs(wave.transform.position.x - origin.x) < .001f && wave.transform.position.z > origin.z,
                    "Released wave changed course with the owner.");
                UnityEngine.Object.DestroyImmediate(wave.gameObject);
                source.transform.rotation = Quaternion.identity;

                target.transform.position = origin + Vector3.forward * 2;
                target.AddComponent<BoxCollider>().size = Vector3.one * .2f;
                var child = new GameObject("Second target collider");
                child.transform.SetParent(target.transform, false);
                child.AddComponent<BoxCollider>().size = Vector3.one * .3f;
                var health = target.AddComponent<CombatHealth>();
                Physics.SyncTransforms();
                wave = SlashingWave.Spawn(source, settings);
                wave.Advance(.5f);
                Require(health.Current == 92, "Swept hit/deduplication failed.");
                Require(wave.DistanceTravelled == 3, "Movement step incorrect.");
                UnityEngine.Object.DestroyImmediate(wave.gameObject);
                health.RestoreFullHealth();
                wave = SlashingWave.Spawn(source, settings);
                wave.Advance(2);
                Require(wave.DistanceTravelled == 4, "Range overshot.");
                UnityEngine.Object.DestroyImmediate(wave.gameObject);
                health.RestoreFullHealth();
                wall.transform.position = origin + Vector3.forward;
                wall.AddComponent<BoxCollider>().size = new Vector3(4, 4, .1f);
                Physics.SyncTransforms();
                wave = SlashingWave.Spawn(source, settings);
                wave.Advance(.5f);
                Require(health.Current == 100, "Wave damaged through wall.");
                UnityEngine.Object.DestroyImmediate(wave.gameObject);
                wall.SetActive(false); target.SetActive(false);

                var preset = new SlashingWave.Settings {
                    spawnOffset = Vector3.zero, slashLength = 4, tiltFromHorizontal = 45,
                    travelYaw = 90, travelElevation = 30, travelSpeed = 10, travelDistance = 20
                };
                var combat = source.AddComponent<ShastraCombatController>();
                var active = typeof(ShastraCombatController).GetField("active", Private);
                var counter = typeof(ShastraCombatController).GetField("isCounter", Private);
                var releaseIndex = typeof(ShastraCombatController).GetField("nextSlashRelease", Private);
                move.slashReleases = new[] { preset, new SlashingWave.Settings { travelSpeed = 16 } };
                move.damage = 15;
                active.SetValue(combat, move);
                var existing = UnityEngine.Object.FindObjectsByType<SlashingWave>(FindObjectsSortMode.None);
                SlashingWave[] SpawnedWaves() => UnityEngine.Object.FindObjectsByType<SlashingWave>(FindObjectsSortMode.None).Except(existing).ToArray();

                combat.OnSlashRelease(null);
                var released = SpawnedWaves();
                try
                {
                    Require(released.Length == 1, "A single release event did not spawn exactly one wave.");
                    wave = released[0];
                    var mesh = wave.GetComponent<MeshFilter>().sharedMesh;
                    Require(Mathf.Abs(mesh.bounds.size.x - 4) < .001f, "Preset mesh length incorrect.");
                    Require(wave.GetComponent<MeshRenderer>().sharedMaterial, "Missing wave material.");
                    Require(Mathf.Abs(Vector3.Angle(Vector3.up, wave.transform.up) - 45) < .001f, "Preset slash tilt incorrect.");
                    combat.OnSlashRelease(null);
                    Require(SpawnedWaves().Length == 2 && SpawnedWaves().Any(slash => slash.Speed == 16),
                        "The second marker did not use the second slash entry.");
                    combat.OnSlashRelease(null);
                    Require(SpawnedWaves().Length == 2, "An extra marker emitted an unconfigured wave.");

                    target.SetActive(true);
                    target.transform.position = origin + new Vector3(Mathf.Sqrt(3), 1, 0);
                    health.RestoreFullHealth();
                    Physics.SyncTransforms();
                    combat.Interrupt();
                    wave.Advance(.3f);
                    var expected = origin + new Vector3(Mathf.Sqrt(3) * 1.5f, 1.5f, 0);
                    Require(Vector3.Distance(wave.transform.position, expected) < .001f, "Preset travel direction or speed incorrect.");
                    Require(health.Current == 92, "Tilted wave did not damage a target on its pitched path.");

                    active.SetValue(combat, move);
                    releaseIndex.SetValue(combat, 0);
                    counter.SetValue(combat, true);
                    combat.OnSlashRelease(null);
                    counter.SetValue(combat, false);
                    move.useBodyHitbox = true;
                    combat.OnSlashRelease(null);
                    Require(SpawnedWaves().Length == 2, "Counter or body attack emitted an axe wave.");
                }
                finally
                {
                    foreach (var spawned in SpawnedWaves()) UnityEngine.Object.DestroyImmediate(spawned.gameObject);
                }
                typeof(ShastraCombatController).GetField("active", Private).SetValue(combat, null);
                typeof(ShastraCombatController).GetProperty("IsBlocking").SetValue(combat, true);
                Require(!combat.LocksMovement, "Blocking locks movement.");
                typeof(ShastraCombatController).GetProperty("IsBlocking").SetValue(combat, false);
                foreach (var phase in new[] { BowCombat.Phase.Aiming, BowCombat.Phase.Shooting })
                {
                    typeof(BowCombat).GetProperty("CurrentPhase").SetValue(combat.Bow, phase);
                    Require(!combat.LocksMovement, phase + " locks movement.");
                }
                typeof(BowCombat).GetProperty("CurrentPhase").SetValue(combat.Bow, BowCombat.Phase.Idle);
                typeof(PlayerPropInteraction).GetProperty("CurrentPhase").SetValue(combat.Props, PlayerPropInteraction.Phase.Throwing);
                Require(!combat.LocksMovement, "Object shot locks movement.");
                typeof(PlayerPropInteraction).GetProperty("CurrentPhase").SetValue(combat.Props, PlayerPropInteraction.Phase.Idle);
                var adapter = source.AddComponent<StarterCombatMovementAdapter>();
                var movement = source.GetComponent<StarterAssets.ThirdPersonController>();
                movement.Grounded = false;
                var input = source.GetComponent<StarterAssets.StarterAssetsInputs>();
                input.move = Vector2.right;
                typeof(StarterCombatMovementAdapter).GetMethod("Update", Private).Invoke(adapter, null);
                Require(input.move == Vector2.right && movement.MoveSpeed > 0 && movement.EnableJump, "Air control suppressed movement input.");
                typeof(ShastraCombatController).GetField("active", Private).SetValue(combat, move);
                typeof(ShastraCombatController).GetField("isDodge", Private).SetValue(combat, true);
                Require(combat.IsDodging && !combat.RequestDodge(), "Repeated Dodge restarted the animation.");
                combat.enabled = false;
                Require(!combat.IsDodging, "Dodge stays locked after interruption.");
                return "PASS: fixed default stats, swept damage, deduplication, range, obstruction, single event, preset length, tilt, travel direction and speed, combat gates, movement and dodge.";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(wall);
                UnityEngine.Object.DestroyImmediate(move);
            }
        }
    }
}
