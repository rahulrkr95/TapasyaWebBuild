# Minimap and heavy impact

Both `Chapter1JamadagnisAshram` (Chapter 1) and `ForestArena` have a `LevelMinimap` on their gameplay HUD. It uses a baked 512px overhead image, with a north-up player arrow and labels updated at 10 Hz. It adds no runtime camera or render texture. It follows the gameplay safe area and hides with the controls when menus open.

## Places and level expansion

- In the scene, expand **Map Places (add labelled children here)**. Move or duplicate a child and edit its **Level Map Marker → Label / Color**. Any scene object can also receive a `LevelMapMarker` component.
- On the HUD's `LevelMinimap`, adjust **World Center** (world X/Z) and **World Size** (square width in metres) as the level expands.
- Use **Tapasya → Minimap → Bake current level** after changing the level. Baking saves the scene and replaces its overview image in `Assets/Tapasya/UI/Minimap`. Existing bounds and place markers are preserved.
- Markers present at scene start are loaded automatically. Call `RefreshMarkers()` after adding new marker objects during gameplay.

## Heavy contact

Successful player heavy hits briefly slow the game almost to a freeze for 85 ms. One shared hold prevents crowd hits from stacking the pause. Heavy hits use a deeper pitch on the existing HeavyHit audio bank, push living enemies at least 2.4 metres into their existing knockdown/get-up reaction, and push lethal ragdolls harder. Camera impulses are shorter and weaker, with at most one pulse per swing. Misses, ignored contacts, and light attacks do not start the heavy hold. Opening a menu releases the hold before storing the pause's resume speed.

## Verification

`Tapasya.Editor.MinimapImpactValidation.Begin()` runs a Play-mode check in the currently open gameplay scene, writes results and a gameplay screenshot to `Artifacts/MinimapImpactReview/<scene>/`, then stops Play mode. It checks advancing frames, map layout and coordinates, authored labels, light/heavy distinctions, shared impact timing, enemy displacement and knockdown, lethal ragdolls, ignored hits, and actual menu pause/resume. Test enemies and state changes exist only for that Play session.
