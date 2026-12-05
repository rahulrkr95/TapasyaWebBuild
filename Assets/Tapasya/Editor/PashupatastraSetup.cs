using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class PashupatastraSetup
    {
        const string Spells = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Prefabs/Spells/";
        [MenuItem("Tools/Tapasya/Combat/Configure Pashupatastra")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
            const string path = "Assets/Resources/AstraInvocations/Astra7.asset";
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(path);
            if (!move)
            {
                move = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Resources/AstraInvocations/Astra2.asset"));
                AssetDatabase.CreateAsset(move, path);
            }
            var clip = AssetDatabase.LoadAllAssetsAtPath(VarunastraSetup.ClipPath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var machine = controller.layers[0].stateMachine.stateMachines.First(m => m.stateMachine.name == "Combat").stateMachine;
            var state = machine.states.FirstOrDefault(s => s.state.name == "Astra7").state;
            if (!state) state = machine.AddState("Astra7");
            state.motion = clip; state.speed = 1;
            move.name = "Invoke Pashupatastra";
            move.stateName = "Base Layer.Combat.Astra7";
            move.animationClip = clip; move.additionalAnimationClips = Array.Empty<AnimationClip>();
            var serialized = new SerializedObject(move);
            serialized.FindProperty("animationSlot").objectReferenceValue = clip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // A slower two-handed invocation; damage comes only from the ability release.
            move.playbackSpeed = .65f; move.damage = 0; move.inPlace = true;
            move.allowHitCancels = false;
            move.invulnerableStart = 0; move.invulnerableEnd = 0;
            move.cooldown = .15f;
            EditorUtility.SetDirty(move); EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
            var library = AssetDatabase.LoadAssetAtPath<AstraVisualLibrary>("Assets/Resources/AstraVisuals.asset");
            library.pashupataInvocation = AssetDatabase.LoadAssetAtPath<GameObject>(Spells + "Human_SpellAura_Shockwave_Ground.prefab");
            library.pashupataImpact = AssetDatabase.LoadAssetAtPath<GameObject>(Spells + "Human_Spell_Shockwave_Explosion.prefab");
            if (!library.pashupataInvocation || !library.pashupataImpact) throw new InvalidOperationException("Spell package effects missing.");
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }
    }
}
