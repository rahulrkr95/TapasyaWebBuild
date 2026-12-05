using UnityEngine;
using StarterAssets;

namespace Tapasya.Combat
{
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(Animator), typeof(CharacterController))]
    public sealed class TargetLocomotionAnimation : MonoBehaviour
    {
        private Animator animator;
        private CharacterController motor;
        private CombatTargeting targeting;
        private ShastraCombatController combat;
        private ThirdPersonController movement;
        private void Awake()
        {
            animator = GetComponent<Animator>(); motor = GetComponent<CharacterController>();
            targeting = GetComponent<CombatTargeting>(); combat = GetComponent<ShastraCombatController>(); movement = GetComponent<ThirdPersonController>();
        }
        private void LateUpdate()
        {
            if (!animator.isActiveAndEnabled || !combat.Health || combat.Health.IsDead) return;
            bool targeted = movement.StrafeMovement && (combat.IsBlocking ||
                (combat.Bow && combat.Bow.IsActive) || (targeting && targeting.ActiveTarget));
            animator.SetFloat("TargetLocomotion", targeted ? 1 : 0);
            Vector3 local = targeted && !combat.LocksMovement && motor.enabled ? transform.InverseTransformDirection(motor.velocity) / Mathf.Max(.01f, movement.MoveSpeed) : Vector3.zero;
            animator.SetFloat("TargetMoveX", Mathf.Clamp(local.x,-1,1), .1f, Time.deltaTime);
            animator.SetFloat("TargetMoveY", Mathf.Clamp(local.z,-1,1), .1f, Time.deltaTime);
        }
    }
}
