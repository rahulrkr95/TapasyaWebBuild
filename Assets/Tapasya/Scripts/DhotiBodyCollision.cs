using UnityEngine;

namespace Tapasya
{
    // Resolves the animated garment surface against the hips, thighs and shins.
    [DefaultExecutionOrder(11000)]
    [ExecuteAlways]
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class DhotiBodyCollision : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("Original garment used for simulation when the renderer shows an editor fit preview.")]
        public Mesh sourceMesh;
        [Header("Dhoti Fit")]
        [Tooltip("Offset in the garment's local coordinates. Y moves the waistband up or down.")]
        public Vector3 fitPosition;
        [Tooltip("Width (X), length (Y), and depth (Z), anchored at the original waistband.")]
        public Vector3 fitScale = Vector3.one;
        [Tooltip("Pulls only the upper back of the dhoti toward the body, in local units.")]
        [Range(0f, .1f)] public float upperBackInset;
        [Tooltip("Scales only the front depth of the dhoti. 1 preserves the original front fit.")]
        [Range(1f, 2f)] public float frontDepthScale = 1f;
        public float thighRadius = .105f;
        public float shinRadius = .08f;
        public float clearance = .012f;
        public Vector2 hipRadii = new Vector2(.155f, .13f);
        [Tooltip("Maximum distance body collision may move the fitted cloth per vertex. Limits oversized collision volumes from changing the garment's fit.")]
        [Min(0f)] public float maximumBodyCorrection = .02f;
        [Header("Mobile Budget")]
        public bool useMobileBudget;
        [Range(1, 6)] public int collisionPasses = 3;
        [Range(15, 60)] public int collisionUpdatesPerSecond = 30;
        float nextCollisionTime;
        SkinnedMeshRenderer garment;
        Mesh original, instance, displayMesh;
        Vector3[] rest, output;
        BoneWeight[] weights;
        Matrix4x4[] skin;
        Matrix4x4[] bindposes;
        int[] vertexGroups;
        BoneWeight[] groupWeights;
        Matrix4x4[] groupMatrices, groupInverses;
        Transform hips;
        readonly Transform[] joints = new Transform[6];
        readonly Vector3[] centers = new Vector3[6];
        Matrix4x4 hipsFromMesh, meshFromHips;
        Vector3[] authoredVertices;
        Vector3 appliedPosition, appliedScale;
        float appliedBackInset;
        float appliedFrontScale;
        Vector3 fitPivot;
        public int CorrectedVertices { get; private set; }
        public float MaximumCorrection { get; private set; }

        void OnEnable()
        {
            garment = GetComponent<SkinnedMeshRenderer>();
            if (!sourceMesh && garment.sharedMesh) sourceMesh = garment.sharedMesh;
            if (!animator) animator = GetComponentInParent<Animator>();
            if (!animator) animator = transform.root.GetComponentInChildren<Animator>();
            var source = sourceMesh ? sourceMesh : garment.sharedMesh;
            if (!animator || !source || !source.isReadable) return;
            displayMesh = garment.sharedMesh;
            original = source;
            instance = Instantiate(original);
            instance.hideFlags = HideFlags.HideAndDontSave;
            instance.name = original.name + " (Body Collision)";
            instance.MarkDynamic();
            authoredVertices = original.vertices;
            rest = (Vector3[])authoredVertices.Clone();
            fitPivot = new Vector3(original.bounds.center.x, original.bounds.max.y, original.bounds.center.z);
            ApplyFit();
            output = (Vector3[])rest.Clone();
            weights = original.boneWeights;
            var groups = new System.Collections.Generic.Dictionary<BoneWeight, int>();
            var unique = new System.Collections.Generic.List<BoneWeight>();
            vertexGroups = new int[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                if (!groups.TryGetValue(weights[i], out int group))
                {
                    group = unique.Count;
                    groups.Add(weights[i], group);
                    unique.Add(weights[i]);
                }
                vertexGroups[i] = group;
            }
            groupWeights = unique.ToArray();
            groupMatrices = new Matrix4x4[groupWeights.Length];
            groupInverses = new Matrix4x4[groupWeights.Length];
            bindposes = original.bindposes;
            skin = new Matrix4x4[garment.bones.Length];
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            joints[0] = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            joints[1] = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            joints[2] = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            joints[3] = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            joints[4] = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            joints[5] = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            garment.sharedMesh = instance;
        }

        void OnValidate()
        {
            fitScale = new Vector3(Mathf.Max(.01f, fitScale.x), Mathf.Max(.01f, fitScale.y), Mathf.Max(.01f, fitScale.z));
            // Store the persistent source so scene saves never depend on a preview mesh.
            if (!sourceMesh)
            {
                var renderer = GetComponent<SkinnedMeshRenderer>();
                if (renderer && renderer.sharedMesh && renderer.sharedMesh.hideFlags == HideFlags.None)
                    sourceMesh = renderer.sharedMesh;
            }
        }

        void ApplyFit()
        {
            for (int i = 0; i < rest.Length; i++)
            {
                rest[i] = fitPivot + Vector3.Scale(authoredVertices[i] - fitPivot, fitScale) + fitPosition;
                float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fitPivot.z, original.bounds.min.z, authoredVertices[i].z));
                float upper = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fitPivot.y - .3f, fitPivot.y - .06f, authoredVertices[i].y));
                rest[i].z += upperBackInset * back * upper;
                if (authoredVertices[i].z > fitPivot.z)
                    rest[i].z += (authoredVertices[i].z - fitPivot.z) * fitScale.z * (frontDepthScale - 1f);
            }
            instance.vertices = rest;
            instance.RecalculateNormals();
            instance.RecalculateTangents();
            instance.RecalculateBounds();
            garment.localBounds = new Bounds(instance.bounds.center, instance.bounds.size + Vector3.one * .6f);
            appliedPosition = fitPosition;
            appliedScale = fitScale;
            appliedBackInset = upperBackInset;
            appliedFrontScale = frontDepthScale;
        }

        void OnDisable()
        {
            if (garment && instance) garment.sharedMesh = original;
            if (instance)
            {
                if (Application.isPlaying) Destroy(instance);
                else DestroyImmediate(instance);
            }
            instance = null;
        }

        void UpdatePose()
        {
            Matrix4x4 fromWorld = transform.worldToLocalMatrix;
            for (int i = 0; i < skin.Length; i++)
                skin[i] = fromWorld * garment.bones[i].localToWorldMatrix * bindposes[i];
            for (int i = 0; i < joints.Length; i++) centers[i] = fromWorld.MultiplyPoint3x4(joints[i].position);
            hipsFromMesh = hips.worldToLocalMatrix * transform.localToWorldMatrix;
            meshFromHips = hipsFromMesh.inverse;
        }

        Matrix4x4 SkinMatrix(BoneWeight w)
        {
            int requested = garment.quality == SkinQuality.Auto ? 4 : (int)garment.quality;
            int influences = Mathf.Min(requested, (int)QualitySettings.skinWeights);
            float b = influences >= 2 ? w.weight1 : 0;
            float c = influences >= 3 ? w.weight2 : 0;
            float d = influences >= 4 ? w.weight3 : 0;
            float sum = Mathf.Max(.000001f, w.weight0 + b + c + d);
            Matrix4x4 result = new Matrix4x4();
            for (int j = 0; j < 16; j++)
                result[j] = (skin[w.boneIndex0][j] * w.weight0 + skin[w.boneIndex1][j] * b
                    + skin[w.boneIndex2][j] * c + skin[w.boneIndex3][j] * d) / sum;
            return result;
        }

        void LateUpdate()
        {
            if (!instance) return;
            if (appliedPosition != fitPosition || appliedScale != fitScale || appliedBackInset != upperBackInset || appliedFrontScale != frontDepthScale) ApplyFit();
            if (!Application.IsPlaying(gameObject)) return;
            if (useMobileBudget)
            {
                if (!garment.isVisible || Time.time < nextCollisionTime) return;
                nextCollisionTime = Time.time + 1f / Mathf.Max(1, collisionUpdatesPerSecond);
            }
            ResolveVertices();
        }

        // Also used by the deterministic pose review without visibility or time gates.
        public void ResolveVertices()
        {
            if (!instance) return;
            UpdatePose();
            for (int i = 0; i < groupWeights.Length; i++)
            {
                groupMatrices[i] = SkinMatrix(groupWeights[i]);
                groupInverses[i] = groupMatrices[i].inverse;
            }
            CorrectedVertices = 0;
            MaximumCorrection = 0;
            for (int i = 0; i < rest.Length; i++)
            {
                int group = vertexGroups[i];
                Matrix4x4 matrix = groupMatrices[group];
                Vector3 posed = matrix.MultiplyPoint3x4(rest[i]);
                Vector3 point = posed;
                // Iterate contacts because the two thigh volumes overlap near the hips.
                for (int pass = 0; pass < (useMobileBudget ? Mathf.Clamp(collisionPasses, 1, 6) : 6); pass++)
                {
                    Vector3 before = point;
                    ResolveHip(ref point);
                    ProjectCapsule(ref point, centers[0], centers[1], thighRadius + clearance);
                    ProjectCapsule(ref point, centers[1], centers[2], shinRadius + clearance);
                    ProjectCapsule(ref point, centers[3], centers[4], thighRadius + clearance);
                    ProjectCapsule(ref point, centers[4], centers[5], shinRadius + clearance);
                    if ((point - before).sqrMagnitude < .000000001f) break;
                }
                // The escape search can examine hundreds of contacts and its distant
                // result is clamped away anyway. Mobile uses bounded local projections.
                if (!useMobileBudget && InsideLegs(point)) point = EscapeOverlappingLegs(point);
                point = posed + Vector3.ClampMagnitude(point - posed, Mathf.Max(0f, maximumBodyCorrection));
                float correction = (point - posed).magnitude;
                if (correction > .00001f)
                {
                    output[i] = groupInverses[group].MultiplyPoint3x4(point);
                    CorrectedVertices++;
                    MaximumCorrection = Mathf.Max(MaximumCorrection, correction);
                }
                else output[i] = rest[i];
            }
            instance.vertices = output;
            instance.RecalculateBounds();
        }

        void ResolveHip(ref Vector3 point)
        {
            Vector3 local = hipsFromMesh.MultiplyPoint3x4(point);
            if (local.y < -.17f || local.y > .055f) return;
            float xRadius = hipRadii.x + clearance, zRadius = hipRadii.y + clearance;
            float distance = new Vector2(local.x / xRadius, local.z / zRadius).magnitude;
            if (distance >= 1) return;
            if (distance < .00001f) local.z = zRadius;
            else { local.x /= distance; local.z /= distance; }
            // Keep the authored low waistband height; hips only push the cloth outward.
            point = meshFromHips.MultiplyPoint3x4(local);
        }

        static void ProjectCapsule(ref Vector3 point, Vector3 a, Vector3 b, float radius)
        {
            Vector3 axis = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, axis) / Mathf.Max(axis.sqrMagnitude, .000001f));
            Vector3 center = a + axis * t;
            Vector3 delta = point - center;
            if (delta.sqrMagnitude >= radius * radius) return;
            point = center + (delta.sqrMagnitude > .00000001f ? delta.normalized : Vector3.forward) * radius;
        }

        bool InsideLegs(Vector3 point)
        {
            for (int j = 0; j < 6; j++)
            {
                if (j == 2 || j == 5) continue;
                Vector3 axis = centers[j + 1] - centers[j];
                float t = Mathf.Clamp01(Vector3.Dot(point - centers[j], axis) / Mathf.Max(axis.sqrMagnitude, .000001f));
                float radius = (j == 0 || j == 3 ? thighRadius : shinRadius) + clearance;
                if ((point - centers[j] - axis * t).sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        Vector3 EscapeOverlappingLegs(Vector3 point)
        {
            // Alternating projections can oscillate where both thigh capsules overlap.
            // Find the closest clear horizontal exit instead of leaving cloth trapped there.
            int steps = useMobileBudget ? Mathf.Min(100, Mathf.CeilToInt(maximumBodyCorrection / .004f)) : 100;
            for (int step = 1; step <= steps; step++)
            {
                float distance = step * .004f;
                Vector3 candidate = point + Vector3.forward * distance;
                if (!InsideLegs(candidate)) return candidate;
                candidate = point + Vector3.back * distance;
                if (!InsideLegs(candidate)) return candidate;
                candidate = point + Vector3.right * distance;
                if (!InsideLegs(candidate)) return candidate;
                candidate = point + Vector3.left * distance;
                if (!InsideLegs(candidate)) return candidate;
            }
            return point;
        }

        public int CountLegPenetrations()
        {
            if (!instance) return -1;
            UpdatePose();
            var baked = new Mesh();
            garment.BakeMesh(baked);
            int count = 0;
            foreach (Vector3 p in baked.vertices)
            {
                bool inside = false;
                for (int j = 0; j < 6; j++)
                {
                    if (j == 2 || j == 5) continue;
                    Vector3 axis = centers[j + 1] - centers[j];
                    float t = Mathf.Clamp01(Vector3.Dot(p - centers[j], axis) / Mathf.Max(axis.sqrMagnitude, .000001f));
                    float radius = (j == 0 || j == 3 ? thighRadius : shinRadius) + clearance - .0005f;
                    inside |= (p - centers[j] - axis * t).sqrMagnitude < radius * radius;
                }
                if (inside) count++;
            }
            Destroy(baked);
            return count;
        }
    }
}
