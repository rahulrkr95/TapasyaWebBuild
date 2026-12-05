using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class SageAccessoryFit
    {
        const string FittedPath = "Assets/3DModels/SageAccessories/JaneyuFitted.asset";
        [MenuItem("Tools/Tapasya/Fit Sacred Thread To Torso")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var original = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/3DModels/SageAccessories/Janeyu.asset");
            var mesh = UnityEngine.Object.Instantiate(original);
            mesh.name = "JaneyuFitted";
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = vertices[i];
                // Preserve the shoulder anchor and diagonal drape, compress the floating loop.
                float shoulder = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.37f, 1.49f, p.y));
                p.z *= Mathf.Lerp(p.z >= 0 ? .60f : .75f, 1, shoulder);
                vertices[i] = p;
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(FittedPath);
            if (saved) { EditorUtility.CopySerialized(mesh, saved); UnityEngine.Object.DestroyImmediate(mesh); }
            else { AssetDatabase.CreateAsset(mesh, FittedPath); saved = mesh; }
            const string prefabPath = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try { Fit(prefab, saved); PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            var player = GameObject.Find("PlayerArmature");
            Fit(player, saved);
            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            AssetDatabase.SaveAssets();
        }
        static void Fit(GameObject player, Mesh mesh)
        {
            var r = player.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name == "Janeyu");
            r.sharedMesh = mesh;
            var cloth = r.GetComponent<Cloth>();
            if (cloth)
            {
                var coefficients = cloth.coefficients;
                for (int i = 0; i < coefficients.Length; i++)
                    if (coefficients[i].maxDistance > 0) coefficients[i].maxDistance = .008f;
                cloth.coefficients = coefficients;
                // A round chest capsule sized for shoulder width pushed the thread off the chest.
                cloth.capsuleColliders = cloth.capsuleColliders.Where(c => c && c.name != "SageClothCollider_Chest").ToArray();
                EditorUtility.SetDirty(cloth);
            }
            EditorUtility.SetDirty(r);
            if (PrefabUtility.IsPartOfPrefabInstance(r))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                if (cloth) PrefabUtility.RecordPrefabInstancePropertyModifications(cloth);
            }
        }
        public static void Capture(string filename)
        {
            Directory.CreateDirectory("Artifacts/AccessoryFit");
            var camera = SceneView.lastActiveSceneView.camera;
            var rt = RenderTexture.GetTemporary(900, 900, 24);
            var old = camera.targetTexture; var active = RenderTexture.active;
            var image = new Texture2D(900, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); image.Apply();
                File.WriteAllBytes("Artifacts/AccessoryFit/" + filename + ".png", image.EncodeToPNG());
            }
            finally { camera.targetTexture = old; RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(image); }
        }
    }
}

