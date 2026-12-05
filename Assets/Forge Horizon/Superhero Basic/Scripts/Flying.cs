using UnityEngine;
using StarterAssets;

namespace ForgeHorizon
{
    [DefaultExecutionOrder(1000)]
    public class Flying : MonoBehaviour
    {
        private SuperheroBasicInputState flyInput; // starterassetsinputs component
        private Camera mainCamera; // main camera
        private Animator animator; // animator component
        private CharacterController characterController; // charactercontroller component
        private SuperheroBasicMovementIntegration movementOverride; // external starter assets bridge

        [Header("Runtime State")]
        public bool isFloating; // track whether or not player is floating
        public bool isFlying; // track whether or not player is flying

        [Header("Flying")]
        [SerializeField] private float flyHorizontalSpeed = 50f; // horizontal flying speed
        [SerializeField] private float flyVerticalSpeed = 50f; // vertical flying speed
        private float flyAnimationLerpSpeed = 5f; // speed at which flying animations transition
        private float flyMovementLerpSpeed = 5f; // smooth transition speed for movement
        private Vector3 smoothMoveDirection = Vector3.zero; // smoothed movement direction
        private float targetSpeed; // speed at which player should move
        private float horizontalFlyInput; // horizontal flying input
        private float verticalFlyInput; // vertical flying input

        [Header("Flight")]
        public float bobbingAmplitude = 0.5f; // amplitude of the bobbing effect
        public float bobbingFrequency = 2f; // frequency of the bobbing effect
        private float bobbingOffset; // offset for the bobbing effect

        private void Awake()
        {
            // initialize components
            flyInput = SuperheroBasicInputState.GetOrAdd(gameObject);
            animator = GetComponent<Animator>();
            characterController = GetComponent<CharacterController>();
            movementOverride = GetComponent<SuperheroBasicMovementIntegration>();
        }

        private void Update()
        {
            // override movement if floating
            if (movementOverride != null && isFloating) movementOverride.RestoreStarterAssetsFrame();

            // handle flying logic
            Fly();
        }

        private void Fly()
        {
            // resolve the camera lazily so late-spawned or retagged cameras still work
            if (mainCamera == null) mainCamera = Camera.main;
            // skip if required components are missing
            if (mainCamera == null || animator == null || characterController == null) return;

            // toggle floating on fly input
            if (flyInput.fly)
            {
                isFloating = !isFloating;
                flyInput.fly = false;
            }

            // update floating animation state
            animator.SetBool("Float", isFloating);

            // disable bobbing if not floating
            if (!isFloating)
            {
                isFlying = false;
                smoothMoveDirection = Vector3.zero;
                return;
            }

            // handle bobbing effect
            if (smoothMoveDirection == Vector3.zero)
            {
                bobbingOffset = Mathf.Sin(Time.time * bobbingFrequency) * bobbingAmplitude;
                Vector3 bobbingMotion = new Vector3(0f, bobbingOffset * Time.deltaTime, 0f);
                characterController.Move(bobbingMotion);
            }

            // get flying movement input
            Vector2 input = flyInput.move;

            // get forward and right direction of the camera
            Vector3 cameraForward = mainCamera.transform.forward;
            Vector3 cameraRight = mainCamera.transform.right;

            // ignore vertical axis for movement
            cameraForward.y = 0f;
            cameraRight.y = 0f;

            // fall back to the player heading when looking straight up or down
            if (cameraForward.sqrMagnitude < 0.0001f)
            {
                cameraForward = transform.forward;
                cameraForward.y = 0f;
                if (cameraForward.sqrMagnitude < 0.0001f) cameraForward = Vector3.forward;
                cameraRight = Vector3.Cross(Vector3.up, cameraForward);
            }

            // normalize to keep consistent direction magnitude
            cameraForward.Normalize();
            cameraRight.Normalize();

            // get normalized movement direction
            Vector3 rawMoveDirection = (cameraForward * input.y + cameraRight * input.x).normalized;

            // set flying state based on movement
            isFlying = rawMoveDirection != Vector3.zero;

            // smoothen movement input for animation
            horizontalFlyInput = Mathf.Lerp(horizontalFlyInput, input.x, Time.deltaTime * flyAnimationLerpSpeed);
            verticalFlyInput = Mathf.Lerp(verticalFlyInput, input.y, Time.deltaTime * flyAnimationLerpSpeed);

            // update flying animation states
            animator.SetFloat("HorizontalFly", horizontalFlyInput);
            // update animation value
            animator.SetFloat("VerticalFly", verticalFlyInput);

            // handle flying
            if (isFlying)
            {
                // smoothen normal flying movement
                smoothMoveDirection = Vector3.Lerp(smoothMoveDirection, rawMoveDirection, Time.deltaTime * flyMovementLerpSpeed);

                // use the flying speed
                targetSpeed = flyHorizontalSpeed;

                // handle final vertical flying movement
                Vector3 finalMove = smoothMoveDirection * targetSpeed;
                finalMove.y = (input.y != 0f) ? Mathf.Sign(input.y) * mainCamera.transform.forward.y * flyVerticalSpeed : 0f;

                // move player
                characterController.Move(finalMove * Time.deltaTime);

                // rotate player with camera forward
                Vector3 cameraLook = mainCamera.transform.forward;
                if (cameraLook != Vector3.zero)
                {
                    // calculate target rotation
                    Quaternion targetRotation = Quaternion.LookRotation(cameraLook);
                    // rotate toward the target
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 10f);
                }
            }
            else
            {
                // stop movement if not flying
                smoothMoveDirection = Vector3.zero;

                // return upright if idle
                Quaternion currentRotation = transform.rotation;
                // calculate upright rotation
                Quaternion uprightRotation = Quaternion.Euler(0f, currentRotation.eulerAngles.y, 0f);
                // rotate toward the target
                transform.rotation = Quaternion.Slerp(currentRotation, uprightRotation, Time.deltaTime * 5f);
            }
        }
    }
}
