# Chapter 1 and combat revision

The cattle enclosure now has continuous box collision along its visible fence segments. The existing south entrance remains open. `ChapterOneSacredValley.RebuildVillageFencesOnCurrentTerrain` recreates these colliders when rebuilding the environment.

Both fields use denser paired grain plants with varied heights, curved tapered leaves and lightweight golden seed heads. Plants are combined by material; the raised soil beds retain terrain fitting and mesh collision. Rebuild using `ChapterOneSacredValley.RebuildFieldsOnCurrentTerrain` in the Chapter 1 scene.

`ChildhoodStoryScene` installs `ChapterOneMissionPointer`. It points at the nearest unfinished, actionable main quest destination, follows moving NPCs, shows distance, and clamps a directional arrow to the screen edge for destinations outside the camera view. Herb collection and returning to Jamadagni respect their prerequisites. Guidance hides during dialogue, the mission journal, pause, and after chapter completion. Saved story progress is reused.

A successful `RequestAstra` protects the player immediately through the active animation. Protection includes the bow volley and ends on completion, interruption, disable, or death. Ordinary spells and attacks do not gain protection. Collision remains enabled. Parvatastra ground strikes and the final burning area are centered on the caster. Boulders erupt at exposed living enemies' feet within that area, before impact knockback, with one boulder per enemy per strike and no random placement.

Chapter 1 begins unarmed, with no Parashu or Astras throughout. Completing the brothers' training quest grants the bow for the forest journey. Bow input and the Shoot HUD button remain unavailable until that saved milestone is complete. Direct bow-volley Astra calls also obey the chapter restriction. A training completion caption and brother dialogue explain the reward.

Archers turn toward the player throughout the aiming part of their attack animation. Released arrows keep a fixed heading and stop after the archer's configured attack range. Other arrows retain their existing 120 metre default limit.

Validation results are recorded in `Artifacts/Chapter1Gameplay/PlayModeValidation.txt` by the Editor-only `ChapterOneRevisionValidation` component. It uses a temporary scene to allow testing Astras with the Chapter 1 player without changing the chapter's ability restrictions or saved quests.

Validation completed: 31 Play mode checks passed, covering chapter weapon progression, all five Astra invulnerability lifetimes, damage after recovery, enemy-targeted Parvatastra placement, projectile range, and archer aiming rotation. A CharacterController traversal check confirmed that the cattle fence stops the player and its entrance remains passable (`FenceValidation.json`). Runtime and Editor C# compiled using Unity's bundled compiler with existing warnings only. Crop geometry was visually inspected in Unity; rebuilding now explicitly updates mesh channels so Editor graphics buffers show the new geometry immediately.
