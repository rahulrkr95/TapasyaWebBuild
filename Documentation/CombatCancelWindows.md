# Confirmed-hit cancel windows

CombatMove exposes normalized cancelStart/cancelEnd values, allowHitCancels,
and separate attack, dodge, jump and weapon-switch options. Defaults are
0.45–0.95 with each option enabled. Tune these against the imported clip after
trimming animation frames; these are starting values, not measured contacts.

Only WeaponHitbox damage results of Hit open cancels. Misses, blocks and parries
do not qualify. Confirmation resets for every swing and interruption. Dodges,
counters and equipment transitions cannot themselves use this cancel path.

During the window, light/heavy input can immediately replace the attack and
an already queued attack can execute before its regular combo window. Ordinary
combo windows remain available on misses. Stamina and normal action restrictions
still apply. Dodge requires a valid hit-cancel window when interrupting an attack.

Jump cancels release the combat pose and movement lock before requesting the
normal grounded jump. Keyboard/gamepad Jump and HUD RequestJump share the same
gate. Launcher jump-follow and aerial attacks are described in AirCombat.md.

A hit-cancel weapon switch commits the equipment change immediately and blends
to locomotion; the next attack uses the new style. Normal idle switching keeps
the draw/sheathe animation. Chapter restrictions still apply.

Play-mode checks: hit then request each action inside/outside the window; repeat
on a miss, block and parry; verify the next swing must earn its own hit; verify
death, guard break, counters, stamina and chapter equipment restrictions.

15 November 2026: completed SimpleCombatControls recipes can interrupt attacks without a confirmed hit or a melee cancel window. Regular melee chaining keeps the rules above. Bhargavastra is P P B (Melee, Melee, Shoot); Hima is P C P. Any overlapping completed recipe resolves after a 0.25-second pause. Dodge, counter, equipment changes, guard and incapacitation remain protected.
