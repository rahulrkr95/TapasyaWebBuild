# Agni and Pārvata revision — 10 November 2026

| Astra | Keyboard sequence | Behavior |
|---|---|---|
| Agni | J → J → Enter | Fireball visual enlarged 2.2×. Contact creates an explosion dealing 35 damage to each exposed enemy within 3 metres. Multiple colliders cannot multiply damage; walls block the blast. |
| Bhookamp | CCPP while unarmed | Three quick alternating-hand pounds raise temporary boulders. A slower two-handed fourth pound creates a four-second ground fire. The three opening strikes deal 12 base damage each, the finisher deals 24, and the fire deals 8 damage per second. |

Invocation requires the keyboard sequence followed by Enter within 2.5 seconds of the last input. There are no Astra HUD buttons, cast buttons, sequence status labels, or on-screen recipe hints. Existing Hima, Varunastra and volley sequences remain assigned. Chapter 1 still rejects Astras.

Bhookamp uses `Bhookamp_Four_Ground_Pounds.anim`, baked from the in-place overhead combat strike. The first three strikes play at 2× source speed, alternating right, left, and right. The two-handed finisher plays at 1× source speed. The impact radius grows from 3 m to 5 m. Damage follows Animator progress at each contact, and interrupting the cast cancels later strikes.

Pārvata is the mountain-raising weapon named in the Mahabharata. Ground-pound casting and the final flames are gameplay adaptations.

Assets are configured through `Tools/SetupParvataAstra.cs`, which uses the Editor AssetDatabase and preserves source animations and vendor materials. `AstraVisuals.asset` exposes effect prefabs, fire-sprite material, projectile scale, explosion radius/damage, burn duration/damage, and normalized strike times for tuning or replacing VFX.

Play-mode verification: `Tapasya.Combat.AstraEruptionValidation.Begin()` in the open Arena. Setup is transient and never saves the scene. All 24 checks passed, including physical keyboard input events, absent HUD buttons, invalid sequences, collision-triggered explosion, direct/splash deduplication, wall occlusion, three impacts, burn ticks, leaving the fire, caster immunity, cancellation and cleanup.

Report: [validation.txt](<D:/UnityProjects/Tapasya/Artifacts/AstraEruptions/validation.txt>)

Previews: [Agni fireball](<D:/UnityProjects/Tapasya/Artifacts/AstraEruptions/agni-fireball.png>), [Agni explosion](<D:/UnityProjects/Tapasya/Artifacts/AstraEruptions/agni-explosion.png>), [Pārvata boulders](<D:/UnityProjects/Tapasya/Artifacts/AstraEruptions/parvata-boulders.png>), [Pārvata ground fire](<D:/UnityProjects/Tapasya/Artifacts/AstraEruptions/parvata-ground-fire.png>).

The unrelated pre-existing hair-mesh readability error still appears at Arena startup; the Astra scripts compile and their checks pass.
