using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tapasya.Editor
{
    [CustomEditor(typeof(CombatMove)), CanEditMultipleObjects]
    public sealed class CombatMoveInspector : UnityEditor.Editor
    {
        private const string ControllerPath = "Assets/Animations/Player/ShastraCombat.controller";

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector())
            {
                foreach (CombatMove move in targets)
                {
                    var asset = new SerializedObject(move);
                    var slot = asset.FindProperty("animationSlot");
                    slot.objectReferenceValue = (move.animationClip || move.HasAnimationSequence) ? FindSlot(move.stateName) : null;
                    asset.ApplyModifiedProperties();
                }
            }

            var selected = (CombatMove)target;
            if (!serializedObject.isEditingMultipleObjects && (selected.animationClip || selected.HasAnimationSequence) &&
                !serializedObject.FindProperty("animationSlot").objectReferenceValue)
                EditorGUILayout.HelpBox("Select an Animator state with an animation clip in ShastraCombat.controller to use this clip.", MessageType.Warning);
        }

        private static AnimationClip FindSlot(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            var parts = path.Split('.');
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller || parts.Length < 2) return null;
            foreach (var layer in controller.layers)
            {
                if (layer.name != parts[0]) continue;
                var machine = layer.stateMachine;
                for (int i = 1; i < parts.Length - 1 && machine; i++)
                    machine = System.Array.Find(machine.stateMachines, child => child.stateMachine.name == parts[i]).stateMachine;
                if (!machine) return null;
                var state = System.Array.Find(machine.states, child => child.state.name == parts[parts.Length - 1]).state;
                return state ? state.motion as AnimationClip : null;
            }
            return null;
        }
    }
}
