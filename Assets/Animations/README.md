# Animation locations

The player animation clips are organized under `Assets/Animations/Player`:

- `Combat/Axe`: light/heavy attacks, combos, counters, and axe guard, in separate subfolders.
- `Combat/Unarmed`: light/heavy attacks, counter, guard, and Brawler source files.
- `Combat/Dodge` and `Combat/Reactions`: shared rolls, hit reactions, and death.
- `Combat/Archery`: bow draw and release sources.
- `Locomotion`: normal walking, running, strafing, jumps, and landings.
- `Equipment` and `Interaction`: equipment changes and object throws.

See the [current player animation inventory](../../Documentation/PlayerAnimationLocations.md).

The player Animator, Arena override, and upper-body masks are under `Player`. Archived player clips live under `Assets/AnimationArchive`. Enemy animations are under `Enemies`, grouped into humanoid and animal clips. Civilian animations are under `NPC/Male` and `NPC/Female`. The unused imported RPG library remains under `RPG`. Animations embedded inside character model FBX files stay with those models.

Moves preserve asset GUIDs and clip identities. `UsedAnimationPaths.txt` resolves historical paths to their current destinations.
