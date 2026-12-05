# Human Melee enemy variants

Open `Assets/Tapasya/Scenes/ForestArena.unity` and press Play. Fifteen enemies are placed in five sequential waves; the original three-axe arena is retained. Prefabs are in `Assets/Tapasya/Enemies`.

Wave order: **4 Bare-Fist Brawlers → 4 Swordsmen → 3 Polearm Sentinels → 2 Greatsword Brutes → 2 Warhammer Crushers**. Kill every enemy in the current wave to activate the next. Future enemies are inactive (no AI, animation or physics simulation), and no more than four enemies fight at once. Dead enemies remain as fallen bodies.

Select `Arena Enemy Waves` to edit the `EnemyWaveController` wave names and enemy references. Its read-only runtime properties expose current wave, remaining enemies and completion. `onWaveStarted` uses a zero-based index; `onArenaCleared` fires once when the final wave dies. Progression listens to existing CombatHealth death events without per-frame polling or scene searches. Restart Play mode to reset the encounter. Do not reuse the same enemy reference in multiple waves; respawn/pooling is not implemented.

Tools → Tapasya → Configure Melee Arena Waves resets the arena's enemy instances to this default wave layout. Tools → Tapasya → Validate Arena Waves In Play Mode checks all fifteen deaths, inactive later waves, activation order, last-enemy gating, repeated-damage handling and single completion. Restart Play mode after this destructive smoke check.

Editor playback: arena scenes keep running when Unity loses focus, so clicking controls or moving between windows does not suspend every actor. This Editor-only setting does not change background behavior in mobile builds. Heavy HUD requests were verified over normal frames with continued enemy movement, and HUD mouse routing passed. **Tools → Tapasya → Validate Heavy Playback In Play Mode** repeats that check in a fresh arena run and temporarily moves current enemies farther away to avoid hit interruptions; restart Play mode afterward.

| Enemy | Weapon | Color | Health | Damage | Reach | Cooldown | Movement |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Swordsman | Sword | Blue | 70 | 12 | 1.7 m | 1.0 s | 2.7 m/s |
| Greatsword Brute | Greatsword | Purple | 110 | 24 | 2.1 m | 1.9 s | 1.9 m/s |
| Polearm Sentinel | Polearm | Green | 85 | 16 | 2.7 m | 1.45 s | 2.2 m/s |
| Warhammer Crusher | Warhammer | Orange | 130 | 30 | 2.0 m | 2.3 s | 1.7 m/s |
| Bare-Fist Brawler | None; right-hand punch | Yellow | 55 | 7 | 1.15 m | 0.6 s | 3.2 m/s |

All five enemy variants use the Human Melee package's HumanM character mesh and HumanM_ModelAvatar, distinct from the Starter Assets player. They share the existing EnemyAI, CombatHealth and EnemyDamageReceiver. Human Melee Animations supplies Attack1H01_R, Attack2H01, AttackPolearm01, Attack2H04 and AttackPunch01_R, respectively, plus matching combat idle and CombatDamage01 recoil. Each variant has an AnimatorOverrideController and a dedicated CombatMove; the player's model, controller and move assets are preserved.

Weapons come from the package demo prefabs. They are attached using its humanoid hand socket offset. Weapon colliders are removed; damage uses the existing AI's range/facing check and player defense API. Materials use URP and preserve package texture references where supplied. The Brawler has no weapon or weapon-mount script. No new navigation, rigidbody or per-frame search is added.

Tune EnemyAI values and CombatHealth on the prefab. Attack timing is normalized clip progress (0.4 for armed attacks, 0.3 for the punch); verify feel on a mobile device. Each currently has one attack, without enemy blocking, combos or special abilities. The same open-arena direct-steering and basic fallen death pose limitations apply.

Tools → Tapasya → Create Melee Enemy Variants regenerates these prefabs and resets the fifteen instances and waves in the melee arena. Save any open scene first. Tools → Tapasya → Validate Melee Enemy Variants runs automatic Play-mode checks for one member of each variant, single damage delivery, hit interruption and death shutdown, then exits Play mode. The variant check temporarily disables wave progression; restart Play mode afterward. The wave progression smoke check passed for all fifteen enemies in the connected Unity Editor.
