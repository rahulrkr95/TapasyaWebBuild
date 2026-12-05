> Controls updated 11 November 2026: see [Simplified combat](SimplifiedCombat.md). The mappings below describe the previous control scheme.

# Current attack and combo controls

Verified against the player prefab, active `CombatStyle` assets and input bindings on 9 November 2026. Chapter 1 exposes bow attacks only; Arena exposes every option below.

Melee L = LIGHT GUI / left mouse / gamepad RB. Melee H = HEAVY GUI / E / gamepad RT. Enter a follow-up during an attack's combo window; normal combos allow a short continuation after recovery. Grounded movement plus an axe attack chooses a directional attack instead of the neutral combo, so release movement to enter neutral chains.

| Stance | Sequence | Result |
|---|---|---|
| Unarmed | L, LL, LLL | Punch, second punch, knee finisher |
| Unarmed | H | Roundhouse kick |
| Unarmed | LH | Punch to kick |
| Unarmed | HL | Kick to punch |
| Unarmed | HH | Double kick |
| Unarmed, airborne | L, LL, LLL | Three aerial strikes |
| Unarmed, airborne | H | Aerial finisher |
| Axe | L, LL, LLL | Three-strike light chain |
| Axe | H | Heavy attack |
| Axe | LH | Rising cleave (launcher on surviving target contact) |
| Axe | HL | Retreating cleave |
| Axe | HH | Mountain breaker |
| Axe | LHH | Ground Combo II extended |
| Axe, airborne | L, LL, LLL | Three aerial strikes |
| Axe, airborne | H | Aerial finisher |

| Axe directional input | Light | Heavy |
|---|---|---|
| Forward + attack | Advancing light | Advancing heavy |
| Backward + attack | Retreating light | Guarded heavy / launcher |
| Left + attack | Left sweeping light | Left heavy sweep |
| Right + attack | Right sweeping light | Right heavy sweep |

Astras require keyboard sequences: L = J, H = K, CAST = Enter. These are separate from melee LMB/E. The sequence expires 2.5 seconds after the last key. There are no Astra HUD buttons or on-screen sequence hints.

| Astra | Sequence | Keyboard | Attack |
|---|---|---|---|
| Agni | L L CAST | J J Enter | Enlarged fireball; explodes on contact for 35 damage in a 3 m radius; walls block damage |
| Hima | L H CAST | J K Enter | Ice projectile |
| Varunastra | H L CAST | K J Enter | Forward water surge, 25 damage |
| Bhargavastra | H H CAST | K K Enter | Seven-arrow rapid volley |
| Pārvata | L L L CAST | J J J Enter | Three ground pounds raise boulders; final strike leaves fire for 4 seconds (8 damage/second) |

Pārvata uses the checked in-place overhead combat strike (Axe_Heavy_Forward_InPlace) repeated three times; no crafting clips are used. The actual FREE spellcasting FBXs and cached package were inspected: the Ground Attack demo controller references absent Ground01_L/R FBXs, while its included spell attacks do not make ground contact. Each strike follows actual clip progress; interruption cancels later strikes. Temporary rocks do not block movement. The mountain-raising Astra name comes from the Mahabharata; the ground-pound casting and final flames are gameplay adaptations. Existing four Astra inputs are retained.

Other combat options:

- AIM / Q / D-pad Down: toggle bow aim. SHOOT / T / D-pad Right: fire; hold to repeat and speed up draw/shoot animations. Fire proximity ignites normal bow arrows.
- BLOCK / right mouse / LB: guard. Time the initial block to parry; the counter is automatic. Axe counters choose CounterJab or the existing AxeCounter; unarmed uses its assigned counter kick.
- ROLL / Left Ctrl / gamepad B: dodge roll; movement steers the roll.
- JUMP / Space / gamepad A: jump. Press again while airborne to double jump. After a successful launcher, Jump within 1.1 seconds follows the launched enemy; then use aerial attacks.
- DRAW/SHEATHE AXE / R / D-pad Up: switch axe and unarmed stances.
- SWITCH / Tab / R3: change target.
- PICK UP / F / gamepad X: interact with NPCs or nearby throwable props. With a prop held, AIM and SHOOT become aim/throw. Aimed prop throwing is disabled in Chapter 1.
- Existing axe slash animation events release shockwaves on the moves that already contain those events; there is no separate shockwave key.

Chapter 1 keeps movement, sprint, dodge, target switching, normal/fire bow arrows, jump and double jump. It hides and rejects melee, axe switching, guarding and Astras. Arena unlocks every combat combo and Astra and applies maximum physical upgrade ranks without rewriting saved progress.
