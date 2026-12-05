# Mobile performance changes

The melee arena uses prewarmed pools keyed by enemy prefab. Each pool reserves the largest configured wave of that archetype; repeated waves reuse the same instances. The current five waves contain five different archetypes, so there are still fifteen pooled bodies, with only the current wave and short-lived corpses active. Corpses freeze after three seconds and return to their pool. Wave transitions wait until death callbacks finish.

Enemy health bars share the existing UI Toolkit panel. They reuse visual elements, track health, hide for dead/inactive/offscreen enemies, and check camera-to-torso obstruction every 0.12 seconds within 30 metres. Decorative elements do not intercept touch input.

Weapon overlap queries reuse a growing buffer rather than allocate on every sample. Animator boolean parameter metadata and HUD ability icons are cached; health text changes only when its displayed value changes. Attack animation evaluation remains active so offscreen attacks retain correct timing.

Mobile builds select the Mobile quality profile and target 60 FPS. Its existing 0.8 render scale is retained; HDR is disabled, shadow distance is 25 metres, and extra lights per object are limited to two. These affect visual fidelity and GPU cost. Desktop quality selection is unchanged.

Validation: Unity Editor compilation and Play mode wave progression passed, including a temporary repeated archetype wave that rented the same four instances with full health and reset ragdolls. No enemies were instantiated during those combat waves. Use Tools > Tapasya > Validate Arena Waves In Play Mode from a fresh arena run to repeat the lifecycle check.

Device profiling remains required: record CPU/GPU frame time, GC allocation, loading time, peak memory, and sustained thermal performance on a representative low-end Android phone. The 60 FPS setting is a target, not a measured result. No Android/iOS build or device benchmark was performed.

Arena pacing: enemies now activate one at a time; the next enemy spawns 0.8 seconds after a defeat. All five variants walk at half their previous speed. The weapon mount preserves an existing grip's authored local alignment instead of overwriting it at startup. Play mode validation passed for single-enemy progression across all waves and axe grip rotation preservation.
