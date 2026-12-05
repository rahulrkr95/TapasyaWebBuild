using Tapasya.Combat;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEditor.Animations;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class AllAttacksRecordingMenu
    {
        static AllAttacksRecordingMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("AllAttacks.Record", false)) return;
                SessionState.SetBool("AllAttacks.Record", false);
                new GameObject("Transient All Attacks Recorder").AddComponent<AllAttacksRecording>();
            };
        }
        [MenuItem("Tools/Tapasya/Record All Attacks With Hitboxes")]
        public static void Record()
        {
            SessionState.SetString("AllAttacks.Focus", "");
            Begin();
        }
        [MenuItem("Tools/Tapasya/Record Judgment With Hitboxes")]
        public static void RecordJudgment()
        {
            SessionState.SetString("AllAttacks.Focus", "Judgment");
            Begin();
        }
        public static void RecordProps()
        {
            SessionState.SetString("AllAttacks.Focus", "Props");
            Begin();
        }
        static void Begin()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play mode first.");
            SimpleUnarmedSetup.Apply();
            AttackDamageWindowAudit.ApplyWindows();
            EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
            SessionState.SetBool("AllAttacks.Record", true);
            Application.runInBackground = true;
            EditorApplication.isPlaying = true;
        }
    }
    public static class SimpleUnarmedSetup
    {
        [MenuItem("Tools/Tapasya/Configure Unarmed Combo")]
        public static void Apply()
        {
            var style = Resources.Load<CombatStyle>("CombatStyles/BareFists");
            const string moves = "Assets/Tapasya/Combat/Unarmed/";
            var punch = AssetDatabase.LoadAssetAtPath<CombatMove>(moves + "FistHook.asset");
            var returnPunch = AssetDatabase.LoadAssetAtPath<CombatMove>(moves + "FistHookReturn.asset");
            var knee = AssetDatabase.LoadAssetAtPath<CombatMove>(moves + "FistKnee.asset");
            var heavy = AssetDatabase.LoadAssetAtPath<CombatMove>(moves + "FistRoundhouse.asset");
            style.lightCombo = new[] { punch, returnPunch, knee };
            style.heavy = heavy;
            style.attackCombos = System.Array.Empty<ShastraCombatController.AttackCombo>();
            style.counter = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Combat/CounterKick.asset");
            style.counterAlternative = null;
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var states = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<AnimatorState>().ToArray();
            const string martial = "Assets/Animations/Player/Combat/Unarmed/MartialArt/";
            SetClip(states, "FistHook", martial + "Atk_P_1.fbx");
            SetClip(states, "FistHookReturn", martial + "Atk_P_2.fbx");
            SetClip(states, "FistKnee", martial + "Atk_P_3.fbx");
            SetClip(states, "FistRoundhouse", martial + "Atk_K_2.fbx");
            SetClip(states, "FistRoundhouseReturn", martial + "Atk_K_1.fbx");
            SetClip(states, "CounterKick", CounterAnimationSetup.KickPath);
            knee.hitBone = HumanBodyBones.RightHand;
            knee.bodyHitCenter = Vector3.zero;
            knee.bodyHitHalfExtents = new Vector3(.085f, .09f, .11f);
            knee.hitStart = .25f; knee.hitEnd = .65f;
            heavy.hitStart = .34f; heavy.hitEnd = .52f;
            heavy.hitBone = HumanBodyBones.RightFoot;
            heavy.bodyHitCenter = Vector3.zero;
            heavy.bodyHitHalfExtents = new Vector3(.23f, .23f, .30f);
            returnPunch.bodyHitHalfExtents = new Vector3(.085f, .09f, .11f);
            EditorUtility.SetDirty(returnPunch);
            EditorUtility.SetDirty(knee);
            EditorUtility.SetDirty(heavy);
            EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
        }
        static void SetClip(AnimatorState[] states, string name, string path)
        {
            var state = states.First(s => s.name == name);
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            state.motion = clip;
            state.mirror = false;
            EditorUtility.SetDirty(state);
        }
    }
}
