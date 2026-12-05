using System.Collections.Generic;
using UnityEngine;

namespace Tapasya
{
    [DefaultExecutionOrder(10000)]
    public sealed class SageHairPhysics : MonoBehaviour
    {
        public Transform[] bones;
        public Vector3[] restPositions;
        public Transform head, chest;
        [Range(0, 1)] public float damping = .45f;
        public float stiffness = 550f;
        public float maxDisplacement = .012f;
        public Vector3 headCenter = new Vector3(0, .0354f, .0125f);
        public Vector3 headRadii = new Vector3(.095f, .13f, .115f);
        public float surfaceClearance = .006f;
        public bool preserveAnchoredVertices;
        [System.Serializable]
        public struct BodyCapsule
        {
            public string name;
            public Transform bone;
            public Vector3 start, end;
            public float radius;
        }
        public BodyCapsule[] bodyColliders;
        public bool fixAttachment = true;
        Vector3 attachmentPosition, attachmentScale;
        Quaternion attachmentRotation;
        struct WorldCapsule { public Vector3 start, axis; public float axisLengthSquared, radius; }
        WorldCapsule[] worldColliders;
        Matrix4x4 headToWorld, worldToHead;
        bool hasHead;
        Vector3 paddedHeadRadii;

        Vector3[] positions, previous, originalVertices, correctedVertices, offsets;
        BoneWeight[] weights;
        int[] collisionVertices;
        SkinnedMeshRenderer hairRenderer;
        Mesh sourceMesh, simulationMesh;
        Vector3 lastAnchor;
        float accumulator;
        public float MaximumMotion { get; private set; }
        public int CorrectedVertexCount { get; private set; }
        public float MinimumHeadDistance { get; private set; }

        void OnEnable()
        {
            attachmentPosition = transform.localPosition;
            attachmentRotation = transform.localRotation;
            attachmentScale = transform.localScale;
            UpdateCollisionShapes();
            ResetSimulation();
            hairRenderer = GetComponent<SkinnedMeshRenderer>();
            if (!hairRenderer || !hairRenderer.sharedMesh || !head) return;
            sourceMesh = hairRenderer.sharedMesh;
            if (!sourceMesh.isReadable)
            {
                Debug.LogError("Hair surface collision requires a readable hair mesh.", this);
                return;
            }
            simulationMesh = Instantiate(sourceMesh);
            simulationMesh.name = sourceMesh.name + " (Physics Instance)";
            simulationMesh.MarkDynamic();
            hairRenderer.sharedMesh = simulationMesh;
            originalVertices = sourceMesh.vertices;
            correctedVertices = (Vector3[])originalVertices.Clone();
            weights = sourceMesh.boneWeights;
            offsets = new Vector3[hairRenderer.bones.Length];
            var candidates = new List<int>();
            for (int i = 0; i < originalVertices.Length; i++)
            {
                // Keep a manually fitted scalp and bun unchanged; only resolve loose locks.
                if (preserveAnchoredVertices && weights[i].boneIndex0 == 0 && weights[i].weight0 >= .999f)
                    continue;
                // Every loose vertex can reach the torso during animation.
                candidates.Add(i);
            }
            collisionVertices = candidates.ToArray();
        }

        void OnDisable()
        {
            if (hairRenderer && simulationMesh) hairRenderer.sharedMesh = sourceMesh;
            if (simulationMesh)
            {
                if (Application.isPlaying) Destroy(simulationMesh);
                else DestroyImmediate(simulationMesh);
            }
            simulationMesh = null;
        }

        public void ResetSimulation()
        {
            if (bones == null || restPositions == null || bones.Length != restPositions.Length) return;
            positions = new Vector3[bones.Length];
            previous = new Vector3[bones.Length];
            UpdateCollisionShapes();
            for (int i = 0; i < bones.Length; i++)
                positions[i] = previous[i] = ResolveSurface(transform.TransformPoint(restPositions[i]));
            lastAnchor = transform.position;
            accumulator = 0;
            MaximumMotion = 0;
        }

