# Throwing animations

Player throws use the imported Kevin Iglesias Human Throwing Animations clips.

| Action | Male clip | Gameplay timing |
| --- | --- | --- |
| Parashu throw | ThrowWeapon01_R | Release at 36% of the clip; windup runs at 0.8x, release at 1.6x, recovery at 1.1x |
| Recall gesture | ThrowBoomerang01_R - Wait | Return flight begins at 15% |
| Catch | ThrowBoomerang01_R - Catch | Catch starts within two metres; restore held weapon after 45% and arrival at hand |
| Object aim | ThrowBall01_R - Hold | Dedicated looping hold pose |
| Object throw | ThrowBall01_R | Release at 56%; completion follows actual clip progress |

Parashu actions use a full body override and lock movement for a planted stance. Block + attack enters slow-motion axe aim. Use look input to move the reticle between enemies on screen, then press attack again to restore the camera and time scale and start the throw. Block + attack recalls the axe while it is away. Object actions retain the existing upper body layer and camera aiming.

The thrown axe starts at the weapon grip, has a short blade trail, and returns to the hand. Release and catch use restrained camera impulses and existing audio. Confirmed hits use heavy impact feedback and preserve 24 damage per outbound/return hit. Taking a hit cancels an unreleased throw. Actions reject duplicate throws and conflicting attacks during animation.

The controller and player assets are configured. `Tools > Tapasya > Use Imported Throw Animations` reapplies the mappings; the older ranged setup also invokes this setup.

Validation: run `Tools/ValidateThrowAnimations.cs` through Unity Pipeline `run_script` while the arena is in Play mode. It temporarily disables player combat input and enemies for isolation; exit Play mode afterwards. Results and live captures are written to `Artifacts/ThrowAnimationIntegration/`. The focused checks cover windup, actual clip selection, release, damage, embedding, recall, catch, interruption, object hold, aim cancellation, and throw completion. The full simplified combat suite was not run for this change.
