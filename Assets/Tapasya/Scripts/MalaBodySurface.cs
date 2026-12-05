using System.Collections.Generic;
using UnityEngine;

namespace Tapasya
{
    // Share one animated-body bake between all necklace strands each frame.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class MalaBodySurface : MonoBehaviour
    {
        SkinnedMeshRenderer skin;
        Mesh baked;
        readonly List<Vector3> vertices = new List<Vector3>();
        int frame = -1;

        public void Sample(int a, int b, int c, Vector3 barycentric, out Vector3 point, out Vector3 normal)
        {
            if (!skin) skin = GetComponent<SkinnedMeshRenderer>();
            if (!baked) { baked = new Mesh { name = "Mala animated body clearance" }; baked.MarkDynamic(); }
            if (frame != Time.frameCount)
            {
                skin.BakeMesh(baked);
                baked.GetVertices(vertices);
                frame = Time.frameCount;
            }
            var va = transform.TransformPoint(vertices[a]);
            var vb = transform.TransformPoint(vertices[b]);
            var vc = transform.TransformPoint(vertices[c]);
            point = va * barycentric.x + vb * barycentric.y + vc * barycentric.z;
            normal = Vector3.Cross(vb - va, vc - va).normalized;
        }

        void OnDisable()
        {
            if (baked) Destroy(baked);
            baked = null;
            vertices.Clear();
            frame = -1;
        }
    }
}
