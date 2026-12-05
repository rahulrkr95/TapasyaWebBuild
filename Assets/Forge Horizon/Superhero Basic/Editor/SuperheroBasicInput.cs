#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgeHorizon
{
    public static class SuperheroBasicInput
    {
        private const string InputActionAssetPath = "Assets/Starter Assets/Runtime/InputSystem/StarterAssets.inputactions"; // starter assets input action path

        [MenuItem("Tools/Forge Horizon/Superhero Basic/Input System/Add or Repair Inputs")]
        public static void InstallFromMenu()
        {
            // install superhero basic input actions
            Install(true);
        }

        public static bool Install(bool showDialogs)
        {
            // load starter assets input actions
            var inputActionAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionAssetPath);
            // stop if input action asset is missing
            if (inputActionAsset == null)
            {
                // show input installation result
                if (showDialogs) EditorUtility.DisplayDialog("Error", "StarterAssets.inputactions could not be found. Import Starter Assets, then use Tools > Forge Horizon > Superhero Basic > Input System > Add or Repair Inputs. ", "OK");
                else Debug.LogWarning("StarterAssets.inputactions could not be found. Import Starter Assets, then use Tools > Forge Horizon > Superhero Basic > Input System > Add or Repair Inputs.");
                
                return false;
            }

            // find or create player action map
            var actionMap = inputActionAsset.FindActionMap("Player") ?? inputActionAsset.AddActionMap("Player");
            // track input action changes
            bool changed = false;
            // add fly input action
            changed |= AddInputAction(actionMap, "Fly", InputActionType.Button, "<Keyboard>/f");

            // save input actions if changes were made
            if (changed)
            {
                // write the input actions json back to disk, the importer reads from the file
                File.WriteAllText(InputActionAssetPath, inputActionAsset.ToJson());
                // refresh input action asset
                AssetDatabase.ImportAsset(InputActionAssetPath, ImportAssetOptions.ForceUpdate);
                // log successful input installation
                Debug.Log("Superhero Basic inputs added.");
            }

            // show input installation result
            if (showDialogs) EditorUtility.DisplayDialog("Superhero Basic Inputs", changed ? "Superhero Basic input actions installed successfully." : "Superhero Basic input actions are already installed.", "OK");

            return true;
        }

        private static bool AddInputAction(InputActionMap map, string name, InputActionType type, string bindingPath, string interaction = null)
        {
            // track input action changes
            bool changed = false;
            // find input action
            var action = map.FindAction(name);
            // create input action if missing
            if (action == null)
            {
                // create missing input action
                action = map.AddAction(name, type);
                // track input change
                changed = true;
            }

            // add input binding if missing
            if (!action.bindings.Any(b => b.path == bindingPath))
            {
                // add missing input binding
                var binding = action.AddBinding(bindingPath);
                if (!string.IsNullOrEmpty(interaction)) binding.WithInteraction(interaction);
                // track input change
                changed = true;
            }

            return changed;
        }
    }
}
#endif
