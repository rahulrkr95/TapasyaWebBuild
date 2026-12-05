# Pashupatastra

Unarmed-only ultimate in recipe slot 7: **C C P C** (Astra, Astra, Unarmed Attack, Astra). Costs 80 Devotion, deals 150 unblockable damage to the first struck receiver within 25 m, and has a 20-second cooldown starting on release. The cast is ground-only. Solid scenery blocks the strike; it does not pierce enemies or damage an area. These are game adaptations, not claims of a prescribed mythological mechanic.

Invocation uses the Kevin Iglesias forward two-handed casting clip at 0.65 playback speed. The single strike releases at observed 50% animation progress. Interruption before release spends the invocation cost but produces no strike and starts no cooldown. It follows the game's existing Astra action protection. Pause and hit-stop follow observed Animator progress.

The white-gold invocation draws a ground sigil and gathers rotating light and rising motes around the animated hands. A brief streak links the release to the strike endpoint, where a light shaft, shockwave, sparks and dust fade through recovery. The hand buildup follows animation progress and clears on interruption. The released effects have their own lifetimes and apply no damage.

Both the input recognizer and combat controller enforce unarmed combat. The pause combo guide and Astra tech-tree tab show the recipe and restrictions. Chapter 1 retains its existing Astra restriction. Existing recipe indices, save IDs and Devotion cost slots are preserved.

Editor setup: **Tools > Tapasya > Combat > Configure Pashupatastra**. This creates `Astra7.asset`, assigns the dedicated `Base Layer.Combat.Astra7` state, and wires the shared VFX library. Validation: `Tapasya.Combat.PashupatastraValidation.Begin()`; results and a cast image are saved under `Artifacts/Pashupatastra`.
