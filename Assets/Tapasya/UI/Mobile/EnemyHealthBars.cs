using System.Collections.Generic;
using Tapasya.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class EnemyHealthBars : MonoBehaviour
    {
        [Min(1)] public float maximumDistance = 30;
        public LayerMask obstructionLayers = ~0;
        private sealed class Bar
        {
            public EnemyAI enemy;
            public VisualElement root, fill;
            public float nextVisibilityCheck;
            public bool unobstructed;
            public float ratio = -1;
        }
        private readonly List<Bar> bars = new List<Bar>();
        private VisualElement layer;
        private bool capacityWarning;
        private Camera view;
        private ShastraCombatController player;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private void OnEnable()
        {
            var authoredLayer = GetComponent<UIDocument>().rootVisualElement.Q("enemyHealthBars");
            if (authoredLayer == null)
            {
                Debug.LogError("Enemy health-bar slots are missing from the assigned UI layout.", this);
                return;
            }
            if (layer != authoredLayer)
            {
                layer = authoredLayer;
                bars.Clear();
                foreach (var element in layer.Children())
                    if (element.ClassListContains("enemy-health-bar"))
                        bars.Add(new Bar { root = element, fill = element.Q("fill") });
            }
            capacityWarning = false;
        }
        private void LateUpdate()
        {
            if (layer == null || layer.panel == null) return;
            if (!view || !view.isActiveAndEnabled) view = Camera.main;
            if (!view) return;
            if (!player) player = FindFirstObjectByType<ShastraCombatController>();
            var targeting = player ? player.GetComponent<CombatTargeting>() : null;
            var axe = player ? player.GetComponent<ParashuRecall>() : null;
            var target = targeting ? targeting.ActiveTarget : null;
            bool throwReady = axe && axe.IsThrowReady(target);
            foreach (var bar in bars)
                if (!bar.enemy || !bar.enemy.isActiveAndEnabled || bar.enemy.Health.IsDead)
                {
                    bar.enemy = null;
                    bar.root.AddToClassList("hidden");
                }
            var enemies = EnemyAI.ActiveEnemies;
            foreach (var enemy in enemies)
            {
                if (!enemy || !enemy.isActiveAndEnabled || enemy.Health.IsDead) continue;
                bool found = false;
                foreach (var bar in bars) if (bar.enemy == enemy) { found = true; break; }
                if (found) continue;
                Bar slot = null;
                foreach (var bar in bars) if (!bar.enemy) { slot = bar; break; }
                if (slot == null)
                {
                    if (!capacityWarning)
                    {
                        Debug.LogWarning("Not enough authored enemy health-bar slots. Increase the slot count in ShastraMobileControls.uxml for this arena.", this);
                        capacityWarning = true;
                    }
                    continue;
                }
                slot.enemy = enemy; slot.nextVisibilityCheck = 0; slot.ratio = -1; slot.unobstructed = false;
            }
            foreach (var bar in bars)
            {
                var enemy = bar.enemy;
                bool visible = enemy && enemy.isActiveAndEnabled && !enemy.Health.IsDead;
                Vector3 anchor = visible ? enemy.transform.position + Vector3.up * 2.05f : Vector3.zero;
                Vector3 viewport = view.WorldToViewportPoint(anchor);
                visible &= viewport.z > view.nearClipPlane && viewport.x > 0 && viewport.x < 1 && viewport.y > 0 && viewport.y < 1 && (anchor - view.transform.position).sqrMagnitude <= maximumDistance * maximumDistance;
                if (visible && Time.unscaledTime >= bar.nextVisibilityCheck)
                {
                    bar.nextVisibilityCheck = Time.unscaledTime + .12f;
                    Vector3 ray = enemy.transform.position + Vector3.up * 1.2f - view.transform.position;
                    int count = Physics.RaycastNonAlloc(view.transform.position, ray.normalized, hits, ray.magnitude, obstructionLayers, QueryTriggerInteraction.Ignore);
                    bar.unobstructed = count < hits.Length;
                    for (int i = 0; i < count && bar.unobstructed; i++)
                    {
                        Transform hit = hits[i].transform;
                        if ((hit.name == "Cavern roof" || hit.name == "Cavern ceiling rock") &&
                            hit.TryGetComponent<Renderer>(out var cover) && cover.forceRenderingOff) continue;
                        if (hit.IsChildOf(enemy.transform) || (enemy.target && hit.IsChildOf(enemy.target.transform))) continue;
                        bar.unobstructed = false;
                    }
                }
                visible &= bar.unobstructed;
                bar.root.EnableInClassList("hidden", !visible);
                bar.root.EnableInClassList("parashu-throw-ready", visible && throwReady && enemy.Health == target);
                if (!visible) continue;
                Vector2 screen = new Vector2(viewport.x * Screen.width, (1 - viewport.y) * Screen.height);
                Vector2 point = RuntimePanelUtils.ScreenToPanel(layer.panel, screen) - layer.worldBound.position;
                bar.root.style.left = point.x - 32; bar.root.style.top = point.y - 12;
                float ratio = Mathf.Clamp01(enemy.Health.Current / Mathf.Max(1, enemy.Health.maximum));
                if (ratio != bar.ratio) { bar.fill.style.width = Length.Percent(ratio * 100); bar.ratio = ratio; }
            }
        }
        private void OnDisable()
        {
            foreach (var bar in bars)
            {
                bar.root.AddToClassList("hidden");
                bar.enemy = null;
            }
        }
    }
}
