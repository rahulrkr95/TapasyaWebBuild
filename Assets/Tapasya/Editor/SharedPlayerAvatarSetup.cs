using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class SharedPlayerAvatarSetup
    {
        public static Avatar PlayerAvatar => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab").GetComponent<Animator>().avatar;
        public static void Configure(ModelImporter importer)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = PlayerAvatar;
        }
        [MenuItem("Tools/Tapasya/Use One Shared Player Avatar")]
        public static string Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var avatar = PlayerAvatar;
            if (!avatar || !avatar.isHuman || !avatar.isValid) throw new InvalidOperationException("Player Avatar is invalid.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var paths = controller.animationClips.Select(AssetDatabase.GetAssetPath).Distinct().Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) && p != AssetDatabase.GetAssetPath(avatar)).ToArray();
            int changed = 0;
            foreach (string path in paths)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var sourceBones = importer.humanDescription.human.Select(h => h.boneName).ToArray();
                if (avatar.humanDescription.human.Any(h => !sourceBones.Contains(h.boneName)))
                {
                    foreach (var clip in controller.animationClips.Where(c => AssetDatabase.GetAssetPath(c) == path).ToArray())
                    {
                        if (!clip.humanMotion) throw new InvalidOperationException("Legacy source must be humanoid before extraction: " + path);
                        string category = clip.name.StartsWith("Atk_P_") ? "Unarmed/Light" : clip.name.StartsWith("Atk_K_") ? "Unarmed/Heavy" : clip.name.StartsWith("Guard_") ? "Unarmed/Defense" : "Reactions";
                        string output = "Assets/Animations/Player/Combat/" + category + "/" + clip.name + ".anim";
                        var extracted = AssetDatabase.LoadAssetAtPath<AnimationClip>(output);
                        if (!extracted) { extracted = UnityEngine.Object.Instantiate(clip); AssetDatabase.CreateAsset(extracted, output); }
                        foreach (var layer in controller.layers) Replace(layer.stateMachine, clip, extracted);
                    }
                    continue;
                }
                if (importer.avatarSetup == ModelImporterAvatarSetup.CopyFromOther && importer.sourceAvatar == avatar) continue;
                Configure(importer); importer.SaveAndReimport(); changed++;
                if (!AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Any(c => !c.name.StartsWith("__") && c.humanMotion))
                    throw new InvalidOperationException("Animation cannot use shared player Avatar: " + path);
            }
            AssetDatabase.SaveAssets();
            return "Shared " + avatar.name + " across " + paths.Length + " player animation FBX files; updated " + changed + ".";
        }
        private static void Replace(AnimatorStateMachine machine, AnimationClip from, AnimationClip to)
        {
            foreach (var child in machine.states)
            {
                if (child.state.motion == from) { child.state.motion = to; EditorUtility.SetDirty(child.state); }
                else if (child.state.motion is BlendTree tree) Replace(tree, from, to);
            }
            foreach (var child in machine.stateMachines) Replace(child.stateMachine, from, to);
        }
        private static void Replace(BlendTree tree, AnimationClip from, AnimationClip to)
        {
            var children = tree.children;
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].motion == from) children[i].motion = to;
                else if (children[i].motion is BlendTree nested) Replace(nested, from, to);
            }
            tree.children = children; EditorUtility.SetDirty(tree);
        }
    }
}
