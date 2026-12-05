# All-moves hit-area video

Capture scope: currently assigned player combat moves in the Arena, including bow aim/walk/shoot/fire arrows, equipment transitions, all directional axe attacks, guards and timed counters, unarmed attacks, full neutral combo branches, isolated aerial strikes, jump/double jump, throwable props and all four Astras. This does not enumerate unused imported animations or enemy-specific move sets.

The 1280×720 recording runs at normal gameplay speed with an orbit camera. Red wireframes observe actual melee physics query boxes, arrow/Astra swept collision volumes, thrown-object colliders and released axe-wave volumes. "HITBOX CLOSED" means no damaging query was observed on that frame. Broad query volumes may exceed the visible weapon/VFX mesh. A half-speed copy duplicates frames for review; its burned-in source time and 1x label describe the original capture.

Aerial strike slots and counter variants are isolated by the transient fixture to show every assigned animation. Ground combos use gameplay attack requests. The Astra segment invokes the real cast request; the GUI sequence path was separately verified in Artifacts/GameplayRevision/validation.txt.

During preparation the recorder exposed a bow transition cancellation: a momentary state mismatch could bypass the initial blend grace after a clip had been observed. BowCombat now grants the requested state 0.25 seconds before treating a mismatch as interruption. The previous first-person-independent fixture showed normal arrow sweeps, while suppressed-HUD capture reproduced cancellation. The final take must pass the bow sweep checks before delivery.

The legacy recorder's strict stationary-move drift assertion is skipped only for ReviewAll so visible drift can be reviewed rather than terminating the movie. No movement correction is applied to conceal it. Recording objects, camera changes, unlocked stamina fixture and disabled enemies exist only in Play Mode; scenes and prefabs are not saved.

Capture entry: Tools > Tapasya > Record All Moves With Hit Areas.
Latest raw take path: Artifacts/AllMovesHitAreas/latest.txt.
Finalize passing takes with Tools/FinalizeAllMovesHitAreas.ps1; it embeds chapters, produces the half-speed video, verifies decoding and writes move-index.md.

Completed take: Artifacts/AllMovesHitAreas/20261109_180850. PASS: 57/57 actions, 6,338 gameplay frames, 7,940 query samples. Normal speed duration: 211.3 seconds. The windup of zero-damage Astra invocation moves may show a zero-damage body query before the projectile is released; its 25-damage sweep is separate.

10 November complete fixed-camera take: Artifacts/AllMovesHitAreas/20261110_065237. PASS: 68/68 actions, 7,384 frames, 8,156 query samples. Includes all five Astra definitions, Pārvata's three eruptions and full burn, current split-arrow volley, prop aim/walk/cancel, movement, and armed jump/dodge. Duration 246.1 seconds, 68 chapters. Pārvata begins at 237.7 seconds. Ground eruption and burn overlap-sphere queries are shown as red spherical rings. Decoder verification passed. No scene was saved; Editor reports an unsaved scene after exit, which is left intact.
