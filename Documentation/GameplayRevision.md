# Gameplay revision — 9 November 2026

The Main Menu now shows an opaque loading screen and progress bar before asynchronously activating Chapter 1 or Arena. Activation waits for progress to reach 90% and a minimum 0.7-second display interval.

Chapter 1 (`Chapter1JamadagnisAshram`) permits bow attacks, movement, dodge, jump and double jump. Axe switching, melee, guarding, Astras and aimed prop throwing are blocked at their gameplay entry points. Arena (`ForestArena`) exposes all melee combos, Astras and maximum physical upgrade ranks without changing the player's saved progression.

Astra invocation uses shared on-screen ASTRA L, ASTRA H and CAST controls. Keyboard equivalents are J, K and Enter. Enter two symbols, then CAST within 2.5 seconds of the last symbol. An incomplete cast clears the sequence; a busy cast preserves it for retry. The sequence resets during pause, dialogue or disabled player input.

| Astra | GUI sequence | Keyboard | Attack |
|---|---|---|---|
| Agni | L L CAST | J J Enter | Imported fireball, 25 damage |
| Hima | L H CAST | J K Enter | Imported ice effect, 25 damage |
| Varunastra | H L CAST | K J Enter | NamuFX forward water surge, 25 damage |
| Bhargavastra | H H CAST | K K Enter | Seven pooled arrows, 12 damage each, 0.09 seconds apart |

Astra casting clips exclusively use the imported Human Spellcasting Animations FREE male directional/omnidirectional clips. Existing locomotion, melee and bow animations are retained. `Resources/AstraVisuals.asset` references imported spell prefabs. Spell package materials use URP shaders; the conversion preserves base textures, colors and particle transparency.

Double jump: press Jump while airborne for one additional upward impulse (1.15 times the normal jump velocity). Landing resets this ability. Holding Jump does not automatically trigger the second jump. The shared Jump GUI control remains visible in both weapon stances.

Setup scripts: `Tools/SetupSpellcastingAstras.cs` binds the animation/VFX assets; `Tools/ConvertSpellcastingURP.cs` converts package materials. These are evaluated through the existing local Unity Pipeline service. No new packages are installed.

Validation entry point: `Tapasya.Validation.GameplayRevisionValidation.Begin()` in Play Mode from MainMenu. Results: `Artifacts/GameplayRevision/validation.txt`. This checks actual GUI submit events, loading activation, both jumps, rejection of a third jump, all four released attacks, and Chapter 1 restrictions.

Full combo and attack reference: [AttackControls.md](AttackControls.md). Play Mode validation passed all 27 assertions (see the validation artifact).
