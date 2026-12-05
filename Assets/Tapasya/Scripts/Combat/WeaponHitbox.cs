using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Scripting.APIUpdating;

namespace Tapasya.Combat
{
    // Query volume, not an always-enabled damage collider. Receivers are deduplicated per swing.
    [MovedFrom(true, sourceNamespace: "Tapasya.Combat", sourceAssembly: "Assembly-CSharp", sourceClassName: "LathiHitbox")]
    public sealed class WeaponHitbox : MonoBehaviour
    {
        public Vector3 center = new Vector3(0, 1, 1);
        public Vector3 halfExtents = new Vector3(.7f, .7f, .8f);
        public LayerMask damageLayers = ~0;
        public Transform volumeRoot;
        [System.NonSerialized] public Transform secondaryVolumeRoot;
        private Transform bodyRoot;
        public Vector3 WorldCenter => bodyRoot ? bodyRoot.position + bodyRoot.rotation * move.bodyHitCenter : (volumeRoot ? volumeRoot : transform).TransformPoint(center);
        private Quaternion WorldRotation => (bodyRoot ? bodyRoot : volumeRoot ? volumeRoot : transform).rotation;
        private Vector3 QueryHalfExtents => bodyRoot ? move.bodyHitHalfExtents * bodyHitboxScale : halfExtents;
        private float bodyHitboxScale = 1;
        private Vector3 previousCenter;
        private Quaternion previousRotation;
        private Vector3 previousSecondaryCenter;
        private Quaternion previousSecondaryRotation;
        public UnityEvent onParried = new UnityEvent();
        private readonly HashSet<IDamageReceiver> struck = new HashSet<IDamageReceiver>();
        private GameObject owner;
        private CombatMove move;
        private bool feedbackSent;
        public bool HasConfirmedHit { get; private set; }
        private uint swingVersion;
        private Collider[] overlaps = new Collider[64];
#if UNITY_EDITOR
        // Recording overlays observe the actual physics queries, including swept samples.
        public event System.Action<Vector3, Quaternion, Vector3> DebugSampledVolume;
#if UNITY_EDITOR
        internal event System.Action<Vector3, float, float> DebugGroundImpact;
#endif
#endif
        public void BeginSwing(GameObject source, CombatMove attack)
        {
            swingVersion++;
            owner = source; move = attack; bodyRoot = null;
            bodyHitboxScale = move && move.useBodyHitbox && owner &&
                owner.TryGetComponent<ShastraCombatController>(out var combat) && combat.IsUnarmed ? 1.5f : 1;
            if (move && owner && move.useForwardHitbox)
                bodyRoot = owner.transform;
            else if (move && move.useBodyHitbox && owner)
            {
                var animator = owner.GetComponentInChildren<Animator>();
                if (animator && animator.isHuman) bodyRoot = animator.GetBoneTransform(move.hitBone);
            }
            feedbackSent = false; HasConfirmedHit = false; struck.Clear(); TrackPose();
        }
        public void TrackPose()
        {
            previousCenter = WorldCenter; previousRotation = WorldRotation;
            if (secondaryVolumeRoot) { previousSecondaryCenter = secondaryVolumeRoot.TransformPoint(center); previousSecondaryRotation = secondaryVolumeRoot.rotation; }
        }
        public void EndSwing() { swingVersion++; bodyRoot = null; move = null; HasConfirmedHit = false; struck.Clear(); }
        public void Sample()
        { Sample(1, 1); }
        public void Sample(float startFraction, float endFraction)
        {
            if (!move || !owner) return;
            // Missing humanoid bones must never fall back to an axe-sized damage volume.
            if (move.useBodyHitbox && !bodyRoot) return;
            SampleVolume(startFraction, endFraction, previousCenter, previousRotation, WorldCenter, WorldRotation);
            if (move && !bodyRoot && secondaryVolumeRoot)
                SampleVolume(startFraction, endFraction, previousSecondaryCenter, previousSecondaryRotation, secondaryVolumeRoot.TransformPoint(center), secondaryVolumeRoot.rotation);
        }
        public void SampleCounterTarget(CombatHealth target)
        {
            if (!move || !owner || !target || target.IsDead || !target.isActiveAndEnabled) return;
            // Ripostes use a short forward contact volume as well as the blade.
            // Retargeted humanoid grips vary enough to miss a capsule by centimetres.
            Vector3 origin = owner.transform.position + Vector3.up;
            Vector3 center = origin + owner.transform.forward * .85f;
            int count;
            while (true)
            {
                count = Physics.OverlapBoxNonAlloc(center, new Vector3(.6f, .85f, .95f), overlaps, owner.transform.rotation, damageLayers, QueryTriggerInteraction.Collide);
                if (count < overlaps.Length) break;
                System.Array.Resize(ref overlaps, overlaps.Length * 2);
            }
            for (int i = 0; i < count; i++)
            {
                var contact = overlaps[i];
                if (contact.GetComponentInParent<CombatHealth>() != target) continue;
                Vector3 point = contact.bounds.center;
                bool blocked = false;
                foreach (var obstruction in Physics.RaycastAll(origin, (point-origin).normalized, Vector3.Distance(origin,point), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!obstruction.transform.IsChildOf(owner.transform) && !obstruction.transform.IsChildOf(target.transform)) { blocked=true; break; }
                if (blocked) return;
                var receiver = contact.GetComponentInParent<IDamageReceiver>();
                if (receiver != null && struck.Add(receiver)) DeliverHit(receiver);
                return;
            }
        }
        public void SampleGroundImpact(Vector3 ground, float radius)
        {
            if (!move || !owner) return;
            Vector3 origin = ground + Vector3.up * .35f;
#if UNITY_EDITOR
            DebugGroundImpact?.Invoke(origin, radius, move.damage);
#endif
            uint impactSwing = swingVersion;
            foreach (var contact in Physics.OverlapSphere(origin, radius, damageLayers, QueryTriggerInteraction.Collide))
            {
                if (swingVersion != impactSwing) break;
                if (contact.transform.IsChildOf(owner.transform)) continue;
                var receiver = contact.GetComponentInParent<IDamageReceiver>();
                if (receiver == null || struck.Contains(receiver)) continue;
                Vector3 offset = contact.bounds.center - origin;
                if (System.Array.Exists(Physics.RaycastAll(origin, offset.normalized, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                    hit => !hit.collider.GetComponentInParent<CombatHealth>())) continue;
                struck.Add(receiver);
                if (DeliverHit(receiver, ground) == DamageResult.Parried) break;
            }
        }
        private DamageResult DeliverHit(IDamageReceiver receiver, Vector3? origin = null)
        {
            uint deliveredSwing = swingVersion;
            Vector3 pushDirection = Vector3.zero;
            if (move.pushAlongAttackerMotion)
            {
                if (owner.TryGetComponent(out CharacterController motor))
                    pushDirection = Vector3.ProjectOnPlane(motor.velocity, Vector3.up);
                if (pushDirection.sqrMagnitude < .0001f)
                    pushDirection = Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up);
                pushDirection.Normalize();
            }
            bool counter = owner.TryGetComponent<ShastraCombatController>(out var combat) && combat.IsCountering;
            float damage = counter ? Mathf.Max(40f, move.damage * 1.5f) : move.damage;
            bool heavy = counter || move.heavyAttack;
            var outcome = receiver.ReceiveDamage(new DamageInfo(owner, origin ?? owner.transform.position, damage, move.unblockable, move.knockbackDistance, move.knockbackDuration, move.knockdownDuration, heavy, launchSpeed: move.launchSpeed, aerialAttack: move.aerialAttack, airSuspension: move.airSuspension, styleId: move.name, pushDirection: pushDirection, meleeMove: move));
            if (move && swingVersion == deliveredSwing && outcome == DamageResult.Hit) HasConfirmedHit = true;
            if (!feedbackSent && move && outcome == DamageResult.Hit)
            {
                feedbackSent = true;
                var shake = owner.GetComponent<CombatCameraShake>();
                if (shake) shake.Hit(heavy || move.unblockable || damage >= 30);
            }
            if (outcome == DamageResult.Parried) onParried.Invoke();
            return outcome;
        }
        private void SampleVolume(float startFraction, float endFraction, Vector3 from, Quaternion fromRotation, Vector3 current, Quaternion rotation)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, current) / .08f + Quaternion.Angle(fromRotation, rotation) / 12), 1, 32);
            for (int step = 0; step <= steps && move; step++)
            {
            float fraction = Mathf.Lerp(startFraction, endFraction, step / (float)steps);
#if UNITY_EDITOR
            DebugSampledVolume?.Invoke(Vector3.Lerp(from, current, fraction), Quaternion.Slerp(fromRotation, rotation, fraction), QueryHalfExtents);
#endif
            int count;
            while (true)
            {
                count = Physics.OverlapBoxNonAlloc(Vector3.Lerp(from, current, fraction), QueryHalfExtents, overlaps, Quaternion.Slerp(fromRotation, rotation, fraction), damageLayers, QueryTriggerInteraction.Collide);
                if (count < overlaps.Length) break;
                System.Array.Resize(ref overlaps, overlaps.Length * 2);
            }
            for (int i = 0; i < count; i++)
            {
                var c = overlaps[i];
                if (c.transform.IsChildOf(owner.transform)) continue;
                var receiver = c.GetComponentInParent<IDamageReceiver>();
                if (receiver == null || !struck.Add(receiver)) continue;
                var outcome = DeliverHit(receiver);
                if (outcome == DamageResult.Parried) break;
                if (!move) break; // A receiver can interrupt the attacker through an event.
            }
            }
        }
        private void OnDisable() { EndSwing(); }
        private void OnDrawGizmosSelected()
        { Gizmos.color = Color.yellow; Gizmos.matrix = Matrix4x4.TRS(WorldCenter, WorldRotation, Vector3.one); Gizmos.DrawWireCube(Vector3.zero, QueryHalfExtents * 2); }
    }
}
