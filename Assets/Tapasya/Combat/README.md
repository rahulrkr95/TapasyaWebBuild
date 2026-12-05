# Tapasya: Parashu axe combat

For the 16 November 2026 Devotion/style-combo system, aimed aerial approach,
Bhookamp launch effects and Bhargavastra arrow rain, see
`Documentation/DevotionAndDivineFlow.md`. Older stamina descriptions below are
historical; stamina has been removed from gameplay.

## Current game status

As of 11 October 2026, Tapasya is a playable third-person 3D axe-combat prototype in a test playground. The player uses a Parashu/battle axe against a damage target, with desktop, gamepad and mobile touch controls. The implemented scope is the combat foundation; a complete adventure/RPG loop is not implemented.

The original combat playground has been removed. Use Assets/Tapasya/Scenes/ForestArena.unity for combat development and validation. The player prefab, input, combat Animator, axe and mobile HUD are assigned. The remaining sections describe historical Phase 1 behavior; see Documentation/AttackAnimationInventory.md for the current animation mapping.

## Engine and technical stack

Versions below are taken from ProjectSettings/ProjectVersion.txt and Packages/manifest.json.

| Area | Current setup |
|---|---|
| Unity Editor | 6000.3.8f1 |
| Language | C# |
| Rendering | Universal Render Pipeline 17.3.0; linear color space |
| Input | Unity Input System 1.18.0; PlayerInput and Shastra.inputactions |
| Camera package | Cinemachine 3.1.7 |
| Movement | Unity Starter Assets ThirdPersonController and CharacterController |
| Animation | Humanoid FBX retargeting and ShastraCombat.controller |
| HUD | UI Toolkit, UIDocument, UXML/USS and custom vector icons |
| Move configuration | CombatMove ScriptableObject assets |
| Damage detection | 3D Physics.OverlapBox queries interpolated between weapon poses |
| Saved input settings | PlayerPrefs binding-override JSON |
| Test tooling | Unity Test Framework 1.6.0 and custom Play-mode validation menus |
| Editor integration | Unity Pipeline 0.8.0-exp.1 |
| Product version | 0.1.0 |

AI Navigation 2.0.10, AI Inference 2.6.1, AI Assistant 2.20.0-pre.2, Multiplayer Center 1.0.1, Timeline 1.8.10 and Visual Scripting 1.9.9 are also installed. Their presence does not establish implemented enemy AI, multiplayer or other gameplay features.

## Runtime architecture

Runtime combat scripts live in Assets/Tapasya/Scripts/Combat; mobile UI lives in Assets/Tapasya/UI/Mobile.

| Component | Responsibility |
|---|---|
| ShastraCombatController | Action state, combo queue, cooldowns, roll displacement, block/parry and incoming damage |
| CombatAnimatorBridge | Starts real Animator states and reads normalized clip progress |
| CombatMove | Configures damage, timing windows, recovery and roll distance |
| WeaponHitbox | Samples the animated axe volume and deduplicates receivers per swing |
| CombatHealth | Health, damage, full-health restoration API and death/change events |
| EnemyDamageReceiver | Basic target damage reception through IDamageReceiver |
| CombatInput | Physical/touch combat input, HUD mouse filtering and interactive rebinding |
| StarterCombatMovementAdapter | Suppresses locomotion during combat while retaining gravity and camera updates |
| HandWeaponMount | Attaches the weapon prefab to the humanoid right-hand grip |
| ShastraMobileHUD / CombatIcon | Touch controls, safe-area layout, health/action feedback and vector icons |

## Current combat tuning

Values come from Assets/Tapasya/Combat/Moves and ShastraPlayer.prefab. Animation windows are normalized progress, not seconds. Recovery starts after action completion; queued light strikes chain without that recovery between them.

| Move | Damage | Recovery (seconds) | Strike window |
|---|---:|---:|---|
| Light1 | 12 | 0.15 | 0.27-0.46 |
| Light2 | 16 | 0.15 | 0.35-0.67 |
| Light3 | 22 | 0.15 | 0.50-0.82 |
| Heavy | 35 | 0.40 | 0.25-0.43 |
| Dodge | 0 | 0.35 | No damage; invulnerable at 0.10-0.65 |

