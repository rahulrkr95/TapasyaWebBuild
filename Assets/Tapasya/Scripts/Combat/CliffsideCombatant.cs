using UnityEngine;
using UnityEngine.AI;

namespace Tapasya.Combat
{
    // Scene-specific routing never owns motion: attack knockback still goes through EnemyAI.
    [RequireComponent(typeof(EnemyAI), typeof(CharacterController))]
    public sealed class CliffsideCombatant : MonoBehaviour
    {
        public float lethalDrop = 8;
        EnemyAI enemy;
        CharacterController motor;
        NavMeshPath path;
        RaycastHit[] groundHits;
        float nextPath, departureHeight, highestAirborne, airborneTime;
        float originalDetectionRange, originalLoseRange;
        bool falling;
        bool hasPath;
        public bool FellFromCliff { get; private set; }

        void Awake()
        {
            enemy = GetComponent<EnemyAI>(); motor = GetComponent<CharacterController>();
            path = new NavMeshPath();
            groundHits = new RaycastHit[24];
        }
        void OnEnable()
        {
            if (!enemy) enemy = GetComponent<EnemyAI>();
            if (!motor) motor = GetComponent<CharacterController>();
            if (groundHits == null) groundHits = new RaycastHit[24];
            enemy.cliffside = this;
            originalDetectionRange = enemy.detectionRange;
            originalLoseRange = enemy.loseRange;
            enemy.detectionRange = Mathf.Max(70, originalDetectionRange);
            enemy.loseRange = Mathf.Max(100, originalLoseRange);
            falling = FellFromCliff = false;
            airborneTime = nextPath = 0;
            hasPath = false;
            departureHeight = highestAirborne = transform.position.y;
            if (path == null) path = new NavMeshPath();
            path.ClearCorners();
        }
        void OnDisable()
        {
            if (!enemy || enemy.cliffside != this) return;
            enemy.cliffside = null;
            enemy.detectionRange = originalDetectionRange;
            enemy.loseRange = originalLoseRange;
        }
        void LateUpdate()
        {
            if (!enemy || !enemy.enabled || enemy.Health.IsDead || !motor.enabled) return;
            if (motor.isGrounded)
            {
                if (falling && highestAirborne - transform.position.y >= lethalDrop) Defeat();
                falling = false; airborneTime = 0;
                departureHeight = highestAirborne = transform.position.y;
                return;
            }
            if (!falling) { falling = true; highestAirborne = departureHeight; }
            airborneTime += Time.deltaTime;
            highestAirborne = Mathf.Max(highestAirborne, transform.position.y);
            if (airborneTime > .15f && highestAirborne - transform.position.y >= lethalDrop) Defeat();
        }
        void Defeat()
        {
            FellFromCliff = true;
            enemy.Health.ApplyDamage(enemy.Health.maximum);
        }
        public Vector3 ChaseDirection(Vector3 target)
        {
            if (falling && airborneTime > .15f) return Vector3.zero;
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + .4f;
                path.ClearCorners();
                hasPath = false;
                if (NavMesh.SamplePosition(transform.position, out var start, 1.5f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(target, out var end, 2.5f, NavMesh.AllAreas))
                    hasPath = NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);
            }
            if (!hasPath || path.status != NavMeshPathStatus.PathComplete) return Vector3.zero;
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                var delta = corners[i] - transform.position; delta.y = 0;
                if (delta.sqrMagnitude > .45f * .45f) return delta.normalized;
            }
            var direct = target - transform.position; direct.y = 0;
            return direct.normalized;
        }
        public Vector3 KeepWalkingOnLedge(Vector3 desired)
        {
            if (desired.sqrMagnitude < .001f) return Vector3.zero;
            // Test physical support rather than casting past a NavMesh corner. A path can
            // legitimately turn at that corner; the old longer ray stopped before the turn.
            var origin = transform.position + desired * .9f;
            origin.y = motor.bounds.min.y + .65f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, 1.8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == groundHits.Length) return Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(transform) ||
                    hit.collider.GetComponentInParent<CharacterController>()) continue;
                if (hit.normal.y >= .7f) return desired;
            }
            return Vector3.zero;
        }
    }
}
