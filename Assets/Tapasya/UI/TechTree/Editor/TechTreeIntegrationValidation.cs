using System;
using System.IO;
using System.Linq;
using Tapasya.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.TechTree.Editor
{
    public static class TechTreeIntegrationValidation
    {
        public static string Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Run in Play mode in MainMenu or ForestArena.");
            var home = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
            var arena = UnityEngine.Object.FindFirstObjectByType<GameplayMenuController>();
            if (!home && !arena) throw new InvalidOperationException("No supported host menu found.");
            var host = (home ? home.gameObject : arena.gameObject).GetComponent<UIDocument>().rootVisualElement;
            var entry = host.Q<Button>("techTreeButton");
            Require(entry != null, "Host Tech Tree entry exists");
            var scale = Time.timeScale;
            var hud = arena ? arena.GetComponent<ShastraMobileHUD>() : null;
            bool inputEnabled = hud && hud.playerInput.enabled;
            if (arena) arena.Pause();
            Submit(entry);
            Require(TechTreeOverlay.IsOpen, "Host button opens shared overlay");
            Require(!host.enabledSelf, "Underlying menu blocked while modal is open");
            if (arena) { Require(Time.timeScale == 0, "Arena stays paused"); Require(!hud.playerInput.enabled, "Player input remains suspended"); }
            var overlay = UnityEngine.Object.FindFirstObjectByType<TechTreeOverlay>();
            var root = overlay.GetComponent<UIDocument>().rootVisualElement;
            var savedIds = TechProgression.LoadUnlockedIds(TechProgression.ActivePlayerId);
            int inspected = 0;
            for (int branch = 0; branch < 3; branch++)
            {
                Submit(root.Q<Button>("branch" + branch));
                Require(root.Q<Button>("branch" + branch).ClassListContains("active-tab"), "Active tab " + branch);
                if (branch == 0)
                {
                    Require(root.Query<Button>(className: "stat-node").ToList().Count == 3, "Three physical stats");
                    Submit(root.Q<Button>("physical-regeneration"));
                    Require(root.Q<Label>("detailTitle").text == "Health Regeneration", "Regeneration selectable");
                    Require(root.Q("detailInputs").style.display == DisplayStyle.None &&
                        root.Q("detailSequence").childCount == 0 &&
                        root.Q<Label>("detailInputHint").text == "", "Stat selection clears the previous move's input");
                    Require(root.Q<Label>("detailDescription").text.Contains("1 Health per second"), "Regeneration gameplay description");
                }
                string[] expected = branch switch
                {
                    0 => new[] { "Unarmed Ground Stomp", "Unarmed Driving Strike", "Unarmed Counter Kick", "Parashu Double Slash", "Parashu Delayed Sweep", "Parashu Lunging Jab", "Parashu Throw", "Parashu Recall", "Bhookamp" },
                    2 => new[] { "Vayavyastra", "Kālastambhanāstra", "Vajra", "Agneyastra", "Himastra", "Bhargavastra", "Nagapasha" },
                    _ => new[] { "Varunastra", "Narayanastra", "Pashupatastra" }
                };
                string[] expectedInputs = branch switch
                {
                    0 => new[] { "PP-P", "PPh", "DP", "P-PP", "PP-P", "PP-PP", "DP", "DP", "CCPP" },
                    2 => new[] { "BB", "BB", "BB-B", "CPB", "CCB", "PPB", "PCB" },
                    _ => new[] { "PPCP", "PCCP", "CCCP" }
                };
                int[] expectedCosts = branch switch
                {
                    0 => new int[9],
                    2 => new[] { 15, 20, 25, 15, 20, 30, 20 },
                    _ => new[] { 25, 60, 80 }
                };
                var rows = root.Query<Button>(className: "move-reference").ToList();
                Require(rows.Select(row => row.Q<Label>(className: "row-title").text).SequenceEqual(expected), "Reference rows in branch " + branch);
                for (int i = 0; i < rows.Count; i++)
                {
                    Submit(rows[i]);
                    Require(root.Q<Label>("detailTitle").text == expected[i], "Selected reference title");
                    var sequence = rows[i].Q(className: "move-sequence");
                    var keys = sequence.Query<CombatIcon>(className: "move-input-icon").ToList();
                    Require(keys.Count > 0 && keys.Count == sequence.childCount && (sequence.Q<Label>()?.text == "Hold") == expectedInputs[i].Contains("h"), "Button sequence for " + expected[i]);
                    var detailInputs = root.Q("detailInputs");
                    Require(detailInputs.style.display == DisplayStyle.Flex, "Selected move shows inputs for " + expected[i]);
                    var detailKeys = root.Q("detailSequence").Query<CombatIcon>(className: "move-input-icon").ToList();
                    Require(detailKeys.Select(key => key.Symbol).SequenceEqual(keys.Select(key => key.Symbol)), "Selected sequence matches row for " + expected[i]);
                    var actualInputs = string.Concat(detailKeys.Select(key => key.parent.Q<Label>()?.text == "Hold" ? 'h' : key.Symbol switch
                    {
                        "fist" or "axe" => 'P',
                        "bow" => 'B',
                        "pause" => '-',
                        "shield" => 'D',
                        "cast" => 'C',
                        _ => '?'
                    }));
                    Require(actualInputs == expectedInputs[i], "Correct inputs for " + expected[i]);
                    Require(!string.IsNullOrWhiteSpace(root.Q<Label>("detailInputHint").text), "Input instructions for " + expected[i]);
                    string expectedCost = expectedCosts[i] == 0 ? "No Devotion required" : $"Costs {expectedCosts[i]} Devotion";
                    Require(root.Q<Label>("detailDevotionCost").text == expectedCost, "Devotion cost for " + expected[i]);
                    if (expected[i] == "Parashu Throw")
                        Require(detailKeys.Select(key => key.Symbol).SequenceEqual(new[] { "shield", "axe" }), "Throw shows Guard and one Parashu button");
                    Require(!root.Q<Button>("unlockButton").enabledSelf, "Reference moves do not spend progression points");
                    Require(rows[i].ClassListContains("selected-node"), "Clicked move highlighted");
                    inspected++;
                }
            }
            Require(savedIds.SetEquals(TechProgression.LoadUnlockedIds(TechProgression.ActivePlayerId)), "Browsing does not change saves");
            Submit(root.Q<Button>("closeButton"));
            Require(!TechTreeOverlay.IsOpen && host.enabledSelf, "Back returns to enabled host menu");
            if (arena)
            {
                Require(Time.timeScale == 0, "Closing tree returns to paused arena menu");
                arena.Resume();
                Require(Time.timeScale == scale, "Resume restores prior time scale");
                Require(hud.playerInput.enabled == inputEnabled, "Resume restores player input");
            }
            else
            {
                Require(host.Q<Button>("comboListButton") == null, "Home exposes the move reference through Skills");
                Require(Time.timeScale == scale, "Closing Skills preserves Home time scale");
            }
            string result = $"PASS: {(home ? "MainMenu" : "Arena")} entry, modal blocking, 3 reference tabs, {inspected} move selections, regeneration and upgrade protection, unchanged saves, close and host restoration.";
            Directory.CreateDirectory("Artifacts/TechTree");
            File.WriteAllText("Artifacts/TechTree/" + (home ? "home" : "arena") + "-validation.txt", result + "\n" + DateTime.UtcNow.ToString("O"));
            return result;
        }

        private static void Submit(Button button)
        {
            using (var evt = NavigationSubmitEvent.GetPooled()) { evt.target = button; button.SendEvent(evt); }
        }
        private static void Require(bool condition, string message) { if (!condition) throw new Exception("Tech Tree validation failed: " + message); }
    }
}
