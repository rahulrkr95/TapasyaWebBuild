using System.Reflection;
using StarterAssets;
using UnityEngine;

namespace ForgeHorizon
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ThirdPersonController))]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(StarterAssetsInputs))]
    public sealed class SuperheroBasicMovementIntegration : MonoBehaviour
    {
        private CharacterController characterController; // charactercontroller component
        private StarterAssetsInputs starterInputs; // starterassetsinputs component
        private Flying flying; // flying component
        private Transform cachedTransform; // cached transform
        private ThirdPersonController thirdPerson; // starter assets controller
        private FieldInfo verticalVelocityField; // starter assets private vertical velocity

        private Vector3 framePosition; // saved frame position
        private Quaternion frameRotation; // saved frame rotation
        private Vector2 savedMove; // saved movement input
        private bool savedJump; // saved jump input
        private bool savedSprint; // saved sprint input
        private bool inputSuppressed; // track whether input is suppressed
        private bool snapshotValid; // track whether frame snapshot is valid

        private void Awake()
        {
            // initialize components
            characterController = GetComponent<CharacterController>();
            starterInputs = GetComponent<StarterAssetsInputs>();
            flying = GetComponent<Flying>();

            // cache the player transform
            cachedTransform = transform;

            // find starter assets vertical velocity so gravity does not build up while floating
            thirdPerson = GetComponent<ThirdPersonController>();
            if (thirdPerson != null) verticalVelocityField = typeof(ThirdPersonController).GetField("_verticalVelocity", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        private void Update()
        {
            // check if superhero movement owns this frame
            snapshotValid = OwnsLocomotion();
            // skip if the frame snapshot is invalid
            if (!snapshotValid) return;

            // store the frame position
            framePosition = cachedTransform.position;
            // store the frame rotation
            frameRotation = cachedTransform.rotation;

            // store and suppress starter assets input
            if (starterInputs != null)
            {
                // store the movement input
                savedMove = starterInputs.move;
                // store the jump input
                savedJump = starterInputs.jump;
                // store the sprint input
                savedSprint = starterInputs.sprint;
                // disable starter assets movement input
                starterInputs.move = Vector2.zero;
                // disable starter assets jump input
                starterInputs.jump = false;
                // disable starter assets sprint input
                starterInputs.sprint = false;
                // track suppressed starter assets input
                inputSuppressed = true;
            }
        }

        public void RestoreStarterAssetsFrame()
        {
            // restore starter assets input
            RestoreInputs();
            // skip if the frame snapshot is invalid
            if (!snapshotValid || cachedTransform == null) return;

            // calculate frame position correction
            Vector3 correction = framePosition - cachedTransform.position;
            if (characterController != null && characterController.enabled && correction.sqrMagnitude > 0.00000001f) characterController.Move(correction);

            // clear accumulated starter assets fall speed
            if (verticalVelocityField != null && verticalVelocityField.FieldType == typeof(float)) verticalVelocityField.SetValue(thirdPerson, 0f);

            // restore the player rotation
            cachedTransform.rotation = frameRotation;
            // clear the frame snapshot
            snapshotValid = false;
        }

        private bool OwnsLocomotion()
        {
            return flying != null && flying.isFloating;
        }

        private void RestoreInputs()
        {
            // skip if starter assets input was not suppressed
            if (!inputSuppressed || starterInputs == null) return;
            // restore the movement input
            starterInputs.move = savedMove;
            // restore the jump input
            starterInputs.jump = savedJump;
            // restore the sprint input
            starterInputs.sprint = savedSprint;
            // clear suppressed input state
            inputSuppressed = false;
        }

        private void OnDisable()
        {
            // restore starter assets input
            RestoreInputs();
            // clear the frame snapshot
            snapshotValid = false;
        }
    }
}
