using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ThrowAnimationSetup
    {
        const string Root = "Assets/Animations/Player/Interaction/Throws/";
        [MenuItem("Tools/Tapasya/Use Imported Throw Animations")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/Animations/Player/BowUpperBody.mask");
            if (!controller || !mask) throw new InvalidOperationException("Player controller or upper body mask missing.");
            var ball = Clip("HumanM@ThrowBall01_R");
            var hold = Clip("HumanM@ThrowBall01_R - Hold");
            var weapon = Clip("HumanM@ThrowWeapon01_R");
            var recall = Clip("HumanM@ThrowBoomerang01_R - Wait");
            var catchClip = Clip("HumanM@ThrowBoomerang01_R - Catch");
            ConfigureLayer(controller, mask, PlayerPropInteraction.AnimationLayer,
                new[] { "HoldObject", "ThrowObject" }, new[] { hold, ball });
            ConfigureLayer(controller, null, ParashuRecall.AnimationLayer,
                new[] { "Throw", "Recall", "Catch" }, new[] { weapon, recall, catchClip });
            if (!controller.parameters.Any(p => p.name == ParashuRecall.SpeedParameter))
                controller.AddParameter(ParashuRecall.SpeedParameter, AnimatorControllerParameterType.Float);
            var axeThrow = controller.layers.First(l => l.name == ParashuRecall.AnimationLayer).stateMachine.states.First(s => s.state.name == "Throw").state;
            axeThrow.speedParameter = ParashuRecall.SpeedParameter; axeThrow.speedParameterActive = true;
            if (!controller.parameters.Any(p => p.name == PlayerPropInteraction.SpeedParameter))
                controller.AddParameter(PlayerPropInteraction.SpeedParameter, AnimatorControllerParameterType.Float);
            var objectState = controller.layers.First(l => l.name == PlayerPropInteraction.AnimationLayer).stateMachine.states.First(s => s.state.name == "ThrowObject").state;
            objectState.speedParameter = PlayerPropInteraction.SpeedParameter; objectState.speedParameterActive = true;
            // Keep the legacy review state's mapping consistent with the actual gameplay clip.
            var combat = controller.layers[0].stateMachine.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            var legacy = combat.states.FirstOrDefault(s => s.state.name == "ThrowObject").state;
            if (legacy) legacy.motion = ball;
            EditorUtility.SetDirty(controller);
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Resources/Interaction/ThrowObject.asset");
            move.stateName = PlayerPropInteraction.AnimationLayer + ".ThrowObject";
            EditorUtility.SetDirty(move);
            // Existing prefab/scene overrides keep their serialized timing fields; update only release timing.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            foreach (var interaction in prefab.GetComponentsInChildren<PlayerPropInteraction>(true))
            { interaction.releaseProgress = .56f; EditorUtility.SetDirty(interaction); }
            PrefabUtility.SavePrefabAsset(prefab);
            foreach (var interaction in UnityEngine.Object.FindObjectsByType<PlayerPropInteraction>(FindObjectsSortMode.None))
            {
                interaction.releaseProgress = .56f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(interaction);
                EditorUtility.SetDirty(interaction);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(interaction.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Imported throw animations wired: object hold/throw, Parashu throw/recall/catch.");
        }
        static AnimationClip Clip(string relative)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(Root + relative + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
            if (!clip || !clip.humanMotion) throw new InvalidOperationException("Missing humanoid clip: " + relative);
            return clip;
        }
        static void ConfigureLayer(AnimatorController controller, AvatarMask mask, string name, string[] states, AnimationClip[] clips)
        {
            if (!controller.layers.Any(l => l.name == name)) controller.AddLayer(name);
            var layers = controller.layers;
            var layer = layers.First(l => l.name == name);
            layer.avatarMask = mask; layer.defaultWeight = 0; layer.blendingMode = AnimatorLayerBlendingMode.Override;
            var machine = layer.stateMachine;
            var empty = machine.states.FirstOrDefault(s => s.state.name == "Empty").state ?? machine.AddState("Empty");
            empty.writeDefaultValues = false; machine.defaultState = empty;
            for (int i = 0; i < states.Length; i++)
            {
                var state = machine.states.FirstOrDefault(s => s.state.name == states[i]).state ?? machine.AddState(states[i]);
                state.motion = clips[i]; state.speed = 1; state.speedParameterActive = false; state.writeDefaultValues = false;
                EditorUtility.SetDirty(state);
            }
            controller.layers = layers;
        }
    }
}
