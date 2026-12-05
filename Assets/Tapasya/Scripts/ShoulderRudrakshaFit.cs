using UnityEngine;

namespace Tapasya
{
    [DefaultExecutionOrder(12000)]
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class ShoulderRudrakshaFit : MonoBehaviour
    {
        private SkinnedMeshRenderer skin;
        private Mesh original, fitted;
        private Vector3[] rest, vertices;
        private Vector3 ringCenter;
        private Transform upperArm, lowerArm;
        private Matrix4x4 bind;
        public int CorrectedBeads { get; private set; }

        private void OnEnable()
        {
            skin = GetComponent<SkinnedMeshRenderer>();
            var animator = GetComponentInParent<Animator>();
            if (!animator || !animator.isHuman || !skin.sharedMesh || skin.bones.Length != 1) return;
            bool left = name.Contains("Left");
            upperArm = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            lowerArm = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            if (!upperArm || !lowerArm) return;
            original = skin.sharedMesh;
            rest = original.vertices; vertices = new Vector3[rest.Length];
            if (rest.Length % 77 != 0) return;
            ringCenter = Vector3.zero;
            for (int start = 0; start < rest.Length; start += 77)
                ringCenter += (rest[start] + rest[start + 66]) * .5f;
            ringCenter /= rest.Length / 77;
            bind = original.bindposes[0];
            fitted = Instantiate(original); fitted.name = original.name + " (Body clearance)";
            fitted.MarkDynamic(); skin.sharedMesh = fitted;
        }

        private void LateUpdate()
        {
            if (!fitted) return;
            Matrix4x4 toWorld = skin.bones[0].localToWorldMatrix * bind;
            Matrix4x4 fromWorld = toWorld.inverse;
            Vector3 axis = lowerArm.position - upperArm.position;
            float lengthSquared = axis.sqrMagnitude;
            float scale = Mathf.Max(Mathf.Abs(upperArm.lossyScale.x), Mathf.Abs(upperArm.lossyScale.y), Mathf.Abs(upperArm.lossyScale.z));
            // Fit a circular band perpendicular to the arm, below the deltoid.
            Vector3 bandCenter = upperArm.position + axis * .65f;
            Vector3 placement = bandCenter - toWorld.MultiplyPoint3x4(ringCenter);
            Vector3 armDirection = axis.normalized;
            CorrectedBeads = 0;
            for (int start = 0; start < rest.Length; start += 77)
            {
                Vector3 localCenter = (rest[start] + rest[start + 66]) * .5f;
                Vector3 restCenter = toWorld.MultiplyPoint3x4(localCenter);
                Vector3 center = restCenter + placement;
                float beadRadius = Vector3.Distance(toWorld.MultiplyPoint3x4(rest[start]), restCenter);
                float row = Mathf.Clamp(Vector3.Dot(center - bandCenter, armDirection), -.016f * scale, .016f * scale);
                center = bandCenter + armDirection * row + Vector3.ProjectOnPlane(center - bandCenter, armDirection);
                float t = lengthSquared > .00001f ? Mathf.Clamp01(Vector3.Dot(center - upperArm.position, axis) / lengthSquared) : 0;
                Vector3 closest = upperArm.position + axis * t;
                Vector3 delta = center - closest;
                float distance = delta.magnitude;
                float clearance = Mathf.Lerp(.09f, .06f, t) * scale + beadRadius + .003f;
                Vector3 direction = distance > .00001f ? delta / distance : upperArm.forward;
                Vector3 correction = fromWorld.MultiplyVector(closest + direction * clearance - restCenter);
                CorrectedBeads++;
                for (int j = 0; j < 77; j++) vertices[start + j] = rest[start + j] + correction;
            }
            fitted.vertices = vertices;
            fitted.RecalculateBounds();
        }

        private void OnDisable()
        {
            if (skin && original) skin.sharedMesh = original;
            if (fitted) Destroy(fitted);
            fitted = null;
        }
    }
}