- Player and playground target maximum health: 100.
- Full three-hit light combo damage: 50 if all strikes connect.
- Light combo queue window: 0.45-0.85; only the first two strikes can queue a successor.
- Roll distance: 3 Unity units, constrained by CharacterController collisions.
- Block facing: 65 degrees either side of forward; blocked damage fraction: 0.15 (85% reduction).
- Parry window: 0.18 seconds; parry cooldown: 0.6 seconds. A fresh block press is required to arm it.
- Attacks, rolls and initial block entry require grounded movement when a ThirdPersonController is present.

## Implemented

Three-hit light combo, heavy attack, directional collision-aware roll, frontal block, timed parry, health/death events, damage interruption and basic enemy damage reception. Starter Assets movement, gravity and camera remain enabled. Combat temporarily suppresses movement/jump/sprint while camera look remains available. Death locks movement; respawn, death and hit-reaction clips are outside this prototype.

The project-owned Assets/Tapasya/Animations/ShastraCombat.controller preserves the original locomotion states and parameters and adds Combat/Light1, Light2, Light3, Heavy, Dodge and Block. CombatActive holds actions until completion/interruption; CombatBlock selects the looping guard. Short transitions return to locomotion. Attack requests enter the requested state at normalized time zero. The original Starter Assets controller is unchanged.

CombatAnimatorBridge reads actual normalized Animator progress. There are no attack-duration coroutines, dummy clips or permanently damaging colliders. CombatMove assets configure damage, recovery cooldowns, strike/queue/invulnerability windows and roll distance. One queued light input advances the combo; Light3 cannot queue a fourth hit. Held block restores after an action without rearming parry. A fresh block press is required; parry has a separate cooldown and frontal facing check.

WeaponHitbox follows the axe head and queries interpolated boxes between animated poses only during the strike interval. Each receiver takes one hit per swing even with multiple colliders. Completion, interruption, disable and parry close the volume. Enemy targets need colliders, CombatHealth and EnemyDamageReceiver. Enemy attacks can call IDamageReceiver.ReceiveDamage with source, damage and attacker world-space origin. No enemy AI is included.

## Imported clips

Your original assignments were retained. FBXs and metadata were moved with AssetDatabase, preserving GUIDs.

| Original file | New path under Assets/Tapasya/Animations/Combat/ |
|---|---|
| light_meele_1.fbx | Light/Axe_Light_01.fbx |
| light_meele_2.fbx | Light/Axe_Light_02.fbx |
| light_meele_3.fbx | Light/Axe_Light_03.fbx |
| heavy_meele.fbx | Heavy/Axe_Heavy.fbx |
| roll.fbx | Dodge/Dodge_Roll.fbx |
| block.fbx | Defense/Axe_Block.fbx |

All six import as Humanoid/Create From This Model with valid Avatars and retarget to the existing character. Only guard loops. Horizontal root translation is extracted and discarded with applyRootMotion disabled, preventing visual lunges away from the CharacterController. Roll movement comes from gameplay. Attack state speed is 1.35, roll 1.6, guard 1. No extra downloads are required.

Strike windows follow sampled animated blade motion: Light1 .27-.46, Light2 .35-.67, Light3 .50-.82, Heavy .25-.43. Combo queue windows remain .45-.85. Refine these editable CombatMove settings during playtesting.

## Real axe and setup

The imported Assets/Snake3D/Battle Axe/Prefabs/axe.prefab is used through Assets/Tapasya/Weapons/Parashu/BattleAxe.prefab. A project-owned URP/Lit material copy retains its base texture and normal map; vendor originals are preserved. HandWeaponMount attaches it to the existing right-hand grip with a shaft offset. The damage box is assigned to the axe head; weapon visuals have no damage colliders. The earlier prototype axe is retained as an unused development asset.

Grip offsets, rotation, volume dimensions and damage layers are editable in ShastraPlayer.prefab. Clips retain their supplied hand poses; no two-handed IK correction is added. Final hand contact and combat feel may benefit from art/playtesting refinements.

For another Starter Assets Humanoid player, select its root and run Tools > Tapasya > Install Shastra on Selected Player, then save. This assigns combat components, input clone, moves, the integrated controller and real weapon. Install Mobile Controls in Current Scene adds the HUD. The prepared playground already has all assignments.

## Controls

