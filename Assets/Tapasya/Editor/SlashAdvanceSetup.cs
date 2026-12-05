using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class SlashAdvanceSetup
    {
        public const string SourcePath = "Assets/AnimationArchive/Unused/Player/Combat/Axe/Source/Axe_Heavy_Forward_Source.fbx";
        public const string MovePath = "Assets/Tapasya/Combat/SlashAdvance.asset";
        [MenuItem("Tools/Tapasya/Add Slash Advance Combo")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var importer = AssetImporter.GetAtPath(SourcePath) as ModelImporter;
            if (!importer) throw new InvalidOperationException("Slash Advance animation is missing.");
            SharedPlayerAvatarSetup.Configure(importer);
            importer.importCameras = false; importer.importLights = false;
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = false; c.loopPose = false;
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
            }
            importer.clipAnimations = clips; importer.SaveAndReimport();
            AxeHeavyForwardInPlaceSetup.Apply();
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AxeHeavyForwardInPlaceSetup.ClipPath);
            var avatar = importer.sourceAvatar;
            if (!avatar || !avatar.isHuman || !avatar.isValid) throw new InvalidOperationException("Slash Advance could not generate a valid Humanoid avatar.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ShastraAnimationSetup.ControllerPath);
            var root = controller.layers[0].stateMachine;
            var combat = root.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            var state = combat.states.FirstOrDefault(s => s.state.name == "SlashAdvance").state;
            if (!state) state = combat.AddState("SlashAdvance", new Vector3(500, 300));
            state.motion = clip; state.speed = 1f;
            // Keep basic axe attacks at their original clip speed.
            var lightNames = new[] { "Light1", "Light2", "Light3", "Heavy" };
            for (int i = 0; i < lightNames.Length; i++)
            {
                var existing = combat.states.First(s => s.state.name == lightNames[i]).state;
                existing.speed = 1f; EditorUtility.SetDirty(existing);
            }
            if (state.transitions.Length == 0)
            {
                var exit = state.AddTransition(root.defaultState);
                exit.hasExitTime = false; exit.hasFixedDuration = true; exit.duration = .08f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive");
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatBlock");
            }
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(MovePath);
            if (!move)
            {
                move = ScriptableObject.CreateInstance<CombatMove>(); AssetDatabase.CreateAsset(move, MovePath);
                move.hitStart = .14f; move.hitEnd = .82f; move.comboStart = .82f; move.comboEnd = .92f;
            }
            move.name = "SlashAdvance"; move.stateName = "Base Layer.Combat.AxeHeavyForward";
            move.damage = 36; move.dualAxes = false; move.unblockable = false; move.inPlace = true;
            move.knockbackDistance = .9f; move.knockbackDuration = .2f;
            move.cooldown = .25f;
            var shader = Shader.Find("Tapasya/Blade Slash");
            if (!shader) throw new InvalidOperationException("Blade slash shader has not imported.");
            const string materialPath = "Assets/Tapasya/Resources/AxeSlash.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
            material.shader = shader; EditorUtility.SetDirty(material);
            var players = UnityEngine.Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None);
            foreach (var player in players) { Undo.RecordObject(player, "Add Slash Advance combo"); Assign(player, move); PrefabUtility.RecordPrefabInstancePropertyModifications(player); }
            const string prefabPath = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var player = prefab.GetComponent<ShastraCombatController>();
                if ((player.attackCombos == null || player.attackCombos.Length == 0) && players.Length > 0)
                    player.attackCombos = players[0].attackCombos;
                Assign(player, move); PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            EditorUtility.SetDirty(move); EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            foreach (var scene in players.Select(p => p.gameObject.scene).Distinct()) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            Debug.Log("SLASH_SETUP_PASS: LHH = Light -> Heavy -> saved forward-heavy clip at 1x; authored clip and existing timing preserved.");
        }
        static void Assign(ShastraCombatController player, CombatMove move)
        {
            var combos = (player.attackCombos ?? Array.Empty<ShastraCombatController.AttackCombo>()).Where(c => c != null && c.sequence != "LHH").ToList();
            combos.Add(new ShastraCombatController.AttackCombo { name = "Twin-axe advance", sequence = "LHH", moves = new[] { player.lightCombo[0], player.heavy, move } });
            player.attackCombos = combos.ToArray(); EditorUtility.SetDirty(player);
        }
    }
}
