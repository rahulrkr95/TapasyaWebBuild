using System.Collections.Generic;
using Tapasya.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    public sealed class GameSettingsOverlay : MonoBehaviour
    {
        private static GameSettingsOverlay current;
        public static bool IsOpen => current != null;
        public static int ClosedFrame { get; private set; } = -1;
        private VisualElement view;
        private Button entry;
        private readonly List<VisualElement> disabled = new List<VisualElement>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { current = null; ClosedFrame = -1; }

        public static void Show(VisualElement root, Button entry)
        {
            if (IsOpen) return;
            var template = Resources.Load<VisualTreeAsset>("GameSettings");
            if (!template) { Debug.LogError("Shared GameSettings layout is missing."); return; }
            current = new GameObject("Game Settings Overlay").AddComponent<GameSettingsOverlay>();
            current.entry = entry;
            current.view = template.CloneTree();
            current.view.AddToClassList("settings-host");
            foreach (var child in root.Children())
                if (child.enabledSelf) { current.disabled.Add(child); child.SetEnabled(false); }
            root.Add(current.view);
            var view = current.view;
            var x = view.Q<Toggle>("invertCameraX");
            var y = view.Q<Toggle>("invertCameraY");
            x.SetValueWithoutNotify(GameSettings.InvertCameraX);
            y.SetValueWithoutNotify(GameSettings.InvertCameraY);
            x.RegisterValueChangedCallback(_ => GameSettings.SetCameraInversion(x.value, y.value));
            y.RegisterValueChangedCallback(_ => GameSettings.SetCameraInversion(x.value, y.value));
            var music = view.Q<Slider>("musicVolume");
            var effects = view.Q<Slider>("effectsVolume");
            music.SetValueWithoutNotify(PlayerPrefs.GetFloat("Tapasya.Music", .5f));
            effects.SetValueWithoutNotify(PlayerPrefs.GetFloat("Tapasya.Effects", .8f));
            void Apply()
            {
                GameAudio.SetVolumes(music.value, effects.value);
                view.Q<Label>("musicValue").text = Mathf.RoundToInt(music.value * 100) + "%";
                view.Q<Label>("effectsValue").text = Mathf.RoundToInt(effects.value * 100) + "%";
            }
            music.RegisterValueChangedCallback(_ => Apply());
            effects.RegisterValueChangedCallback(_ => Apply());
            effects.RegisterCallback<PointerUpEvent>(_ => GameAudio.Play("UI", Vector3.zero, .25f, true));
            Apply();
            view.Q<Button>("closeSettings").clicked += current.Close;
            x.Focus();
        }

        private void Update()
        {
            if (view?.panel == null) { Close(); return; }
            if ((Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) ||
                (Gamepad.current?.startButton.wasPressedThisFrame ?? false) ||
                (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false)) Close();
        }

        private void Close()
        {
            Release();
            Destroy(gameObject);
        }

        private void Release()
        {
            if (current != this) return;
            PlayerPrefs.Save();
            view?.RemoveFromHierarchy();
            foreach (var child in disabled) child.SetEnabled(true);
            disabled.Clear();
            current = null;
            ClosedFrame = Time.frameCount;
            entry?.Focus();
        }

        private void OnDestroy() { Release(); }
    }
}
