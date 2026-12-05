using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Editor
{
    [CustomEditor(typeof(DhotiBodyCollision))]
    public sealed class DhotiBodyCollisionEditor : UnityEditor.Editor
    {
        [MenuItem("Tools/Tapasya/Edit Dhoti Fit")]
        static void SelectDhoti()
        {
            var selected = Selection.activeGameObject;
            var animator = selected ? selected.GetComponentInParent<Animator>() : null;
            var root = animator ? animator.gameObject : selected;
            var dhoti = root ? root.GetComponentInChildren<DhotiBodyCollision>(true) : null;
            if (!dhoti) dhoti = Object.FindFirstObjectByType<DhotiBodyCollision>();
            if (!dhoti)
            {
                Debug.LogWarning("Select your player in the Hierarchy, or open ShastraPlayer in Prefab Mode, then choose Edit Dhoti Fit.");
                return;
            }
            Selection.activeGameObject = dhoti.gameObject;
            EditorGUIUtility.PingObject(dhoti);
        }

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            root.Add(new HelpBox("Edit outside Play mode to keep your changes. Position: X sideways, Y up/down, Z forward/back. Scale: X width, Y length, Z depth. Scale 1 is the original size. Save the scene or prefab when finished.", HelpBoxMessageType.Info));
            root.Add(new PropertyField(serializedObject.FindProperty("fitPosition"), "Position Offset"));
            root.Add(new PropertyField(serializedObject.FindProperty("fitScale"), "Scale"));
            root.Add(new PropertyField(serializedObject.FindProperty("upperBackInset"), "Upper Back Inset"));
            root.Add(new PropertyField(serializedObject.FindProperty("frontDepthScale"), "Front Depth Scale"));
            root.Add(new Button(() =>
            {
                serializedObject.Update();
                serializedObject.FindProperty("fitPosition").vector3Value = Vector3.zero;
                serializedObject.FindProperty("fitScale").vector3Value = Vector3.one;
                serializedObject.FindProperty("upperBackInset").floatValue = 0f;
                serializedObject.FindProperty("frontDepthScale").floatValue = 1f;
                serializedObject.ApplyModifiedProperties();
                EditorApplication.QueuePlayerLoopUpdate();
                SceneView.RepaintAll();
            }) { text = "Reset Dhoti Fit" });
            var advanced = new Foldout { text = "Body Collision / Advanced", value = false };
            foreach (var name in new[] { "animator", "sourceMesh", "thighRadius", "shinRadius", "clearance", "hipRadii", "maximumBodyCorrection", "useMobileBudget", "collisionPasses", "collisionUpdatesPerSecond" })
                advanced.Add(new PropertyField(serializedObject.FindProperty(name)));
            root.Add(advanced);
            root.RegisterCallback<SerializedPropertyChangeEvent>(_ =>
            {
                EditorApplication.QueuePlayerLoopUpdate();
                SceneView.RepaintAll();
            });
            return root;
        }
    }
}
