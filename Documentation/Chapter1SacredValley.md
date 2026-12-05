# Chapter 1 sacred valley

Updated 3 November 2026 in `Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity`.

The chapter now includes Renuka's household hut, village shelters, fenced crop terraces, a cattle shelter and three cows, a river with two cascades, a timber bridge, a mountain ascent with stone inlays and shrine waypoints, and a separate summit havan kund. The home kund is disabled and replaced by a small stone Shiva temple using the existing statue. The home location label is **Shiva Temple**. The banyan canopy was restored after terrain alignment.

Terrain is generated from an authored 1025 × 1025 unsigned 16-bit heightmap. Its size is 400 × 110 × 400 metres at (-200, 0, -200). The export is `Artifacts/Chapter1Review/SacredValley/Chapter1-Valley-1025-16bit.raw`, little endian with rows south to north. A PNG preview and import notes are alongside it. The generator applies terrace, river channel, mountain, and path constraints, rather than attempting to recover elevations from the concept image.

Scene-specific fog fields on `ForestWeatherCycle` preserve the original defaults for other scenes. Cattle have a chapter-specific URP material. Terrain layers use new non-directional ground textures. The minimap was refreshed and assigned to the chapter.

## Verification

- Unity Editor compiled with no current compilation errors.
- Eight authored location labels and no missing scene scripts.
- Maximum sampled mountain-route terrain grade: 33.6 degrees; player's limit: 45 degrees.
- Maximum sampled walking-surface height change: 0.16 m; player's step offset: 0.25 m.
- No missing surface samples along the route.
- Play Mode physics traversal passed 1,893 movement samples from the bridge approach into the summit's usable ritual radius. The temporary CharacterController copied the player's height, radius, centre, skin width, slope limit, and step offset. Maximum horizontal target error was zero. This checks scene collision; it does not exercise gamepad input or animation.
- Home temple active, home kund disabled, summit kund active in Play Mode.
- Rendered overview, settlement, bridge, summit, waterfalls, Shiva temple, and banyan canopy inspected. Captures and `playmode-traversal.json` are in the review folder.

Scene and terrain backups were preserved before the valley and temple changes. No packages were installed. Device builds, mobile performance, baked lighting, and story quests were not validated. This is a playable environment pass using the current asset library; it does not reproduce the reference illustration's final art quality.

## Editor tools

`ChapterOneSacredValley.GenerateHeightmap()` regenerates terrain and repositions landscape scenery. `FinishReview()` refreshes ground inlays, canopy placement, captures, and the minimap. `VerifyTraversal()` requires Play Mode and writes its result artifact. The build and temple menu commands reject duplicate installations. The original pre-valley backup remains under the review folder; do not remove it while using the canopy restoration helper.
