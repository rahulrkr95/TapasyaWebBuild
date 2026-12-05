using System.Collections.Generic;
using System.Linq;
using Tapasya.Combat;

namespace Tapasya.UI
{
    internal static class CombatMoveCatalog
    {
        internal static readonly string[] Categories = { "Physical Combos", "Bow Combos", "Astra / Cast Combos" };

        internal readonly struct Entry
        {
            internal readonly string Name, Inputs, InputHint, Description, Icon;
            internal readonly char Stance;
            internal readonly float DevotionCost;

            internal Entry(string name, string inputs, string inputHint, string description, string icon, char stance = default, float devotionCost = 0)
            {
                Name = name; Inputs = inputs; InputHint = inputHint; Description = description; Icon = icon; Stance = stance;
                DevotionCost = devotionCost;
            }
        }

        internal static IEnumerable<Entry> ForCategory(int category, ShastraCombatController combat)
        {
            if (category == 0)
            {
                yield return new Entry("Unarmed Ground Stomp", "PP-P", "Tap Melee twice, then tap again during the second jab's recovery.", "Stomp the ground and stagger nearby enemies.", "fighter", 'U');
                yield return new Entry("Unarmed Driving Strike", "PPh", "After the second jab, hold Melee.", "Break guard and stagger the target in place.", "fighter", 'U');
                yield return new Entry("Unarmed Counter Kick", "DP", "Parry, then tap Melee during the counter kick.", "Queue a ground stomp after the kick.", "fighter", 'U');
                yield return new Entry("Parashu Double Slash", "P-PP", "Tap Melee once, wait until the opening slash starts recovering, then tap twice.", "Finish with a double slash that sends out two slash waves.", "axe", 'A');
                yield return new Entry("Parashu Delayed Sweep", "PP-P", "Tap Melee twice quickly, then tap again just after the right slash lands.", "Sweep with the axe and send a horizontal slash wave forward.", "axe", 'A');
                yield return new Entry("Parashu Lunging Jab", "PP-PP", "Use Delayed Sweep, then tap Melee again during the sweep.", "Lunge toward the targeted enemy with an axe jab.", "axe", 'A');
                yield return new Entry("Parashu Throw", "DP", "Activate Guard and tap Melee once. Parashu aims at your combat target.", "The outbound axe can damage an enemy. Fight unarmed while the axe is away.", "axe", 'A');
                yield return new Entry("Parashu Recall", "DP", "With the axe away, toggle Block on, then tap Melee. For the follow-up, tap Cast while the axe is returning.", "Recall Parashu and damage enemies along its return path.", "axe", 'U');
            }
            else if (category == 1)
            {
                string bowUnlock = combat && !combat.AstrasAvailable ? " Unlock Astra abilities to use this combo." : "";
                yield return new Entry("Vayavyastra", "BB", $"Tap Shoot twice on the ground, within {SimpleCombatControls.ComboTimeout:0.##} s.",
                    "One arrow bursts into wind, damaging and pushing back nearby enemies." + bowUnlock, "bolt",
                    devotionCost: CombatDevotion.BowFinisherCost(BowArrowFinisher.Vayavyastra));
                yield return new Entry(BowArrowImpact.KalastambhanastraName, "BB", $"Double-tap Shoot in midair, within {SimpleCombatControls.ComboTimeout:0.##} s.",
                    "Enemies hit move and attack at one-third speed for 10 seconds.", "bolt",
                    devotionCost: CombatDevotion.BowFinisherCost(BowArrowFinisher.Kalastambhanastra));
                yield return new Entry("Vajra", SimpleCombatControls.VajraInputs, $"On the ground, double-tap Shoot within {SimpleCombatControls.ComboTimeout:0.##} s, then wait {SimpleCombatControls.VajraPauseMin:0.##}–{SimpleCombatControls.VajraPauseMax:0.##} s before tapping Shoot again.",
                    "A skyward shot calls down five lightning bolts, launching and briefly blinding enemies that survive." + bowUnlock, "bolt",
                    devotionCost: CombatDevotion.BowFinisherCost(BowArrowFinisher.Vajra));
            }

            for (int i = 0; i < SimpleCombatControls.ComboRecipes.Length; i++)
            {
                bool bhookamp = i == SimpleCombatControls.BhookampIndex;
                bool bow = SimpleCombatControls.RecipeCategory(i) == CombatComboCategory.Bow;
                if ((bhookamp ? 0 : bow ? 1 : 2) != category) continue;

                string recipe = SimpleCombatControls.ComboRecipes[i];
                bool unarmed = SimpleCombatControls.RequiresUnarmed(i);
                string inputs = string.Join(" → ", recipe.Select(input => input == 'P' ? unarmed ? "Unarmed Attack" : "Melee" : input == 'B' ? "Shoot" : "Astra"));
                var (description, icon) = i switch
                {
                    0 => ("Loose a red arrow that becomes an explosive fireball and detonates burning enemies in its blast.", "flame"),
                    1 => ("Freeze nearby enemies and slow enemies farther out. Strike a frozen enemy with melee to shatter the ice outward.", "ice"),
                    2 => ("Send a water surge forward.", "water"),
                    3 => ("Aim upward to rain arrows over the target area.", "flame"),
                    SimpleCombatControls.BhookampIndex => ("Three quick ground pounds launch enemies. A fourth pound leaves a fire eruption.", "fighter"),
                    NarayanastraCast.Index => ("Levitate and rain divine weapons on enemies across the arena.", "bolt"),
                    SimpleCombatControls.NagapashaIndex => ("Bind and poison the closest clear enemy within 20 m for ten seconds.", "bolt"),
                    PashupatastraAbility.Index => ($"Deliver one focused {PashupatastraAbility.Damage:0}-damage strike. {PashupatastraAbility.Cooldown:0} s cooldown.", "bolt"),
                    _ => ("", "bolt")
                };
                float cost = combat ? combat.Devotion.AstraCost(i) : CombatDevotion.DefaultAstraCost(i);
                string requirement = unarmed ? " Requires unarmed combat." : "";
                string availability = combat && !combat.AstrasAvailable ? " Unlock Astra abilities to use this combo." : "";
                yield return new Entry(SimpleCombatControls.ComboNames[i], recipe,
                    $"Tap {inputs}. Up to {SimpleCombatControls.RecipeInputWindow:0.##} s between inputs.",
                    description + requirement + availability, icon, unarmed ? 'U' : default, cost);
            }
        }
    }
}
