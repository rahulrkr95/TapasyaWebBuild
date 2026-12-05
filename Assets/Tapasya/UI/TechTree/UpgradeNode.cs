using System;
using UnityEngine.UIElements;

namespace Tapasya.TechTree
{
    [UxmlElement]
    public partial class UpgradeNode : Button
    {
        public TechUpgrade Data { get; private set; }
        public UpgradeNode() { AddToClassList("upgrade-node"); }

        public void Bind(TechUpgrade data, Action<UpgradeNode> select, bool unlocked, bool demo = true, int rank = 0)
        {
            Clear();
            Data = data;
            name = data.id;
            tooltip = data.description;
            EnableInClassList("demo-locked", !unlocked);
            EnableInClassList("milestone", data.majorStoryMilestone || data.branchFinale);
            var header = new VisualElement(); header.AddToClassList("node-header");
            var symbol = new Label(data.branch == TechBranch.PhysicalAbility ? "P" : data.branch == TechBranch.Astra ? "A" : "S");
            symbol.AddToClassList("node-symbol");
            if (data.icon != null) { symbol.text = ""; symbol.Add(new Image { sprite = data.icon }); }
            header.Add(symbol);
            var title = new Label(data.displayName); title.AddToClassList("node-title"); header.Add(title);
            Add(header);
            var summary = new Label(data.shortDescription); summary.AddToClassList("node-summary"); Add(summary);
            var position = new Label(data.maxRank > 1
                ? $"LEVEL {rank}/{data.maxRank}" + (rank >= data.maxRank ? " · MAXED" : "")
                : $"TIER {data.tier:00}   ·   {(unlocked ? "UNLOCKED" : "LOCKED")}{(demo ? " DEMO" : "")}");
            position.AddToClassList("node-position"); Add(position);
            if (data.majorStoryMilestone || data.branchFinale)
            {
                var badge = new Label(data.majorStoryMilestone ? "MAJOR STORY MILESTONE" : "BRANCH FINALE");
                badge.AddToClassList("milestone-label"); Add(badge);
            }
            clicked += () => select(this);
        }
    }
}
