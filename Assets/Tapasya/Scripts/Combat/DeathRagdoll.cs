using System.Collections.Generic;
using UnityEngine;
using StarterAssets;

namespace Tapasya.Combat
{
    // Built from the avatar so arena instances and newly spawned enemies share the same setup.
    [DisallowMultipleComponent, RequireComponent(typeof(CombatHealth))]
    public sealed class DeathRagdoll : MonoBehaviour
    {
        private readonly List<Rigidbody> bodies = new List<Rigidbody>();
        private readonly List<Collider> colliders = new List<Collider>();
        private readonly List<System.Action> enemyJointBuilders = new List<System.Action>();
        private readonly List<CharacterJoint> enemyJoints = new List<CharacterJoint>();
        private readonly List<FixedJoint> fallBraces = new List<FixedJoint>();
        private CombatHealth health;
        private Animator animator;
        private Transform[] poseBones;
        private Vector3[] posePositions;
        private Quaternion[] poseRotations;
        private Collider[] standingColliders;
        private bool[] standingEnabled;
        private KevinIglesias.SpineProxy[] spineProxies;
        private bool[] spineProxyEnabled;
        private bool waitingForEnemyCollapse;
        public bool IsRagdoll { get; private set; }
        public int BodyCount => bodies.Count;

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            animator = GetComponentInChildren<Animator>();
            standingColliders = GetComponentsInChildren<Collider>(true);
            standingEnabled = new bool[standingColliders.Length];
            for (int i = 0; i < standingColliders.Length; i++) standingEnabled[i] = standingColliders[i].enabled;
            if (!animator || !animator.isHuman) return;
            AddBone(HumanBodyBones.Hips, HumanBodyBones.Spine, null, 12, .14f);
            AddBone(HumanBodyBones.Spine, HumanBodyBones.Neck, HumanBodyBones.Hips, 14, .15f);
            AddBone(HumanBodyBones.Head, HumanBodyBones.LastBone, HumanBodyBones.Spine, 5, .12f);
            AddBone(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.Spine, 3, .065f);
            AddBone(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftUpperArm, 2, .055f);
            AddBone(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.Spine, 3, .065f);
            AddBone(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightUpperArm, 2, .055f);
            AddBone(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.Hips, 8, .09f);
            AddBone(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftUpperLeg, 5, .075f);
            AddBone(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.Hips, 8, .09f);
            AddBone(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightUpperLeg, 5, .075f);
            // Adding rigidbodies changes the animated hierarchy; rebuild bindings before the first pose.
            animator.Rebind();
            animator.Update(0);
            if (!GetComponent<EnemyAI>()) health.Died += Activate;
            poseBones = GetComponentsInChildren<Transform>(true);
            posePositions = new Vector3[poseBones.Length]; poseRotations = new Quaternion[poseBones.Length];
            for (int i = 0; i < poseBones.Length; i++) { posePositions[i] = poseBones[i].localPosition; poseRotations[i] = poseBones[i].localRotation; }
            spineProxies = GetComponentsInChildren<KevinIglesias.SpineProxy>(true);
            spineProxyEnabled = new bool[spineProxies.Length];
            for (int i = 0; i < spineProxies.Length; i++) spineProxyEnabled[i] = spineProxies[i].enabled;
        }

        public void ResetPose()
        {
            waitingForEnemyCollapse = false;
            ReleaseFallBraces();
            foreach (var body in bodies)
            {
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;
            }
            foreach (var joint in enemyJoints) if (joint) Destroy(joint);
            enemyJoints.Clear();
            foreach (var collider in colliders) collider.enabled = false;
            if (poseBones != null)
                for (int i = 0; i < poseBones.Length; i++)
                    if (poseBones[i] && poseBones[i] != transform) { poseBones[i].localPosition = posePositions[i]; poseBones[i].localRotation = poseRotations[i]; }
            if (standingColliders != null)
                for (int i = 0; i < standingColliders.Length; i++) if (standingColliders[i]) standingColliders[i].enabled = standingEnabled[i];
            foreach (var hitbox in GetComponentsInChildren<WeaponHitbox>(true)) { hitbox.EndSwing(); hitbox.enabled = true; }
            if (spineProxies != null)
                for (int i = 0; i < spineProxies.Length; i++) if (spineProxies[i]) spineProxies[i].enabled = spineProxyEnabled[i];
            IsRagdoll = false;
        }

