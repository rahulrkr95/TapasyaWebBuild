using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

namespace Tapasya.TechTree.Editor
{
    public static class TechTreeSetup
    {
        public const string Folder = "Assets/Tapasya/UI/TechTree";
        public const string ScenePath = Folder + "/Preview/TechTreePreview.unity";
        [MenuItem("Tools/Tapasya/Tech Tree/Create or Validate Preview")]
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode before creating the preview.");
            Directory.CreateDirectory(Folder + "/Data"); Directory.CreateDirectory(Folder + "/Preview");
            AssetDatabase.Refresh();
            PhysicalAbilitySetup.Create();
            var branches = new TechBranchDefinition[3];
            // Only explicitly approved definitions belong in this tree.
            var branchFiles = new[] { "Protection", "Astra", "Shastra" };
            for (int b = 0; b < branchFiles.Length; b++)
            {
                string path = b == 0 ? PhysicalAbilitySetup.BranchPath : Folder + "/Data/" + branchFiles[b] + ".asset";
                branches[b] = AssetDatabase.LoadAssetAtPath<TechBranchDefinition>(path);
                if (!branches[b]) throw new InvalidOperationException("Missing curated branch: " + branchFiles[b]);
            }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Folder + "/TechTreePanel.asset");
            if (!panel)
            {
                panel = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Tapasya/UI/MainMenu/MainMenuPanel.asset"));
                panel.name = "TechTreePanel";
                panel.referenceResolution = new Vector2Int(1672, 941);
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.screenMatchMode = PanelScreenMatchMode.Expand;
                AssetDatabase.CreateAsset(panel, Folder + "/TechTreePanel.asset");
            }
            panel.referenceResolution = new Vector2Int(1672, 941);
            EditorUtility.SetDirty(panel);
            if (!File.Exists(ScenePath))
            {
                var previous = SceneManager.GetActiveScene();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    var cameraObject = new GameObject("Tech Tree Preview Camera"); SceneManager.MoveGameObjectToScene(cameraObject, scene);
                    var camera = cameraObject.AddComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = new Color(.067f,.086f,.106f); camera.cullingMask = 0;
                    var ui = new GameObject("Tech Tree"); SceneManager.MoveGameObjectToScene(ui, scene);
                    var document = ui.AddComponent<UIDocument>(); document.panelSettings = panel;
                    document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/TechTree.uxml");
                    ui.AddComponent<TechTreeController>().branches = branches;
                    EditorSceneManager.SaveScene(scene, ScenePath);
                }
                finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid()) SceneManager.SetActiveScene(previous); }
            }
            CreateOverlayPrefab(panel, branches);
            AssetDatabase.SaveAssets(); Validate();
        }

        private static void CreateOverlayPrefab(PanelSettings source, TechBranchDefinition[] branches)
        {
            const string panelPath = Folder + "/TechTreeOverlayPanel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            if (!panel)
            {
                panel = UnityEngine.Object.Instantiate(source); panel.name = "TechTreeOverlayPanel";
                panel.sortingOrder = 1000;
                AssetDatabase.CreateAsset(panel, panelPath);
            }
            panel.referenceResolution = source.referenceResolution;
            EditorUtility.SetDirty(panel);
            var ui = new GameObject("Tech Tree Overlay");
            try
            {
                var document = ui.AddComponent<UIDocument>(); document.panelSettings = panel;
                document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/TechTree.uxml");
                var controller = ui.AddComponent<TechTreeController>();
                controller.branches = branches;
                controller.usePlayerProgression = true;
                ui.AddComponent<TechTreeOverlay>();
                PrefabUtility.SaveAsPrefabAsset(ui, "Assets/Resources/TechTreeOverlay.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(ui); }
        }

        [MenuItem("Tools/Tapasya/Tech Tree/Open Preview Scene")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Create(); EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Tools/Tapasya/Tech Tree/Validate Data")]
        public static void Validate()
        {
            var all = AssetDatabase.FindAssets("t:TechUpgrade", new[] { Folder }).Select(id => AssetDatabase.LoadAssetAtPath<TechUpgrade>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
            if (all.Length != 11 || all.Select(x => x.id).Distinct().Count() != 11) throw new Exception("Expected three Shastra combos, five Astras, Health, Devotion and Regeneration.");
            foreach (var upgrade in all)
            {
                if (string.IsNullOrWhiteSpace(upgrade.description)) throw new Exception("Missing description: " + upgrade.id);
                foreach (string id in upgrade.prerequisiteIds)
                    if (!all.Any(x => x.id == id && x.branch == upgrade.branch && x.tier < upgrade.tier)) throw new Exception("Invalid prerequisite: " + upgrade.id);
            }
            foreach (var branchFile in new[] { "Protection", "Astra", "Shastra" })
            {
                string path = branchFile == "Protection" ? PhysicalAbilitySetup.BranchPath : Folder + "/Data/" + branchFile + ".asset";
                var branch = AssetDatabase.LoadAssetAtPath<TechBranchDefinition>(path);
                int expected = branchFile == "Astra" ? 5 : 3;
                if (!branch || branch.upgrades.Length != expected || branch.upgrades.Any(x => !x || x.branch != branch.branch)) throw new Exception("Invalid curated branch " + branchFile);
            }
            Directory.CreateDirectory("Artifacts/TechTree");
            PhysicalAbilitySetup.Validate();
            File.WriteAllText("Artifacts/TechTree/validation.txt", "PASS: 3 Shastra combos; Health/Devotion each have 10 levels; Regeneration; 5 Astras; valid prerequisites.\n" + DateTime.UtcNow.ToString("O"));
            Debug.Log("Tech Tree validation passed: 11 upgrade entries. Preview: " + ScenePath);
        }
    }
}
