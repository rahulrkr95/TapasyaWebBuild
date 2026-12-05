using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Animations;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class DefenseImpactSetup
    {
        [MenuItem("Tools/Tapasya/Configure Block Contact and Counter Reactions")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var layers = controller.layers; layers[0].iKPass = true; controller.layers = layers;
            var combat = layers[0].stateMachine.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            var fall = ShastraAnimationSetup.Clip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@CombatDeath01.fbx");
            AddState(combat, "Knockdown", fall, 1.6f);
            // Reuse the fall in reverse until a dedicated get-up clip is supplied.
            if (!controller.parameters.Any(p => p.name == "EnemyRecoveryTime"))
                controller.AddParameter("EnemyRecoveryTime", AnimatorControllerParameterType.Float);
            AddState(combat, "GetUp", fall, 0);
            var getUp = combat.states.First(s => s.state.name == "GetUp").state;
            getUp.timeParameter = "EnemyRecoveryTime"; getUp.timeParameterActive = true;
            AddState(combat, "Stagger", ShastraAnimationSetup.Clip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@CombatDamage02.fbx"), 1);
            EditorUtility.SetDirty(controller);
            if (!AssetDatabase.IsValidFolder("Assets/Tapasya/Resources")) AssetDatabase.CreateFolder("Assets/Tapasya", "Resources");
            const string path = "Assets/Tapasya/Resources/BlockSparks.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "BlockSparks" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            foreach (var name in new[] { "CounterKick", "CounterJab" })
            {
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Combat/" + name + ".asset");
                if (move) { move.knockdownDuration = 1.8f; EditorUtility.SetDirty(move); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Guard contact, random counters, weapon sparks, attack hand IK, knockdown and temporary reverse-fall recovery configured.");
        }
        private static void AddState(AnimatorStateMachine machine, string name, AnimationClip clip, float speed)
        {
            var state = machine.states.FirstOrDefault(s => s.state.name == name).state;
            if (!state) state = machine.AddState(name);
            state.motion = clip; state.speed = speed;
        }
    }
}
