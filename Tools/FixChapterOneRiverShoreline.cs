// Run through Tools/ChapterUnity.ps1 -Code (Get-Content this-file -Raw).
// Fits the lower river's existing ribbon into the terrain banks. No terrain,
// bridge, collision, material or scene changes are required.
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (!scene.path.EndsWith("/Chapter1JamadagnisAshram.unity"))
    throw new System.Exception("Chapter 1 must be open.");
var terrain = UnityEngine.Terrain.activeTerrain;
var filter = UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsSortMode.None)
    .Single(f => f.name == "River reach 0");
var mesh = filter.sharedMesh;
var vertices = mesh.vertices;
UnityEditor.Undo.RegisterCompleteObjectUndo(mesh, "Fit river shoreline to banks");
int changed = 0;
float maxExtension = 0;
for (int i = 0; i < vertices.Length; i += 2)
{
    float center = (vertices[i].x + vertices[i + 1].x) * .5f;
    // Use the authored centreline so repeating the repair cannot shift it.
    center = 31 + 10 * UnityEngine.Mathf.Sin(vertices[i].z * .034f);
    for (int side = 0; side < 2; side++)
    {
        int index = i + side;
        float direction = side == 0 ? -1 : 1;
        var edge = filter.transform.TransformPoint(vertices[index]);
        float original = UnityEngine.Mathf.Abs(edge.x - center);
        float width = original;
        while (width < 18)
        {
            var point = new UnityEngine.Vector3(center + direction * width, edge.y, edge.z);
            if (terrain.SampleHeight(point) + terrain.transform.position.y >= edge.y + .35f) break;
            width += .1f;
        }
        if (width >= 18) throw new System.Exception("No riverbank found at z=" + edge.z);
        if (width <= original) continue;
        edge.x = center + direction * width;
        vertices[index] = filter.transform.InverseTransformPoint(edge);
        maxExtension = UnityEngine.Mathf.Max(maxExtension, width - original);
        changed++;
    }
}
mesh.vertices = vertices;
mesh.RecalculateNormals();
mesh.RecalculateTangents();
mesh.RecalculateBounds();
UnityEditor.EditorUtility.SetDirty(mesh);
UnityEditor.AssetDatabase.SaveAssets();
return new { changed, maxExtension, mesh = UnityEditor.AssetDatabase.GetAssetPath(mesh) };
