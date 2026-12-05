using Unity.Cinemachine;
using UnityEngine;

namespace Tapasya.Combat
{
    [DisallowMultipleComponent]
    public sealed class CounterCameraShift : CinemachineExtension
    {
        public ShastraCombatController combat;
        [Min(0)] public float lateralDistance = 1.35f;
        [Range(0, 1)] public float pushIn = .35f;
        [Min(.01f)] public float blendIn = .14f, hold = .22f, blendOut = .3f;
        [Range(30, 100)] public float sideAngle = 75;
        [Min(1)] public float cinematicDistance = 3.4f;
        [Min(0)] public float framingHeight = 1.25f;
        [Min(.1f)] public float maximumDuration = 3;
        public bool IsShifting => shifting;
        public float Weight { get; private set; }
        private CinemachineThirdPersonFollow follow;
        private float elapsed, releaseWeight, releaseElapsed;
        private bool shifting, releasing, nextRight = true;
        private ShastraCombatController subscribedCombat;
        private Transform counterTarget;
        private Vector3 counterForward;

        protected override void OnEnable()
        {
            base.OnEnable();
            follow = GetComponent<CinemachineThirdPersonFollow>();
            if (!combat) combat = FindFirstObjectByType<ShastraCombatController>();
            subscribedCombat = combat;
            if (subscribedCombat) subscribedCombat.onCounterStarted.AddListener(BeginShift);
        }
        private float destinationSide;
        private void BeginShift()
        {
            if (!isActiveAndEnabled || !combat || !combat.IsParryCounterProtected) return;
            if (shifting) Restore();
            destinationSide = nextRight ? 1 : 0; nextRight = !nextRight;
            var targeting = combat.GetComponent<CombatTargeting>();
            counterTarget = targeting && targeting.Target ? targeting.Target.transform : null;
            counterForward = combat.transform.forward;
            elapsed = releaseElapsed = Weight = 0;
            shifting = true; releasing = false;
        }
        private void Update() => Tick(Time.deltaTime);
        private void Tick(float delta)
        {
            if (!shifting) return;
            if (delta <= 0) return;
            elapsed += delta;
            if (!releasing && (!combat || !combat.isActiveAndEnabled || combat.Health.IsDead ||
                (!combat.IsParryCounterProtected && elapsed >= blendIn + hold) || elapsed >= maximumDuration))
            { releasing = true; releaseWeight = Weight; releaseElapsed = 0; }
            if (releasing)
            {
                releaseElapsed += delta;
                Weight = releaseWeight * (1 - Mathf.SmoothStep(0, 1, releaseElapsed / Mathf.Max(.01f, blendOut)));
                if (releaseElapsed >= blendOut) { Restore(); return; }
            }
            else Weight = Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(.01f, blendIn));
            // Apply the cinematic only to the output CameraState below. The authored
            // follow rig stays untouched, so startup and the return cannot change its scale.
        }
        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !shifting || Weight <= 0 || !combat) return;
            Vector3 playerPosition = combat.transform.position;
            Vector3 forward = counterTarget ? counterTarget.position - playerPosition : counterForward;
            forward.y = 0;
            if (forward.sqrMagnitude < .001f) forward = counterForward;
            forward.Normalize();
            // Frame the duel from the side, using the attacker's direction rather than camera input.
            Vector3 focus = playerPosition + Vector3.up * framingHeight;
            if (counterTarget) focus += Vector3.ClampMagnitude(counterTarget.position - playerPosition, 2.5f) * .4f;
            var lens = state.Lens;
            if (lens.Orthographic)
            {
                // Keep the gameplay heading and projection during an isometric counter.
                lens.OrthographicSize *= Mathf.Lerp(1f, .85f, Weight);
                state.Lens = lens;
                return;
            }
            Vector3 direction = Quaternion.AngleAxis(destinationSide > .5f ? sideAngle : -sideAngle, Vector3.up) * -forward;
            Vector3 desired = focus + direction * cinematicDistance + Vector3.up * .35f;
            Vector3 offset = desired - focus;
            float clearDistance = offset.magnitude;
            // Ignore the combatants, but keep the cinematic camera in front of arena walls.
            foreach (var hit in Physics.SphereCastAll(focus, .18f, offset.normalized, clearDistance,
                follow ? follow.AvoidObstacles.CollisionFilter.value : Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<CombatHealth>()) continue;
                clearDistance = Mathf.Min(clearDistance, Mathf.Max(.1f, hit.distance - .05f));
            }
            desired = focus + offset.normalized * clearDistance;
            state.RawPosition = Vector3.Lerp(state.RawPosition, desired, Weight);
            Vector3 look = focus - state.RawPosition;
            if (look.sqrMagnitude > .001f)
                state.RawOrientation = Quaternion.Slerp(state.RawOrientation, Quaternion.LookRotation(look, Vector3.up), Weight);
        }
        private void Restore()
        {
            // The effect only modifies CameraState, so releasing it reveals the
            // current follow settings without overwriting changes from other triggers.
            shifting = releasing = false; Weight = 0;
            counterTarget = null;
        }
        private void OnDisable()
        {
            if (subscribedCombat) subscribedCombat.onCounterStarted.RemoveListener(BeginShift);
            subscribedCombat = null; Restore();
        }
    }
}
