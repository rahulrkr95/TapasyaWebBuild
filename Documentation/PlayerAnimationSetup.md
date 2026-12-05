# Player animation setup

The player uses one Animator and the existing `ArmatureAvatar` from the Starter Assets Armature model. Compatible FBX clips copy that Avatar instead of generating separate Avatars. Legacy clips from other skeletons are extracted as standalone humanoid `.anim` clips and retarget through the same player Avatar.

Active axe attacks live in `Assets/Animations/Player/Combat/Axe`: neutral, forward, backward, left and right light/heavy attacks, plus the new axe counter. Directional CombatMove assets reference their own states. The original kick and axe-jab counters remain available alongside the new axe counter. Brawler attacks, guard, hit reactions, idle and walking play at 1×, as do the axe attacks.

`Tools > Tapasya > Use New Player Axe Attacks` configures the new clips and preserves enemy overrides. Replaced, unreferenced axe animation FBX files have been deleted. `Tools > Tapasya > Use One Shared Player Avatar` applies the shared Avatar to all player animation imports.

The mobile HUD is authored in both `ForestArena` and `Chapter1JamadagnisAshram` on the UI layer. Its UIDocument layout, menu component and player input references are saved in each scene. Runtime code binds the existing UXML controls; it does not instantiate or destroy HUD GameObjects. `Tools > Tapasya > Author Mobile HUD In Gameplay Scenes` maintains this setup in the Editor. Future gameplay scenes should run `Install Mobile Controls in Current Scene` before saving.
