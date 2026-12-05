using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace Tapasya.Combat
{
    // Gameplay volume is independent of the decorative crescent mesh.
    public sealed class SlashingWave : MonoBehaviour
    {
        [Serializable]
        public sealed class Settings
        {
            [Tooltip("Full width of the slash in metres. Zero uses twice the X half extent.")]
            [Range(0, 12)] public float slashLength;
            [Tooltip("Roll of the slash from the horizontal plane, in degrees.")]
            [Range(-180, 180)] public float tiltFromHorizontal;
            [Tooltip("Travel heading relative to the fighter. Positive turns right.")]
            [Range(-180, 180)] public float travelYaw;
            [Tooltip("Travel elevation in degrees. Positive travels upward.")]
            [Range(-90, 90)] public float travelElevation;
            [Tooltip("Travel speed in metres per second.")]
            [FormerlySerializedAs("minimumSpeed"), Range(.1f, 40)] public float travelSpeed = 6;
            [FormerlySerializedAs("minimumDistance"), Range(.1f, 30)] public float travelDistance = 4;
            [FormerlySerializedAs("minimumDamage"), Range(1, 100)] public float damage = 8;
            [Tooltip("Requested target push distance in metres. Zero uses the normal hit reaction.")]
            [Range(0, 5)] public float knockbackDistance;
            public Vector3 spawnOffset = new Vector3(0, 1, .8f);
            public Vector3 halfExtents = new Vector3(1.1f, .45f, .25f);
            public LayerMask collisionLayers = ~0;
            public Color color = new Color(1, .65f, .22f, .85f);
        }

        public static event Action<Vector3, Quaternion, Vector3, float> DebugVolume;
        public float Speed => Mathf.Max(.1f, settings.travelSpeed);
        public float MaximumDistance => Mathf.Max(.1f, settings.travelDistance);
        public float Damage => Mathf.Max(1, settings.damage);
        public float DistanceTravelled { get; private set; }
        Settings settings;
        bool punchShockwave;
        bool recallImpact;
        Color[] recallColors;
        const float RecallHalfAngle = 75f;
        static readonly float RecallEdge = Mathf.Cos(RecallHalfAngle * Mathf.Deg2Rad);
        GameObject owner;
        Vector3 extents, travelDirection;
        Mesh mesh;
        readonly HashSet<IDamageReceiver> struck = new HashSet<IDamageReceiver>();
        readonly HashSet<CombatHealth> struckHealth = new HashSet<CombatHealth>();
        readonly Collider[] overlaps = new Collider[64];
        readonly RaycastHit[] hits = new RaycastHit[64];
        static readonly IComparer<RaycastHit> NearerFirst = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));
        static readonly int PressureRing = Shader.PropertyToID("_PressureRing");

        public static SlashingWave Spawn(GameObject source, Settings configuration, bool punchShockwave = false)
        {
            var go = new GameObject(punchShockwave ? "Unarmed Shockwave" : "SlashingWave");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, source.scene);
            var wave = go.AddComponent<SlashingWave>();
            wave.settings = configuration ?? new Settings();
            wave.owner = source;
            wave.punchShockwave = punchShockwave;
            var size = wave.settings.halfExtents;
            if (wave.settings.slashLength > 0) size.x = wave.settings.slashLength * .5f;
            wave.extents = new Vector3(Mathf.Max(.05f, size.x), Mathf.Max(.05f, size.y), Mathf.Max(.05f, size.z));
            wave.SetLaunchPose();
            if (punchShockwave) wave.BuildPunchVisual();
            else wave.BuildVisual();
            return wave;
        }

        internal static SlashingWave SpawnRecallImpact(GameObject source, LayerMask collisionLayers)
        {
            var go = new GameObject("Parashu Recall Impact");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, source.scene);
            var wave = go.AddComponent<SlashingWave>();
            wave.owner = source;
            wave.recallImpact = true;
            wave.settings = new Settings
            {
                travelSpeed = 14,
                travelDistance = 5,
                damage = 8,
                knockbackDistance = 3.5f,
                spawnOffset = Vector3.up * .45f,
                collisionLayers = collisionLayers
            };
            wave.SetLaunchPose();
            wave.BuildRecallVisual();
            wave.UpdateRecallVisual();
            return wave;
        }

        void SetLaunchPose()
        {
            Vector3 forward = Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            Quaternion facing = Quaternion.LookRotation(forward);
            Quaternion heading = facing * Quaternion.AngleAxis(settings.travelYaw, Vector3.up);
            travelDirection = heading * (Quaternion.AngleAxis(-settings.travelElevation, Vector3.right) * Vector3.forward);
            var rotation = heading * Quaternion.AngleAxis(settings.tiltFromHorizontal, Vector3.forward);
            transform.SetPositionAndRotation(owner.transform.position + facing * settings.spawnOffset, rotation);
        }

        void Update() { Advance(Time.deltaTime); }

        // Also used by deterministic editor validation of the actual physics path.
        public void Advance(float seconds)
        {
            if (seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            if (!owner) { Destroy(gameObject); return; }
            if (recallImpact) { AdvanceRecallImpact(seconds); return; }
            float step = Mathf.Min(Speed * seconds, Mathf.Max(0, MaximumDistance - DistanceTravelled));
            Vector3 displacement = travelDirection * step;
            if (DebugVolume != null)
            {
                Vector3 local = Quaternion.Inverse(transform.rotation) * displacement * .5f;
                var padding = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
                DebugVolume.Invoke(transform.position + displacement * .5f, transform.rotation, extents + padding, Damage);
            }
            // Check the starting volume too: casts alone omit colliders already overlapping it.
            int count = Physics.OverlapBoxNonAlloc(transform.position, extents, overlaps, transform.rotation, settings.collisionLayers, QueryTriggerInteraction.Collide);
            var contacts = count == overlaps.Length ? Physics.OverlapBox(transform.position, extents, transform.rotation, settings.collisionLayers, QueryTriggerInteraction.Collide) : overlaps;
            if (contacts != overlaps) count = contacts.Length;
            // Resolve solid obstruction before damage, including crowded initial overlaps.
            for (int i = 0; i < count; i++)
                if (IsObstruction(contacts[i])) { Destroy(gameObject); return; }
            for (int i = 0; i < count; i++) Hit(contacts[i]);

            count = Physics.BoxCastNonAlloc(transform.position, extents, travelDirection, hits, transform.rotation, step, settings.collisionLayers, QueryTriggerInteraction.Collide);
            var results = count == hits.Length ? Physics.BoxCastAll(transform.position, extents, travelDirection, transform.rotation, step, settings.collisionLayers, QueryTriggerInteraction.Collide) : hits;
            if (results != hits) count = results.Length;
            Array.Sort(results, 0, count, NearerFirst);
            for (int i = 0; i < count; i++)
            {
                var contact = results[i].collider;
                if (IsObstruction(contact)) { Destroy(gameObject); return; }
                Hit(contact);
            }
            transform.position += displacement;
            DistanceTravelled += step;
            if (DistanceTravelled >= MaximumDistance) Destroy(gameObject);
        }

        void AdvanceRecallImpact(float seconds)
        {
            float previousRadius = DistanceTravelled;
            DistanceTravelled = Mathf.Min(MaximumDistance, DistanceTravelled + Speed * seconds);
            Vector3 origin = transform.position;
            var halfSize = new Vector3(DistanceTravelled, 1.25f, DistanceTravelled);
            int count = Physics.OverlapBoxNonAlloc(origin, halfSize, overlaps, Quaternion.identity,
                settings.collisionLayers, QueryTriggerInteraction.Collide);
            var contacts = count == overlaps.Length ? Physics.OverlapBox(origin, halfSize, Quaternion.identity,
                settings.collisionLayers, QueryTriggerInteraction.Collide) : overlaps;
            if (contacts != overlaps) count = contacts.Length;

            for (int i = 0; i < count; i++)
            {
                var contact = contacts[i];
                if (IsOwn(contact)) continue;
                var enemy = contact.GetComponentInParent<EnemyDamageReceiver>();
                if (!enemy || struck.Contains(enemy)) continue;
                Vector3 center = contact.bounds.center;
                Vector3 offset = Vector3.ProjectOnPlane(center - origin, Vector3.up);
                float radius = offset.magnitude;
                if (radius > DistanceTravelled || radius < previousRadius * .7f) continue;
                Vector3 outward = radius > .01f ? offset / radius : travelDirection;
                if (Vector3.Dot(travelDirection, outward) < RecallEdge || RecallImpactIsObstructed(origin, center)) continue;

                struck.Add(enemy);
                enemy.ReceiveDamage(new DamageInfo(owner, origin, Damage, knockbackDistance: settings.knockbackDistance,
                    knockbackDuration: .36f, styleId: "Parashu recall impact", pushDirection: outward));
            }

            UpdateRecallVisual();
            if (DistanceTravelled >= MaximumDistance) Destroy(gameObject);
        }

        bool RecallImpactIsObstructed(Vector3 origin, Vector3 target)
        {
            Vector3 delta = target - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude,
                settings.collisionLayers, QueryTriggerInteraction.Ignore);
            var results = count == hits.Length ? Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
                settings.collisionLayers, QueryTriggerInteraction.Ignore) : hits;
            if (results != hits) count = results.Length;
            for (int i = 0; i < count; i++)
                if (IsObstruction(results[i].collider)) return true;
            return false;
        }

        bool IsOwn(Collider contact) => !contact || contact.transform.IsChildOf(owner.transform);
        bool IsObstruction(Collider contact) => !IsOwn(contact) && !contact.isTrigger &&
            contact.GetComponentInParent<IDamageReceiver>() == null && !contact.GetComponentInParent<CombatHealth>();

        void Hit(Collider contact)
        {
            if (IsOwn(contact)) return;
            var receiver = contact.GetComponentInParent<IDamageReceiver>();
            if (receiver != null)
            {
                if (struck.Add(receiver)) receiver.ReceiveDamage(new DamageInfo(owner, transform.position, Damage,
                    knockbackDistance: settings.knockbackDistance, styleId: punchShockwave ? "Unarmed shockwave" : "Parashu wave",
                    pushDirection: travelDirection));
                return;
            }
            var health = contact.GetComponentInParent<CombatHealth>();
            if (health && struckHealth.Add(health)) health.ApplyDamage(Damage);
        }

        void BuildVisual()
        {
            const int segments = 24;
            var vertices = new Vector3[(segments + 1) * 2];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(-1.4f, 1.4f, t);
                for (int side = 0; side < 2; side++)
                {
                    int index = i * 2 + side;
                    vertices[index] = new Vector3(Mathf.Sin(angle) / Mathf.Sin(1.4f) * extents.x, 0, Mathf.Cos(angle) * extents.z * 2 - side * .3f);
                    uv[index] = new Vector2(t, side);
                    colors[index] = new Color(1.7f, 1.05f, .12f, settings.color.a * Mathf.Sin(t * Mathf.PI));
                }
                if (i == segments) continue;
                int v = i * 2, a = i * 6;
                triangles[a] = v; triangles[a + 1] = v + 2; triangles[a + 2] = v + 1;
                triangles[a + 3] = v + 1; triangles[a + 4] = v + 2; triangles[a + 5] = v + 3;
            }
            SetVisualMesh("Slash shockwave crescent", vertices, colors, uv, triangles);
        }

        void BuildRecallVisual()
        {
            const int segments = 40;
            const int bandCount = 2;
            var vertices = new Vector3[bandCount * (segments + 1) * 2];
            recallColors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[bandCount * segments * 6];
            for (int band = 0; band < bandCount; band++)
            {
                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    float angle = Mathf.Lerp(-RecallHalfAngle, RecallHalfAngle, t) * Mathf.Deg2Rad;
                    Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    int v = (band * (segments + 1) + i) * 2;
                    vertices[v] = radial * (band == 0 ? .70f : .91f) + Vector3.down * .22f;
                    vertices[v + 1] = radial * (band == 0 ? 1f : .98f) + Vector3.up * (band == 0 ? -.19f : .65f);
                    uv[v] = new Vector2(t, 0);
                    uv[v + 1] = new Vector2(t, 1);
                    if (i == segments) continue;
                    int a = (band * segments + i) * 6;
                    triangles[a] = v; triangles[a + 1] = v + 2; triangles[a + 2] = v + 1;
                    triangles[a + 3] = v + 1; triangles[a + 4] = v + 2; triangles[a + 5] = v + 3;
                }
            }
            SetVisualMesh("Parashu recall shockwave", vertices, recallColors, uv, triangles);
        }

        void UpdateRecallVisual()
        {
            float radius = Mathf.Max(.1f, DistanceTravelled);
            transform.localScale = new Vector3(radius, Mathf.Lerp(.35f, 1, radius / MaximumDistance), radius);
            float opacity = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, 1, radius / MaximumDistance));
            for (int i = 0; i < recallColors.Length; i++)
            {
                int bandVertex = i % (recallColors.Length / 2);
                float t = (bandVertex / 2) / (recallColors.Length / 4f - 1);
                float edgeFade = Mathf.SmoothStep(0, 1, Mathf.Min(t, 1 - t) * 12);
                recallColors[i] = new Color(3.2f, 1.05f, .18f, opacity * edgeFade);
            }
            mesh.colors = recallColors;
        }

        void BuildPunchVisual()
        {
            const int segments = 32;
            var vertices = new Vector3[(segments + 1) * 3];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 12];
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = t * Mathf.PI * 2;
                for (int band = 0; band < 3; band++)
                {
                    int index = i * 3 + band;
                    float radius = .55f + band * .225f;
                    vertices[index] = new Vector3(Mathf.Cos(angle) * extents.x * radius,
                        Mathf.Sin(angle) * extents.y * radius, band * -.12f);
                    colors[index] = settings.color;
                    uv[index] = new Vector2(t, band * .5f);
                }
                if (i == segments) continue;
                for (int band = 0; band < 2; band++)
                {
                    int vertex = i * 3 + band, index = i * 12 + band * 6;
                    triangles[index] = vertex;
                    triangles[index + 1] = vertex + 3;
                    triangles[index + 2] = vertex + 1;
                    triangles[index + 3] = vertex + 1;
                    triangles[index + 4] = vertex + 3;
                    triangles[index + 5] = vertex + 4;
                }
            }
            SetVisualMesh("Punch pressure ring", vertices, colors, uv, triangles);
        }

        void SetVisualMesh(string name, Vector3[] vertices, Color[] colors, Vector2[] uv, int[] triangles)
        {
            mesh = new Mesh { name = name };
            mesh.vertices = vertices; mesh.colors = colors; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("AxeSlash");
            if (punchShockwave)
            {
                var properties = new MaterialPropertyBlock();
                properties.SetFloat(PressureRing, 1);
                renderer.SetPropertyBlock(properties);
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}
