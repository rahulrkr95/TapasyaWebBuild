using System;
using Tapasya.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Tapasya.TechTree
{
    /// <summary>Shared modal UI. The caller owns pausing and restoring its screen.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TechTreeController))]
    public sealed class TechTreeOverlay : MonoBehaviour
    {
        private static TechTreeOverlay current;
        private VisualElement host;
        private bool hostWasEnabled;
        private Action onClosed;
        private TechTreeController controller;
        private bool sceneResident;
        public static bool IsOpen => current != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { current = null; }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>()?.rootVisualElement;
            if (!Application.IsPlaying(gameObject) && GetComponent<TechTreeController>().startHidden && root != null)
                root.style.display = DisplayStyle.None;
        }

        public static bool Show(VisualElement hostRoot, Action closed = null, bool combosOnly = false, ShastraCombatController combat = null)
        {
            if (current) return false;
            var instance = FindFirstObjectByType<TechTreeOverlay>();
            bool resident = instance != null;
            if (!instance)
            {
                var prefab = Resources.Load<GameObject>("TechTreeOverlay");
                if (!prefab) { Debug.LogError("Tech Tree overlay prefab missing. Run Tools > Tapasya > Tech Tree > Create or Validate Preview."); return false; }
                instance = Instantiate(prefab).GetComponent<TechTreeOverlay>();
            }
            instance.sceneResident = resident;
            current = instance;
            instance.host = hostRoot;
            instance.hostWasEnabled = hostRoot == null || hostRoot.enabledSelf;
            instance.onClosed = closed;
            hostRoot?.SetEnabled(false);
            instance.controller = instance.GetComponent<TechTreeController>();
            instance.controller.Closed += instance.Dismiss;
            instance.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.Flex;
            instance.controller.SetView(combosOnly, combat);
            instance.controller.Open();
            return true;
        }

        public static void Close() { if (current) current.controller.Close(); }

        private void Update()
        {
            if (current != this) return;
            if ((Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) ||
                (Gamepad.current?.startButton.wasPressedThisFrame ?? false)) Close();
        }

        private void Dismiss()
        {
            Release();
            if (sceneResident)
            {
                GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
                return;
            }
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Release()
        {
            if (controller != null) controller.Closed -= Dismiss;
            if (host != null) { host.SetEnabled(hostWasEnabled); host = null; }
            if (current == this) current = null;
            var callback = onClosed; onClosed = null; callback?.Invoke();
        }

        private void OnDestroy() { Release(); }
    }
}
