using UnityEngine;

namespace Tapasya.Combat
{
    // Non-humanoid hit reactions and fallback poses for controllers without recovery clips.
    [RequireComponent(typeof(EnemyAI))]
    public sealed class TigerEnemyVisuals : MonoBehaviour
    {
        public Transform rig;
        private EnemyAI enemy;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float fall;
        private float flinchUntil;
        private bool hasAnimatedRecovery, flinchApplied;
        private Quaternion animatedRotation;
        public void Flinch() => flinchUntil = Time.time + .22f;
        private Animator animator;
        private bool animatedDeath;
        private CharacterController motor;
        private float deathFallSpeed;
        private static readonly int Death = Animator.StringToHash("Base Layer.Combat.Death");
        public void PlayDeath()
        {
            RestoreFlinchPose();
            animatedDeath = animator && animator.HasState(0, Death);
            if (!animatedDeath) return;
            deathFallSpeed = 0;
            motor.enabled = true;
            animator.enabled = true;
            animator.SetFloat("Speed", 0);
            animator.SetFloat("MotionSpeed", 1);
            animator.CrossFadeInFixedTime(Death, .12f, 0, 0);
        }
        private void Awake()
        {
            enemy = GetComponent<EnemyAI>();
            animator = GetComponent<Animator>();
            motor = GetComponent<CharacterController>();
            hasAnimatedRecovery = animator && animator.HasState(0, Animator.StringToHash("Base Layer.Combat.Knockdown"));
            if (rig) { restPosition = rig.localPosition; restRotation = rig.localRotation; }
        }
        private void OnEnable()
        {
            fall = flinchUntil = 0;
            flinchApplied = false;
            animatedDeath = false;
            if (rig) { rig.localPosition = restPosition; rig.localRotation = restRotation; }
        }
        private void RestoreFlinchPose()
        {
            if (flinchApplied && rig) rig.localRotation = animatedRotation;
            flinchApplied = false;
        }
        private void Update() => RestoreFlinchPose();
        private void OnDisable() => RestoreFlinchPose();
        private void LateUpdate()
        {
            if (animatedDeath)
            {
                if (motor.enabled)
                {
                    deathFallSpeed = Mathf.Max(-25, deathFallSpeed - 20 * Time.deltaTime);
                    motor.Move(Vector3.up * (deathFallSpeed * Time.deltaTime));
                    if (motor.isGrounded) motor.enabled = false;
                }
                return;
            }
            if (!rig) return;
            if (hasAnimatedRecovery)
            {
                if (enemy.CurrentState == EnemyAI.State.Hit && !enemy.IsFrozen && Time.time < flinchUntil)
                {
                    float phase = 1 - Mathf.Clamp01((flinchUntil - Time.time) / .22f);
                    animatedRotation = rig.localRotation;
                    rig.localRotation = animatedRotation * Quaternion.Euler(-12 * Mathf.Sin(phase * Mathf.PI), 0, 0);
                    flinchApplied = true;
                }
                return;
            }
            bool down = enemy.Health.IsDead || enemy.CurrentState == EnemyAI.State.KnockedDown;
            fall = Mathf.MoveTowards(fall, down ? 1 : 0, Time.deltaTime * 3);
            rig.localPosition = restPosition + Vector3.down * (.28f * fall);
            rig.localRotation = restRotation * Quaternion.Euler(0, 0, 78 * fall);
        }
    }
}