        private void AddBone(HumanBodyBones bone, HumanBodyBones end, HumanBodyBones? parent, float mass, float radius)
        {
            Transform jointTransform = animator.GetBoneTransform(bone);
            if (!jointTransform) return;
            Transform endTransform = end == HumanBodyBones.LastBone ? null : animator.GetBoneTransform(end);
            Vector3 tip = endTransform ? jointTransform.InverseTransformPoint(endTransform.position)
                : jointTransform.InverseTransformVector(jointTransform.up * .18f);
            Vector3 size = new Vector3(Mathf.Abs(tip.x), Mathf.Abs(tip.y), Mathf.Abs(tip.z));
            int axis = size.x > size.y ? (size.x > size.z ? 0 : 2) : (size.y > size.z ? 1 : 2);
            float scale = Mathf.Max(.001f, Mathf.Abs(jointTransform.lossyScale[axis]));
            var collider = jointTransform.gameObject.AddComponent<CapsuleCollider>();
            collider.direction = axis;
            collider.center = tip * .5f;
            // Keep the capsule inside the bone segment, including its rounded ends.
            float length = Mathf.Max(.001f, Mathf.Abs(tip[axis]));
            // Hips-to-spine is a short bone offset, not the size of the pelvis.
            // Preserve torso/head volume instead of giving a heavy body a tiny inertia tensor.
            collider.radius = bone == HumanBodyBones.Hips || bone == HumanBodyBones.Head
                ? radius / scale : Mathf.Min(radius / scale, length * .3f);
            collider.height = Mathf.Max(length * .9f, collider.radius * 2);
            collider.enabled = false;
            colliders.Add(collider);
            var body = jointTransform.gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.isKinematic = true;
            // Keep physics interpolation off while animation owns the bone transforms.
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.solverIterations = 12;
            body.solverVelocityIterations = 4;
            bool enemyBody = GetComponent<EnemyAI>();
            body.linearDamping = enemyBody ? .6f : .2f;
            body.angularDamping = enemyBody ? 5f : 2f;
            if (enemyBody) body.sleepThreshold = .02f;
            body.maxAngularVelocity = 7f;
            body.maxDepenetrationVelocity = 2f;
            bodies.Add(body);
            if (!parent.HasValue) return;
            Transform parentTransform = animator.GetBoneTransform(parent.Value);
            var connected = parentTransform ? parentTransform.GetComponent<Rigidbody>() : null;
            if (!connected) return;
            // Pooled enemies rebind their Animator after Awake. Build their joint
            // reference rotations only when animation hands the final pose to physics.
            if (GetComponent<EnemyAI>())
            {
                enemyJointBuilders.Add(() => enemyJoints.Add(CreateJoint(jointTransform, connected, tip)));
                return;
            }
            CreateJoint(jointTransform, connected, tip);
        }

        private static CharacterJoint CreateJoint(Transform jointTransform, Rigidbody connected, Vector3 tip)
        {
            var joint = jointTransform.gameObject.AddComponent<CharacterJoint>();
            joint.connectedBody = connected;
            joint.axis = tip.sqrMagnitude > .0001f ? tip.normalized : Vector3.up;
            joint.swingAxis = Vector3.Cross(joint.axis, Mathf.Abs(joint.axis.y) < .9f ? Vector3.up : Vector3.right).normalized;
            joint.lowTwistLimit = new SoftJointLimit { limit = -25 };
            joint.highTwistLimit = new SoftJointLimit { limit = 25 };
            joint.swing1Limit = new SoftJointLimit { limit = 45 };
            joint.swing2Limit = new SoftJointLimit { limit = 30 };
            joint.enableProjection = true;
            return joint;
        }

        public void Activate() => Activate(false, null);