| Action | Keyboard/mouse | Gamepad | Mobile |
|---|---|---|---|
| Move/look | Starter Assets defaults | Left/right sticks | MOVE/LOOK sticks |
| Jump/sprint | Starter Assets defaults | Starter Assets defaults | JUMP / hold SPRINT |
| Light attack | Left mouse | RB/R1 | LIGHT |
| Heavy attack | E | RT/R2 | HEAVY |
| Roll | Left Ctrl | B/Circle | ROLL |
| Block/parry | Hold right mouse; press for parry | Hold LB/L1 | Hold BLOCK; press for parry |

Edit Assets/Tapasya/Input/Shastra.inputactions for configurable defaults. CombatInput.Rebind(actionName, bindingIndex) provides interactive rebinding, Escape cancellation and saved PlayerPrefs overrides. A rebinding menu is not included.

The UI Toolkit HUD supports independent fingers, safe-area insets and compact layout. Release/cancel/capture loss, focus loss, app pause and disable clear touches. Touch combat merges with physical input. The original Starter touch panel remains disabled to avoid duplicates. Android/iOS hardware and physical gamepad testing remain required.

## Build and platform status

EditorBuildSettings.asset enables MainMenu, ForestArena and Chapter1JamadagnisAshram. MainMenu is the startup scene.

Saved Android settings specify ARM64, IL2CPP and minimum SDK 25, with automatic target SDK selection. These settings do not establish a successful Android build. The company name is still DefaultCompany and Android/iOS application identifiers retain Unity template defaults; replace these before release.

Android/iOS hardware testing and physical gamepad testing remain required. No measured FPS, memory budget, verified shipping build or performance target is documented here.

## Validation and limits

Previously recorded Play-mode results: 33 framework checks, 22 injected touch/input checks and 45 checks using actual imported Animator clips. These historical results were not rerun during the 11 October 2026 documentation inspection. Coverage includes damage timing/deduplication, skipped windows, combo bounds/cooldowns, parry expiry/rearm/facing, roll invulnerability, health/death, three-clip combo playback, heavy damage, roll displacement, guard entry/release, interruption and locomotion restoration. The animation suite advances Animator frames manually and follows the blade with a transient target to isolate timing from target placement. It supplements gameplay testing and does not replace device/combat-feel testing.

Rerun Tools > Tapasya > Validate Phase 1 in Play Mode, Validate Mobile Controls in Play Mode and Validate Imported Animations in Play Mode. Pose renders were reviewed with the real axe. No synthetic animation assets are shipped. No Astra powers, Tapasya mechanics, divine boons, progression, story missions or elaborate AI are implemented.

## RPG HUD and click routing update

The mobile HUD now includes native vector axe/heavy-axe, shield, roll, jump and sprint icons, a smoothly updating health bar, pressed/active highlights, action progress rings, recovery dimming and a live combat status label. Visual dimming explains action locks without preventing combo input or held block. Mouse-bound combat actions are suppressed over HUD controls, including quick press-and-release clicks; touch buttons continue to route their own action. Mouse attacks outside controls and keyboard/gamepad bindings remain available.

Tools > Tapasya > Validate HUD Mouse Routing in Play Mode checks each button against its actual gameplay state and the physical mouse binding. It temporarily selects gameplay input buffers for the Editor test and restores focus settings afterward. Use the Game view in Play mode to interact; HUD elements displayed in Edit mode do not run gameplay.

Previously recorded final HUD verification: 32 mouse/button routing checks, 22 multi-touch checks, 33 combat framework checks and 45 imported-animation checks passed (132 total). The RPG panel was rendered at 1280x720 and reviewed for icon visibility, text and button placement. These results were not rerun during the documentation inspection. Device testing remains required.

## Not yet implemented

- Autonomous enemy AI, enemy attack behavior, bosses and encounter logic.
- Story missions, quests and a developed adventure/world loop.
- Astra powers, Tapasya mechanics, divine boons and character progression.
- Inventory, equipment selection and a player-facing weapon selection system.
- Respawn flow, death animation and hit-reaction clips; death currently locks movement.
- A player-facing input rebinding menu and two-handed weapon IK correction.
- Multiplayer, player accounts, cloud saves, in-app purchases and ads.

The playground and HUD provide a foundation for these systems; an RPG-styled HUD does not imply that RPG progression already exists.
