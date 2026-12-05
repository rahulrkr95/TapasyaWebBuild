using UnityEngine;
namespace Tapasya.Editor
{
    public static class SageMalaReview
    {
        public static string Capture()
        {
            var player = GameObject.Find("PlayerArmature");
            var snapshot = new GameObject("Mala Review Snapshot");
            snapshot.transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);
            foreach (var renderer in player.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                Mesh mesh = null;
                if (renderer is SkinnedMeshRenderer skin) { mesh = new Mesh(); skin.BakeMesh(mesh); }
                else { var filter = renderer.GetComponent<MeshFilter>(); if (filter) mesh = filter.sharedMesh; }
                if (!mesh) continue;
                var go = new GameObject(renderer.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                go.transform.localScale = renderer.transform.lossyScale;
                go.transform.SetParent(snapshot.transform, true);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            }
            var center = player.transform.position + Vector3.up * 1.4f;
            HairPreview.Capture(snapshot, "mala-physics-side", center, .42f, player.transform.right);
            HairPreview.Capture(snapshot, "mala-physics-front", center, .42f, player.transform.forward);
            Object.Destroy(snapshot);
            return player.GetComponentInChildren<SageMalaPhysics>().CheckSimulation();
        }
    }
}
