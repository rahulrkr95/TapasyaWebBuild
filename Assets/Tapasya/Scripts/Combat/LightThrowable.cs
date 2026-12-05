using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LightThrowable : MonoBehaviour
    {
        public static readonly HashSet<LightThrowable> Available = new HashSet<LightThrowable>();
        [Min(0)] public float impactDamage = 18;
        [SerializeField] private bool pickupEnabled = true;
        private enum Fragments { None, Clay, Timber }
        [SerializeField] private Fragments impactFragments;
        public bool IsHeld { get; private set; }
        public bool IsFlying { get; private set; }
        public Rigidbody Body { get; private set; }
        Collider[] colliders, ownerColliders;
        Transform hand;
        GameObject owner;
        Vector3 centerOffset;
        float ignoreUntil, launchedAt;
        bool spent;
        bool shattered;
        Mesh clayShard;
        Renderer[] renderers;
        public Bounds WorldBounds
        {
            get
            {
                if (renderers == null) renderers = GetComponentsInChildren<Renderer>();
                var bounds = new Bounds(transform.position, Vector3.zero);
                if (renderers.Length > 0) { bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds); }
                return bounds;
            }
        }
        public bool CanPickup
        {
            get
            {
                if (!pickupEnabled || shattered || IsHeld || !Body || Body.mass > 5 ||
                    (IsFlying && Body.linearVelocity.sqrMagnitude >= 4)) return false;
                var size = WorldBounds.size;
                return Mathf.Max(size.x, size.y, size.z) <= .9f;
            }
        }
        void Awake() { Body = GetComponent<Rigidbody>(); colliders = GetComponentsInChildren<Collider>(); }
        void OnEnable() { Available.Add(this); }
        void OnDisable() { RestoreOwnerCollisions(); Available.Remove(this); }
        void OnDestroy() { if (clayShard) Destroy(clayShard); }

        public static void ShatterNear(CharacterController actor)
        {
            if (!actor || !actor.enabled) return;
            Bounds body = actor.bounds;
            Vector3 feet = new Vector3(body.center.x, body.min.y + .2f, body.center.z);
            float range = Mathf.Max(body.extents.x, body.extents.z) + .45f;
            foreach (var prop in Available)
            {
                if (!prop || prop.impactFragments == Fragments.None || prop.shattered ||
                    prop.IsHeld || prop.IsFlying || prop.Body.mass > 5 || prop.gameObject.scene != actor.gameObject.scene)
                    continue;
                Bounds bounds = prop.WorldBounds;
                if ((bounds.ClosestPoint(feet) - feet).sqrMagnitude <= range * range)
                    prop.Shatter(feet, bounds);
            }
        }

        private void Shatter(Vector3 impact, Bounds bounds)
        {
            shattered = true;
            RestoreOwnerCollisions();
            foreach (var collider in colliders) collider.enabled = false;
            Body.detectCollisions = false;
            Body.linearVelocity = Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;

            var pieces = new List<Transform>();
            if (impactFragments == Fragments.Clay)
            {
                clayShard = new Mesh { name = "Clay shard" };
                clayShard.vertices = new[] { new Vector3(-.08f, -.065f, 0), new Vector3(.08f, -.045f, 0),
                    new Vector3(-.025f, .09f, 0), new Vector3(0, 0, .035f) };
                clayShard.triangles = new[] { 0, 2, 1, 0, 1, 3, 1, 2, 3, 2, 0, 3 };
                clayShard.RecalculateNormals();
                for (int i = 0; i < 14; i++)
                {
                    var piece = new GameObject("Clay shard");
                    piece.transform.SetParent(transform);
                    piece.transform.SetPositionAndRotation(bounds.center + Random.insideUnitSphere * .2f, Random.rotation);
                    piece.AddComponent<MeshFilter>().sharedMesh = clayShard;
                    piece.AddComponent<MeshRenderer>().sharedMaterial = renderers[0].sharedMaterial;
                    pieces.Add(piece.transform);
                }
                foreach (var renderer in renderers) renderer.enabled = false;
            }
            else
            {
                foreach (var renderer in renderers) pieces.Add(renderer.transform);
            }
            StartCoroutine(Scatter(pieces, impact, bounds.min.y));
        }

        private System.Collections.IEnumerator Scatter(List<Transform> pieces, Vector3 impact, float ground)
        {
            var starts = new Vector3[pieces.Count];
            var velocities = new Vector3[pieces.Count];
            var rotations = new Quaternion[pieces.Count];
            var spins = new Vector3[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                starts[i] = pieces[i].position;
                rotations[i] = pieces[i].rotation;
                Vector3 away = Vector3.ProjectOnPlane(starts[i] - impact, Vector3.up).normalized;
                velocities[i] = away * Random.Range(.8f, 2f) + Random.insideUnitSphere * 1.2f +
                    Vector3.up * Random.Range(1.1f, 2.5f);
                spins[i] = Random.insideUnitSphere * 650f;
            }
            for (float elapsed = 0; elapsed < 2f; elapsed += Time.deltaTime)
            {
                for (int i = 0; i < pieces.Count; i++)
                {
                    if (elapsed > 0 && pieces[i].position.y <= ground + .04f) continue;
                    Vector3 point = starts[i] + velocities[i] * elapsed + Vector3.down * (5f * elapsed * elapsed);
                    point.y = Mathf.Max(ground + .04f, point.y);
                    pieces[i].SetPositionAndRotation(point, rotations[i] * Quaternion.Euler(spins[i] * elapsed));
                }
                yield return null;
            }
            Destroy(gameObject);
        }
        public bool Hold(Transform grip)
        {
            if (!CanPickup || !grip) return false;
            RestoreOwnerCollisions();
            centerOffset = transform.InverseTransformPoint(WorldBounds.center);
            hand = grip; IsHeld = true; IsFlying = false; owner = null; spent = false;
            Body.linearVelocity = Body.angularVelocity = Vector3.zero; Body.isKinematic = true; Body.useGravity = false;
            foreach (var c in colliders) c.enabled = false;
            return true;
        }
        void LateUpdate()
        {
            if (!IsHeld || !hand) return;
            transform.rotation = hand.rotation;
            transform.position = hand.position + hand.forward * .13f - transform.TransformVector(centerOffset);
        }
        public void Release(GameObject source, Vector3 velocity)
        {
            hand = null; IsHeld = false; IsFlying = velocity.sqrMagnitude > 4; owner = source; spent = false; launchedAt = Time.time;
            foreach (var c in colliders) c.enabled = true;
            Body.isKinematic = false; Body.useGravity = true; Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.linearVelocity = velocity; Body.angularVelocity = transform.right * 10;
            if (source)
            {
                ownerColliders = source.GetComponentsInChildren<Collider>();
                foreach (var a in colliders) foreach (var b in ownerColliders) if (a && b) Physics.IgnoreCollision(a, b, true);
                ignoreUntil = Time.time + .5f;
            }
        }
        void FixedUpdate()
        {
            if (ownerColliders != null && Time.time >= ignoreUntil) RestoreOwnerCollisions();
            if (IsFlying && Time.time - launchedAt > .3f && Body.linearVelocity.sqrMagnitude < 1) IsFlying = false;
#if UNITY_EDITOR
            if (IsFlying && !spent) foreach (var c in colliders) if (c.enabled) DebugCollider?.Invoke(c, impactDamage);
#endif
        }
        void OnCollisionEnter(Collision collision)
        {
            if (!IsFlying || spent || !owner || collision.transform.IsChildOf(owner.transform)) return;
            var receiver = collision.collider.GetComponentInParent<IDamageReceiver>();
            if (receiver != null && collision.relativeVelocity.sqrMagnitude >= 4)
            {
                spent = true;
                var result = receiver.ReceiveDamage(new DamageInfo(owner, transform.position, impactDamage, false, .4f, .2f));
                if (result == DamageResult.Hit && collision.collider.GetComponentInParent<EnemyDamageReceiver>())
                    owner.GetComponent<CombatCameraShake>()?.Hit(impactDamage >= 30);
            }
        }
        void RestoreOwnerCollisions()
        {
            if (ownerColliders == null || colliders == null) return;
            foreach (var a in colliders) foreach (var b in ownerColliders) if (a && b) Physics.IgnoreCollision(a, b, false);
            ownerColliders = null;
        }
#if UNITY_EDITOR
        public static event System.Action<Collider, float> DebugCollider;
#endif
    }
}
