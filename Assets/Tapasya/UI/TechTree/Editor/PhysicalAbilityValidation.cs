using System;
using System.Collections.Generic;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.TechTree.Editor
{
    public static class PhysicalAbilityValidation
    {
        private sealed class MemoryStorage : ITechProgressionStorage
        {
            public readonly Dictionary<string, string> records = new Dictionary<string, string>();
            public string Read(string id) => records.TryGetValue(id, out var value) ? value : "";
            public void Write(string id, string json) => records[id] = json;
        }

        [MenuItem("Tools/Tapasya/Tech Tree/Validate Physical Abilities")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run this isolated validation outside Play mode.");
            var prior = (ITechProgressionStorage)typeof(TechProgression).GetField("storage", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            string priorPlayer = TechProgression.ActivePlayerId;
            GameObject player = null, ui = null;
            var store = new MemoryStorage();
            try
            {
                TechProgression.ConfigureStorage(store);
                TechProgression.ActivePlayerId = "physical-validation";
                var branch = Resources.Load<TechBranchDefinition>("PhysicalAbilities");
                Require(branch && branch.upgrades.Length == 3, "Runtime branch loads");
                var healthUpgrade = branch.upgrades[0];
                var devotionUpgrade = branch.upgrades[1];
                var regeneration = branch.upgrades[2];
                player = new GameObject("Transient physical upgrade validation") { hideFlags = HideFlags.HideAndDontSave };
                player.SetActive(false);
                var health = player.AddComponent<CombatHealth>();
                health.RestoreFullHealth();
                var combat = player.AddComponent<ShastraCombatController>();
                var physical = player.AddComponent<PhysicalAbilityProgression>();
                Invoke(physical, "Start");
                Invoke(physical, "OnEnable");
                Require(health.maximum == 100 && combat.Devotion.maximum == 100, "Empty profile keeps base stats");

                ui = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("TechTreeOverlay"));
                ui.hideFlags = HideFlags.HideAndDontSave;
                var controller = ui.GetComponent<TechTreeController>();
                Invoke(controller, "OnEnable");
                controller.ShowBranch(0);
                var root = ui.GetComponent<UIDocument>().rootVisualElement;
                Require(root.Query<Button>(className: "stat-node").ToList().Count == 3 && root.Q<Button>("physical-regeneration") != null, "Physical branch has three stat nodes and regeneration");
                for (int rank = 1; rank <= 10; rank++)
                {
                    Submit(root.Q<Button>(healthUpgrade.id));
                    Require(root.Q<Button>("unlockButton").enabledSelf, "Next health rank enabled");
                    Submit(root.Q<Button>("unlockButton"));
                    Require(TechProgression.RankOf(healthUpgrade, TechProgression.LoadUnlockedIds(TechProgression.ActivePlayerId)) == rank, "Health rank saved and reloaded");
                    Require(health.maximum == 100 + rank * (rank + 1), "Incremental health applied once");
                    Require(combat.Devotion.maximum == 100, "Health does not upgrade Devotion");
                }
                Require(!root.Q<Button>("unlockButton").enabledSelf && !TechProgression.RecordNextRank(healthUpgrade), "Rank eleven rejected by UI and storage");
                Require(root.Q<Label>("detailTier").text.Contains("10 / 10"), "UI shows maximum level");
                for (int rank = 1; rank <= 10; rank++) Require(TechProgression.RecordNextRank(devotionUpgrade), "Devotion rank purchased");
                Require(combat.Devotion.maximum == 210 && health.maximum == 210, "Both stats reach +110");
                Invoke(physical, "Refresh");
                Require(combat.Devotion.maximum == 210 && health.maximum == 210, "Refresh does not stack bonuses");
                Require(TechProgression.RecordNextRank(regeneration), "Regeneration unlocks");
                Require((float)typeof(PhysicalAbilityProgression).GetField("healthRegeneration", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(physical) == 1, "Health regeneration is one per second");
                health.ApplyDamage(20);
                health.Heal(5);
                Require(health.Current == 195, "Healing restores damaged health");
                health.Heal(1000);
                Require(health.Current == health.maximum, "Healing caps at maximum");
                TechProgression.ActivePlayerId = "physical-validation-other";
                Require(health.maximum == 100 && combat.Devotion.maximum == 100, "Profiles isolate all physical bonuses");
                TechProgression.ActivePlayerId = "physical-validation";
                Require(health.maximum == 210 && combat.Devotion.maximum == 210, "Saved profile reapplies bonuses");
                health.ApplyDamage(1000);
                health.Heal(1000);
                Invoke(physical, "Refresh");
                Require(health.IsDead, "Healing and upgrades never revive the player");
                System.IO.Directory.CreateDirectory("Artifacts/TechTree");
                System.IO.File.WriteAllText("Artifacts/TechTree/physical-validation.txt", "PASS: 10 health UI purchases; 10 devotion ranks; incremental stat gains; rank cap; save reload; profile isolation; non-stacking bonuses; health regeneration; healing cap; no revival.\n" + DateTime.UtcNow.ToString("O"));
                Debug.Log("Physical Ability validation passed.");
            }
            finally
            {
                if (ui) { Invoke(ui.GetComponent<TechTreeController>(), "OnDisable"); UnityEngine.Object.DestroyImmediate(ui); }
                if (player) { Invoke(player.GetComponent<PhysicalAbilityProgression>(), "OnDisable"); UnityEngine.Object.DestroyImmediate(player); }
                TechProgression.ActivePlayerId = priorPlayer;
                TechProgression.ConfigureStorage(prior);
            }
        }

        private static void Invoke(object target, string method) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        private static void Submit(Button button)
        {
            using (var evt = NavigationSubmitEvent.GetPooled()) { evt.target = button; button.SendEvent(evt); }
        }
        private static void Require(bool value, string message) { if (!value) throw new Exception("Physical Ability validation failed: " + message); }
    }
}
