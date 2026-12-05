using System;
using System.Linq;
using Tapasya.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Editor
{
    public static class MainMenuSetup
    {
        public const string ScenePath = "Assets/Tapasya/Scenes/MainMenu.unity";
        [MenuItem("Tools/Tapasya/Create Main Menu")]
        public static void Create()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the current scene first.");
            const string folder = "Assets/Tapasya/UI/MainMenu/";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(folder + "MainMenuPanel.asset");
            if (!panel)
            {
                panel = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Tapasya/UI/Mobile/ShastraMobilePanel.asset"));
                panel.name = "MainMenuPanel";
                panel.referenceResolution = new Vector2Int(1280, 720);
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.screenMatchMode = PanelScreenMatchMode.Expand;
                AssetDatabase.CreateAsset(panel, folder + "MainMenuPanel.asset");
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Menu Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.05f, .08f, .1f);
            camera.gameObject.AddComponent<AudioListener>();
            var menu = new GameObject("Main Menu");
            var document = menu.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(folder + "MainMenuPanel.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(folder + "MainMenu.uxml");
            menu.AddComponent<MainMenuController>();
            var overlay = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/TechTreeOverlay.prefab"));
            overlay.GetComponent<Tapasya.TechTree.TechTreeController>().startHidden = true;
            overlay.GetComponent<UIDocument>().sortingOrder = 10;
            EditorSceneManager.SaveScene(scene, ScenePath);
            const string arena = "Assets/Tapasya/Scenes/ForestArena.unity";
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath && s.path != arena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene(arena, true) }.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Main menu created. Arena opens the forest; Story opens Chapter 1: Jamadagni's Ashram.");
        }
    }
}
