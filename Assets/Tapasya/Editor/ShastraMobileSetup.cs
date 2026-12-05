using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.SceneManagement;
using StarterAssets;
using Tapasya.Combat;
using Tapasya.UI;

namespace Tapasya.Editor
{
    public static class ShastraMobileSetup
    {
        [MenuItem("Tools/Tapasya/Author Mobile HUD In Gameplay Scenes")]
        public static void AuthorGameplayHUDs()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play mode first.");
            var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var paths = new[] { "Assets/Tapasya/Scenes/ForestArena.unity", "Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity" };
            foreach (string path in paths)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                if (scene.IsValid() && scene.isDirty) throw new System.InvalidOperationException("Save scene before authoring HUD: " + path);
            }
            foreach (string path in paths)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                    Install();
                    foreach (var root in scene.GetRootGameObjects())
                        foreach (var hud in root.GetComponentsInChildren<ShastraMobileHUD>(true))
                        {
                            hud.gameObject.layer = LayerMask.NameToLayer("UI");
                            EditorUtility.SetDirty(hud.gameObject);
                        }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save HUD in " + path);
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
            if (original.IsValid() && original.isLoaded) UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
            Debug.Log("HUD_AUTHORING_PASS: mobile HUD and menu serialized on the UI layer in Arena and Chapter 1.");
        }
        [MenuItem("Tools/Tapasya/Install Authored Gameplay Menus")]
        public static void InstallGameplayMenus()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play mode first.");
            var paths = new[] { "Assets/Tapasya/Scenes/ForestArena.unity", "Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity" };
            foreach (var path in paths)
            {
                var loaded = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                if (loaded.IsValid() && loaded.isDirty) throw new System.InvalidOperationException("Save scene before installing menus: " + path);
            }
            foreach (var path in paths)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    bool changed = false;
                    foreach (var root in scene.GetRootGameObjects())
                        foreach (var hud in root.GetComponentsInChildren<ShastraMobileHUD>(true))
                            if (!hud.GetComponent<GameplayMenuController>())
                            {
                                Undo.AddComponent<GameplayMenuController>(hud.gameObject);
                                changed = true;
                            }
                    if (changed)
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save " + path);
                    }
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
            Debug.Log("Authored gameplay menu controllers installed in all three gameplay scenes.");
        }

        [MenuItem("Tools/Tapasya/Install Mobile Controls in Current Scene")]
        public static void Install()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play mode first.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            ShastraCombatController player = null;
            ShastraMobileHUD hud = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!player) player = root.GetComponentInChildren<ShastraCombatController>(true);
                if (!hud) hud = root.GetComponentInChildren<ShastraMobileHUD>(true);
            }
            if (!player) throw new System.InvalidOperationException("Install a Shastra player first.");
            const string folder = "Assets/Tapasya/UI/Mobile/";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(folder + "ShastraMobilePanel.asset");
            if (!panel)
            {
                panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Starter Assets/Runtime/Mobile/UI/TouchScreenInputPanelSetting.asset"));
                panel.name = "ShastraMobilePanel";
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1280, 720);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = .5f;
                AssetDatabase.CreateAsset(panel, folder + "ShastraMobilePanel.asset");
            }
            foreach (var old in Object.FindObjectsByType<TouchscreenInput>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            { if (old.gameObject.scene != scene) continue; Undo.RecordObject(old.gameObject, "Disable duplicate touch controls"); old.gameObject.SetActive(false); }
            if (!hud)
            {
                var go = new GameObject("Shastra Mobile Controls"); Undo.RegisterCreatedObjectUndo(go, "Create mobile controls");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<UIDocument>(); hud = go.AddComponent<ShastraMobileHUD>();
            }
            var doc = hud.GetComponent<UIDocument>(); Undo.RecordObjects(new Object[] { hud, doc }, "Wire mobile controls");
            hud.gameObject.layer = LayerMask.NameToLayer("UI");
            if (!hud.GetComponent<GameplayMenuController>()) Undo.AddComponent<GameplayMenuController>(hud.gameObject);
            string layout = scene.name == "Chapter1JamadagnisAshram" ? "Chapter1Controls.uxml" : "ShastraMobileControls.uxml";
            doc.panelSettings = panel; doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(folder + layout); doc.sortingOrder = 10;
            hud.movementInput = player.GetComponent<StarterAssetsInputs>(); hud.combatInput = player.GetComponent<CombatInput>(); hud.playerInput = player.GetComponent<PlayerInput>();
            // Touch controls supplement the physical bindings, including mouse and right-stick look.
            Undo.RecordObject(hud.movementInput, "Enable physical camera input");
            hud.movementInput.cursorInputForLook = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hud.movementInput);
            EditorUtility.SetDirty(hud.movementInput);
            hud.gameObject.SetActive(true); EditorUtility.SetDirty(hud); EditorUtility.SetDirty(doc);
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            Debug.Log("Mobile controls installed. Save the current scene.");
        }
    }
}
