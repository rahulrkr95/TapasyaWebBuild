using System;
using System.Linq;
using Tapasya.Combat;
using Tapasya.TechTree;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class RpgLightCombatSetup
    {
        const string ControllerPath = "Assets/Animations/Player/ShastraCombat.controller";
        const string MoveFolder = "Assets/Tapasya/Combat/Moves/";
        public const string FinisherClipPath = "Assets/Animations/Player/Combat/Parashu/Axe_Combo_ROTATE_STRIKE.anim";

        [MenuItem("Tools/Tapasya/Use RPG Light Attacks and Unlockable Combos")]
        public static string Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var root = controller.layers[0].stateMachine;
            var machine = root.stateMachines.First(s => s.stateMachine.name == "Combat").stateMachine;
            var rising = CopyMove("Assets/Tapasya/Combat/RisingCleave.asset", MoveFolder + "Advancing light.asset");
            var retreat = CopyMove("Assets/Tapasya/Combat/RetreatingCleave.asset", MoveFolder + "Retreating light.asset");
            rising.stateName = "Base Layer.Combat.AxeCounter"; rising.heavyAttack = true;
            retreat.stateName = "Base Layer.Combat.AxeHeavyBack"; retreat.heavyAttack = false;
            rising.playbackSpeed = retreat.playbackSpeed = 1;
            EditorUtility.SetDirty(rising); EditorUtility.SetDirty(retreat);

            ConfigureLight(controller, machine, root, "Light1", "Neutral", "A_3", .18f, .65f);
            ConfigureLight(controller, machine, root, "Light2", "Left", "A_1", .18f, .65f);
            ConfigureLight(controller, machine, root, "Light3", "Right", "A_2", .18f, .65f);
            ConfigureLight(controller, machine, root, "Advancing light", "Forward", "B_3", .20f, .60f);
            ConfigureLight(controller, machine, root, "Retreating light", "Back", "B_2", .28f, .68f);
            ConfigureLight(controller, machine, root, "Left sweeping light", "Left", "A_1", .25f, .62f);
            ConfigureLight(controller, machine, root, "Right sweeping light", "Right", "A_2", .20f, .64f);

            var finisher = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Combat/MountainBreaker.asset");
            var source = ShastraAnimationSetup.Clip("Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Neutral.fbx");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FinisherClipPath);
            if (!clip) { clip = UnityEngine.Object.Instantiate(source); clip.name = "Axe_Combo_MountainBreaker"; AssetDatabase.CreateAsset(clip, FinisherClipPath); }
            var forwardBinding = AnimationUtility.GetCurveBindings(source).First(b => b.type == typeof(Animator) && b.path == "" && b.propertyName == "RootT.z");
            var authored = AnimationUtility.GetEditorCurve(source, forwardBinding);
            float first = authored.Evaluate(0);
            finisher.forwardDisplacement = new AnimationCurve(authored.keys.Select(k => new Keyframe(k.time / source.length, k.value - first,
                k.inTangent * source.length, k.outTangent * source.length)).ToArray());
            AnimationUtility.SetEditorCurve(clip, forwardBinding, AnimationCurve.Constant(0, source.length, first));
            SetState(machine, root, "MountainBreaker", clip);
            finisher.stateName = "Base Layer.Combat.MountainBreaker"; finisher.inPlace = false; finisher.playbackSpeed = 1;
            EditorUtility.SetDirty(clip); EditorUtility.SetDirty(finisher);

            var style = Resources.Load<CombatStyle>("CombatStyles/Axe");
            var light = AssetDatabase.LoadAssetAtPath<CombatMove>(MoveFolder + "Light1.asset");
            var heavy = AssetDatabase.LoadAssetAtPath<CombatMove>(MoveFolder + "Heavy.asset");
            var risingUpgrade = Upgrade(8, "Rising Cleave", "Left click, then E during the combo window. Unleash the former forward-light axe sequence.");
            var retreatUpgrade = Upgrade(9, "Retreating Cleave", "E, then left click during the combo window. Follow a heavy strike with the former backward-light axe attack.");
            var mountainUpgrade = Upgrade(10, "Mountain Breaker", "E, then E during the combo window. Advance with a powerful two-strike axe finisher.");
            style.attackCombos = new[] {
                new ShastraCombatController.AttackCombo { name = "Mountain breaker", sequence = "HH", moves = new[] { heavy, finisher }, requiredUpgrade = mountainUpgrade },
                new ShastraCombatController.AttackCombo { name = "Rising cleave", sequence = "LH", moves = new[] { light, rising }, requiredUpgrade = risingUpgrade },
                new ShastraCombatController.AttackCombo { name = "Retreating cleave", sequence = "HL", moves = new[] { heavy, retreat }, requiredUpgrade = retreatUpgrade }
            };
            EditorUtility.SetDirty(style); EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return "Installed RPG light set; LH/HL/HH Tech Tree combos; HH motor travel " + finisher.forwardDisplacement.Evaluate(1).ToString("F3") + " humanoid-scale units.";
        }

        static CombatMove CopyMove(string destination, string source)
        {
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(destination);
            if (!move) { move = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<CombatMove>(source)); move.name = System.IO.Path.GetFileNameWithoutExtension(destination); AssetDatabase.CreateAsset(move, destination); }
            return move;
        }
        static TechUpgrade Upgrade(int tier, string title, string description)
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<TechUpgrade>($"Assets/Tapasya/UI/TechTree/Data/Shastra{tier:00}.asset");
            upgrade.displayName = title; upgrade.shortDescription = description; upgrade.description = description;
            upgrade.descriptionProvisional = false; EditorUtility.SetDirty(upgrade); return upgrade;
        }
        static void ConfigureLight(AnimatorController controller, AnimatorStateMachine machine, AnimatorStateMachine root,
            string asset, string direction, string candidate, float start, float end)
        {
            string path = "Assets/Animations/Player/Combat/Parashu/Axe_Light_" + (candidate switch { "A_3" => "Neutral", "B_3" => "Forward", "B_2" => "Backward", "A_1" => "Left", "A_2" => "Right", _ => throw new InvalidOperationException("Unknown light clip " + candidate) }) + ".fbx";
            var clip = ShastraAnimationSetup.Clip(path);
            string state = "RpgLight" + direction;
            SetState(machine, root, state, clip);
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(MoveFolder + asset + ".asset");
            move.stateName = "Base Layer.Combat." + state; move.playbackSpeed = 1; move.heavyAttack = false;
            move.inPlace = true; move.useBodyHitbox = false; move.dualAxes = false;
            move.hitStart = start; move.hitEnd = end; move.additionalDamageWindows = Array.Empty<CombatMove.DamageWindow>();
            move.comboStart = Mathf.Max(end, .68f); move.comboEnd = .9f;
            move.forwardDisplacement = new AnimationCurve(); EditorUtility.SetDirty(move);
        }
        static void SetState(AnimatorStateMachine machine, AnimatorStateMachine root, string name, AnimationClip clip)
        {
            var state = machine.states.FirstOrDefault(s => s.state.name == name).state;
            if (!state)
            {
                state = machine.AddState(name);
                var exit = state.AddTransition(root.defaultState); exit.hasExitTime = false; exit.hasFixedDuration = true; exit.duration = .08f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatActive"); exit.AddCondition(AnimatorConditionMode.IfNot, 0, "CombatBlock");
            }
            state.motion = clip; state.speed = 1; state.mirror = false; EditorUtility.SetDirty(state);
        }
    }
}
