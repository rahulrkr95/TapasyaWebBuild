using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgeHorizon
{
    [DefaultExecutionOrder(-50)] // resolve input before the flying script reads it
    [DisallowMultipleComponent]
    public sealed class SuperheroBasicInputState : MonoBehaviour
    {
        public bool fly; // fly input state
        private bool actionReceived; // true once the Fly input action has fired
        public Vector2 move; // movement input

        public static SuperheroBasicInputState GetOrAdd(GameObject target)
        {
            // skip if target is missing
            if (target == null) return null;
            // get superhero basic input state component
            var state = target.GetComponent<SuperheroBasicInputState>();
            // return the component
            return state != null ? state : target.AddComponent<SuperheroBasicInputState>();
        }

        private void Update()
        {
            // get current keyboard
            var keyboard = Keyboard.current;

            // toggle flying with the fly key
            // fallback only when the Fly input action is not installed or delivering input
            if (!actionReceived && keyboard != null && keyboard.fKey.wasPressedThisFrame) fly = true;
        }

        public void FlyInput(bool value)
        {
            // only latch presses so a release cannot cancel an unconsumed toggle
            if (!value) return;
            actionReceived = true;
            fly = true;
        }
        public void MoveInput(Vector2 value) => move = value;

        public void OnFly(InputValue value) => FlyInput(value.isPressed);
        public void OnMove(InputValue value) => MoveInput(value.Get<Vector2>());
    }
}
