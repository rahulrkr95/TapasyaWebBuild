using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tapasya.TechTree.Editor
{
    public static class PhysicalAbilitySetup
    {
        public const string BranchPath = TechTreeSetup.Folder + "/Resources/PhysicalAbilities.asset";

        public static void Create()
        {
            if (!AssetDatabase.IsValidFolder(TechTreeSetup.Folder + "/Resources"))
                AssetDatabase.CreateFolder(TechTreeSetup.Folder, "Resources");
            var branch = AssetDatabase.LoadAssetAtPath<TechBranchDefinition>(BranchPath);
            if (!branch)
            {
                string error = AssetDatabase.MoveAsset(TechTreeSetup.Folder + "/Data/Protection.asset", BranchPath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                branch = AssetDatabase.LoadAssetAtPath<TechBranchDefinition>(BranchPath);
            }
            branch.upgrades = new[]
            {
                Define("Health", PhysicalUpgradeEffect.Health, 10, 2, true,
                    "Increase maximum Health. Ten levels with gains of +2, +4, +6, +8, +10, +12, +14, +16, +18 and +20 points (+110 total)."),
                Define("Devotion", PhysicalUpgradeEffect.Devotion, 10, 2, true,
                    "Increase maximum Devotion. Ten levels with gains of +2, +4, +6, +8, +10, +12, +14, +16, +18 and +20 points (+110 total)."),
                Define("Regeneration", PhysicalUpgradeEffect.Regeneration, 1, 1, false,
                    "Regenerate 1 Health per second while alive.  Does not revive a fallen player.")
            };
            branch.subtitle = "Health, Devotion and Regeneration.";
            EditorUtility.SetDirty(branch);
            AssetDatabase.SaveAssets();
        }

        private static TechUpgrade Define(string name, PhysicalUpgradeEffect effect, int maxRank, float amount, bool incremental, string description)
        {
            string path = TechTreeSetup.Folder + "/Data/Physical" + (effect == PhysicalUpgradeEffect.Devotion ? "Stamina" : name) + ".asset";
            var upgrade = AssetDatabase.LoadAssetAtPath<TechUpgrade>(path);
            if (!upgrade)
            {
                upgrade = ScriptableObject.CreateInstance<TechUpgrade>();
                AssetDatabase.CreateAsset(upgrade, path);
            }
            upgrade.id = "physical-" + (effect == PhysicalUpgradeEffect.Devotion ? "stamina" : name.ToLowerInvariant());
            upgrade.displayName = name;
            upgrade.branch = TechBranch.PhysicalAbility;
            upgrade.tier = 1;
            upgrade.maxRank = maxRank;
            upgrade.physicalEffect = effect;
            upgrade.amountPerRank = amount;
            upgrade.increasingGains = incremental;
            upgrade.shortDescription = maxRank > 1 ? "10 levels · increasing gains to maximum " + name + "." : "+1 Health/sec recovery.";
            upgrade.description = description;
            upgrade.descriptionProvisional = false;
            upgrade.prerequisiteIds = Array.Empty<string>();
            EditorUtility.SetDirty(upgrade);
            return upgrade;
        }

        public static void Validate()
        {
            var branch = AssetDatabase.LoadAssetAtPath<TechBranchDefinition>(BranchPath);
            if (!branch || branch.upgrades.Length != 3) throw new Exception("Physical Ability must contain Health, Devotion and Regeneration.");
            foreach (var upgrade in branch.upgrades)
            {
                int expected = upgrade.physicalEffect == PhysicalUpgradeEffect.Regeneration ? 1 : 10;
                if (upgrade.maxRank != expected) throw new Exception("Incorrect level cap: " + upgrade.id);
                if (expected == 10 && (upgrade.GainAtRank(1) != 2 || upgrade.GainAtRank(10) != 20 || upgrade.TotalAtRank(10) != 110))
                    throw new Exception("Incorrect incremental gains: " + upgrade.id);
            }
        }
    }
}
