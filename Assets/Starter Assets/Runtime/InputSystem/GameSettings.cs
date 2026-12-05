using UnityEngine;

namespace Tapasya
{
    public static class GameSettings
    {
        public static float GameplayOrthographicSize => 3.6f;

        public static bool InvertCameraX => PlayerPrefs.GetInt("Tapasya.InvertCameraX", 0) != 0;
        public static bool InvertCameraY => PlayerPrefs.GetInt("Tapasya.InvertCameraY", 0) != 0;

        public static void SetCameraInversion(bool horizontal, bool vertical)
        {
            PlayerPrefs.SetInt("Tapasya.InvertCameraX", horizontal ? 1 : 0);
            PlayerPrefs.SetInt("Tapasya.InvertCameraY", vertical ? 1 : 0);
        }
    }
}
