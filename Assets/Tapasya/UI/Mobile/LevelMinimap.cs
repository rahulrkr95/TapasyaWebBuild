using System.Collections.Generic;
using Tapasya.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    // Static editor-baked overview: no second runtime camera or RenderTexture.
    [RequireComponent(typeof(UIDocument))]
    public sealed class LevelMinimap : MonoBehaviour
    {
        public Texture2D overview;
        public Vector2 worldCenter;
        [Min(1)] public float worldSize = 100;
        public string levelLabel = "Level";
        public Transform player;
        VisualElement panel, map;
        Label playerDot;
        EnemyWaveController arena;
        readonly List<LevelMapMarker> markers = new List<LevelMapMarker>();
        readonly List<Label> labels = new List<Label>();
        float nextUpdate;
        public Vector2 MapPosition(Vector3 point) => new Vector2(
            Mathf.Clamp01((point.x - worldCenter.x) / worldSize + .5f),
            Mathf.Clamp01(.5f - (point.z - worldCenter.y) / worldSize));

        void Start()
        {
            if (!player) player = FindFirstObjectByType<ShastraCombatController>()?.transform;
            arena = FindFirstObjectByType<EnemyWaveController>();
            var root = GetComponent<UIDocument>().rootVisualElement;
            panel = new VisualElement { name = "levelMinimap", pickingMode = PickingMode.Ignore };
            panel.AddToClassList("level-minimap");
            panel.style.color = new Color(1, .9f, .7f);
            panel.style.unityFontDefinition = FontDefinition.FromFont(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            var title = new Label(levelLabel + "  ·  N ↑") { pickingMode = PickingMode.Ignore };
            title.AddToClassList("map-heading");
            panel.Add(title);
            map = new VisualElement { name = "mapOverview", pickingMode = PickingMode.Ignore };
            map.AddToClassList("map-overview");
            map.style.backgroundImage = new StyleBackground(overview);
            map.style.overflow = Overflow.Hidden;
            panel.Add(map); (root.Q("safeArea") ?? root).Add(panel);
            RefreshMarkers();
            playerDot = Dot("▲", new Color(.4f, 1, .95f));
            playerDot.style.fontSize = 17; playerDot.style.unityFontStyleAndWeight = FontStyle.Bold;
            playerDot.style.backgroundColor = Color.clear;
            playerDot.style.marginLeft = -7; playerDot.style.marginTop = -8;
            UpdatePositions();
        }

        Label Dot(string text, Color color)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute; label.style.color = color;
            label.style.fontSize = 10; label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.backgroundColor = new Color(.02f, .035f, .035f, .8f);
            map.Add(label); return label;
        }
        public void RefreshMarkers()
        {
            if (map == null) return;
            foreach (var label in labels) label.RemoveFromHierarchy();
            labels.Clear(); markers.Clear();
            foreach (var marker in FindObjectsByType<LevelMapMarker>(FindObjectsSortMode.None))
                if (marker.gameObject.scene == gameObject.scene)
                { markers.Add(marker); labels.Add(Dot("• " + marker.label, marker.color)); }
        }
        void Update()
        {
            if (Time.unscaledTime < nextUpdate || map == null) return;
            nextUpdate = Time.unscaledTime + .1f;
            bool show = !arena || !arena.IsAwayFromForest;
            panel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            UpdatePositions();
        }
        void Place(Label label, Vector3 point)
        {
            var uv = MapPosition(point);
            label.style.left = Mathf.Clamp(uv.x * map.contentRect.width, 0, Mathf.Max(0, map.contentRect.width - 18));
            label.style.top = Mathf.Clamp(uv.y * map.contentRect.height, 0, Mathf.Max(0, map.contentRect.height - 18));
        }
        void UpdatePositions()
        {
            if (player && playerDot != null)
            {
                Place(playerDot, player.position);
                playerDot.style.rotate = new Rotate(new Angle(player.eulerAngles.y, AngleUnit.Degree));
            }
            for (int i = 0; i < markers.Count; i++)
            {
                var marker = markers[i];
                labels[i].style.display = marker && marker.isActiveAndEnabled ? DisplayStyle.Flex : DisplayStyle.None;
                if (marker) { labels[i].text = "• " + marker.label; labels[i].style.color = marker.color; Place(labels[i], marker.transform.position); }
            }
        }
        void OnDestroy() { panel?.RemoveFromHierarchy(); }
    }
}
