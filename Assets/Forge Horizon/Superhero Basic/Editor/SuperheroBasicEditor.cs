#if UNITY_EDITOR
using StarterAssets;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForgeHorizon
{
    public class SuperheroBasicEditor : EditorWindow
    {
        private const string AnimatorControllerPath = "Assets/Forge Horizon/Superhero Basic/Animations/Animator Controllers/Player.controller"; // flying animator controller

        private GameObject playerGameObject; // player gameobject

        [MenuItem("Tools/Forge Horizon/Superhero Basic/Player Editor")]
        public static void ShowWindow()
        {
            // open the superhero basic editor
            GetWindow<SuperheroBasicEditor>("Superhero Basic");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Player GameObject:", EditorStyles.boldLabel);

            // draw the player gameobject field
            playerGameObject = (GameObject)EditorGUILayout.ObjectField(playerGameObject, typeof(GameObject), true);

            EditorGUILayout.Space();

            if (!GUILayout.Button("Add Flying")) return;

            // skip if player gameobject is not assigned
            if (playerGameObject == null)
            {
                // show editor dialog
                EditorUtility.DisplayDialog("Warning", "Please assign a Player GameObject.", "OK");
                return;
            }

            // stop if the starter assets controller is missing
            if (playerGameObject.GetComponent<ThirdPersonController>() == null)
            {
                // show editor dialog
                EditorUtility.DisplayDialog("Error", "The ThirdPersonController component could not be found on player gameobject.", "OK");
                return;
            }

            // make sure the fly input action exists
            SuperheroBasicInput.Install(false);

            // attach the flying animator controller
            if (!AttachAnimatorController()) return;

            // add the components flying relies on
            GetOrAddComponent<SuperheroBasicInputState>(playerGameObject);
            GetOrAddComponent<SuperheroBasicMovementIntegration>(playerGameObject);

            // add and configure flying
            if (!AttachFlyingScript()) return;

            // show editor dialog
            EditorUtility.DisplayDialog("Success", "Flying added to the attached Player GameObject.", "OK");

            // mark scene dirty
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            if (EditorUtility.DisplayDialog("Save Scene", "Save changes to the scene?", "Yes", "No"))
            {
                // save scene
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                // close
                Close();
            }
        }

        private T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(target);
        }

        private bool AttachAnimatorController()
        {
            // get animator component
            Animator animator = playerGameObject.GetComponent<Animator>();
            // stop if animator component is missing
            if (animator == null)
            {
                // show editor dialog
                EditorUtility.DisplayDialog("Error", "The Animator component could not be found on player gameobject.", "OK");
                return false;
            }

            // load animator controller
            AnimatorController animatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath);
            // stop if animator controller is missing
            if (animatorController == null)
            {
                // show editor dialog
                EditorUtility.DisplayDialog("Error", "The player animator controller could not be found at the specified path.", "OK");
                return false;
            }

            // assign the controller if needed
            if (animator.runtimeAnimatorController != animatorController)
            {
                Undo.RecordObject(animator, "Assign Superhero Basic Animator Controller");
                animator.runtimeAnimatorController = animatorController;
                EditorUtility.SetDirty(animator);
            }

            return true;
        }

        private bool AttachFlyingScript()
        {
            // get or add the flying component
            GetOrAddComponent<Flying>(playerGameObject);

            return true;
        }
    }
}
#endif
