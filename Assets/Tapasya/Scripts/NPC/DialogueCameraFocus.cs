using Unity.Cinemachine;
using UnityEngine;

namespace Tapasya.NPC
{
    // Changes only the output state; the player's follow rig and lens remain intact.
    [DisallowMultipleComponent]
    public sealed class DialogueCameraFocus : CinemachineExtension
    {
        public float distance = 2.2f, framingHeight = 1.5f, blendSeconds = .35f;
        Transform speaker, listener;
        float weight;
        bool talking;
        public void Focus(Transform npc, Transform player) { speaker = npc; listener = player; talking = true; }
        public void Release() { talking = false; }
        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize) return;
            weight = Mathf.MoveTowards(weight, talking && speaker && listener ? 1 : 0,
                Mathf.Max(0, deltaTime) / Mathf.Max(.01f, blendSeconds));
            if (!speaker || !listener || weight <= 0) return;
            Vector3 focus = speaker.position + Vector3.up * framingHeight;
            if (state.Lens.Orthographic)
            {
                Vector3 midpoint = (focus + listener.position + Vector3.up * framingHeight) * .5f;
                Vector3 forward = state.RawOrientation * Vector3.forward;
                float depth = Vector3.Dot(midpoint - state.RawPosition, forward);
                state.RawPosition = Vector3.Lerp(state.RawPosition, midpoint - forward * depth, weight);
                var lens = state.Lens;
                float size = Mathf.Max(3f, Vector3.Distance(focus, listener.position + Vector3.up * framingHeight));
                lens.OrthographicSize = Mathf.Lerp(lens.OrthographicSize, Mathf.Min(lens.OrthographicSize, size), weight);
                state.Lens = lens;
                return;
            }
            Vector3 towardPlayer = listener.position - speaker.position; towardPlayer.y = 0;
            if (towardPlayer.sqrMagnitude < .01f) towardPlayer = speaker.forward;
            Vector3 direction = Quaternion.AngleAxis(20, Vector3.up) * towardPlayer.normalized;
            Vector3 desired = focus + direction * distance + Vector3.up * .1f;
            Vector3 offset = desired - focus;
            float clear = offset.magnitude;
            foreach (var hit in Physics.SphereCastAll(focus, .15f, offset.normalized, clear, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(speaker) || hit.transform.IsChildOf(listener)) continue;
                clear = Mathf.Min(clear, Mathf.Max(.15f, hit.distance - .05f));
            }
            state.RawPosition = Vector3.Lerp(state.RawPosition, focus + offset.normalized * clear, weight);
            Vector3 look = focus - state.RawPosition;
            if (look.sqrMagnitude > .001f)
                state.RawOrientation = Quaternion.Slerp(state.RawOrientation, Quaternion.LookRotation(look, Vector3.up), weight);
        }
        void OnDisable() { talking = false; weight = 0; speaker = listener = null; }
    }
}
