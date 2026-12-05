#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    [InitializeOnLoad]
    public static class ArenaLightingBake
    {
        const string ScenePath = "Assets/Tapasya/Scenes/ForestArena.unity";
        const string MeshFolder = "Assets/Tapasya/Scenes/ForestArena/BakeMeshes";
        const string Request = "Tools/bake-arena-lighting.request";
        const string Report = "Artifacts/ArenaLightingBake.txt";

        static ArenaLightingBake() => EditorApplication.update += StartPending;

        static void StartPending()
        {
            if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || EditorApplication.isUpdating || Lightmapping.isRunning ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty)) return;
            File.Delete(Request);
            Bake();
        }

        [MenuItem("Tools/Tapasya/Bake All Arena Locations")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Lightmapping.isRunning ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            {
                Debug.LogError("Stop Play Mode and save open scenes before baking arena lighting.");
                return;
            }

            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(ScenePath);
                var run = UnityEngine.Object.FindFirstObjectByType<EndlessArenaRun>();
                if (!run) throw new InvalidOperationException("ForestArena has no EndlessArenaRun.");
                var source = new SerializedObject(run);
                T Read<T>(string property) where T : UnityEngine.Object =>
                    source.FindProperty(property).objectReferenceValue as T;

                if (!AssetDatabase.IsValidFolder(MeshFolder))
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(MeshFolder).Replace('\\', '/'), "BakeMeshes");

                var roots = new GameObject[2];
                for (int i = 0; i < roots.Length; i++)
                {
                    new EndlessArenaLayout(run.transform, i + 1, Read<Material>("cavernStone"),
                        Read<Material>("terraceStone"), Read<Material>("terraceGround"),
                        Read<Mesh>("cliffMesh"), Read<Mesh>("mountainMesh"), Read<Material>("mountainBackdrop"),
                        Read<Material>("dryTreeBark"), prepareBake: true);
                    var root = run.transform.Find(i == 0 ? "Patal Lok" : "Himalayas").gameObject;
                    roots[i] = root;
                    PrepareGeometry(root);
                    PrepareCharacterProbes(root.transform, underground: i == 0);
                }

                var lights = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>(true)).ToArray();
                foreach (var light in lights) light.lightmapBakeType = LightmapBakeType.Baked;
                Lightmapping.lightingSettings.realtimeGI = false;
                Lightmapping.lightingSettings.bakedGI = true;

                WriteReport("Baking Forest Arena, Patal Lok and Himalayas.");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!Lightmapping.Bake()) throw new InvalidOperationException("Unity did not complete the arena bake.");
                var results = roots.Select(root => (root.name, count: root.GetComponentsInChildren<MeshRenderer>()
                    .Count(renderer => renderer.lightmapIndex >= 0 && renderer.lightmapIndex < LightmapSettings.lightmaps.Length))).ToArray();
                if (!Lightmapping.lightingDataAsset || results.Any(result => result.count == 0))
                    throw new InvalidOperationException("At least one location did not receive baked lighting.");
                foreach (var root in roots) root.SetActive(false);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Unable to save baked arena.");
                AssetDatabase.SaveAssets();
                WriteReport($"PASS: {LightmapSettings.lightmaps.Length} arena lightmaps and {lights.Length} baked lights. " +
                    string.Join(", ", results.Select(result => $"{result.name}: {result.count} lightmapped renderers.")));
            }
            catch (Exception error)
            {
                WriteReport("FAIL: " + error);
                Debug.LogException(error);
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        static void PrepareGeometry(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh || renderer.sharedMaterial &&
                    renderer.sharedMaterial.shader.name == "Tapasya/Patal Magma") continue;
                if (!AssetDatabase.Contains(filter.sharedMesh))
                {
                    var mesh = filter.sharedMesh;
                    string path = $"{MeshFolder}/{root.name}-{mesh.name}.asset";
                    var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!stored)
                    {
                        Unwrapping.GenerateSecondaryUVSet(mesh);
                        AssetDatabase.CreateAsset(mesh, path);
                    }
                    else
                    {
                        filter.sharedMesh = stored;
                        if (renderer.TryGetComponent<MeshCollider>(out var collider) && collider.sharedMesh == mesh)
                            collider.sharedMesh = stored;
                    }
                }

                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) | StaticEditorFlags.ContributeGI);
                renderer.receiveGI = ReceiveGI.Lightmaps;
            }
        }

        static void PrepareCharacterProbes(Transform root, bool underground)
        {
            const string Name = "Character light probes";
            var existing = root.Find(Name);
            var probes = existing ? existing.GetComponent<LightProbeGroup>() : null;
            if (!probes)
            {
                probes = new GameObject(Name).AddComponent<LightProbeGroup>();
                probes.transform.SetParent(root, false);
            }

            var positions = new System.Collections.Generic.List<Vector3>();
            for (int z = -12; z <= (underground ? 12 : 24); z += 4)
            {
                float width = underground ? 14 : Mathf.Lerp(14, 3,
                    Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - Mathf.Abs(z - 8) / 7f)));
                float height = underground ? 0 : 4 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 14, z));
                for (int i = -2; i <= 2; i++)
                {
                    float x = width * i * .5f;
                    positions.Add(new Vector3(x, height + .5f, z));
                    positions.Add(new Vector3(x, height + 2.4f, z));
                }
            }
            probes.probePositions = positions.ToArray();
        }

        static void WriteReport(string result)
        {
            Directory.CreateDirectory("Artifacts");
            File.WriteAllText(Report, result + System.Environment.NewLine);
        }
    }
}
#endif
