# Combat polish — 14 November 2026

- Boar and bear locomotion now blend idle/walk/run using measured travel speed. Their natural clip cadence is preserved instead of applying humanoid walk cadence.
- Animals use their imported, non-looping death clips; humanoid enemies retain ragdolls. Pooled respawns restore the live Animator state.
- Launches give both player and enemy a 0.65-second apex pause. Successful aerial hits can suspend them again; gravity resumes afterward, and the enemy's existing six-second air limit remains.
- Jump uses the existing input action. A second press while airborne gives one extra impulse and creates a temporary platform with two expanding energy rings. A third press is rejected; landing resets it.
- Basic cast has a compact luminous core, short blue trail, release ring and contact ring. Its damage and targeting are unchanged.
- Archers (40 HP, 6 arrow damage, 2.5-second cooldown) are introduced in wave 3, after the normal armed swordsmen in wave 2 have been defeated. Wave 1 opens with a bare-fist brawler. Later waves retain animal and heavy introductions, replacing one common swordsman where available. Arrows use the existing projectile pool and real collision/damage path.
- `CombatPolishSetup.Apply()` configures animal controllers and the archer prefab in the active arena. `CombatPolishValidation.Begin()` runs acceptance checks in Play mode. `AirCombatArenaValidation.Begin()` checks real launcher contact and aerial follow-ups.
- The all-moves recorder includes basic cast, charged bow, Parashu throw/recall, both launchers and diving slams, existing melee chains, aerial strikes, all Astras and ordinary bow actions.

Validation completed in Unity 6000.3.28f1:

- `Artifacts/CombatPolish/verification.txt`: 24 acceptance assertions passed, including real archer arrow damage, both animal death clips and pooled reuse, double-jump rejection/reset, and VFX cleanup.
- `Artifacts/AirCombatArena/verification.txt`: current held-attack launcher dealt real contact damage; aerial follow-up hits connected; player/enemy landed and enemy recovered. The regression was updated from the superseded backward-heavy control to the current held-attack launcher.
- Unity script compilation succeeded. Existing unrelated validation/clothing warnings remain.

Video capture completed: 71/71 entries, 7,787 advancing gameplay frames, 8,407 actual damage-query samples. Final MP4 is `Artifacts/AllMovesHitAreas/20261115_053828/all-moves-hit-areas.mp4` (4 minutes 20 seconds, 71 chapter markers). FFmpeg full-file decode passed. Assigned legacy directional animation variants are included as labeled catalog entries; their old directional input mappings are not restored.

Live Play mode images also confirm both animals deform into their final death poses; screenshots are Boar-Die-runtime.png and Bear-Die-runtime.png under Artifacts/CombatPolish.
