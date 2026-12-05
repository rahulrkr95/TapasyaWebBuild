using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class AxeEquipmentSetup
    {
        [MenuItem("Tools/Tapasya/Configure Bow Equip And Unequip")]
        public static void ApplyBow()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var layer = controller.layers.First(l => l.name == BowCombat.AnimationLayer);
            foreach (string action in new[] { "Equip", "Unequip" })
            {
                string file = action == "Equip" ? "Standing Equip Bow" : "Standing Disarm Bow";
                string source = "Assets/AnimationArchive/" + file + ".fbx";
                string path = "Assets/Animations/Player/Equipment/" + file + ".fbx";
                if (AssetDatabase.LoadMainAssetAtPath(source))
                {
                    string error = AssetDatabase.MoveAsset(source, path);
                    if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                }
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (!importer) throw new InvalidOperationException("Missing bow equipment clip: " + path);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importCameras = importer.importLights = false;
                var settings = importer.defaultClipAnimations[0];
                settings.name = "Bow" + action; settings.loopTime = settings.loopPose = false;
                settings.lockRootRotation = settings.lockRootHeightY = settings.lockRootPositionXZ = true;
                settings.keepOriginalPositionY = true;
                importer.clipAnimations = new[] { settings }; importer.SaveAndReimport();
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
                if (!clip.humanMotion) throw new InvalidOperationException("Bow equipment must be humanoid");
                var state = layer.stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Bow" + action) ?? layer.stateMachine.AddState("Bow" + action);
                state.motion = clip; state.speed = 1; state.speedParameter = BowCombat.SpeedParameter;
                state.speedParameterActive = true; state.writeDefaultValues = false;
                string movePath = "Assets/Tapasya/Resources/Archery/" + action + ".asset";
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>(movePath);
                if (!move) { move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, movePath); }
                move.stateName = BowCombat.AnimationLayer + ".Bow" + action; move.playbackSpeed = 1; move.damage = 0;
                EditorUtility.SetDirty(state); EditorUtility.SetDirty(move);
            }
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
        }
        [MenuItem("Tools/Tapasya/Configure Axe Sheathe And Draw")]
        public static void Apply()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var combat = controller.layers[0].stateMachine.stateMachines.First(x => x.stateMachine.name == "Combat").stateMachine;
            Configure(combat, "Standing Disarm Underarm", "SheatheAxe");
            Configure(combat, "Unarmed Equip Underarm", "DrawAxe");
            ApplyUpperBody();
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("AxeEquipmentSetup PASS: archived humanoid clips assigned to SheatheAxe and DrawAxe.");
        }

        [MenuItem("Tools/Tapasya/Configure Upper Body Axe Equipment")]
        public static void ApplyUpperBody()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var combat = controller.layers[0].stateMachine.stateMachines.First(x => x.stateMachine.name == "Combat").stateMachine;
            const string maskPath = "Assets/Animations/Player/EquipmentUpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (!mask) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, maskPath); }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            foreach (var part in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm,
                AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                mask.SetHumanoidBodyPartActive(part, true);
            var layers = controller.layers;
            int index = Array.FindIndex(layers, x => x.name == CombatAnimatorBridge.EquipmentLayer);
            if (index < 0) { controller.AddLayer(CombatAnimatorBridge.EquipmentLayer); layers = controller.layers; index = layers.Length - 1; }
            var layer = layers[index];
            layer.avatarMask = mask; layer.defaultWeight = 0; layer.iKPass = false;
            layer.blendingMode = AnimatorLayerBlendingMode.Override;
            var machine = layer.stateMachine;
            var empty = machine.states.Select(x => x.state).FirstOrDefault(x => x.name == "Empty") ?? machine.AddState("Empty");
            machine.defaultState = empty;
            foreach (string name in new[] { "SheatheAxe", "DrawAxe" })
            {
                var source = combat.states.First(x => x.state.name == name).state;
                var state = machine.states.Select(x => x.state).FirstOrDefault(x => x.name == name) ?? machine.AddState(name);
                state.motion = source.motion; state.speed = 1; state.writeDefaultValues = false;
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Resources/CombatStyles/" + name + ".asset");
                move.stateName = CombatAnimatorBridge.EquipmentLayer + "." + name;
                EditorUtility.SetDirty(move); AssetDatabase.SaveAssetIfDirty(move);
            }
            controller.layers = layers;
            EditorUtility.SetDirty(mask); EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(mask); AssetDatabase.SaveAssetIfDirty(controller);
        }

        static void Configure(AnimatorStateMachine combat, string file, string stateName)
        {
            string source = "Assets/AnimationArchive/" + file + ".fbx";
            string path = "Assets/Animations/Player/Equipment/" + file + ".fbx";
            if (AssetDatabase.LoadMainAssetAtPath(source))
            {
                string error = AssetDatabase.MoveAsset(source, path);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!importer) throw new InvalidOperationException("Missing equipment animation: " + path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importCameras = importer.importLights = false;
            var clips = importer.defaultClipAnimations;
            if (clips.Length == 0) throw new InvalidOperationException("No animation in " + path);
            var settings = clips[0];
            settings.name = stateName;
            settings.loopTime = settings.loopPose = false;
            settings.lockRootRotation = settings.lockRootHeightY = settings.lockRootPositionXZ = true;
            settings.keepOriginalPositionY = true;
            importer.clipAnimations = new[] { settings };
            importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (!model || !avatar || !avatar.isValid || !avatar.isHuman || clip.length <= 0)
                throw new InvalidOperationException("Invalid humanoid equipment animation: " + path);
            var state = combat.states.First(s => s.state.name == stateName).state;
            state.motion = clip;
            state.speed = 1;
            EditorUtility.SetDirty(state);
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Resources/CombatStyles/" + stateName + ".asset");
            move.playbackSpeed = 1;
            EditorUtility.SetDirty(move);
        }
    }
}
