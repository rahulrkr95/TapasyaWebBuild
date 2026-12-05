using UnityEngine;

namespace Tapasya
{
    // Three GPU-skinned fold bones; no per-vertex simulation or frame allocations.
    [DefaultExecutionOrder(10500)]
    public sealed class DhotiMobileSway : MonoBehaviour
    {
        public SkinnedMeshRenderer garment;
        public Transform motionRoot;
        public Transform[] folds;
        [Range(0f, 10f)] public float maximumAngle = 4f;
        [Range(1f, 20f)] public float response = 9f;
        Quaternion[] restRotations;
        Vector3 previousPosition, previousVelocity;
        Vector2 angle;
        bool wasVisible;

        void OnEnable()
        {
            if (!motionRoot || folds == null) return;
            restRotations = new Quaternion[folds.Length];
            for (int i = 0; i < folds.Length; i++)
                if (folds[i]) restRotations[i] = folds[i].localRotation;
            previousPosition = motionRoot.position;
            previousVelocity = Vector3.zero;
            angle = Vector2.zero;
            wasVisible = false;
        }

        void LateUpdate()
        {
            UpdateMotion(Time.deltaTime, garment && garment.isVisible);
        }

        void UpdateMotion(float dt, bool visible)
        {
            if (!motionRoot || restRotations == null) return;
            if (dt <= 0f) return;
            Vector3 delta = motionRoot.position - previousPosition;
            previousPosition = motionRoot.position;
            if (!visible || !wasVisible || dt > .1f || delta.sqrMagnitude > 1f)
            {
                previousVelocity = Vector3.zero;
                angle = Vector2.zero;
                Restore();
                wasVisible = visible;
                return;
            }
            Vector3 velocity = delta / dt;
            Vector3 acceleration = motionRoot.InverseTransformDirection((velocity - previousVelocity) / dt);
            previousVelocity = velocity;
            Vector3 localVelocity = motionRoot.InverseTransformDirection(velocity);
            Vector2 target = new Vector2(-localVelocity.z * .7f - acceleration.z * .035f,
                localVelocity.x * .7f + acceleration.x * .035f);
            float speed = new Vector2(localVelocity.x, localVelocity.z).magnitude;
            target.x += Mathf.Sin(Time.time * 8f) * Mathf.Min(speed, 2f) * .45f;
            target = Vector2.ClampMagnitude(target, maximumAngle);
            angle = Vector2.Lerp(angle, target, 1f - Mathf.Exp(-response * dt));
            for (int i = 0; i < folds.Length; i++)
                if (folds[i]) folds[i].localRotation = restRotations[i] *
                    Quaternion.Euler(angle.x * (i == 0 ? .7f : 1f), 0f, angle.y);
        }

        void Restore()
        {
            for (int i = 0; i < folds.Length; i++)
                if (folds[i]) folds[i].localRotation = restRotations[i];
        }

        void OnDisable()
        {
            if (restRotations != null) Restore();
        }
    }
}
