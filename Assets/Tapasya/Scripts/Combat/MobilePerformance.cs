using UnityEngine;
namespace Tapasya.Combat
{
    public static class MobilePerformance
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Configure()
        {
            if (!Application.isMobilePlatform) return;
            QualitySettings.SetQualityLevel(0, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }
    }
}
