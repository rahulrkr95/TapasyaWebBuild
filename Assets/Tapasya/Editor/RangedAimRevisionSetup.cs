using System;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class RangedAimRevisionSetup
    {
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            ArcherySetup.Apply();
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var layers = controller.layers;
            int index = Array.FindIndex(layers, l => l.name == PlayerPropInteraction.AnimationLayer);
            if (index < 0) { controller.AddLayer(PlayerPropInteraction.AnimationLayer); layers = controller.layers; index = layers.Length - 1; }
            var layer = layers[index];
            layer.avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/Animations/Player/BowUpperBody.mask");
            layer.defaultWeight = 0; layer.blendingMode = AnimatorLayerBlendingMode.Override;
            var machine = layer.stateMachine;
            var empty = machine.states.FirstOrDefault(s => s.state.name == "Empty").state ?? machine.AddState("Empty");
            empty.writeDefaultValues = false; machine.defaultState = empty;
            var throwing = machine.states.FirstOrDefault(s => s.state.name == "ThrowObject").state ?? machine.AddState("ThrowObject");
            throwing.motion = AssetDatabase.LoadAllAssetsAtPath("Assets/AnimationArchive/Unused/Player/Interaction/Armature@Throw Object.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
            throwing.speed = 1; throwing.speedParameter = PlayerPropInteraction.SpeedParameter; throwing.speedParameterActive = true; throwing.writeDefaultValues = false;
            if (!controller.parameters.Any(p => p.name == PlayerPropInteraction.SpeedParameter)) controller.AddParameter(PlayerPropInteraction.SpeedParameter, AnimatorControllerParameterType.Float);
            controller.layers = layers; EditorUtility.SetDirty(controller);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            foreach (var interaction in prefab.GetComponentsInChildren<PlayerPropInteraction>(true)) Configure(interaction);
            PrefabUtility.SavePrefabAsset(prefab);
            foreach (var interaction in UnityEngine.Object.FindObjectsByType<PlayerPropInteraction>(FindObjectsSortMode.None))
            {
                Configure(interaction); PrefabUtility.RecordPrefabInstancePropertyModifications(interaction);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(interaction.gameObject.scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(interaction.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
            ThrowAnimationSetup.Apply();
            Debug.Log("RANGED AIM REVISION: alternate Bow B draw/release; upper-body object aim and throw.");
        }
        static void Configure(PlayerPropInteraction interaction)
        {
            interaction.aimProgress = .5f; interaction.releaseProgress = .58f;
            EditorUtility.SetDirty(interaction);
        }
        public static void CaptureCandidates()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var camera = new GameObject("Transient pose review").AddComponent<Camera>();
            camera.enabled = false; camera.fieldOfView = 38;
            var target = new RenderTexture(640, 480, 24); target.Create(); camera.targetTexture = target;
            var pixels = new Texture2D(640, 480, TextureFormat.RGB24, false);
            const string folder = "Artifacts/RangedAimRevision/Candidates";
            Directory.CreateDirectory(folder);
            string[] paths = {
                "Assets/Animations/RPG/DoubleL/FBX Unity/Bow/Attack A/Bow_Attack_A_1_All.fbx",
                "Assets/AnimationArchive/Unused/Player/Combat/Archery/Bow_Attack_B_1_All.fbx",
                "Assets/AnimationArchive/Unused/Player/Interaction/Armature@Throw Object.fbx"
            };
            try
            {
                AnimationMode.StartAnimationMode();
                foreach (string path in paths)
                {
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
                    foreach (float progress in new[] { .1f, .2f, .3f, .4f, .5f, .6f })
                    {
                        AnimationMode.BeginSampling();
                        AnimationMode.SampleAnimationClip(player.gameObject, clip, clip.length * progress);
                        AnimationMode.EndSampling();
                        Vector3 center = player.transform.position + Vector3.up * 1.05f;
                        camera.transform.position = center + player.transform.right * 3.6f + player.transform.forward * 3.6f + Vector3.up * .55f;
                        camera.transform.LookAt(center);
                        camera.Render();
                        var old = RenderTexture.active; RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, 640, 480), 0, 0); pixels.Apply(); RenderTexture.active = old;
                        File.WriteAllBytes(folder + "/" + Path.GetFileNameWithoutExtension(path).Replace("@", "_") + "-" + Mathf.RoundToInt(progress * 100) + ".png", pixels.EncodeToPNG());
                    }
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