        internal void Activate(bool airborne, Vector3? inheritedVelocity)
        {
            if (IsRagdoll || bodies.Count == 0) return;
            IsRagdoll = true;
            var motor = GetComponent<CharacterController>();
            Vector3 velocity = inheritedVelocity ?? (motor && motor.enabled ? motor.velocity : Vector3.zero);
            var combat = GetComponent<ShastraCombatController>();
            if (combat) { combat.Interrupt(); combat.enabled = false; }
            var movement = GetComponent<ThirdPersonController>();
            if (movement) movement.enabled = false;
            var adapter = GetComponent<StarterCombatMovementAdapter>();
            if (adapter) adapter.enabled = false;
            var input = GetComponent<CombatInput>();
            if (input) input.enabled = false;
            if (motor) motor.enabled = false;
            foreach (var hitbox in GetComponentsInChildren<WeaponHitbox>()) { hitbox.EndSwing(); hitbox.enabled = false; }
            animator.enabled = false;
            foreach (var otherAnimator in GetComponentsInChildren<Animator>(true)) otherAnimator.enabled = false;
            // This imported rig helper writes spine.rotation in LateUpdate even
            // with its Animator disabled, which otherwise fights the joint solver.
            foreach (var proxy in spineProxies) if (proxy) proxy.enabled = false;
            // Match the final animated pose before releasing the kinematic bodies.
            // Animation can translate bones after the rig was constructed in Awake.
            Physics.SyncTransforms();
            foreach (var buildJoint in enemyJointBuilders) buildJoint();
            foreach (var body in bodies)
            {
                var joint = body.GetComponent<CharacterJoint>();
                if (!joint || !joint.connectedBody) continue;
                joint.autoConfigureConnectedAnchor = false;
                joint.connectedAnchor = joint.connectedBody.transform.InverseTransformPoint(
                    body.transform.TransformPoint(joint.anchor));
            }
            foreach (var collider in GetComponentsInChildren<Collider>(true))
                if (!colliders.Contains(collider)) collider.enabled = false;
            foreach (var collider in colliders) collider.enabled = true;
            foreach (var body in bodies)
            {
                body.isKinematic = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.useGravity = true;
                body.constraints = RigidbodyConstraints.None;
                body.ResetCenterOfMass();
                body.ResetInertiaTensor();
                body.linearVelocity = velocity;
                body.angularVelocity = Vector3.zero;
                body.WakeUp();
            }
            // Apply after every body is dynamic, and reapply on each pooled death.
            for (int i = 0; i < colliders.Count; i++)
                for (int j = i + 1; j < colliders.Count; j++)
                    Physics.IgnoreCollision(colliders[i], colliders[j]);
            if (airborne)
            {
                foreach (var joint in enemyJoints)
                {
                    var brace = joint.gameObject.AddComponent<FixedJoint>();
                    brace.connectedBody = joint.connectedBody;
                    fallBraces.Add(brace);
                }
                foreach (var body in bodies)
                {
                    if (!body.TryGetComponent<RagdollLandingContact>(out var contact))
                        contact = body.gameObject.AddComponent<RagdollLandingContact>();
                    contact.Owner = this;
                }
            }
            else
                bodies[0].AddForce(-transform.forward * .5f, ForceMode.VelocityChange);
            waitingForEnemyCollapse = GetComponent<EnemyAI>();
        }

        internal void OnFallCollision(Collision collision)
        {
            if (fallBraces.Count == 0 || collision.collider.GetComponentInParent<CombatHealth>()) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y < .5f) continue;
                ReleaseFallBraces();
                // Break balance if the body landed upright.
                bodies[0].AddForce(-transform.forward * .5f, ForceMode.VelocityChange);
                break;
            }
        }

        private void ReleaseFallBraces()
        {
            foreach (var brace in fallBraces) if (brace) Destroy(brace);
            fallBraces.Clear();
        }

        private void FixedUpdate()
        {
            if (!waitingForEnemyCollapse || fallBraces.Count > 0) return;
            foreach (var body in bodies)
                if (!body.IsSleeping()) return;

            waitingForEnemyCollapse = false;
            // Hold the settled pose before removing the contacts that support it.
            foreach (var body in bodies)
            {
                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;
            }
            foreach (var collider in colliders) collider.enabled = false;
        }

        private void OnDestroy() { if (health) health.Died -= Activate; }

        public void ApplyKnockback(Vector3 origin, float distance, float duration)
        {
            if (!IsRagdoll || !float.IsFinite(distance) || !float.IsFinite(duration) || distance <= 0) return;
            Vector3 direction = transform.position - origin; direction.y = 0;
            if (direction.sqrMagnitude < .0001f) direction = -transform.forward;
            Vector3 impulse = direction.normalized * Mathf.Min(8, distance / Mathf.Max(.01f, duration)) + Vector3.up * .6f;
            foreach (var body in bodies)
            {
                if (body.isKinematic) continue;
                body.linearVelocity += impulse;
                body.WakeUp();
            }
        }
    }
}
