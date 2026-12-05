# Chapter 2: Akhand Tapasya

Scene: `Assets/Tapasya/Scenes/Chapters/Chapter2AkhandTapasya.unity` — Chapter 2: Akhand Tapasya (अखंड तपस्या), The Unbroken Tapasya. The chapter is visible but locked in the main menu. Arena uses its restored original forest environment.

The playable level is a mountainside with three combat terraces at Y=22, 32 and 43 m. Two broad switchbacks connect every level with the current walking/running animations. The fronts have exposed drops rather than invisible perimeter walls. Tapered rock feet, rock outcrops, mountain ridges, 215 pine prefabs, bushes, meadow, and four deer surround the fighting spaces.

The upper sacred terrace contains the bespoke banyan embedded against the mountain, the existing Shiva sculpture facing outward toward the open valley, and the working havan kund about 5.6 m away. The sculpture's imported front is local -Z; its facing was verified by rendering its actual face from the opening. Havan fire, light, and tapasya interaction are preserved. The minimap shows all three terraces and the shrine. Colour grading uses a lightweight URP global Volume with Neutral tonemapping, exposure/contrast/saturation adjustments and a subtle vignette. Weather remains active, with the rain curtain covering the new elevation range.

## Combat and navigation

Heavy attacks push enemies toward the edge; ordinary hit knockback also applies. Enemies that fall eight metres are defeated and enter the existing death/ragdoll and wave-completion flow. Voluntary enemy movement checks for physical ground support, while hit reactions retain their knockback. Short falls and ordinary ground attacks do not automatically defeat enemies.

`CliffsideCombatant` is attached only to arena enemies by `CliffsideArenaRules`; other scenes keep their existing AI behaviour. A baked NavMesh guides the existing CharacterController across terraces, so no second movement component competes with knockback. The bake includes static trees, rocks, shrine and havan. Radius=.45 m, height=1.8 m, step=.2 m, slope=40 degrees, voxel=.09 m. Use **Tools > Tapasya > Rebake Cliffside Navigation** after moving solid scenery. The normal enemy prefab movement speed remains 1.6 m/s. If the player falls below Y=-15, the arena returns them to the lower starting terrace and applies 25% maximum-health damage.

Traversal currently uses the switchbacks; supplied climbing and hanging animations can be integrated as additional traversal features.

## Verification

- Actual player CharacterController walked both switchbacks to the upper terrace: all 24 corners reached, no blockage.
- In advancing Play mode, an autonomous enemy followed the route from Y=22 to Y=43 and remained alive. The routing test temporarily used 8 m/s to shorten the test; the saved prefab speed was unchanged.
- A heavy hit pushed an enemy off an exposed edge and defeated it. The same hit on safe ground left the control enemy alive. The pre-hit ledge safety check rejected unsupported walking.
- Pooled enemy reuse restored health and cleared fall state.
- Final scene audit: three terraces, 215 pine prefab roots, four deer, outward-facing Shiva, active weather and camera post-processing, no unsupported materials. The successful live run had zero current errors. Final compilation succeeded with zero errors; four existing warnings concern CombatRecoveryValidation.camera and obsolete cloth APIs in clothing editor scripts.
- Close-up, front, overview and statue-facing renders were visually reviewed.

Reports are under `Artifacts/CliffsideArena`: `physical-route-verification.json`, `playmode-verification.json`, `enemy-route-verification.json`, and `scene-audit.json`. The scene before this rebuild is preserved as `before-cliffside.unity` there. Old inactive arena geometry is tagged EditorOnly to exclude it from builds. The scene builder records the initial layout; the saved scene includes the final art pass. Use the saved scene for subsequent edits.

Verification was in the Unity Editor. Android device performance and a release build have not been profiled or validated by this task.




