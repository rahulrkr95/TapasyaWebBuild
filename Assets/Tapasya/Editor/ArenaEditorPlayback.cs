using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class ArenaEditorPlayback
    {
        private static double fitUntil;
        private static bool IsArena => SceneManager.GetActiveScene().path.StartsWith("Assets/Tapasya/Scenes/");
        static ArenaEditorPlayback()
        {
            EditorApplication.delayCall += ScheduleFit;
            EditorApplication.playModeStateChanged += state =>
            {
                if (!IsArena) return;
                if (state == PlayModeStateChange.EnteredPlayMode) Application.runInBackground = true;
                ScheduleFit();
            };
        }
        private static void ScheduleFit()
        {
            if (!IsArena) return;
            // Layout and DPI initialization can reset zoom after the first few editor ticks.
            // Keep fitting only through startup/reload; the slider remains usable during play.
            fitUntil = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update -= FitStartupView;
            EditorApplication.update += FitStartupView;
            FitStartupView();
        }
        private static void FitStartupView()
        {
            var type = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var minimum = type?.GetProperty("minScale", flags);
            var snap = type?.GetMethod("SnapZoom", flags);
            if (IsArena && minimum != null && snap != null)
                foreach (var view in Resources.FindObjectsOfTypeAll(type))
                {
                    snap.Invoke(view, new object[] { (float)minimum.GetValue(view) });
                    ((EditorWindow)view).Repaint();
                }
            if (EditorApplication.timeSinceStartup >= fitUntil || !IsArena)
                EditorApplication.update -= FitStartupView;
        }
    }
}
