# Unity project context

- 16 November 2026: Devotion replaces stamina; Divine Flow ranks confirmed combat and scales enemy death drops. Paid bow/throw/Astra actions, aimed air approach, Parvatastra juggling and ballistic Bhargavastra are described in `DevotionAndDivineFlow.md`. Unity 6000.3.28f1, URP 17.5.0, Input System 1.20.1. The saved capacity-upgrade ID remains stable.

Inspected 3 November 2026 for the axe shockwave feature.

- Confirmed Unity 6000.3.8f1, URP 17.5, Input System 1.19, Cinemachine 3.1.7 and Unity Test Framework 1.6 (`ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`).
- First-party runtime code is primarily `Assets/Tapasya/Scripts/Combat`; UI uses UI Toolkit in `Assets/Tapasya/UI/Mobile`. Editor setup/validation utilities live in `Assets/Tapasya/Editor`. Combat code uses the default Assembly-CSharp boundary; Starter Assets has separate assemblies.
- `ShastraCombatController` owns player action state, stamina, guard, equipment changes and damage reception. `CombatMove` and `CombatStyle` ScriptableObjects configure attacks; `CombatAnimatorBridge` reads actual animation progress; `WeaponHitbox` owns melee sweeps and per-move hit deduplication. Damage routes through `IDamageReceiver`/`DamageInfo` to `CombatHealth`.
- `StarterCombatMovementAdapter` suppresses Starter Assets movement only for blocking action states (melee/dodge, incapacitation), not guarding or bow actions. Bow and prop actions use upper-body Animator layers. `CombatTargeting` and `TargetLocomotionAnimation` manage facing and locomotion selection.
- Player controller: `Assets/Animations/Player/ShastraCombat.controller`; player prefab: `Assets/Tapasya/Prefabs/ShastraPlayer.prefab`. Build order is MainMenu, ForestArena, Chapters/Chapter1JamadagnisAshram, Chapters/Chapter2AkhandTapasya (`ProjectSettings/EditorBuildSettings.asset`). No first-party network authority was found in the inspected combat paths.
- Current light attacks use RPG DoubleL clips; the older animation inventory is stale. See `SlashingWaves.md` for the verified current event targets.
- Existing validation commonly uses public static Play Mode checks with isolated objects and assertions. Unity Pipeline is installed and exposes a local Editor service; its connection file is `Library/Pipeline/.unity-pipeline-port`. Treat that file's token as private and do not copy it into documentation or artifacts.
- Existing user changes were present in player/arena assets and project settings before this task. Preserve them. No package, scene or prefab rewrite is required by shockwaves.
- Target device/build performance and visual wave polish still need gameplay review after manual animation events are placed.

- 9 November 2026 gameplay revision: see `GameplayRevision.md` for loading, GUI Astra sequences, imported spellcasting/VFX assets, URP conversion, double jump and bow-only Chapter 1 restrictions. This supersedes older Chapter 1 unarmed-combat notes. Arena applies all physical upgrade ranks transiently.

- 15 November 2026: merged Chapters 2 and 3 into Chapter 2: Akhand Tapasya; see ChapterSelection.md. Chapter 2 retains its locked menu state. Scene GUIDs were preserved. Input System is now 1.20.1. Unity Pipeline is available through Tools/ChapterUnity.ps1.

- 15 November 2026 combo cancellation: completed SimpleCombatControls recipes interrupt attacks via RequestAstra's opt-in cancelAttack argument; protected actions remain gated. Bhargavastra uses PPB (bow), Hima PCP has no shared prefix, and future overlapping recipes resolve after 0.25 s. Unity is now 6000.3.28f1. C# compiled with Unity Roslyn/project references; live Editor validation timed out during shader compilation. See SimplifiedCombat.md.
