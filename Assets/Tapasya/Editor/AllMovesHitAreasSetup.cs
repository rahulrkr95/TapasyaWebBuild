using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class AllMovesHitAreasSetup
    {
        const string TargetShowcaseRequest = "Tools/record-target-attack-showcase.request";
        const string MegaShowcaseRequest = "Tools/record-mega-attack-showcase.request";
        const string Request = "Tools/record-all-moves.request";
        const string ChangedMovesRequest = "Tools/record-changed-moves.request";
        const string TopDownRequest = "Tools/record-top-down-moves.request";
        static AllMovesHitAreasSetup() { EditorApplication.update += TryStartPending; }
        static void TryStartPending()
        {
            bool showcase = File.Exists(TargetShowcaseRequest);
            bool mega = File.Exists(MegaShowcaseRequest);
            bool changedMoves = File.Exists(ChangedMovesRequest);
            bool topDown = File.Exists(TopDownRequest);
            if ((!mega && !showcase && !changedMoves && !topDown && !File.Exists(Request)) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return;
            if (mega || topDown || showcase)
            {
                string[] range = File.ReadAllText(mega ? MegaShowcaseRequest : showcase ? TargetShowcaseRequest : TopDownRequest).Trim().Split(':');
                if (int.TryParse(range[0], out int firstMove))
                    SessionState.SetInt("AllAttacks.ReviewStartIndex", firstMove);
                if (range.Length >= 2 && int.TryParse(range[1], out int endMove))
                    SessionState.SetInt("AllAttacks.ReviewEndIndex", endMove);
                if (mega && range.Length == 3 && int.TryParse(range[2], out int frameOffset))
                    SessionState.SetInt("AllAttacks.ShowcaseFrameOffset", frameOffset);
            }
            File.Delete(mega ? MegaShowcaseRequest : showcase ? TargetShowcaseRequest : topDown ? TopDownRequest : changedMoves ? ChangedMovesRequest : Request);
            try { if (mega) RecordMegaThirdPerson(); else Record(changedMoves && !topDown && !showcase, topDown && !showcase, showcase); }
            catch (Exception error) { Directory.CreateDirectory("Artifacts/AllMovesHitAreas"); File.WriteAllText("Artifacts/AllMovesHitAreas/start-error.txt", error.ToString()); Debug.LogException(error); }
        }
        [MenuItem("Tools/Tapasya/Record Current Arena Attacks With Hitboxes")]
        public static void Record() => Record(false);

        [MenuItem("Tools/Tapasya/Record Single and Group Attack Showcase")]
        public static void RecordTargetShowcase() => Record(false, showcase: true);

        [MenuItem("Tools/Tapasya/Record Mega Showcase (Isometric)")]
        public static void RecordMegaIsometric() => Record(false, topDown: true, showcase: true, mega: true);

        [MenuItem("Tools/Tapasya/Record Mega Showcase (Third Person)")]
        public static void RecordMegaThirdPerson() => Record(false, showcase: true, mega: true);

        private static void Record(bool changedMoves, bool topDown = false, bool showcase = false, bool mega = false)
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) throw new InvalidOperationException("Stop Play Mode and finish compilation first.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene before starting the recording.");
            EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
            SessionState.SetString("AllAttacks.Focus", "ReviewAll");
            SessionState.SetBool("AllAttacks.TopDown", topDown);
            SessionState.SetBool("AllAttacks.ChangedMoves", changedMoves);
            SessionState.SetBool("AllAttacks.TargetShowcase", showcase);
            SessionState.SetBool("AllAttacks.MegaShowcase", mega);
            SessionState.SetBool("AllAttacks.Record", true);
            Application.runInBackground = true;
            EditorApplication.isPlaying = true;
        }
    }
}
