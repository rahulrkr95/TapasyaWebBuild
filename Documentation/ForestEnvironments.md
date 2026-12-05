# Forest Arena and childhood ashram

- Main menu **Arena** opens `ForestArena` with existing waves, controls, player, combat moves, and progression.
- **Story Mode** opens **Chapter 1: Jamadagni's Ashram** (`Chapter1JamadagnisAshram`), preserving the previous ashram, banyan, shelters, ritual area, and training gameplay. This environment update does not add story missions or a new child character model.
- Arena has mixed broadleaf/conifer forest, boulders, undergrowth, one central ritual kund, and four existing timber torch fires. Wildlife glades contain four idle animated deer outside the combat boundary. The ashram has two deer, two chickens, and a dog. Arena waves now include the Animals_FREE tiger, introduced immediately after the first bare-fist brawler; Chapter 1 has no tiger enemies.
- Arena and Chapter 1 both use `ForestWeatherCycle`, holding each phase for 75 seconds, then blending over 18 seconds. Order: Sunny → Rainy → Night → Rainy → Sunny, repeated. The returning Sunny is also the beginning of the next loop.
- Lighting, procedural sky parameters, fog, rain emission, and ambient audio use the same smooth transition weight. Rain and night ambience are generated locally at runtime. Fire particle systems, positional fire audio, and warm point lights remain independent of weather.
- Weather follows game time, so pause also pauses the cycle. Effects volume controls the weather ambience. Sky instances and generated audio clips are released when leaving either scene.

Validation completed in Unity Editor:

- Main menu Story route loaded Chapter1JamadagnisAshram with both shelters and its animals.
- Main menu Arena route loaded ForestArena with the weather controller and visibility fill.
- Live accelerated cycle: Night → Rainy → Sunny → Rainy → Night → Rainy (continuous equivalent of the requested cycle); 1,978 frames advanced. Intermediate rain blends, active rain particles/audio, and live enemies observed.
- Existing ForestCombatValidation passed (directional moves, dodge, tapasya unlock gating, saved progression restoration).
- Original ForestEnvironmentReview passed (separate chapter build registration, conifers, central kund, four torches, four deer; predates Arena tiger integration).
- Sunny, rainy, night, overview, ashram, deer, menu, and live combat screenshots are in Artifacts/EnvironmentReview.
- No C# compilation failures or current Console errors/warnings at final review. Device builds and mobile performance were not tested.

Use Tools → Tapasya → Separate Childhood and Forest Arena to reconstruct the Arena additions. Existing Chapter1JamadagnisAshram is never overwritten by that tool. Run `ForestEnvironmentReview.Capture()` for the scene checks and rendered captures.

## Arena tiger and startup framing

- `ArenaTigerSetup.Apply()` creates the Animals_FREE tiger combat prefab and updates Arena waves without changing their counts or timings. Difficulty sits between the bare-fist brawler and swordsman: 65 health, 10 damage, 1.9 m/s. It uses the existing targeting, guard, parry, counter, knockback, death and pooling paths. Imported player-input scripts are removed. A sampled bite clip supplies windup/contact/recovery because the pack only provides idle/walk/run clips; `TigerEnemyVisuals` supplies falling/recovery for its non-humanoid rig.
- Twelve nature-pack stones with colliders sit within the playable clearing, avoiding the player and enemy spawn locations. They are static scenery with Contribute GI enabled.
- Arena and Chapter 1 follow cameras start 4.5 metres behind the player with a smaller shoulder offset and 50-degree field of view. The saved main-camera pose matches the follow camera, keeping the player visible at startup.
- `ArenaTigerValidation.Run()` verifies the Arena in Play mode: starting player framing, stones, wave order, difficulty, input removal, actual animated bite/contact, one damage application per attack, rear parry, tiger targeting, counter, stagger, death and pooled reset.
- Review captures are in `Assets/Artifacts/ArenaUpdate`. Generate lighting after final scene edits; this update does not run a lighting bake.
