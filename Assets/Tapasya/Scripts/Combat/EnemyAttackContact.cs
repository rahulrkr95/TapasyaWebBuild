using UnityEngine;

namespace Tapasya.Combat
{
    // Retarget attack hands to the front surface of the player's capsule or raised guard.
    // CharacterController collision alone cannot constrain animated bones.
    [DefaultExecutionOrder(1100)]
    [RequireComponent(typeof(Animator), typeof(EnemyAI))]
    public sealed class EnemyAttackContact : MonoBehaviour
    {
        [Min(0)] public float handClearance = .08f;
        private Animator animator;
        private EnemyAI enemy;
        private HandWeaponMount mount;
        private Renderer[] weaponRenderers;
        private float lastWeaponContact = float.NegativeInfinity;
        public bool HasRecentWeaponContact => Time.time - lastWeaponContact <= .12f;
        public int CorrectionCount { get; private set; }
        private void Awake() { animator = GetComponent<Animator>(); enemy = GetComponent<EnemyAI>(); mount = GetComponent<HandWeaponMount>(); }
        private void OnAnimatorIK(int layer)
        {
            if (!animator.isHuman) return;
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0);
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0);
            if (!enemy.isActiveAndEnabled || enemy.CurrentState != EnemyAI.State.Attack || !enemy.target || enemy.target.Health.IsDead) return;
            var motor = enemy.target.GetComponent<CharacterController>();
            if (!motor) return;
            // Constrain the equipped weapon as well as the hands. Animated bones bypass physics colliders.
            float weaponCorrection = WeaponCorrection(motor, out Vector3 outward);
            if (weaponCorrection > 0)
            {
                MoveHand(AvatarIKGoal.RightHand, HumanBodyBones.RightHand, outward * weaponCorrection);
                MoveHand(AvatarIKGoal.LeftHand, HumanBodyBones.LeftHand, outward * weaponCorrection);
                CorrectionCount++;
                return;
            }
            ClampHand(AvatarIKGoal.RightHand, HumanBodyBones.RightHand, motor);
            ClampHand(AvatarIKGoal.LeftHand, HumanBodyBones.LeftHand, motor);
        }
        private void MoveHand(AvatarIKGoal goal, HumanBodyBones bone, Vector3 correction)
        {
            var hand = animator.GetBoneTransform(bone);
            if (!hand) return;
            animator.SetIKPositionWeight(goal, 1);
            animator.SetIKPosition(goal, hand.position + correction);
        }
        private void LateUpdate()
        {
            if (!enemy || enemy.IsFrozen || enemy.IsNagapashaBound || enemy.CurrentState == EnemyAI.State.Dead || enemy.CurrentState == EnemyAI.State.KnockedDown ||
                enemy.CurrentState == EnemyAI.State.GettingUp || !enemy.target || enemy.target.Health.IsDead) return;
            var targetMotor = enemy.target.GetComponent<CharacterController>();
            var motor = GetComponent<CharacterController>();
            if (!targetMotor || !motor || !motor.enabled) return;
            // IK has a finite arm reach. Preserve the weapon grip and give the attacker
            // clearance when the arm solver cannot fully resolve a long weapon.
            float correction = WeaponCorrection(targetMotor, out Vector3 outward);
            if (correction > .001f) { motor.Move(outward * correction); CorrectionCount++; }
        }
        private float WeaponCorrection(CharacterController target, out Vector3 outward)
        {
            outward = transform.position - target.transform.position; outward.y = 0;
            if (!mount || !mount.WeaponDrawn || !mount.grip || !mount.grip.gameObject.activeInHierarchy) return 0;
            if (outward.sqrMagnitude < .001f) outward = -target.transform.forward;
            outward.Normalize();
            if (weaponRenderers == null || weaponRenderers.Length == 0) weaponRenderers = mount.grip.GetComponentsInChildren<Renderer>();
            Vector3 center = target.transform.TransformPoint(target.center);
            float radius = target.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
            float halfHeight = target.height * Mathf.Abs(target.transform.lossyScale.y) * .5f;
            Vector3 sideways = Vector3.Cross(Vector3.up, outward);
            float correction = 0;
            foreach (var renderer in weaponRenderers)
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer is ParticleSystemRenderer || renderer is TrailRenderer) continue;
                var bounds = renderer.bounds;
                Vector3 offset = bounds.center - center;
                float lateralExtent = Vector3.Dot(new Vector3(Mathf.Abs(sideways.x), 0, Mathf.Abs(sideways.z)), bounds.extents);
                if (Mathf.Abs(offset.y) > halfHeight + bounds.extents.y || Mathf.Abs(Vector3.Dot(offset, sideways)) > radius + lateralExtent) continue;
                float extent = Vector3.Dot(new Vector3(Mathf.Abs(outward.x), 0, Mathf.Abs(outward.z)), bounds.extents);
                float front = radius + handClearance;
                var combat = enemy.target;
                if (combat.IsBlocking && combat.animationBridge && combat.animationBridge.IsBlockPoseReady && combat.hitbox && Mathf.Abs(bounds.center.y - combat.hitbox.WorldCenter.y) < bounds.extents.y + .45f)
                    front = Mathf.Max(front, Vector3.Dot(combat.hitbox.WorldCenter - center, outward) + handClearance);
                float penetration = front - (Vector3.Dot(offset, outward) - extent);
                if (penetration >= -.08f && enemy.CurrentState == EnemyAI.State.Attack) lastWeaponContact = Time.time;
                correction = Mathf.Max(correction, penetration);
            }
            return correction;
        }
        private void ClampHand(AvatarIKGoal goal, HumanBodyBones bone, CharacterController target)
        {
            var hand = animator.GetBoneTransform(bone);
            if (!hand) return;
            Vector3 position = hand.position;
            Vector3 center = target.transform.TransformPoint(target.center);
            Vector3 outward = transform.position - target.transform.position; outward.y = 0;
            if (outward.sqrMagnitude < .001f) return;
            outward.Normalize();
            float radius = target.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
            float halfHeight = target.height * Mathf.Abs(target.transform.lossyScale.y) * .5f;
            Vector3 offset = position - center;
            float front = radius + handClearance;
            float along = Vector3.Dot(offset, outward);
            Vector3 sideways = offset - outward * along; sideways.y = 0;
            if (Mathf.Abs(offset.y) > halfHeight + handClearance || sideways.sqrMagnitude > (radius + .18f) * (radius + .18f)) return;
            var combat = enemy.target;
            if (combat.IsBlocking && combat.animationBridge && combat.animationBridge.IsBlockPoseReady && combat.hitbox)
            {
                Vector3 weapon = combat.hitbox.WorldCenter;
                if (Mathf.Abs(position.y - weapon.y) < .45f)
                    front = Mathf.Max(front, Vector3.Dot(weapon - center, outward) + handClearance);
            }
            if (along >= front) return;
            animator.SetIKPositionWeight(goal, 1);
            animator.SetIKPosition(goal, position + outward * (front - along));
            CorrectionCount++;
        }
    }
}
