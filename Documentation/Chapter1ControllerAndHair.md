# Chapter 1 controller and hair fit

## Arena hair replacement — 15 November 2026

User-approved Inspector default: `Chapter1ArenaHair` local position `(0.000812, -0.01485, 0)`, rotation `(0, 0, 0)` and scale `(0.75, 1, 1)`. Keep `SageHairPhysics` enabled and attachment locking active so animation starts from this saved fit. This supersedes the earlier rearward attachment and unit Transform scale described below; the collision measurements below apply to that earlier fit.

Chapter 1 now uses `Chapter1ArenaHair`, with Arena's current hairstyle, matching UVs/material and 32 simulated controls. The previous `SageWavyBun` used a different 18-control mesh. A dedicated `Chapter1ArenaHair_Fitted.asset` bakes the child's fitted proportions into the vertices, control rest positions and bind poses, leaving the hair Transform at unit scale. This preserves the translation-only skinning assumptions used by `SageHairPhysics`. The child's four bone-attached body capsules and head collision volume remain in use, with Arena damping, stiffness, attachment locking and anchored-vertex preservation.

The Arena hair albedo and both older Chapter 1 hair albedo files have zero saturation, using luminance-weighted grayscale with unchanged alpha. Original PNGs are backed up under `Artifacts/Chapter1HairRepair/`. This also removes the warm tint from Arena's shared hair texture.

`Tools/MatchChapterOneArenaHair.cs` applies the replacement. The rearward attachment uses Arena's local Z of -0.025 m, covering the rear scalp. `Tools/VerifyChapterOneArenaHair.cs` tests 12 translated/rotated poses with head and shoulder movement. The final check passed: anchored vertex error 0, maximum body capsule penetration 0.00000114 m (under the existing 0.001 m tolerance), and skinning error 0.00000183 m. Every pixel in all three textures was checked for zero saturation and unchanged alpha and dimensions. Front and side previews are `Screenshots/Chapter1-Hair-After.png` and `Screenshots/Chapter1-Hair-After-Side.png`. Actual gameplay animation and target-device review remain manual checks.

## Earlier controller fit

Updated 11 November 2026 in `Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity`.

The child uses a CharacterController height of 1.2 m (previously 1.35), radius 0.16 m (previously 0.22), center Y 0.6 m, skin width 0.015 m and step offset 0.18 m. The Starter Assets ground-check radius is 0.16 m and offset -0.08 m.

Chapter hair retains its fitted mesh, transform and 18 simulation bones. The existing SageHairPhysics now uses Arena's stable spring tuning: damping 0.45, stiffness 550, maximum displacement 0.012 m, fixed attachment and preserved anchored vertices. Four capsules are fitted to the child's own chest, upper back and shoulders. The previous child hair settings were damping 0.18, stiffness 95, maximum displacement 0.055 m and no body collision capsules.

Only the Chapter 1 scene is saved by `Tools/FitChapterOneControllerAndHair.cs`. Shared meshes, vendor assets and Arena settings are preserved.

The current combat video recorder checks the saved capsule dimensions, hair configuration and bounded hair motion during actual Chapter 1 attacks. Outputs are in `Artifacts/CurrentCombatVideos/`.

The child scene also uses a dedicated unarmed style with a 0.6 m approach distance, preserving Arena's style. Final video verification passed 31 Chapter 1 checks, including real punch/launcher contact, saved capsule dimensions, active body collision capsules and bounded simulated hair motion. See Artifacts/CurrentCombatVideos/README.md.
