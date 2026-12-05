using System.Collections;
using Tapasya.Combat;
using Tapasya.TechTree;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    public sealed class CombatAbilityHUD : MonoBehaviour
    {
        VisualElement panel;
        ShastraCombatController combat;
        CombatInput input;
        bool unarmed, running, started;
        public bool IsRunning => running;
        public bool Contains(Vector2 point) => panel != null && panel.worldBound.Contains(point);
        void OnEnable()
        {
            if (started) Initialize();
        }
        void Start()
        {
            started = true;
            Initialize();
        }
        void Initialize()
        {
            var hud = GetComponent<ShastraMobileHUD>();
            var root = GetComponent<UIDocument>()?.rootVisualElement;
            input = hud ? hud.combatInput : null;
            if (root == null || !input || !input.TryGetComponent(out combat)) return;
            panel = new VisualElement { name = "combatAbilities" };
            panel.style.position = Position.Absolute;
            panel.style.top = 85; panel.style.left = Length.Percent(28);
            panel.style.width = Length.Percent(47);
            panel.style.flexDirection = FlexDirection.Row;
            panel.style.flexWrap = Wrap.Wrap;
            root.Add(panel);
            Rebuild();
            RefreshVisibility();
        }
        void Update()
        {
            if (panel == null) return;
            RefreshVisibility();
            if (combat && unarmed != combat.IsUnarmed) Rebuild();
        }
        void RefreshVisibility() => panel.style.display = input && input.AcceptsTouch ? DisplayStyle.Flex : DisplayStyle.None;
        void Add(string title, System.Action action)
        {
            var button = new Button(action) { text = title };
            button.style.width = Length.Percent(31); button.style.height = 44;
            button.style.marginLeft = button.style.marginRight = button.style.marginBottom = 3;
            button.style.borderLeftWidth = button.style.borderRightWidth = button.style.borderTopWidth = button.style.borderBottomWidth = 1;
            button.style.borderLeftColor = button.style.borderRightColor = button.style.borderTopColor = button.style.borderBottomColor = new Color(.65f,.48f,.22f);
            button.style.borderTopLeftRadius = button.style.borderTopRightRadius = button.style.borderBottomLeftRadius = button.style.borderBottomRightRadius = 8;
            button.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.style.fontSize = 12;
            button.style.color = Color.white;
            button.style.backgroundColor = new Color(.09f,.13f,.18f,.95f);
            panel.Add(button);
        }
        void Rebuild()
        {
            panel.Clear(); unarmed = combat.IsUnarmed;
            if (!combat.AstrasAvailable) return;
            Add("LIGHT CHAIN · LLL", () => Trigger("LLL"));
            Add("AERIAL · LLL", () => TriggerAerial());
            foreach (var combo in combat.AvailableCombos ?? System.Array.Empty<ShastraCombatController.AttackCombo>())
                if (ShastraCombatController.IsAllowedCombo(combo))
                { var sequence = combo.sequence; Add(combo.name + " · " + sequence, () => Trigger(sequence)); }
        }
        public bool Trigger(string sequence)
        {
            if (running || !input.AcceptsTouch || combat.IsBusy || combat.IsBlocking || combat.IsAirborne) return false;
            StartCoroutine(Play(sequence)); return true;
        }
        public bool TriggerAerial()
        {
            if (running || !input.AcceptsTouch || !combat.RequestJump()) return false;
            StartCoroutine(Aerial()); return true;
        }
        IEnumerator Aerial()
        {
            running = true;
            yield return new WaitForSeconds(.18f);
            yield return Play("LLL");
        }
        IEnumerator Play(string sequence)
        {
            running = true; bool stance = combat.IsUnarmed;
            foreach (char button in sequence)
            {
                if (!input.AcceptsTouch || combat.Health.IsDead || combat.IsUnarmed != stance) break;
                bool accepted = button == 'L' ? combat.RequestLight() : combat.RequestHeavy();
                if (!accepted) break;
                while (combat.IsBusy) { if (!input.AcceptsTouch) { running = false; yield break; } yield return null; }
            }
            running = false;
        }
        void OnDisable() { StopAllCoroutines(); running = false; panel?.RemoveFromHierarchy(); panel = null; }
    }
}
