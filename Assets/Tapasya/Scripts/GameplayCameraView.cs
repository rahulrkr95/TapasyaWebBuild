using StarterAssets;
using UnityEngine.InputSystem;
using Tapasya.NPC;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tapasya
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]
    public sealed class GameplayCameraView : MonoBehaviour
    {
        [SerializeField] private bool isometric = true;
        [SerializeField] private float heading = 45f;
        [SerializeField] private float pitch = 35.264f;
        [SerializeField, Min(0f)] private float pitchRange = 20f;
        [FormerlySerializedAs("orthographicSize")]
        [SerializeField, Min(0f)] private float orthographicSizeOverride;
        [SerializeField] private CinemachineCamera sceneCamera;
        [SerializeField] private CinemachineCamera thirdPersonCamera;

        public float OrthographicSize => orthographicSizeOverride > 0f
            ? orthographicSizeOverride : GameSettings.GameplayOrthographicSize;
        public bool IsIsometric { get; private set; }
        public bool CanSwitchView => orbit && thirdPersonCamera && thirdPersonCamera.isActiveAndEnabled;

        private ThirdPersonController player;
        private CinemachineCamera isometricCamera;
        private CinemachineBrain brain;
        private CinemachineOrbitalFollow orbit;
        private StarterAssetsInputs movementInput;
        private PlayerInput playerInput;
        private CinemachineBrain.LensModeOverrideSettings previousLensMode;
        private bool previousOrthographic;
        private float previousOrthographicSize;
        private bool initialized;

        private void Start()
        {
            if (!isometric) return;

            foreach (var input in FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
            {
                if (input.gameObject.scene == gameObject.scene && input.TryGetComponent(out player))
                {
                    playerInput = input;
                    break;
                }
            }

            var output = Camera.main;
            if (!player || !output || !output.TryGetComponent(out brain))
            {
                if (sceneCamera) sceneCamera.enabled = false;
                Debug.LogError("Isometric gameplay requires a player and a Main Camera with a Cinemachine Brain.", this);
                return;
            }

            movementInput = player.GetComponent<StarterAssetsInputs>();
            const float orbitRadius = 25f;
            var targetOffset = Vector3.up * 1.2f;
            var rotation = Quaternion.Euler(pitch, heading, 0);
            var offset = targetOffset - rotation * Vector3.forward * orbitRadius;
            var rig = sceneCamera;
            if (!rig)
            {
                var fallback = new GameObject("Isometric Camera");
                fallback.transform.SetParent(transform);
                rig = fallback.AddComponent<CinemachineCamera>();
            }
            var cameraObject = rig.gameObject;
            isometricCamera = rig;
            cameraObject.transform.SetPositionAndRotation(player.transform.position + offset, rotation);
            rig.Priority = 20;
            rig.Follow = player.transform;
            var lens = LensSettings.FromCamera(output);
            lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize = OrthographicSize;
            rig.Lens = lens;

            orbit = cameraObject.AddComponent<CinemachineOrbitalFollow>();
            orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbit.Radius = orbitRadius;
            orbit.TargetOffset = targetOffset;
            orbit.HorizontalAxis.Value = orbit.HorizontalAxis.ClampValue(heading);
            orbit.VerticalAxis.Range = new Vector2(pitch - pitchRange, pitch + pitchRange);
            orbit.VerticalAxis.Center = pitch;
            orbit.VerticalAxis.Value = pitch;
            var tracking = orbit.TrackerSettings;
            tracking.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            tracking.PositionDamping = new Vector3(.2f, .35f, .2f);
            orbit.TrackerSettings = tracking;

            var impulse = cameraObject.AddComponent<CinemachineImpulseListener>();
            impulse.ChannelMask = -1;
            impulse.Gain = .45f;
            cameraObject.AddComponent<DialogueCameraFocus>();

            previousOrthographic = output.orthographic;
            previousOrthographicSize = output.orthographicSize;
            previousLensMode = brain.LensModeOverride;
            brain.LensModeOverride = new CinemachineBrain.LensModeOverrideSettings
            {
                Enabled = true,
                DefaultMode = LensSettings.OverrideModes.Perspective
            };
            initialized = true;
            ApplyView(true, output);
        }

        public bool TrySwitchView()
        {
            if (!initialized || !CanSwitchView || !player || !brain || !brain.OutputCamera) return false;
            ApplyView(!IsIsometric, brain.OutputCamera);
            return true;
        }

        private void ApplyView(bool useIsometric, Camera output)
        {
            IsIsometric = useIsometric;
            isometricCamera.enabled = useIsometric;
            player.FixedViewHeading = useIsometric ? orbit.HorizontalAxis.Value : (float?)null;

            // Seed the new projection and pose even when the game is paused.
            output.orthographic = useIsometric;
            var activeCamera = useIsometric ? isometricCamera : thirdPersonCamera;
            activeCamera.PreviousStateIsValid = false;
            activeCamera.UpdateCameraState(brain.DefaultWorldUp, -1);
            var state = activeCamera.State;
            output.transform.SetPositionAndRotation(state.GetFinalPosition(), state.GetFinalOrientation());
            output.fieldOfView = state.Lens.FieldOfView;
            if (useIsometric) output.orthographicSize = state.Lens.OrthographicSize;
            brain.ResetState();
        }

        private void Update()
        {
            if (!IsIsometric || !orbit || !player || !movementInput || Time.timeScale <= 0 ||
                player.SuppressCameraRotation || player.LockCameraPosition) return;

            float horizontal = movementInput.look.x;
            float vertical = movementInput.look.y;
            bool hasHorizontal = Mathf.Abs(horizontal) >= .1f;
            bool hasVertical = Mathf.Abs(vertical) >= .1f;
            if (!hasHorizontal && !hasVertical) return;

            float multiplier = playerInput.currentControlScheme == "KeyboardMouse" ? 1f : Time.deltaTime;
            if (hasHorizontal)
                orbit.HorizontalAxis.Value = orbit.HorizontalAxis.ClampValue(orbit.HorizontalAxis.Value +
                    horizontal * multiplier * (GameSettings.InvertCameraX ? -1f : 1f));
            if (hasVertical)
                orbit.VerticalAxis.Value = orbit.VerticalAxis.ClampValue(orbit.VerticalAxis.Value +
                    vertical * multiplier * (GameSettings.InvertCameraY ? -1f : 1f));

            orbit.transform.rotation = Quaternion.Euler(orbit.VerticalAxis.Value, orbit.HorizontalAxis.Value, 0);
            player.FixedViewHeading = orbit.HorizontalAxis.Value;
        }

        private void OnDestroy()
        {
            if (!initialized) return;
            if (player) player.FixedViewHeading = null;
            if (!brain) return;
            brain.LensModeOverride = previousLensMode;
            if (brain.OutputCamera)
            {
                brain.OutputCamera.orthographic = previousOrthographic;
                brain.OutputCamera.orthographicSize = previousOrthographicSize;
            }
        }
    }
}
