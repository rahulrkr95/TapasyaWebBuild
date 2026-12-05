using System.Collections.Generic;
using UnityEngine;

namespace Tapasya
{
    // A closed position-based bead chain. The bracelets retain their original skinning.
    [DefaultExecutionOrder(11000)]
    public sealed class SageMalaPhysics : MonoBehaviour
    {
        public Transform chest;
        public Transform characterRoot;
        public int beadCount = 46;
        public float beadRadius = .012f;
        public float maximumTravel = .055f;
        public float damping = .12f;
        public Vector3[] clearanceNormals;
        public MalaBodySurface bodySurface;
        public int[] surfaceTriangles;
        public Vector3[] surfaceBarycentrics;
        public float surfaceClearance = .024f;
        Mesh original, instance;
        SkinnedMeshRenderer skin;
        Transform[] originalBones, beadBones;
        Vector3[] positions, previous, rest;
        Vector3[] targets, surfaceNormals;
        float[] lengths;
        Vector3 lastChest;
        Matrix4x4 rootToChest;
        float accumulator;
        public float MaximumMotion { get; private set; }
        public int CollisionCorrections { get; private set; }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            skin = GetComponent<SkinnedMeshRenderer>();
            var animator = GetComponentInParent<Animator>();
            if (!chest && animator && animator.isHuman)
                chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
            if (!characterRoot && animator) characterRoot = animator.transform;
            if (!skin || !skin.sharedMesh || !chest || !characterRoot) return;
            original = skin.sharedMesh;
            originalBones = skin.bones;
            var vertices = original.vertices;
            var weights = original.boneWeights;
            var groups = new List<int[]>();
            // The procedural bead topology has 77 vertices per bead.
            for (int start = 0; start + 77 <= vertices.Length && groups.Count < beadCount; start += 77)
            {
                if (weights[start].boneIndex0 != 0) continue;
                var indices = new int[77];
                for (int j = 0; j < 77; j++) indices[j] = start + j;
                groups.Add(indices);
            }
            if (groups.Count != beadCount) return;
            beadBones = new Transform[beadCount];
            positions = new Vector3[beadCount]; previous = new Vector3[beadCount];
            rest = new Vector3[beadCount]; lengths = new float[beadCount];
            targets = new Vector3[beadCount]; surfaceNormals = new Vector3[beadCount];
            var bones = new List<Transform>(originalBones);
            var binds = new List<Matrix4x4>(original.bindposes);
            for (int i = 0; i < beadCount; i++)
            {
                Vector3 center = Vector3.zero;
                // Midpoint of the polar vertices is the exact center, without seam bias.
                center = (vertices[groups[i][0]] + vertices[groups[i][66]]) * .5f;
                var bone = new GameObject("MalaBead_" + i.ToString("00")).transform;
                bone.SetParent(chest, false);
                int sourceBone = weights[groups[i][0]].boneIndex0;
                bone.position = (originalBones[sourceBone].localToWorldMatrix * original.bindposes[sourceBone]).MultiplyPoint3x4(center);
                bone.rotation = chest.rotation;
                beadBones[i] = bone;
                rest[i] = chest.InverseTransformPoint(bone.position);
                positions[i] = previous[i] = bone.position;
                int boneIndex = bones.Count; bones.Add(bone);
                binds.Add(bone.worldToLocalMatrix * transform.localToWorldMatrix);
                foreach (int index in groups[i]) weights[index] = new BoneWeight { boneIndex0 = boneIndex, weight0 = 1 };
            }
            for (int i = 0; i < beadCount; i++) lengths[i] = Vector3.Distance(positions[i], positions[(i + 1) % beadCount]);
            rootToChest = chest.worldToLocalMatrix * characterRoot.localToWorldMatrix;
            lastChest = chest.position;
            instance = Instantiate(original); instance.name = original.name + " (Flexible Mala)";
            instance.boneWeights = weights; instance.bindposes = binds.ToArray();
            skin.bones = bones.ToArray(); skin.sharedMesh = instance;
        }

        bool Pinned(int i) => i == beadCount * 3 / 4 || i == (beadCount * 3 / 4 + 1) % beadCount;
        Vector3 Target(int i) => targets[i];

        void UpdateTargets()
        {
            bool fitted = bodySurface && surfaceTriangles != null && surfaceTriangles.Length == beadCount * 3
                && surfaceBarycentrics != null && surfaceBarycentrics.Length == beadCount;
            for (int i = 0; i < beadCount; i++)
            {
                if (fitted)
                {
                    int index = i * 3;
                    bodySurface.Sample(surfaceTriangles[index], surfaceTriangles[index + 1], surfaceTriangles[index + 2],
                        surfaceBarycentrics[i], out var point, out var normal);
                    surfaceNormals[i] = normal;
                    targets[i] = point + normal * surfaceClearance;
                }
                else
                {
                    targets[i] = chest.TransformPoint(rest[i]);
                    surfaceNormals[i] = clearanceNormals != null && clearanceNormals.Length == beadCount
                        ? chest.TransformDirection(clearanceNormals[i]).normalized : Vector3.zero;
                }
            }
        }

