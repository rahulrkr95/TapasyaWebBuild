using UnityEngine;
using StarterAssets;

namespace Tapasya.Combat
{
    // Retains Starter Assets gravity, grounded checks and camera updates even during a roll.
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ThirdPersonController), typeof(StarterAssetsInputs))]
    public sealed class StarterCombatMovementAdapter : MonoBehaviour
    {
        private ShastraCombatController combat;
        private ThirdPersonController movement;
        private StarterAssetsInputs input;
        private Vector2 savedMove;
        private bool savedJump, savedSprint, suppressed;
        private float savedSpeed, savedSprintSpeed;
        private bool originalJumpEnabled;
        public void ClearMovementInput()
        {
            savedMove = Vector2.zero; savedJump = savedSprint = false;
            if (!input) input = GetComponent<StarterAssetsInputs>();
            input.MoveInput(Vector2.zero); input.SprintInput(false); input.JumpInput(false);
        }
        private void Awake() { combat = GetComponent<ShastraCombatController>(); movement = GetComponent<ThirdPersonController>(); input = GetComponent<StarterAssetsInputs>(); originalJumpEnabled = movement.EnableJump; }
        private void OnEnable() { movement.Landed += HandleLanding; }
        private void HandleLanding(CharacterController actor)
        {
            if (combat && combat.Health && !combat.Health.IsDead) LightThrowable.ShatterNear(actor);
        }
        private void Update()
        {
            movement.EnableJump = (originalJumpEnabled || combat != null) && !(combat && combat.IsBlocking);
            UpdateAirApproach();
            if (!combat || !combat.LocksMovement) return;
            suppressed = true; savedMove = input.move; savedJump = input.jump; savedSprint = input.sprint;
            savedSpeed = movement.MoveSpeed; savedSprintSpeed = movement.SprintSpeed;
            input.move = Vector2.zero; input.jump = false; input.sprint = false;
            movement.MoveSpeed = movement.SprintSpeed = 0;
        }
        private void UpdateAirApproach()
        {
            if (!combat || !movement.CombatAirborne) return;
            Transform best = null;
            if (!combat.Health.IsDead && !combat.IsGuardBroken &&
                !combat.ActiveMoveName.Contains("Slam") && !combat.ActiveMoveName.Contains("Diving") &&
                ((input.move.y > .1f) || (combat.IsBusy && combat.IsAirborne && combat.AllowsAutomaticAirApproach)))
            {
                var camera = Camera.main;
                Vector3 aim = camera && !movement.FixedViewHeading.HasValue ? camera.transform.forward : transform.forward;
                Vector3 origin = transform.position + Vector3.up;
                float score = float.MaxValue;
                foreach (var enemy in EnemyAI.ActiveEnemies)
                {
                    if (!enemy || !enemy.IsAirborne || !enemy.Health || enemy.Health.IsDead) continue;
                    Vector3 delta = enemy.transform.position + Vector3.up - origin;
                    float angle = Vector3.Angle(aim, delta);
                    if (delta.sqrMagnitude > 100 || angle > 28) continue;
                    bool blocked = false;
                    foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                        if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(enemy.transform)) { blocked = true; break; }
                    if (blocked) continue;
                    float candidate = angle + delta.magnitude;
                    if (candidate < score) { score = candidate; best = enemy.transform; }
                }
            }
            if (best) GetComponent<CombatTargeting>()?.FocusTarget(best.GetComponent<CombatHealth>());
            movement.SetCombatAirApproach(best);
        }
        private void LateUpdate() { Restore(); }
        private void OnDisable()
        {
            Restore();
            if (!movement) return;
            movement.Landed -= HandleLanding;
            movement.EnableJump = originalJumpEnabled;
        }
        private void Restore()
        {
            if (!suppressed) return;
            input.move = savedMove; input.jump = savedJump; input.sprint = savedSprint;
            movement.MoveSpeed = savedSpeed; movement.SprintSpeed = savedSprintSpeed; suppressed = false;
        }
    }
}
