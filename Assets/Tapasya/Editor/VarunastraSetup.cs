using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class VarunastraSetup
    {
        const string Water = "Assets/NamuFX/StylizedWaterEffects/Prefabs/";
        public const string ClipPath = "Assets/Animations/Player/Combat/Astras/HumanM@MagicAttackDirect2H01.fbx";

        [MenuItem("Tools/Tapasya/Combat/Configure Varunastra")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
            var impact = AssetDatabase.LoadAssetAtPath<GameObject>(Water + "Water_Impact.prefab");
            if (!impact) throw new InvalidOperationException("NamuFX Water_Impact is missing.");
            var library = AssetDatabase.LoadAssetAtPath<AstraVisualLibrary>("Assets/Resources/AstraVisuals.asset");
            library.varunaImpact = impact;
            library.varunaRange = 9; library.varunaRadius = .75f; library.varunaDamage = 25;
            // Slot 2 is now a surge, not the old solar projectile prefab.
            if (library.projectiles.Length > 2) library.projectiles[2] = null;
            EditorUtility.SetDirty(library);

            var clip = AssetDatabase.LoadAllAssetsAtPath(ClipPath).OfType<AnimationClip>().First(a => !a.name.StartsWith("__"));
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var combat = controller.layers[0].stateMachine.stateMachines.First(m => m.stateMachine.name == "Combat").stateMachine;
            var state = combat.states.First(s => s.state.name == "Astra2").state;
            state.motion = clip; state.speed = 1;
            EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Resources/AstraInvocations/Astra2.asset");
            move.name = "Invoke Varunastra"; move.playbackSpeed = 1; move.inPlace = true;
            EditorUtility.SetDirty(move);
            AssetDatabase.SaveAssets();
        }
    }
}
