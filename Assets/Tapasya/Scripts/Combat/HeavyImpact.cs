using UnityEngine;

namespace Tapasya.Combat
{
    // A single shared hold prevents a cleaving swing from stacking pauses per victim.
    public sealed class HeavyImpact : MonoBehaviour
    {
        const float HoldScale = .025f;
        static HeavyImpact instance;
        float restoreScale, until, nextImpact;
        public static int ImpactCount { get; private set; }
        public bool Holding { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; ImpactCount = 0; }

        public static void Connect()
        {
            if (Time.timeScale <= 0) return;
            if (!instance) instance = new GameObject("Heavy impact timing").AddComponent<HeavyImpact>();
            if (Time.unscaledTime < instance.nextImpact) return;
            instance.nextImpact = Time.unscaledTime + .18f;
            instance.restoreScale = Time.timeScale;
            instance.until = Time.unscaledTime + .085f;
            instance.Holding = true;
            Time.timeScale = HoldScale;
            ImpactCount++;
        }

        void Update()
        {
            if (Holding && Time.unscaledTime >= until) Restore();
        }

        public static void Release() { if (instance) instance.Restore(); }

        static bool IsHoldingTime => instance && instance.Holding && Mathf.Approximately(Time.timeScale, HoldScale);
        internal static float GameplayScale => IsHoldingTime ? instance.restoreScale : Time.timeScale;

        internal static void ChangeGameplayScale(float expected, float scale)
        {
            if (!Mathf.Approximately(GameplayScale, expected)) return;
            if (IsHoldingTime) instance.restoreScale = scale;
            else Time.timeScale = scale;
        }

        void Restore()
        {
            // A pause menu or another time owner takes precedence over our hold.
            if (Holding && Mathf.Approximately(Time.timeScale, HoldScale)) Time.timeScale = restoreScale;
            Holding = false;
        }
        void OnDisable() { Restore(); }
        void OnDestroy() { Restore(); if (instance == this) instance = null; }
    }
}
