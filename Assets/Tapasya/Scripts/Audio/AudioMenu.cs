using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Audio
{
    public static class AudioMenu
    {
        public static void Bind(VisualElement root)
        {
            var settings = root.Q<Button>("settingsButton");
            if (settings == null || settings.userData != null) return;
            settings.userData = true;
            settings.clicked += () => Tapasya.UI.GameSettingsOverlay.Show(root, settings);
            root.RegisterCallback<ClickEvent>(evt => Click(evt.target as VisualElement), TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(evt => Click(evt.target as VisualElement), TrickleDown.TrickleDown);
            root.RegisterCallback<FocusInEvent>(evt =>
            {
                if (evt.target is Button button && button.enabledInHierarchy)
                    GameAudio.Play("UIFocus", Vector3.zero, .12f, true);
            });
        }
        private static void Click(VisualElement element)
        {
            var button = element as Button ?? element?.GetFirstAncestorOfType<Button>();
            if (button != null && button.enabledInHierarchy) GameAudio.Play("UI", Vector3.zero, .25f, true);
        }
    }
}
