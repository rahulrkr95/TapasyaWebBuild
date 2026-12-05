# Archery

Hold **Q**, **D-pad down**, or the **BOW** touch button to draw. Aim with the existing camera/look controls, then release to shoot. Releasing during the draw queues the shot after drawing finishes. Escape, blocking, dodging, taking damage, death, lost focus, or pausing cancels aiming.

Drawing or aiming within three metres of a playing fire/flame particle effect ignites the arrow. The crosshair shows **FIRE** and the HUD bow icon gains a flame. Normal arrows deal 24 damage; fire arrows deal 36. Arrows stop at the nearest solid obstacle and use the existing damage receivers.

The bow and arrow use the imported Medieval Weapon Pack models, adapted into `Resources/Archery/EquippedBow` and `ArrowVisual` with URP materials. The bow follows the left palm, its string follows the right-hand nock, and the arrow points toward the aim direction. The bow model has no Animator or Avatar; the player continues using the single `ArmatureAvatar`. `BowCombat.bowPrefab` can override the shared model.

`ShastraCombatController` adds `BowCombat` automatically, so the arena, Chapter 1 and future scenes using the shared player combat setup receive archery. Future fire effects should include a particle system with `Fire` or `Flame` in its name. Inactive or stopped effects cannot ignite arrows.

`Tools > Tapasya > Configure Archery` imports the supplied humanoid animations, creates the shared animator states and Resources assets, and applies 0.5× playback to Brawler attacks, guard, reactions and movement clips. The active bow FBX files live in `Assets/Animations/Player/Combat/Archery`.

## Validation

Validated in Unity Play mode in ForestArena and Chapter1JamadagnisAshram: drawing reaches a held aiming pose, release returns to idle with normal animator speed, fire proximity is detected in both scenes, and Chapter 1 ignites an arrow near a torch. Isolated projectile targets confirmed 24 normal damage and 36 fire damage. The Chapter 1 aiming HUD was captured in `Artifacts/ArcheryReview/chapter-fire-aim.png`.
