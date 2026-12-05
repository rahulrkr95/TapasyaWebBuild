# Arena launcher and air combos

With the axe equipped, backward + Heavy launches on actual blade contact.
Rising Cleave (the existing unlocked Light → Heavy branch) also launches.
Press Jump within 1.1 seconds of a successful launch to rise after the first
launched enemy. Press Light repeatedly to perform the equipped style's three
air strikes. Heavy uses the third aerial strike. No launcher occurs on a miss
or on a killing hit.

Air moves are separate CombatMove assets under
Assets/Resources/CombatStyles/Air. They reuse existing animation poses at a
faster playback speed, with separate damage/cancel/recovery settings. These are
functional aerial attacks; bespoke airborne animation clips can replace their
stateName values later. Ground attack assets and animation imports are retained.

EnemyAI owns launch velocity, apex hang, aerial hit reactions, gravity, floor
and ceiling collision, knockdown on landing and get-up recovery. Air hits briefly
suspend living enemies instead of applying grounded heavy knockback. Suspension
stops extending after six seconds. CharacterController remains the movement
authority; living enemies do not become ragdolls.

The player's normal character motor owns the jump-follow velocity, short
horizontal target chase, and brief suspension on confirmed aerial contact.
Air attacks use real swept hitboxes. Jump following retains a specific living
target; target death releases the player's chase/hold. Normal melee air attacks are free. Devotion costs and aimed approach are described in DevotionAndDivineFlow.md.
This revision does not add a slam, shockwave, air dodge or enemy-step jump reset.

Editor verification entry point:
Tapasya.Combat.AirCombatArenaValidation.Begin(). It loads ForestArena
additively, leaves existing scenes unsaved, then runs Play-mode-only setup with
a real swordsman and normal gameplay attack requests. Results and screenshots
are written under Artifacts/AirCombatArena. A passing run requires real launcher
contact, target retention, jump follow-up, multiple aerial weapon contacts,
landing and enemy recovery.

Begin(true) additionally verifies a confirmed-hit switch from axe to fists before
the jump follow-up, then actual unarmed air hits. Its results are saved under
Artifacts/AirCombatArena/Unarmed.
