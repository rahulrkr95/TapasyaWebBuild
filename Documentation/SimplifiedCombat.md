# Shared combat controls and Astra combos

Devotion, Divine Flow, Bhookamp juggling and the ballistic Bhargavastra
finisher now follow [DevotionAndDivineFlow.md](DevotionAndDivineFlow.md), updated
16 November 2026. Its resource rules supersede older stamina behavior.

Updated 15 November 2026.

The same input and combat controllers run in Arena and Chapter 1. Chapter 1 starts unarmed and permits fist/kick combos, unarmed hold launcher, aerial combos, bow, guard/parry, dodge and jumping. Parashu, throw/recall and every magic shot/Astra are locked there. Arena has acquired Parashu and Astra powers.

| Action | Keyboard/mouse | Controller | Touch |
|---|---|---|---|
| Melee light / air chain | Tap left mouse | Tap RB | Tap PARASHU / UNARMED |
| Rising strike + follow on launch contact | Hold left mouse 0.25 s | Hold RB | Hold melee |
| Aerial descending finisher | Fresh hold while airborne | Fresh hold RB | Fresh hold melee |
| Enter axe aim / recall while axe is away | Block + left mouse | LB + RB | BLOCK + melee |
| Select a target while aiming | Mouse look | Right stick | Look swipe |
| Confirm axe throw | Left mouse | RB | Melee |
| Quick arrow | Tap T | D-pad Right | Tap SHOOT |
| Charged arrow | Hold T, release | Hold D-pad Right, release | Hold SHOOT, release |
| Basic magic shot / combo input | Press E | Press RT | Press ASTRA |
| Jump / platform second jump | Space | A | JUMP |
| Dodge | Left Ctrl | B | ROLL |
| Guard / timed parry | Right mouse | LB | BLOCK |

## Variable Astra sequences

P = melee (Parashu or fists), LMB. C = ASTRA button, E. B = SHOOT button, T. Bhargavastra uses the bow recipe P P B. Cast may appear in the middle or more than once; the final input need not be Cast. Inputs are recorded during recovery. A completed recipe starts its finisher immediately, interrupting the current attack even on a miss. Protected actions, guard, stun, chapter restrictions and aerial eligibility still apply; blocked finishers remain buffered for up to 2.5 seconds. Overlapping complete recipes wait only 0.25 seconds for continuation. Hima no longer overlaps Bhargavastra and starts immediately. Short suffixes cannot steal a longer recipe. Intermediate Cast does not erase the history. The last 2.5 seconds between key presses determine continuation; inactive sequences expire. Damage scaling remains attached to each power when its recipe changes. The HUD displays the current key sequence.

| Sequence | Invocation | Damage multiplier |
|---|---|---|
| C alone, with no completed recipe | Glowing purple projectile | None |
| C P B | Agneyastra glowing red arrow becomes an explosive fireball | 1x |
| P C P | Hima outward snow burst: 5 m radius; surviving enemies freeze for 5 seconds | 1x |
| C P P C | Varunastra forward water surge | 1.25x |
| P P B | Bhargavastra bow arrow volley | 1.5x |
| C C P P | Bhookamp ground eruptions (unarmed only, 40 Devotion) | 2x initial impacts |

Bhookamp starts on the final unarmed attack press and leaves a fire patch. Basic shots and projectile Astras can cast airborne; ground eruptions wait for landing. Tap Cast for a spell or combo input. Hold Cast for 0.45 seconds near an available Havan Kund to begin Tapasya. Release after it starts, then hold Cast again to cancel. No spell selector or separate J/K/Enter sequence mode is used. Damage and cancelled input clear pending combos. New attack input replaces a pending invocation. Recipe strings can be extended; the buffer length is calculated from the longest recipe.

## Parashu away and unarmed combat

Throwing switches the Arena player to the same unarmed style used by Chapter 1. Normal melee presses punch/kick; a ground hold performs an unarmed rising strike. The HUD changes from axe/PARASHU to fist/UNARMED. Arena retains its acquired magic and bow abilities while unarmed.

The axe deals 24 damage to its first outbound target and embeds in that enemy, following its movement. World hits lodge the axe in the environment. A missed throw stops at its range limit. It stays away until Block + Attack recalls it; it does not automatically return after one second. If its host disappears, it remains recoverable from its last position. Recall damages the embedded target when extracted and other enemies along its path, once per target on that leg. The player stays unarmed until the axe reaches the hand, then returns to Parashu combat. The return can pass through obstacles to prevent losing the weapon. Chapter 1 cannot throw or recall an unacquired axe.

## Other behavior

Movement plus light/heavy no longer selects directional attacks in either Chapter 1 or Arena. Movement can accompany the normal light chain or held rising attack. The tech tree no longer advertises directional attack inputs.

Parashu light chains use three distinct clips on ground and in air: `Axe_Light_Neutral.fbx`, `Axe_Light_Left.fbx`, then `Axe_Light_Right.fbx`. Each retains its authored start/release/end slash events. Stage damage remains unchanged.

Parashu's held rising attack uses `Rising Cleave.fbx` (Rising Cleave). The cleave itself lifts the player as it launches enemies. Airborne light taps chain into an axe-first dash, a forward spin, and a heavy ground pound. This animation is excluded from automatic parry counters; the armed counter remains the axe jab. The historical `CombatStyles/AxeCounter` resource supplies the rising attack's animation state and contact window.

A melee press attacks immediately. Continuing to hold on the ground requests a launcher once per press. Confirmed launch contact triggers jump follow, while misses remain grounded. One platform-assisted additional jump is available per airtime. Bow reaches full charge in 1.1 seconds, scales to 2.5x damage, and pierces enemies at full charge while stopping at world geometry. Current clips are reused and need animation polish.

## Verification

Outside Play mode in the Arena, run `Tapasya.Combat.SimpleCombatValidation.Begin()` through Unity eval. The opt-in harness uses temporary setup and real animation/hitbox contacts, projectiles, touch state, and synthetic mouse/keyboard/gamepad events. It checks variable-length recipe effects, intermediate Cast, weak basic shot, sequence expiry, damage scaling, unarmed chapter policy, embedded axe/recall and HUD icon/label. Results and screenshots are under `Artifacts/SimpleCombat/`. Stop Play mode to discard test setup.