        void LateUpdate()
        {
            if (!instance) return;
            UpdateTargets();
            if ((chest.position - lastChest).sqrMagnitude > .5f * .5f)
                for (int i = 0; i < beadCount; i++) positions[i] = previous[i] = Target(i);
            lastChest = chest.position;
            accumulator = Mathf.Min(accumulator + Time.deltaTime, .05f);
            const float step = 1f / 90f;
            CollisionCorrections = 0;
            while (accumulator >= step)
            {
                accumulator -= step;
                for (int i = 0; i < beadCount; i++)
                {
                    var old = positions[i];
                    positions[i] += (positions[i] - previous[i]) * (1 - damping) + Physics.gravity * (step * step);
                    previous[i] = old;
                }
                for (int iteration = 0; iteration < 12; iteration++)
                {
                    for (int i = 0; i < beadCount; i++)
                    {
                        int next = (i + 1) % beadCount;
                        var delta = positions[next] - positions[i];
                        float distance = delta.magnitude;
                        if (distance < .00001f) continue;
                        var correction = delta * ((distance - lengths[i]) / distance);
                        if (Pinned(i)) { if (!Pinned(next)) positions[next] -= correction; }
                        else if (Pinned(next)) positions[i] += correction;
                        else { positions[i] += correction * .5f; positions[next] -= correction * .5f; }
                    }
                    for (int i = 0; i < beadCount; i++)
                    {
                        var target = Target(i);
                        positions[i] = Pinned(i) ? target : target + Vector3.ClampMagnitude(positions[i] - target, maximumTravel);
                        if (!Pinned(i))
                        {
                            positions[i] = ProjectBody(positions[i]);
                            // Non-neighbour beads cannot pass through each other.
                            for (int j = 0; j < i - 1; j++)
                            {
                                if (i == beadCount - 1 && j == 0) continue;
                                var delta = positions[i] - positions[j]; float distance = delta.magnitude;
                                if (distance > .00001f && distance < beadRadius * 2)
                                    positions[i] = positions[j] + delta * (beadRadius * 2 / distance);
                            }
                            // Preserve the fitted surface clearance as gravity pulls the strand down.
                            if (surfaceNormals[i].sqrMagnitude > .5f)
                            {
                                var normal = surfaceNormals[i];
                                float inward = Vector3.Dot(positions[i] - target, normal);
                                if (inward < -.002f) positions[i] += normal * (-.002f - inward);
                            }
                        }
                    }
                }
            }
            MaximumMotion = 0;
            for (int i = 0; i < beadCount; i++)
            {
                beadBones[i].position = positions[i];
                MaximumMotion = Mathf.Max(MaximumMotion, Vector3.Distance(positions[i], Target(i)));
            }
        }

        Vector3 ProjectBody(Vector3 world)
        {
            var local = rootToChest.inverse.MultiplyPoint3x4(chest.InverseTransformPoint(world));
            // Two overlapping, tapered body volumes follow the animated chest.
            for (int pass = 0; pass < 2; pass++)
            {
                local = ProjectEllipsoid(local, new Vector3(0, 1.32f, .015f), new Vector3(.13f, .18f, .105f));
                local = ProjectEllipsoid(local, new Vector3(0, 1.51f, 0), new Vector3(.06f, .10f, .055f));
            }
            return chest.TransformPoint(rootToChest.MultiplyPoint3x4(local));
        }
        Vector3 ProjectEllipsoid(Vector3 p, Vector3 center, Vector3 radii)
        {
            radii += Vector3.one * (beadRadius + .003f);
            var d = p - center;
            var q = new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z);
            float distance = q.magnitude;
            if (distance >= 1) return p;
            CollisionCorrections++;
            if (distance < .00001f) q = Vector3.forward; else q /= distance;
            return center + Vector3.Scale(q, radii);
        }
        public string CheckSimulation()
        {
            if (!instance) return "Mala simulation inactive";
            int invalid = 0, penetrating = 0;
            float stretch = 0;
            for (int i = 0; i < beadCount; i++)
            {
                var p = positions[i];
                if (float.IsNaN(p.x) || float.IsInfinity(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.y) || float.IsNaN(p.z) || float.IsInfinity(p.z)) invalid++;
                if (!Pinned(i) && Vector3.Distance(p, ProjectBody(p)) > .002f) penetrating++;
                stretch = Mathf.Max(stretch, Mathf.Abs(Vector3.Distance(p, positions[(i + 1) % beadCount]) - lengths[i]));
            }
            int surfacePenetrations = 0;
            float minimumClearance = float.PositiveInfinity;
            for (int i = 0; i < beadCount; i++)
            {
                if (surfaceNormals[i].sqrMagnitude < .5f) continue;
                float clearance = surfaceClearance + Vector3.Dot(positions[i] - targets[i], surfaceNormals[i]) - beadRadius;
                minimumClearance = Mathf.Min(minimumClearance, clearance);
                if (clearance < 0) surfacePenetrations++;
            }
            return "beads=" + beadCount + " invalid=" + invalid + " body penetrations=" + penetrating
                + " surface penetrations=" + surfacePenetrations + " minimum bead clearance=" + minimumClearance.ToString("F4")
                + "m max link error=" + stretch.ToString("F4") + "m motion=" + MaximumMotion.ToString("F4") + "m";
        }
        void OnDisable()
        {
            if (skin && original) { skin.sharedMesh = original; skin.bones = originalBones; }
            if (beadBones != null) foreach (var bone in beadBones) if (bone) Destroy(bone.gameObject);
            if (instance) Destroy(instance);
            instance = null;
        }
    }
}


