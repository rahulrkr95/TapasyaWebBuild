# Chapter 1 spawn and river access

Updated 15 November 2026.

The requested starting location is the open courtyard immediately east of the ashram, at `(-3, 27.3029, -9)`, facing 30 degrees toward the courtyard. A two-metre capsule clearance query found no obstacles. The scene was saved with this position; `Artifacts/Chapter1TraversalSafety/AshramSpawn.json` records the check.

The saved player spawn was at Y 25.15 while the edited terrain at (-6, -6) was Y 27.2029. The player therefore started underground despite a working TerrainCollider and collision layers. The scene spawn is now Y 27.3029. `ChapterSpawnPose` also lifts buried starts above the current terrain, keeping elevated starts intact and disabling the CharacterController during the animator's temporary origin rebind.

The 114 existing river exclusion boxes now extend from below the terrain to above its maximum elevation and cover the full channel width. The bridge opening remains clear. Two tall collision barriers follow the bridge sides to prevent jumping from the deck into the river. These are invisible collision volumes; the bridge remains the crossing route.

`Tools/FixChapterOneTraversal.cs` applies the scene changes and preserves a scene backup under `Artifacts/Chapter1TraversalSafety/`. `Tools/VerifyChapterOneTraversalSafety.cs` checks 72 attempted river entries from both banks at ground and elevated heights, crossings in both directions, side exits from the bridge, and the live player's terrain clearance. Both bridge crossings passed with zero horizontal target error. The live player was grounded after 330 frames / 18.98 seconds of gameplay. Final evidence is written to `Artifacts/Chapter1TraversalSafety/Verification.json`.

Validation uses the player's CharacterController dimensions and real scene collision in Play mode. Target-device input and rendering were not tested.
