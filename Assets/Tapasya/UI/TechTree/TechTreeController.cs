using System;
using System.Linq;
using System.Collections.Generic;
using Tapasya.Combat;
using Tapasya.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Tapasya.TechTree
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class TechTreeController : MonoBehaviour
    {
        public TechBranchDefinition[] branches;
        public bool usePlayerProgression;
        public bool startHidden;
        public event Action Closed;
        private VisualElement root, screen, tree;
        private Button close, reopen, unlock;
        private readonly List<Button> choices = new List<Button>();
        private readonly Action[] tabActions = new Action[3];
        private readonly Button[] tabs = new Button[3];
        private HashSet<string> unlockedIds = new HashSet<string>();
        private readonly List<Skill> skills = new List<Skill>();
        private Skill selected;
        private int branchIndex;
        private bool combosOnly;
        private ShastraCombatController combat;
        private string saveError;
        private Font displayFont;
        private static readonly int[] TabOrder = { 0, 2, 1 };
        private sealed class Skill
        {
            public string title, description, icon;
            public CombatMoveCatalog.Entry move;
            public string[] levels;
            public TechUpgrade data;
            public bool reference;
            public bool existingBase;
            public int Rank(HashSet<string> ids) => data ? TechProgression.RankOf(data, ids) : existingBase ? 1 : 0;
        }
        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.AddToClassList("tech-document");
            displayFont = Resources.Load<Font>("TechTreeDisplay");
            root.style.unityFontDefinition = FontDefinition.FromFont(displayFont ? displayFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            screen = root.Q("techScreen"); tree = root.Q("tree");
            close = root.Q<Button>("closeButton"); reopen = root.Q<Button>("reopenButton"); unlock = root.Q<Button>("unlockButton");
            close.clicked += Close; reopen.clicked += Open; unlock.clicked += UnlockSelected;
            for (int i = 0; i < 3; i++)
            {
                int index = i; tabs[i] = root.Q<Button>("branch" + i);
                tabActions[i] = () => ShowBranch(index); tabs[i].clicked += tabActions[i];
                if (i == 2)
                {
                    var emblem = tabs[i].Q(className: "tab-emblem");
                    var bow = new CombatIcon { Symbol = "bow", pickingMode = PickingMode.Ignore };
                    bow.style.flexGrow = 1;
                    emblem.Add(bow);
                }
            }
            screen.RegisterCallback<GeometryChangedEvent>(Resize);
            TechProgression.Changed += ReloadProgression;
            ReadProgression(); Open(); ShowBranch(0);
            if (startHidden) root.style.display = DisplayStyle.None;
        }
        private void ReadProgression()
        {
            saveError = null;
            try { unlockedIds = TechProgression.LoadUnlockedIds(TechProgression.ActivePlayerId); }
            catch (Exception error) { unlockedIds.Clear(); saveError = error.Message; Debug.LogWarning(error.Message, this); }
        }
        private void ReloadProgression()
        {
            string title = selected?.title;
            ReadProgression(); ShowBranch(branchIndex);
            var prior = skills.FirstOrDefault(s => s.title == title);
            if (prior != null) Select(prior);
        }
        public void Open() { screen.RemoveFromClassList("hidden"); root.Q("closedScreen").AddToClassList("hidden"); close?.Focus(); }
        internal void SetView(bool referenceOnly, ShastraCombatController source)
        {
            combosOnly = referenceOnly;
            combat = source;
            root.Q<Label>(className: "brand-subtitle").text = referenceOnly ? "COMBO LIST" : "SKILLS";
            root.Q(className: "points-panel").style.display = referenceOnly ? DisplayStyle.None : DisplayStyle.Flex;
            root.Q<Label>("techFooter").text = referenceOnly ? "Q / E   Switch Tab        A / D   Select Move" :
                "Q / E   Switch Tab        A / D   Select Skill        Enter   Upgrade";
            ShowBranch(0);
        }
        public void Close() { screen.AddToClassList("hidden"); root.Q("closedScreen").RemoveFromClassList("hidden"); Closed?.Invoke(); }
        private void Resize(GeometryChangedEvent evt) => screen.EnableInClassList("portrait", evt.newRect.width < 900 || evt.newRect.height > evt.newRect.width);
        private TechUpgrade Physical(PhysicalUpgradeEffect effect) => branches?.Where(b => b && b.branch == TechBranch.PhysicalAbility).SelectMany(b => b.upgrades).FirstOrDefault(u => u && u.physicalEffect == effect);
        private Skill Add(string title, string description, string icon, string[] levels, TechUpgrade data = null)
        {
            var skill = new Skill { title = title, description = description, icon = icon, levels = levels, data = data, existingBase = data == null && title != "Strength" };
            skills.Add(skill); return skill;
        }
        public void ShowBranch(int index)
        {
            if (index < 0 || index > 2) return;
            branchIndex = index;
            for (int i = 0; i < 3; i++) { tabs[i].EnableInClassList("active-tab", i == index); screen.EnableInClassList("branch-" + i, i == index); }
            tree.Clear(); skills.Clear(); choices.Clear(); selected = null;
            root.Q<ScrollView>("treeScroll").scrollOffset = Vector2.zero;
            int category = Array.IndexOf(TabOrder, index);
            string title = CombatMoveCatalog.Categories[category];
            root.Q<Label>("branchTitle").text = title.ToUpperInvariant();
            root.Q<Label>("branchSubtitle").text = category == 0 ? "Unarmed and Parashu attacks" :
                category == 1 ? "Arrows and bow finishers" : "Spell shots and Astra finishers";
            if (category == 0 && !combosOnly) BuildPhysical();
            foreach (var move in CombatMoveCatalog.ForCategory(category, combat)) AddMove(move);
            Select(skills.First(skill => skill.reference));
        }
        private void AddMove(CombatMoveCatalog.Entry move)
        {
            var skill = Add(move.Name, move.Description, move.Icon, Array.Empty<string>());
            skill.reference = true;
            skill.move = move;
            var row = new Button(() => Select(skill)); row.AddToClassList("move-reference");
            row.Add(Icon(move.Icon, "reference-icon"));
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("move-reference-text");
            var title = new Label(move.Name) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("row-title");
            text.Add(title);
            var sequence = new VisualElement { pickingMode = PickingMode.Ignore };
            sequence.AddToClassList("move-sequence");
            FillSequence(sequence, move);
            text.Add(sequence);
            var cost = new Label(FormatDevotionCost(move.DevotionCost)) { pickingMode = PickingMode.Ignore };
            cost.AddToClassList("detail-input-title");
            text.Add(cost);
            row.Add(text);
            tree.Add(row); Track(row, skill);
        }
        private static string FormatDevotionCost(float cost) =>
            cost == 0 ? "No Devotion required" : $"Costs {cost:0.##} Devotion";

        private void FillSequence(VisualElement sequence, CombatMoveCatalog.Entry move)
        {
            sequence.Clear();
            bool unarmed = move.Stance == 'U' || (move.Stance == default && combat && combat.IsUnarmed);
            foreach (char input in move.Inputs)
            {
                string symbol = input switch
                {
                    'P' or 'h' => unarmed ? "fist" : "axe",
                    'B' => "bow",
                    '-' => "pause",
                    'D' => "shield",
                    'C' => "cast",
                    _ => null
                };
                if (symbol == null) continue;
                var key = new VisualElement { pickingMode = PickingMode.Ignore };
                if (input == 'h')
                {
                    key.AddToClassList("move-input-hold");
                    key.Add(new Label("Hold"));
                    key.tooltip = "Hold Melee";
                }
                key.AddToClassList("move-input-key");
                var icon = new CombatIcon { Symbol = symbol, ShowRing = false };
                icon.AddToClassList("move-input-icon");
                key.Add(icon);
                sequence.Add(key);
            }
        }
        private void BuildPhysical()
        {
            var stats = new VisualElement(); stats.AddToClassList("physical-stats"); tree.Add(stats);
            Stat(stats, Add("Strength", "Increase physical strength and unarmed attack power.", "fist", Enumerable.Range(1, 10).Select(i => "Strength level " + i).ToArray()));
            var health = Physical(PhysicalUpgradeEffect.Health);
            Stat(stats, Add("Health", health ? health.description : "Increase maximum health.", "health", Enumerable.Range(1, 10).Select(i => "Increase maximum health").ToArray(), health));
            var devotion = Physical(PhysicalUpgradeEffect.Devotion);
            Stat(stats, Add("Devotion", devotion ? devotion.description : "Increase maximum devotion.", "bolt", Enumerable.Range(1, 10).Select(i => "Increase maximum devotion").ToArray(), devotion));
            var regen = Physical(PhysicalUpgradeEffect.Regeneration);
            var regeneration = Add("Health Regeneration", regen ? regen.description : "Recover health over time while alive.", "health", new[] { "Gain health regeneration" }, regen);
            var regenButton = new Button(() => Select(regeneration)) { text = "◇  HEALTH REGENERATION     " + (regen && regeneration.Rank(unlockedIds) > 0 ? "ACQUIRED" : "GAIN SKILL") };
            regenButton.name = regen ? regen.id : "physical-regeneration"; regenButton.AddToClassList("regeneration"); tree.Add(regenButton); Track(regenButton, regeneration);
            var label = new Label("PHYSICAL COMBOS"); label.AddToClassList("section-title"); tree.Add(label);
        }
        private void Stat(VisualElement parent, Skill skill)
        {
            var button = new Button(() => Select(skill)); button.name = skill.data ? skill.data.id : "strength"; button.AddToClassList("stat-node");
            var ring = new VisualElement(); ring.AddToClassList("stat-ring");
            ring.Add(Icon(skill.icon, "stat-icon"));
            var title = new Label(skill.title.ToUpperInvariant()); title.AddToClassList("stat-title"); ring.Add(title);
            var rank = new Label(skill.data ? $"Lv. {skill.Rank(unlockedIds)} / {skill.data.maxRank}" : "Coming Soon"); rank.AddToClassList("stat-rank"); ring.Add(rank);
            button.Add(ring); parent.Add(button); Track(button, skill);
        }
        private VisualElement Icon(string icon, string className)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore }; element.AddToClassList(className);
            if (icon == "axe") { var original = Resources.Load<Texture2D>("TechTreeIcons/OriginalParashu"); if (original) element.style.backgroundImage = new StyleBackground(original); return element; }
            var asset = Resources.Load<VectorImage>("TechTreeIcons/" + icon);
            if (asset) element.style.backgroundImage = Background.FromVectorImage(asset);
            return element;
        }
        private void Track(Button button, Skill skill) { button.userData = skill; choices.Add(button); }
        private void Select(Skill skill)
        {
            selected = skill;
            foreach (var button in choices) button.EnableInClassList("selected-node", button.userData == skill);
            int rank = skill.Rank(unlockedIds), maximum = skill.data ? skill.data.maxRank : skill.levels.Length;
            root.Q<Label>("detailTitle").text = skill.title;
            var tier = root.Q<Label>("detailTier");
            tier.text = $"Lv. {rank} / {maximum}";
            tier.style.display = skill.reference ? DisplayStyle.None : DisplayStyle.Flex;
            unlock.style.display = skill.reference ? DisplayStyle.None : DisplayStyle.Flex;
            root.Q<Label>("detailDescription").text = skill.description;
            var inputs = root.Q("detailInputs");
            inputs.style.display = skill.reference ? DisplayStyle.Flex : DisplayStyle.None;
            var sequence = root.Q("detailSequence");
            if (skill.reference) FillSequence(sequence, skill.move);
            else sequence.Clear();
            root.Q<Label>("detailInputHint").text = skill.reference ? skill.move.InputHint : "";
            root.Q<Label>("detailDevotionCost").text = skill.reference ? FormatDevotionCost(skill.move.DevotionCost) : "";
            root.Q<ScrollView>("details").scrollOffset = Vector2.zero;
            var levels = root.Q("detailLevels"); levels.Clear();
            for (int i = 0; i < skill.levels.Length; i++)
            {
                string benefit = skill.data ? $"+{skill.data.GainAtRank(i + 1):0.##} " + (skill.data.physicalEffect == PhysicalUpgradeEffect.Regeneration ? "Health/sec" : skill.title) : skill.levels[i];
                var label = new Label($"{(i < rank ? "◆" : "◇")}  Lv. {i + 1}   {benefit}" + (i < rank ? "  ✓" : skill.data ? "" : "  · Coming Soon"));
                label.AddToClassList("detail-level"); label.EnableInClassList("available", i < rank || skill.data); levels.Add(label);
            }
            bool ready = skill.data && rank < skill.data.maxRank && skill.data.prerequisiteIds.All(unlockedIds.Contains);
            root.Q<Label>("detailState").text = skill.reference ? "" : saveError != null ? "Save unavailable" : skill.data ? rank >= maximum ? "Maximum level acquired" : "Skill available" : skill.existingBase ? "Available for testing · See input sequence" : "Coming Soon";
            unlock.text = skill.data ? rank >= maximum ? "ACQUIRED" : "UPGRADE" : skill.existingBase ? "UNLOCKED" : "COMING SOON";
            unlock.SetEnabled(usePlayerProgression && saveError == null && ready);
        }
        private void UnlockSelected()
        {
            if (!usePlayerProgression || selected?.data == null || saveError != null) return;
            try { TechProgression.RecordNextRank(selected.data); }
            catch (Exception error) { saveError = error.Message; root.Q<Label>("detailState").text = "Save unavailable"; unlock.SetEnabled(false); Debug.LogWarning(error.Message, this); }
        }
        private void Update()
        {
            if (screen == null || screen.ClassListContains("hidden") || root.resolvedStyle.display == DisplayStyle.None) return;
            var keyboard = Keyboard.current; if (keyboard == null) return;
            int tab = Array.IndexOf(TabOrder, branchIndex);
            if (keyboard.qKey.wasPressedThisFrame) ShowBranch(TabOrder[(tab + 2) % 3]);
            else if (keyboard.eKey.wasPressedThisFrame) ShowBranch(TabOrder[(tab + 1) % 3]);
            else if (keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            {
                int index = skills.IndexOf(selected), direction = keyboard.aKey.wasPressedThisFrame ? -1 : 1;
                Select(skills[(index + direction + skills.Count) % skills.Count]);
            }
            else if (keyboard.enterKey.wasPressedThisFrame) UnlockSelected();
        }
        private void OnDisable()
        {
            if (close != null) close.clicked -= Close;
            if (reopen != null) reopen.clicked -= Open;
            if (unlock != null) unlock.clicked -= UnlockSelected;
            for (int i = 0; i < 3; i++) if (tabs[i] != null) tabs[i].clicked -= tabActions[i];
            screen?.UnregisterCallback<GeometryChangedEvent>(Resize);
            TechProgression.Changed -= ReloadProgression;
        }
    }
}
