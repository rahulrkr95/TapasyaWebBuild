using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tapasya.Combat
{
    [DefaultExecutionOrder(100)]
    public sealed class CombatTargeting : MonoBehaviour
    {
        public float range = 35, turnSpeed = 540;
        public CombatHealth Target { get; private set; }
        internal CombatHealth ActiveTarget => Valid(Target) ? Target : null;
        internal bool CanSwitchTarget => ActiveTarget && candidates.Count > 1;
        private ShastraCombatController combat;
        private PlayerInput input;
        private float scanAt;
        private readonly List<CombatHealth> candidates = new List<CombatHealth>();
        private void Awake() { combat = GetComponent<ShastraCombatController>(); input = GetComponent<PlayerInput>(); }
        private bool Valid(CombatHealth enemy) => enemy && enemy.isActiveAndEnabled && !enemy.IsDead && (enemy.transform.position - transform.position).sqrMagnitude <= range * range;
        internal CombatHealth FindDirectionalTarget(Vector3 origin, Vector3 facing, float distance, out Vector3 point,
            Transform ignored = null, CombatHealth excluded = null)
        {
            const float halfAngle = 30f;
            facing = Vector3.ProjectOnPlane(facing, Vector3.up);
            float bestAngle = halfAngle;
            float bestDistance = float.PositiveInfinity;
            CombatHealth best = null;
            point = origin + facing.normalized * distance;

            foreach (var enemy in EnemyAI.ActiveEnemies)
            {
                if (!enemy || !enemy.Health || enemy.Health == excluded || enemy.Health.IsDead || !enemy.Health.isActiveAndEnabled ||
                    !enemy.TryGetComponent<CharacterController>(out var body) || !body.enabled) continue;

                Vector3 center = body.bounds.center;
                Vector3 offset = center - origin;
                float squaredDistance = offset.sqrMagnitude;
                Vector3 planarOffset = Vector3.ProjectOnPlane(offset, Vector3.up);
                if (squaredDistance > distance * distance || planarOffset.sqrMagnitude < .0001f) continue;
                float angle = Vector3.Angle(facing, planarOffset);
                if (angle > halfAngle || (enemy.Health != Target &&
                    (angle > bestAngle || (angle == bestAngle && squaredDistance >= bestDistance)))) continue;

                bool blocked = false;
                foreach (var hit in Physics.RaycastAll(origin, offset.normalized, offset.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(enemy.transform) ||
                        (ignored && hit.transform.IsChildOf(ignored))) continue;
                    blocked = true;
                    break;
                }
                if (blocked) continue;

                point = center;
                if (enemy.Health == Target) return Target;
                best = enemy.Health;
                bestAngle = angle;
                bestDistance = squaredDistance;
            }
            return best;
        }
        private void Scan()
        {
            candidates.Clear();
            foreach (var enemy in EnemyAI.ActiveEnemies)
            {
                var health = enemy.GetComponent<CombatHealth>();
                if (Valid(health)) candidates.Add(health);
            }
            candidates.Sort((a,b) => (a.transform.position-transform.position).sqrMagnitude.CompareTo((b.transform.position-transform.position).sqrMagnitude));
            scanAt = Time.time + .25f;
        }
        public void SwitchTarget()
        {
            if (!combat || !combat.Health || combat.Health.IsDead || Time.timeScale <= 0) return;
            Scan();
            if (candidates.Count == 0) { SetTarget(null); return; }
            SetTarget(candidates[(candidates.IndexOf(Target) + 1) % candidates.Count]);
        }
        public bool FocusTarget(CombatHealth enemy)
        {
            if (!Valid(enemy)) return false;
            SetTarget(enemy); AlignImmediately(); return true;
        }
        private void SetTarget(CombatHealth enemy)
        {
            if (Target == enemy) return;
            if (Target) Target.Died -= OnTargetDied;
            Target = enemy;
            var movement = GetComponent<StarterAssets.ThirdPersonController>();
            if (movement) movement.FaceCombatTarget(Target ? Target.transform : null);
            if (Target) Target.Died += OnTargetDied;
        }
        private void OnTargetDied()
        {
            GetComponent<StarterAssets.ThirdPersonController>()?.EndCombatAirControl();
            SetTarget(null);
            if (!combat || !combat.Health || combat.Health.IsDead || !isActiveAndEnabled) return;
            Scan(); SetTarget(candidates.Find(Valid)); AlignImmediately();
        }
        public void AlignImmediately()
        {
            if (combat && (combat.IsDodging || combat.ActiveTapasya)) return;
            Acquire();
            if (!Valid(Target)) return;
            Vector3 direction = Target.transform.position - transform.position; direction.y = 0;
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
        }
        private void Acquire()
        {
            if (Time.time >= scanAt || !Valid(Target)) Scan();
            if (!Valid(Target)) SetTarget(candidates.Find(Valid));
        }
        private void LateUpdate()
        {
            if (combat && combat.ActiveTapasya) return;
            var movement = GetComponent<StarterAssets.ThirdPersonController>();
            if (combat && combat.Bow && combat.Bow.IsActive) { if (movement) { movement.StrafeMovement = true; movement.FaceCombatTarget(null); } return; }
            bool canTarget = combat && combat.Health && !combat.Health.IsDead &&
                Time.timeScale > 0 && (!input || input.inputIsActive);
            if (canTarget)
            {
                if ((Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame)) SwitchTarget();
                Acquire();
            }
            var target = ActiveTarget;
            if (combat && combat.IsBlocking && !target)
            {
                if ((!movement || !movement.FixedViewHeading.HasValue) && Camera.main)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0), turnSpeed * Time.deltaTime);
            }
            if (movement) movement.StrafeMovement = combat && combat.Health && !combat.Health.IsDead &&
                (target || combat.IsBlocking);
            if (!canTarget || !target || combat.IsDodging) return;
            Vector3 direction = target.transform.position - transform.position; direction.y = 0;
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }
        private void OnDisable() { SetTarget(null); var movement = GetComponent<StarterAssets.ThirdPersonController>(); if (movement) movement.StrafeMovement = false; }
    }
}
