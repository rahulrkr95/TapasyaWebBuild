using UnityEngine;

namespace Tapasya.Combat
{
    // Local steering for scenes without a baked NavMesh. CharacterController remains
    // the sole movement authority, including gravity, knockback and collisions.
    public sealed class EnemyObstacleSteering
    {
        private readonly RaycastHit[] hits = new RaycastHit[64];
        private int detourSide;

        public void Reset() => detourSide = 0;

        public Vector3 GetDirection(CharacterController motor, Transform target, Vector3 desired,
            float lookAhead, int layers)
        {
            if (!motor || !motor.enabled || desired.sqrMagnitude < .001f) return Vector3.zero;
            desired.y = 0;
            desired.Normalize();
            if (Clear(motor, target, desired, lookAhead, layers))
            {
                detourSide = 0;
                return desired;
            }

            // Keep the chosen side until the direct route opens. Reconsidering left
            // versus right every frame makes enemies oscillate in front of a wall.
            if (detourSide != 0)
            {
                Vector3 detour = FindDetour(motor, target, desired, lookAhead, layers, detourSide);
                if (detour != Vector3.zero) return detour;
                detour = FindDetour(motor, target, desired, lookAhead, layers, -detourSide);
                if (detour != Vector3.zero) { detourSide = -detourSide; return detour; }
                return Vector3.zero;
            }

            for (int angle = 30; angle <= 150; angle += 30)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 candidate = Quaternion.AngleAxis(angle * side, Vector3.up) * desired;
                    if (!Clear(motor, target, candidate, lookAhead, layers)) continue;
                    detourSide = side;
                    return candidate;
                }
            }
            return Vector3.zero;
        }

        private Vector3 FindDetour(CharacterController motor, Transform target, Vector3 desired,
            float lookAhead, int layers, int side)
        {
            for (int angle = 30; angle <= 150; angle += 30)
            {
                Vector3 candidate = Quaternion.AngleAxis(angle * side, Vector3.up) * desired;
                if (Clear(motor, target, candidate, lookAhead, layers)) return candidate;
            }
            return Vector3.zero;
        }

        private bool Clear(CharacterController motor, Transform target, Vector3 direction, float distance, int layers)
        {
            Vector3 scale = motor.transform.lossyScale;
            float radius = motor.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float height = Mathf.Max(radius * 2, motor.height * Mathf.Abs(scale.y));
            Vector3 center = motor.transform.TransformPoint(motor.center);
            float feet = center.y - height * .5f;
            // Lift the bottom above the controller's traversable step height so
            // walkable ground and small steps do not look like walls.
            Vector3 bottom = new Vector3(center.x, feet + radius + motor.stepOffset * Mathf.Abs(scale.y) + .03f, center.z);
            Vector3 top = new Vector3(center.x, Mathf.Max(bottom.y, center.y + height * .5f - radius), center.z);
            int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, direction, hits,
                distance + .05f, layers, QueryTriggerInteraction.Ignore);
            // A full buffer may hide a blocking collider. Stop rather than assume clear.
            if (count == hits.Length) return false;
            float walkableNormal = Mathf.Cos(motor.slopeLimit * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                Collider collider = hits[i].collider;
                if (!collider || collider.transform.IsChildOf(motor.transform)) continue;
                if (target && collider.transform.IsChildOf(target)) continue;
                if (collider is CharacterController) return false;
                if (hits[i].normal.y > .01f && hits[i].normal.y >= walkableNormal) continue;
                return false;
            }
            return true;
        }
    }
}
