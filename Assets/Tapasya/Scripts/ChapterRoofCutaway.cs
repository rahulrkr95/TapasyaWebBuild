using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tapasya
{
    [DefaultExecutionOrder(1000)]
    public sealed class ChapterRoofCutaway : MonoBehaviour
    {
        [Serializable]
        private sealed class Roof
        {
            public Renderer[] sightlineMeshes = Array.Empty<Renderer>();
            public Renderer[] renderers = Array.Empty<Renderer>();

            private readonly List<Renderer> hidden = new();
            private float restoreAt;

            public void UpdateVisibility(Ray ray, float distance, bool targetVisible)
            {
                if (targetVisible)
                {
                    foreach (Renderer mesh in sightlineMeshes)
                    {
                        if (!mesh || !mesh.enabled || !mesh.gameObject.activeInHierarchy)
                            continue;

                        Matrix4x4 toLocal = mesh.worldToLocalMatrix;
                        Vector3 localSegment = toLocal.MultiplyVector(ray.direction * distance);
                        var localRay = new Ray(toLocal.MultiplyPoint3x4(ray.origin), localSegment);
                        Bounds bounds = mesh.localBounds;
                        if (!bounds.Contains(localRay.origin) &&
                            (!bounds.IntersectRay(localRay, out float hit) ||
                             hit >= localSegment.magnitude))
                            continue;

                        foreach (Renderer renderer in renderers)
                        {
                            if (!renderer || renderer.forceRenderingOff)
                                continue;

                            renderer.forceRenderingOff = true;
                            hidden.Add(renderer);
                        }

                        restoreAt = Time.unscaledTime + 0.15f;
                        return;
                    }
                }

                if (!targetVisible || Time.unscaledTime >= restoreAt)
                    Restore();
            }

            public void Restore()
            {
                foreach (Renderer renderer in hidden)
                {
                    if (renderer)
                        renderer.forceRenderingOff = false;
                }

                hidden.Clear();
            }
        }

        [SerializeField] private Transform playerCameraTarget = null;
        [SerializeField] private Roof[] roofs = Array.Empty<Roof>();

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            if (!camera || !playerCameraTarget || !playerCameraTarget.gameObject.activeInHierarchy)
            {
                OnDisable();
                return;
            }

            Vector3 target = playerCameraTarget.position - Vector3.up * 0.35f;
            Vector3 viewport = camera.WorldToViewportPoint(target);
            Ray ray = camera.ViewportPointToRay(viewport);
            float distance = Vector3.Dot(target - ray.origin, ray.direction);
            bool targetVisible = distance > 0f &&
                viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;

            foreach (Roof roof in roofs)
                roof.UpdateVisibility(ray, distance, targetVisible);
        }

        private void OnDisable()
        {
            foreach (Roof roof in roofs)
                roof.Restore();
        }
    }
}
