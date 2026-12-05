using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tapasya.Combat
{
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class AxeAttackTrail : MonoBehaviour
    {
        [Min(.01f)] public float lifetime = .11f;
        [Min(.01f)] public float width = .42f;
        public Color color = new Color(1.8f, 1.25f, .12f, .82f);
        public bool IsEmitting { get; private set; }
        public int SampleCount => samples.Count;
        public Mesh SlashMesh => mesh;
        struct Sample { public Vector3 inner, outer; public float time; }
        readonly List<Sample> samples = new List<Sample>(64);
        readonly List<Vector3> vertices = new List<Vector3>(128);
        readonly List<Vector2> uvs = new List<Vector2>(128);
        readonly List<Color> colors = new List<Color>(128);
        readonly List<int> triangles = new List<int>(384);
        Vector3 bladeInner, bladeOuter;
        Mesh mesh;
        GameObject slash;
        MeshRenderer meshRenderer;
        void Awake()
        {
            if (mesh) return;
            var bounds = new Bounds(); bool found = false;
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh) continue;
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; } else bounds.Encapsulate(point);
                }
            }
            bladeOuter = found ? new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) : new Vector3(0, .85f, 0);
            bladeInner = bladeOuter - Vector3.up * width;
            mesh = new Mesh { name = "Blade slash sweep" }; mesh.MarkDynamic();
            slash = new GameObject("Axe Slash Arc", typeof(MeshFilter), typeof(MeshRenderer));
            slash.layer = gameObject.layer;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(slash, gameObject.scene);
            slash.GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = slash.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = Resources.Load<Material>("AxeSlash");
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off; meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off; meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            meshRenderer.enabled = false;
        }
        internal void UseGoldenFlightStyle(float bladeWidth)
        {
            bladeInner = bladeOuter - Vector3.up * bladeWidth;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_GoldenFlight", 1f);
            meshRenderer.SetPropertyBlock(properties);
            meshRenderer.probeAnchor = transform;
            meshRenderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        }

        public void SetEmitting(bool emitting)
        {
            if (emitting == IsEmitting) return;
            IsEmitting = emitting;
            if (!emitting) return;
            ResetSweep(); AddSample();
        }
        public void ResetSweep() { samples.Clear(); if (mesh) mesh.Clear(); if (meshRenderer) meshRenderer.enabled = false; }
        void AddSample()
        {
            samples.Add(new Sample { inner = transform.TransformPoint(bladeInner), outer = transform.TransformPoint(bladeOuter), time = Time.time });
            if (samples.Count > 64) samples.RemoveAt(0);
        }
        void LateUpdate()
        {
            if (!mesh) return;
            samples.RemoveAll(s => Time.time - s.time >= lifetime);
            if (IsEmitting && (samples.Count == 0 || (samples[samples.Count - 1].outer - transform.TransformPoint(bladeOuter)).sqrMagnitude >= .0001f)) AddSample();
            vertices.Clear(); uvs.Clear(); colors.Clear(); triangles.Clear();
            for (int i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                float freshness = Mathf.Clamp01(1 - (Time.time - s.time) / Mathf.Max(.01f, lifetime));
                float alongSweep = samples.Count > 1 ? i / (float)(samples.Count - 1) : 1;
                vertices.Add(Vector3.Lerp(s.outer, s.inner, Mathf.SmoothStep(0, 1, freshness) * Mathf.SmoothStep(0, 1, alongSweep))); vertices.Add(s.outer);
                uvs.Add(new Vector2(freshness, 0)); uvs.Add(new Vector2(freshness, 1));
                var tint = color; tint.a *= freshness * freshness * Mathf.SmoothStep(0, .25f, alongSweep); colors.Add(tint); colors.Add(tint);
                if (i == 0) continue;
                int a = (i - 1) * 2;
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 2);
                triangles.Add(a + 1); triangles.Add(a + 3); triangles.Add(a + 2);
            }
            mesh.Clear();
            if (samples.Count >= 2) { mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds(); }
            meshRenderer.enabled = samples.Count >= 2;
        }
        void OnDisable() { IsEmitting = false; ResetSweep(); }
        void OnDestroy() { if (slash) Destroy(slash); if (mesh) Destroy(mesh); }
    }
}
