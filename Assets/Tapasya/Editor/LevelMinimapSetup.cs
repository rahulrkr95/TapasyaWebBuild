using System.IO;
using System.Linq;
using Tapasya.Combat;
using Tapasya.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Editor
{
    public static class LevelMinimapSetup
    {
        [MenuItem("Tapasya/Minimap/Bake current level")]
        public static void BakeCurrent()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var hud = Object.FindFirstObjectByType<ShastraMobileHUD>();
            if (!hud) throw new System.InvalidOperationException("This level needs its gameplay HUD.");
            var map = hud.GetComponent<LevelMinimap>();
            bool fresh = !map;
            if (!map) map = Undo.AddComponent<LevelMinimap>(hud.gameObject);
            var ground = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.gameObject.scene == scene && !(r is SkinnedMeshRenderer))
                .OrderByDescending(r => r.bounds.size.x * r.bounds.size.z).First();
            Bounds bounds = ground.bounds;
            foreach (var terrain in Terrain.activeTerrains)
                bounds.Encapsulate(new Bounds(terrain.transform.position + terrain.terrainData.size * .5f, terrain.terrainData.size));
            if (fresh)
            {
                map.worldCenter = new Vector2(bounds.center.x, bounds.center.z);
                map.worldSize = Mathf.Max(bounds.size.x, bounds.size.z) * 1.04f;
            }
            map.levelLabel = scene.name == "Chapter1JamadagnisAshram" ? "CHAPTER 1" :
                scene.name == "Chapter2AkhandTapasya" ? "CHAPTER 2" : "ARENA";
            map.player = Object.FindFirstObjectByType<ShastraCombatController>()?.transform;
            var go = new GameObject("Temporary minimap bake camera");
            var camera = go.AddComponent<Camera>();
            var rt = new RenderTexture(512, 512, 24);
            var image = new Texture2D(512, 512, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            bool fog = RenderSettings.fog;
            try
            {
                RenderSettings.fog = false;
                camera.enabled = false; camera.orthographic = true; camera.orthographicSize = map.worldSize * .5f;
                camera.aspect = 1; camera.nearClipPlane = .1f; camera.farClipPlane = 2000;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.08f, .14f, .12f);
                camera.transform.SetPositionAndRotation(new Vector3(map.worldCenter.x, bounds.max.y + 350, map.worldCenter.y), Quaternion.Euler(90, 0, 0));
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); image.Apply();
                const string folder = "Assets/Tapasya/UI/Minimap";
                Directory.CreateDirectory(folder);
                string path = folder + "/" + scene.name + ".png";
                File.WriteAllBytes(path, image.EncodeToPNG()); AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Compressed;
                importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
                map.overview = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            finally
            {
                RenderSettings.fog = fog;
                RenderTexture.active = previous; camera.targetTexture = null;
                Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(image);
            }
            if (fresh && map.player)
            {
                var marker = new GameObject("Map Places (add labelled children here)");
                var start = new GameObject("Starting point"); start.transform.SetParent(marker.transform);
                start.transform.position = map.player.position;
                start.AddComponent<LevelMapMarker>().label = "Start";
                var center = new GameObject(scene.name == "Chapter1JamadagnisAshram" ? "Ashram" : "Clearing");
                center.transform.SetParent(marker.transform);
                center.transform.position = new Vector3(map.worldCenter.x, map.player.position.y, map.worldCenter.y);
                center.AddComponent<LevelMapMarker>().label = center.name;
            }
            EditorUtility.SetDirty(map); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Baked minimap: " + scene.name + " (" + map.worldSize + "m). No runtime camera.");
        }
    }
}

