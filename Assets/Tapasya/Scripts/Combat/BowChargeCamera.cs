using Unity.Cinemachine;
using UnityEngine;

namespace Tapasya.Combat
{
    [DisallowMultipleComponent]
    public sealed class BowChargeCamera : CinemachineExtension
    {
        internal BowCombat Bow { private get; set; }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !Bow) return;
            float charge = Bow.ChargeEffectStrength;
            if (charge <= 0) return;

            var lens = state.Lens;
            float zoom = 1f - .12f * Mathf.SmoothStep(0, 1, charge);
            if (lens.Orthographic) lens.OrthographicSize *= zoom;
            else lens.FieldOfView *= zoom;
            state.Lens = lens;

            float time = Time.time * 19f;
            float shake = Mathf.Lerp(0f, .24f, charge * charge);
            var jitter = new Vector3(
                Mathf.PerlinNoise(time, 0) - .5f,
                Mathf.PerlinNoise(time, 11) - .5f,
                0);
            state.PositionCorrection += state.RawOrientation * jitter * shake;
        }
    }
}
