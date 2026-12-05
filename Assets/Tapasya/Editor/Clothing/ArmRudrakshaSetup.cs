using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ArmRudrakshaSetup
    {

        const int BeadVertices = 77, BeadsPerRow = 18, Samples = 180;

        [MenuItem("Tools/Tapasya/Fit Symmetric Arm Rudraksha")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode before fitting fixed cosmetics.");
            var controller = UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.ShastraCombatController>();
            if (!controller) throw new InvalidOperationException("Open the player scene before fitting arm bands.");
            var player = controller.gameObject;
            GameObject probe = null;
            Mesh baked = null;
            try
            {
                var animator = player.GetComponent<Animator>();
                var skins = player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var body = skins.First(r => r.name == "Parshuram Body");
                baked = new Mesh();
                body.BakeMesh(baked);
                probe = new GameObject("Arm surface probe");
                probe.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                probe.transform.localScale = body.transform.lossyScale;
                var collider = probe.AddComponent<MeshCollider>();
                collider.sharedMesh = baked;
                var bands = new SkinnedMeshRenderer[2];
                var centers = new Vector3[2];
                var axes = new Vector3[2];
                var fronts = new Vector3[2];
                var ups = new Vector3[2];
                var profile = new float[Samples];
                for (int side = 0; side < 2; side++)
                {
                    bool left = side == 0;
                    bands[side] = skins.First(r => r.name == "Rudraksha" + (left ? "Left" : "Right") + "Shoulder");
                    if (bands[side].sharedMesh.vertexCount != BeadVertices * BeadsPerRow * 2 || bands[side].bones.Length != 1)
                        throw new InvalidOperationException("Unexpected arm band topology or skin binding.");
                    var upper = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                    var lower = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                    axes[side] = (lower.position - upper.position).normalized;
                    centers[side] = Vector3.Lerp(upper.position, lower.position, .65f);
                    fronts[side] = Vector3.ProjectOnPlane(player.transform.forward, axes[side]).normalized;
                    ups[side] = Vector3.Cross(axes[side], fronts[side]).normalized * (left ? 1 : -1);
                    for (int row = 0; row < 2; row++)
                    for (int i = 0; i < Samples; i++)
                    {
                        float angle = i * Mathf.PI * 2 / Samples;
                        var direction = fronts[side] * Mathf.Cos(angle) + ups[side] * Mathf.Sin(angle);
                        var center = centers[side] + axes[side] * ((row - .5f) * .022f);
                        if (!collider.Raycast(new Ray(center + direction * .25f, -direction), out var hit, .25f))
                            throw new InvalidOperationException("Could not measure upper-arm surface.");
                        // One shared outline gives both fixed bands matching clearance and shape.
                        profile[i] = Mathf.Max(profile[i], .25f - hit.distance + .015f);
                    }
                }
                var contour = new Vector2[Samples + 1];
                var distance = new float[Samples + 1];
                for (int i = 0; i <= Samples; i++)
                {
                    float angle = i * Mathf.PI * 2 / Samples;
                    contour[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * profile[i % Samples];
                    if (i > 0) distance[i] = distance[i - 1] + Vector2.Distance(contour[i - 1], contour[i]);
                }
                for (int side = 0; side < 2; side++)
                {
                    var skin = bands[side];
                    var mesh = skin.sharedMesh;
                    Undo.RecordObject(mesh, "Fit symmetric arm rudraksha");
                    var vertices = mesh.vertices;
                    var toWorld = skin.bones[0].localToWorldMatrix * mesh.bindposes[0];
                    var fromWorld = toWorld.inverse;
                    for (int row = 0; row < 2; row++)
                    for (int bead = 0; bead < BeadsPerRow; bead++)
                    {
                        // Equal arc spacing keeps beads even on the muscle-shaped outline.
                        float along = (bead + row * .5f) / BeadsPerRow * distance[Samples];
                        int segment = 1;
                        while (segment < Samples && distance[segment] < along) segment++;
                        var point = Vector2.Lerp(contour[segment - 1], contour[segment],
                            Mathf.InverseLerp(distance[segment - 1], distance[segment], along));
                        var center = centers[side] + axes[side] * ((row - .5f) * .022f)
                            + fronts[side] * point.x + ups[side] * point.y;
                        int start = (row * BeadsPerRow + bead) * BeadVertices;
                        var originalCenter = (vertices[start] + vertices[start + 66]) * .5f;
                        var offset = fromWorld.MultiplyPoint3x4(center) - originalCenter;
                        for (int j = 0; j < BeadVertices; j++) vertices[start + j] += offset;
                    }
                    mesh.vertices = vertices;
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("Fitted matching fixed rudraksha bands: 18 beads per row, two rows, 65% along each upper arm.");
            }
            finally
            {
                if (probe) UnityEngine.Object.DestroyImmediate(probe);
                if (baked) UnityEngine.Object.DestroyImmediate(baked);

            }
        }
    }
}

