using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class ArcherySetup
    {
        [MenuItem("Tools/Tapasya/Configure Archery")]
        public static void Apply()
        {
            System.IO.Directory.CreateDirectory("Assets/Tapasya/Resources/Archery");
            AssetDatabase.Refresh();
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var machine = controller.layers[0].stateMachine;
            const string archer = "Assets/Animations/Player/Combat/Archery/HumanArcher/";
            Configure("Draw", archer + "HumanM@BowShot01 - Load.fbx", machine);
            Configure("Hold", archer + "HumanM@BowShot01 - Hold.fbx", machine);
            Configure("Shoot", archer + "HumanM@BowShot01 - Release.fbx", machine);
            ApplyUpperBody();
            Material("Bow", new Color(.32f, .15f, .055f));
            Material("Fire", new Color(1, .25f, .015f));
            ApplyBrawlerSpeed(controller.layers[0].stateMachine);
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            Debug.Log("ARCHERY_SETUP_PASS: shared draw/shoot states and resources ready.");
        }
        [MenuItem("Tools/Tapasya/Configure Upper Body Archery")]
        public static void ApplyUpperBody()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            const string maskPath = "Assets/Animations/Player/BowUpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (!mask) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, maskPath); }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            foreach (var part in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm,
                AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                mask.SetHumanoidBodyPartActive(part, true);
            var layers = controller.layers;
            int index = System.Array.FindIndex(layers, l => l.name == BowCombat.AnimationLayer);
            if (index < 0) { controller.AddLayer(BowCombat.AnimationLayer); layers = controller.layers; index = layers.Length - 1; }
            var layer = layers[index]; layer.avatarMask = mask; layer.defaultWeight = 0;
            layer.blendingMode = AnimatorLayerBlendingMode.Override;
            var machine = layer.stateMachine;
            var empty = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Empty") ?? machine.AddState("Empty");
            machine.defaultState = empty;
            if (!controller.parameters.Any(p => p.name == BowCombat.SpeedParameter))
                controller.AddParameter(BowCombat.SpeedParameter, AnimatorControllerParameterType.Float);
            foreach (string name in new[] { "Draw", "Hold", "Shoot" })
            {
                var legacy = layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Bow" + name);
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Bow" + name) ?? machine.AddState("Bow" + name);
                if (legacy) state.motion = legacy.motion;
                state.speed = 1; state.speedParameter = BowCombat.SpeedParameter; state.speedParameterActive = true;
                state.writeDefaultValues = false;
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Resources/Archery/" + name + ".asset");
                move.stateName = BowCombat.AnimationLayer + ".Bow" + name; EditorUtility.SetDirty(move);
                if (legacy) layers[0].stateMachine.RemoveState(legacy);
            }
            controller.layers = layers;
            EditorUtility.SetDirty(mask); EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
        }
        private static bool IsBrawler(Motion motion) => motion && (AssetDatabase.GetAssetPath(motion).StartsWith("Assets/Animations/Player/Combat/Unarmed/") ||
            (AssetDatabase.GetAssetPath(motion).StartsWith("Assets/Animations/Player/Combat/Reactions/") && motion.name.StartsWith("Hit_")));
        private static void NormalizeTreeSpeed(BlendTree tree)
        {
            var children = tree.children;
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].motion is BlendTree nested) NormalizeTreeSpeed(nested);
                else if (IsBrawler(children[i].motion)) children[i].timeScale = 1f;
            }
            tree.children = children; EditorUtility.SetDirty(tree);
        }
        private static void ApplyBrawlerSpeed(AnimatorStateMachine machine)
        {
            foreach (var entry in machine.states)
            {
                var state = entry.state;
                if (state.motion is BlendTree tree) NormalizeTreeSpeed(tree);
                else if (IsBrawler(state.motion))
                { state.speed = 1f; EditorUtility.SetDirty(state); }
            }
            foreach (var child in machine.stateMachines) ApplyBrawlerSpeed(child.stateMachine);
            foreach (var guid in AssetDatabase.FindAssets("t:CombatMove", new[] { "Assets/Tapasya/Combat/Unarmed" }))
            {
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>(AssetDatabase.GUIDToAssetPath(guid));
                move.playbackSpeed = 1f; EditorUtility.SetDirty(move);
            }
        }
        private static void Configure(string name, string path, AnimatorStateMachine machine)
        {
            // Keep the package's humanoid mapping and authored loop settings.
            var animation = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Bow" + name);
            if (!state) state = machine.AddState("Bow" + name);
            state.motion = animation; state.speed = 1;
            foreach (var transition in state.transitions) state.RemoveTransition(transition);
            string assetPath = "Assets/Tapasya/Resources/Archery/" + name + ".asset";
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(assetPath);
            if (!move) { move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, assetPath); }
            move.stateName = "Base Layer.Bow" + name; move.playbackSpeed = 1; EditorUtility.SetDirty(move);
            Debug.Log(name + " clip: " + animation.length + "s, humanoid=" + animation.humanMotion);
        }
        private static void Material(string name, Color color)
        {
            string path = "Assets/Tapasya/Resources/Archery/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", color); EditorUtility.SetDirty(material);
        }
    }
}
