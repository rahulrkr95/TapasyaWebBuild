using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class CombatShowcaseRecording
    {
        public static void Record()
        {
            EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
            SessionState.SetString("AllAttacks.Focus", "FullCombat");
            SessionState.SetBool("AllAttacks.Record", true);
            Application.runInBackground = true;
            EditorApplication.isPlaying = true;
        }
    }
}