        void LateUpdate()
        {
            if (fixAttachment)
            {
                transform.localPosition = attachmentPosition;
                transform.localRotation = attachmentRotation;
                transform.localScale = attachmentScale;
            }
            if (positions == null || positions.Length != bones.Length) ResetSimulation();
            if (positions == null) return;
            UpdateCollisionShapes();
            if ((transform.position - lastAnchor).sqrMagnitude > 1f) ResetSimulation();
            lastAnchor = transform.position;
            accumulator += Mathf.Min(Time.deltaTime, .05f);
            const float dt = 1f / 90f;
            int steps = 0;
            while (accumulator >= dt && steps++ < 5)
            {
                for (int i = 0; i < bones.Length; i++)
                {
                    // Spring toward a collision-safe rest point. Pulling toward a
                    // rest point inside the body makes contacts fight the spring.
                    Vector3 target = ResolveSurface(transform.TransformPoint(restPositions[i]));
                    Vector3 p = positions[i];
                    Vector3 next = p + (p - previous[i]) * (1 - damping)
                        + (target - p) * stiffness * dt * dt + Vector3.down * .45f * dt * dt;
                    next = target + Vector3.ClampMagnitude(next - target, maxDisplacement);
                    Vector3 unprojected = next;
                    next = ResolveSurface(next);
                    // Remove collision velocity so contact cannot repeatedly kick locks inward.
                    previous[i] = p + (next - unprojected);
                    positions[i] = next;
                    MaximumMotion = Mathf.Max(MaximumMotion, (next - target).magnitude);
                }
                accumulator -= dt;
            }
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].position = positions[i];
                bones[i].rotation = transform.rotation;
            }
            CorrectSurface();
        }

        void UpdateCollisionShapes()
        {
            hasHead = head != null;
            if (hasHead)
            {
                headToWorld = head.localToWorldMatrix;
                worldToHead = head.worldToLocalMatrix;
                paddedHeadRadii = headRadii + Vector3.one * surfaceClearance;
            }
            int count = bodyColliders == null ? 0 : bodyColliders.Length;
            if (worldColliders == null || worldColliders.Length != count) worldColliders = new WorldCapsule[count];
            for (int i = 0; i < count; i++)
            {
                var capsule = bodyColliders[i];
                if (!capsule.bone) { worldColliders[i] = default; continue; }
                Vector3 a = capsule.bone.TransformPoint(capsule.start);
                Vector3 axis = capsule.bone.TransformPoint(capsule.end) - a;
                Vector3 scale = capsule.bone.lossyScale;
                float radiusScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                worldColliders[i] = new WorldCapsule { start = a, axis = axis, axisLengthSquared = axis.sqrMagnitude,
                    radius = (capsule.radius + surfaceClearance) * radiusScale };
            }
        }

        Vector3 ResolveSurface(Vector3 world)
        {
            // Revisit overlapping volumes so the last contact cannot push hair
            // back through an earlier shoulder, neck, or torso surface.
            for (int pass = 0; pass < 8; pass++)
            {
                Vector3 before = world;
                if (worldColliders != null)
                    foreach (var capsule in worldColliders)
                    {
                        if (capsule.radius <= 0) continue;
                        float t = capsule.axisLengthSquared > .000001f
                            ? Mathf.Clamp01(Vector3.Dot(world - capsule.start, capsule.axis) / capsule.axisLengthSquared) : 0;
                        ProjectSphere(ref world, capsule.start + capsule.axis * t, capsule.radius);
                    }
                if (hasHead) world = headToWorld.MultiplyPoint3x4(ResolveHeadPoint(worldToHead.MultiplyPoint3x4(world)));
                if ((world - before).sqrMagnitude < 1e-12f) break;
            }
            return world;
        }

        Vector3 ResolveHeadPoint(Vector3 point)
        {
            // The neck capsule reaches below the head; resolve the head last at their junction.
            Vector3 neckCenter = new Vector3(0, Mathf.Clamp(point.y, -.17f, -.045f), 0);
            ProjectSphere(ref point, neckCenter, .065f + surfaceClearance);
            Vector3 d = point - headCenter;
            Vector3 normalized = new Vector3(d.x / paddedHeadRadii.x, d.y / paddedHeadRadii.y, d.z / paddedHeadRadii.z);
            float distanceSquared = normalized.sqrMagnitude;
            if (distanceSquared < 1f)
            {
                float length = Mathf.Sqrt(distanceSquared);
                if (length < .00001f) point = headCenter + Vector3.back * paddedHeadRadii.z;
                else point = headCenter + d / length;
            }
            return point;
        }

        void CorrectSurface()
        {
            if (!simulationMesh || collisionVertices == null || !hasHead) return;
            Matrix4x4 hairToWorld = transform.localToWorldMatrix;
            Matrix4x4 worldToHair = transform.worldToLocalMatrix;
            offsets[0] = Vector3.zero;
            for (int i = 0; i < bones.Length; i++)
                offsets[i + 1] = worldToHair.MultiplyPoint3x4(positions[i]) - restPositions[i];
            CorrectedVertexCount = 0;
            float minimumHeadDistanceSquared = float.PositiveInfinity;
            foreach (int i in collisionVertices)
            {
                BoneWeight w = weights[i];
                // These controls have translation-only skin matrices in hair space.
                Vector3 offset = offsets[w.boneIndex0] * w.weight0 + offsets[w.boneIndex1] * w.weight1
                    + offsets[w.boneIndex2] * w.weight2 + offsets[w.boneIndex3] * w.weight3;
                Vector3 posed = originalVertices[i] + offset;
                Vector3 resolvedWorld = ResolveSurface(hairToWorld.MultiplyPoint3x4(posed));
                Vector3 resolvedHead = worldToHead.MultiplyPoint3x4(resolvedWorld);
                Vector3 resolved = worldToHair.MultiplyPoint3x4(resolvedWorld);
                correctedVertices[i] = originalVertices[i] + resolved - posed;
                if ((resolved - posed).sqrMagnitude > .00000001f) CorrectedVertexCount++;
                Vector3 local = resolvedHead - headCenter;
                Vector3 normalized = new Vector3(local.x / paddedHeadRadii.x,
                    local.y / paddedHeadRadii.y, local.z / paddedHeadRadii.z);
                minimumHeadDistanceSquared = Mathf.Min(minimumHeadDistanceSquared, normalized.sqrMagnitude);
            }
            MinimumHeadDistance = Mathf.Sqrt(minimumHeadDistanceSquared);
            simulationMesh.vertices = correctedVertices;
        }

        static void ProjectSphere(ref Vector3 point, Vector3 center, float radius)
        {
            Vector3 d = point - center;
            float distanceSquared = d.sqrMagnitude;
            if (distanceSquared >= radius * radius) return;
            point = center + (distanceSquared > .000001f ? d / Mathf.Sqrt(distanceSquared) : Vector3.back) * radius;
        }
    }
}
