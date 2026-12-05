# Current animation and attack inventory

Inspected 22 October 2026 from Unity Animator assets and current combat source. Paths below are actual project files. Assigned states are distinguished from actions reachable through current controls. This is a reference audit, not a visual review of every imported clip.

## Every player attack asset, including directional attacks and counters

Directional attacks are attacks with their own move assets, but most currently select the same Animator states as neutral attacks. Distinct damage, names, timing or movement do not create distinct animations.

| Move asset | Damage | Animator state | Actual animation file |
|---|---:|---|---|
| CounterJab ([Assets/Tapasya/Combat/CounterJab.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/CounterJab.asset>)) | 24 | CounterJab | [Assets/Animations/Player/Combat/Parashu/Counter_AxeJab.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Parashu/Counter_AxeJab.fbx>) |
| CounterKick ([Assets/Tapasya/Combat/CounterKick.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/CounterKick.asset>)) | 12 | CounterKick | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Counter/Counter_Kick.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Counter/Counter_Kick.fbx>) |
| Judgment ([Assets/Tapasya/Combat/Judgment.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Judgment.asset>)) | 50 | Heavy | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| MountainBreaker ([Assets/Tapasya/Combat/MountainBreaker.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/MountainBreaker.asset>)) | 60 | Heavy | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| Advancing heavy ([Assets/Tapasya/Combat/Moves/Advancing heavy.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Advancing heavy.asset>)) | 42 | Heavy | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| Advancing light ([Assets/Tapasya/Combat/Moves/Advancing light.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Advancing light.asset>)) | 13.200001 | Light1 | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) |
| Dodge ([Assets/Tapasya/Combat/Moves/Dodge.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Dodge.asset>)) | 0 | Dodge | [Assets/AnimationArchive/Unused/Player/Combat/Dodge/Dodge_Roll.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Dodge/Dodge_Roll.fbx>) |
| Guarded heavy ([Assets/Tapasya/Combat/Moves/Guarded heavy.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Guarded heavy.asset>)) | 31.5 | Heavy | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| Heavy ([Assets/Tapasya/Combat/Moves/Heavy.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Heavy.asset>)) | 35 | Heavy | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| Left heavy sweep ([Assets/Tapasya/Combat/Moves/Left heavy sweep.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Left heavy sweep.asset>)) | 39.6 | Light3 | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| Left sweeping light ([Assets/Tapasya/Combat/Moves/Left sweeping light.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Left sweeping light.asset>)) | 16 | Light2 | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) |
| Light1 ([Assets/Tapasya/Combat/Moves/Light1.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Light1.asset>)) | 12 | Light1 | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) |
| Light2 ([Assets/Tapasya/Combat/Moves/Light2.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Light2.asset>)) | 16 | Light2 | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) |
| Light3 ([Assets/Tapasya/Combat/Moves/Light3.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Light3.asset>)) | 22 | Light3 | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| Retreating light ([Assets/Tapasya/Combat/Moves/Retreating light.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Retreating light.asset>)) | 13.6 | Light2 | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) |
| Right heavy sweep ([Assets/Tapasya/Combat/Moves/Right heavy sweep.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Right heavy sweep.asset>)) | 28.8 | Light2 | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) |
| Right sweeping light ([Assets/Tapasya/Combat/Moves/Right sweeping light.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Moves/Right sweeping light.asset>)) | 22 | Light3 | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| RisingWrath ([Assets/Tapasya/Combat/RisingWrath.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/RisingWrath.asset>)) | 38 | Light3 | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| SlashAdvance ([Assets/Tapasya/Combat/SlashAdvance.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/SlashAdvance.asset>)) | 36 | SlashAdvance | [Assets/Animations/Player/Combat/Heavy/Slash_Advance.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Slash_Advance.fbx>) |
| ThunderReturn ([Assets/Tapasya/Combat/ThunderReturn.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/ThunderReturn.asset>)) | 42 | Light3 | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| FistHook ([Assets/Tapasya/Combat/Unarmed/FistHook.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Unarmed/FistHook.asset>)) | 10 | FistHook | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_1.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_1.fbx>) |
| FistHookReturn ([Assets/Tapasya/Combat/Unarmed/FistHookReturn.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Unarmed/FistHookReturn.asset>)) | 14 | FistHookReturn | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_2.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_2.fbx>) |
| FistKnee ([Assets/Tapasya/Combat/Unarmed/FistKnee.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Unarmed/FistKnee.asset>)) | 12 | FistKnee | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_1.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_1.fbx>) |
| FistRoundhouse ([Assets/Tapasya/Combat/Unarmed/FistRoundhouse.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Unarmed/FistRoundhouse.asset>)) | 26 | FistRoundhouse | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx>) |
| FistRoundhouseReturn ([Assets/Tapasya/Combat/Unarmed/FistRoundhouseReturn.asset](<D:/UnityProjects/Tapasya/Assets/Tapasya/Combat/Unarmed/FistRoundhouseReturn.asset>)) | 32 | FistRoundhouseReturn | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx>) |

## Combo mapping

L = light; H = heavy. Multi-input branches require progression unlocks. Directional input currently takes precedence over combo selection, so release movement to use these neutral sequences.

| Input | Axe sequence and finisher | Actual files in order |
|---|---|---|
| LLL | Threefold strike | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) → [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) → [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| LLH | Sage’s judgment | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) → [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) → [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| LHL | Rising wrath | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) → [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) → [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| HLL | Thunder return | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) → [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) → [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| HH | Mountain breaker | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) → [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| LHH | Twin-axe advance | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) → [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) → [Assets/Animations/Player/Combat/Heavy/Slash_Advance.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Slash_Advance.fbx>) |

## All player controller assignments

Includes movement, defense, counters, hit reactions, and currently inaccessible states. Repeated rows show shared clips or blend-tree branches.

| State / blend branch | Imported clip name | Actual animation file |
|---|---|---|
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Blend Tree | Idle | [Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Blend Tree | Walk_N | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N.anim.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Blend Tree | Run_N | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N.anim.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Target Directional Movement | Idle | [Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Target Directional Movement | Walk_N | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N.anim.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Target Directional Movement | Walk Backward | [Assets/Animations/Player/Locomotion/Walk_Backward.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/Walk_Backward.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Target Directional Movement | Strafe Left | [Assets/Animations/Player/Locomotion/Strafe_Left.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/Strafe_Left.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Target Movement Selector > Target Directional Movement | Strafe Right | [Assets/Animations/Player/Locomotion/Strafe_Right.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/Strafe_Right.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Blend Tree | Fight_Idle | [Assets/Animations/Player/Combat/Unarmed/Fight_Idle.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Unarmed/Fight_Idle.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Blend Tree | Walk_F | [Assets/Animations/Player/Combat/Unarmed/Walk_F.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Unarmed/Walk_F.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Blend Tree | Run_N | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N.anim.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Target Directional Movement | Fight_Idle | [Assets/Animations/Player/Combat/Unarmed/Fight_Idle.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Unarmed/Fight_Idle.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Target Directional Movement | Walk_F | [Assets/Animations/Player/Combat/Unarmed/Walk_F.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Unarmed/Walk_F.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Target Directional Movement | Walk_B | [Assets/Animations/Player/Combat/Unarmed/Walk_B.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Unarmed/Walk_B.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Target Directional Movement | Strafe Left | [Assets/Animations/Player/Locomotion/Strafe_Left.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/Strafe_Left.fbx>) |
| Base Layer.Idle Walk Run Blend > Weapon Style Selector > Unarmed Target Movement Selector > Unarmed Target Directional Movement | Strafe Right | [Assets/Animations/Player/Locomotion/Strafe_Right.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/Strafe_Right.fbx>) |
| Base Layer.InAir | InAir | [Assets/Animations/Player/Locomotion/StarterAssets/Jump--InAir.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Jump--InAir.anim.fbx>) |
| Base Layer.JumpLand > Blend Tree | JumpLand | [Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx>) |
| Base Layer.JumpLand > Blend Tree | Walk_N_Land | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N_Land.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N_Land.anim.fbx>) |
| Base Layer.JumpLand > Blend Tree | Run_N_Land | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N_Land.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N_Land.anim.fbx>) |
| Base Layer.JumpStart | JumpStart | [Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx>) |
| Base Layer.Combat.Light1 | Axe_Light_01 | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) |
| Base Layer.Combat.Light2 | Axe_Light_02 | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) |
| Base Layer.Combat.Light3 | Axe_Light_03 | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) |
| Base Layer.Combat.Heavy | Axe_Heavy | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) |
| Base Layer.Combat.Dodge | Dodge_Roll | [Assets/AnimationArchive/Unused/Player/Combat/Dodge/Dodge_Roll.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Dodge/Dodge_Roll.fbx>) |
| Base Layer.Combat.Block | Axe_Block | [Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx>) |
| Base Layer.Combat.CounterKick | Counter Kick | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Counter/Counter_Kick.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Counter/Counter_Kick.fbx>) |
| Base Layer.Combat.CounterJab | Counter Axe Jab | [Assets/Animations/Player/Combat/Parashu/Counter_AxeJab.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Parashu/Counter_AxeJab.fbx>) |
| Base Layer.Combat.Knockdown | HumanM@CombatDeath01 | [Assets/Animations/Enemies/HumanM@CombatDeath01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatDeath01.fbx>) |
| Base Layer.Combat.GetUp | HumanM@CombatDeath01 | [Assets/Animations/Enemies/HumanM@CombatDeath01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatDeath01.fbx>) |
| Base Layer.Combat.Stagger | Hit_B | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Hit_B.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Hit_B.fbx>) |
| Base Layer.Combat.SlashAdvance | Slash Advance | [Assets/Animations/Player/Combat/Heavy/Slash_Advance.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Slash_Advance.fbx>) |
| Base Layer.Combat.FistHook | Atk_P_1 | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_1.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_1.fbx>) |
| Base Layer.Combat.FistKnee | Atk_K_1 | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_1.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_1.fbx>) |
| Base Layer.Combat.FistHookReturn | Atk_P_2 | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_2.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_P_2.fbx>) |
| Base Layer.Combat.FistRoundhouse | Atk_K_2 | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx>) |
| Base Layer.Combat.FistRoundhouseReturn | Atk_K_2 | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Atk_K_2.fbx>) |
| Base Layer.Combat.FistBlock | Guard_Idle | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Guard_Idle.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Guard_Idle.fbx>) |
| Base Layer.Combat.SheatheAxe | Sheathe Axe | [Assets/AnimationArchive/Unused/Player/Equipment/Axe_Sheathe.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Equipment/Axe_Sheathe.fbx>) |
| Base Layer.Combat.DrawAxe | Draw Axe | [Assets/AnimationArchive/Unused/Player/Equipment/Axe_Draw.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Equipment/Axe_Draw.fbx>) |
| Base Layer.Combat.LightHit | Hit_F | [Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Hit_F.fbx](<D:/UnityProjects/Tapasya/Assets/AnimationArchive/Unused/Player/Combat/Unarmed/Brawler/Hit_F.fbx>) |

## Enemy-specific overrides

Enemy controllers inherit the shared player controller above, then replace these clips. Each enemy attack asset uses Light1. A clip in an override is a controller assignment; it is not proof that every inherited state is used by enemy AI.

| Enemy / original file replaced | Clip | Actual animation file |
|---|---|---|
| BareFistBrawler replaces Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx | HumanM@CombatIdle01 | [Assets/Animations/Enemies/HumanM@CombatIdle01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatIdle01.fbx>) |
| BareFistBrawler replaces Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx | HumanM@AttackPunch01_R | [Assets/Animations/Enemies/HumanM@AttackPunch01_R.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@AttackPunch01_R.fbx>) |
| BareFistBrawler replaces Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx | HumanM@CombatDamage01 | [Assets/Animations/Enemies/HumanM@CombatDamage01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatDamage01.fbx>) |
| GreatswordBrute replaces Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx | HumanM@CombatIdle2H01 | [Assets/Animations/Enemies/HumanM@CombatIdle2H01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatIdle2H01.fbx>) |
| GreatswordBrute replaces Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx | HumanM@Attack2H01 | [Assets/Animations/Enemies/HumanM@Attack2H01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@Attack2H01.fbx>) |
| GreatswordBrute replaces Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx | HumanM@CombatDamage01 | [Assets/Animations/Enemies/HumanM@CombatDamage01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatDamage01.fbx>) |
| PolearmSentinel replaces Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx | HumanM@CombatIdlePolearm01 | [Assets/Animations/Enemies/HumanM@CombatIdlePolearm01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatIdlePolearm01.fbx>) |
| PolearmSentinel replaces Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx | HumanM@AttackPolearm01 | [Assets/Animations/Enemies/HumanM@AttackPolearm01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@AttackPolearm01.fbx>) |
| PolearmSentinel replaces Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx | HumanM@CombatDamage01 | [Assets/Animations/Enemies/HumanM@CombatDamage01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatDamage01.fbx>) |
| Swordsman replaces Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx | HumanM@CombatIdle1H01 | [Assets/Animations/Enemies/HumanM@CombatIdle1H01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatIdle1H01.fbx>) |
| Swordsman replaces Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx | HumanM@Attack1H01_R | [Assets/Animations/Enemies/HumanM@Attack1H01_R.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@Attack1H01_R.fbx>) |
| Swordsman replaces Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx | HumanM@CombatDamage01 | [Assets/Animations/Enemies/HumanM@CombatDamage01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatDamage01.fbx>) |
| WarhammerCrusher replaces Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx | HumanM@CombatIdle2H01 | [Assets/Animations/Enemies/HumanM@CombatIdle2H01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatIdle2H01.fbx>) |
| WarhammerCrusher replaces Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx | HumanM@Attack2H04 | [Assets/Animations/Enemies/HumanM@Attack2H04.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@Attack2H04.fbx>) |
| WarhammerCrusher replaces Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx | HumanM@CombatDamage01 | [Assets/Animations/Enemies/HumanM@CombatDamage01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Enemies/HumanM@CombatDamage01.fbx>) |

## Other gameplay scene animation dependencies

Wildlife clips are embedded in FBX model files. The Starter Assets controller is also retained as a scene dependency and shares the locomotion files above.

| State / scene dependency | Clip | Actual animation file |
|---|---|---|
| SCENE DEPENDENCY Assets/Tapasya/Scenes/ForestArena.unity : Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Deer.controller | — | — |
| Deer.Base Layer.Blend Tree > Blend Tree | Deer_001_idle | [Assets/ithappy/Animals_FREE/Meshes/Deer_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Deer_001.fbx>) |
| Deer.Base Layer.Blend Tree > Blend Tree > BlendTree | Deer_001_walk | [Assets/ithappy/Animals_FREE/Meshes/Deer_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Deer_001.fbx>) |
| Deer.Base Layer.Blend Tree > Blend Tree > BlendTree | Deer_001_run | [Assets/ithappy/Animals_FREE/Meshes/Deer_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Deer_001.fbx>) |
| SCENE DEPENDENCY Assets/Tapasya/Scenes/ForestArena.unity : Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller | — | — |
| StarterAssetsThirdPerson.Base Layer.Idle Walk Run Blend > Blend Tree | Idle | [Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx>) |
| StarterAssetsThirdPerson.Base Layer.Idle Walk Run Blend > Blend Tree | Walk_N | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N.anim.fbx>) |
| StarterAssetsThirdPerson.Base Layer.Idle Walk Run Blend > Blend Tree | Run_N | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N.anim.fbx>) |
| StarterAssetsThirdPerson.Base Layer.InAir | InAir | [Assets/Animations/Player/Locomotion/StarterAssets/Jump--InAir.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Jump--InAir.anim.fbx>) |
| StarterAssetsThirdPerson.Base Layer.JumpLand > Blend Tree | JumpLand | [Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx>) |
| StarterAssetsThirdPerson.Base Layer.JumpLand > Blend Tree | Walk_N_Land | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N_Land.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N_Land.anim.fbx>) |
| StarterAssetsThirdPerson.Base Layer.JumpLand > Blend Tree | Run_N_Land | [Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N_Land.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N_Land.anim.fbx>) |
| StarterAssetsThirdPerson.Base Layer.JumpStart | JumpStart | [Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx>) |
| SCENE DEPENDENCY Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity : Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller | — | — |
| SCENE DEPENDENCY Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity : Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Deer.controller | — | — |
| SCENE DEPENDENCY Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity : Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Dog.controller | — | — |
| Dog.Base Layer.Blend Tree > Blend Tree | Dog_001_idle | [Assets/ithappy/Animals_FREE/Meshes/Dog_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Dog_001.fbx>) |
| Dog.Base Layer.Blend Tree > Blend Tree > BlendTree | Dog_001_walk | [Assets/ithappy/Animals_FREE/Meshes/Dog_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Dog_001.fbx>) |
| Dog.Base Layer.Blend Tree > Blend Tree > BlendTree | Dog_001_run | [Assets/ithappy/Animals_FREE/Meshes/Dog_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Dog_001.fbx>) |
| SCENE DEPENDENCY Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity : Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Chicken.controller | — | — |
| Chicken.Base Layer.Blend Tree > Blend Tree | Chicken_001_idle | [Assets/ithappy/Animals_FREE/Meshes/Chicken_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Chicken_001.fbx>) |
| Chicken.Base Layer.Blend Tree > Blend Tree > BlendTree | Chicken_003_walk | [Assets/ithappy/Animals_FREE/Meshes/Chicken_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Chicken_001.fbx>) |
| Chicken.Base Layer.Blend Tree > Blend Tree > BlendTree | Chicken_002_run | [Assets/ithappy/Animals_FREE/Meshes/Chicken_001.fbx](<D:/UnityProjects/Tapasya/Assets/ithappy/Animals_FREE/Meshes/Chicken_001.fbx>) |

## Current behavior and gaps

- Weapon switching is enabled: R, gamepad D-pad Up, or the HUD equipment button requests sheathe/draw while grounded and free of combat actions. Unarmed movement uses the fist move set, including during directional input.
- Fist state names are historical: FistHook/FistKnee/FistHookReturn now use Brawler Atk_P_1/Atk_K_1/Atk_P_2. Do not assume the old hook/knee labels accurately describe the new poses without previewing them.
- The simple unarmed loadout uses only FistHook for light, FistRoundhouse for heavy, block, shared dodge and jump. Unarmed combos and automatic counters are disabled. Other fist assets/states in this inventory are retained but unassigned to the current player loadout.
- Axe parry ripostes use Counter_AxeJab.fbx and Counter_Kick.fbx. Guard contact recoil is procedural chest motion over the block clip; it has no separate animation file.
- Jump initiation is disabled, although jump, in-air and landing assignments remain. Falling and landing still have a use.
- Enemy knockdown and get-up share HumanM@CombatDeath01.fbx; recovery samples the clip through EnemyRecoveryTime rather than using a dedicated authored get-up. Death uses ragdoll behavior, not a distinct player death clip.
- Fly is an empty controller state with no motion assigned and no gameplay caller found.
- Two BareFistBrawler clips remain referenced from Assets/AnimationArchive/Unused/Enemies. The folder name does not establish that those clips are unused.

## Suggested distinct attack slots

Keep directional attacks in the same attack catalog as neutral attacks, with input direction as a selector. Give every slot its own move asset, Animator state, clip, hit timing, stamina cost, displacement and hitbox configuration. Existing directional assets already provide part of this structure.

| Attack slot | Suggested motion | Current file / missing requirement |
|---|---|---|
| Neutral light 1 | Quick diagonal cut (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) — existing neutral clip |
| Neutral light 2 | Return cut (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) — existing neutral clip |
| Neutral light 3 | Broad finishing cut (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) — existing neutral clip |
| Neutral heavy | Committed overhead chop (design suggestion; preview required) | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) — existing neutral clip |
| Forward light | Short stepping chop (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_01.fbx>) — shared placeholder; needs a distinct clip |
| Backward light | Retreating check cut (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) — shared placeholder; needs a distinct clip |
| Left light | Left-directed quick sweep (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) — shared placeholder; needs a distinct clip |
| Right light | Right-directed quick sweep (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) — shared placeholder; needs a distinct clip |
| Forward heavy | Committed advancing cleave (design suggestion; preview required) | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) — shared placeholder; needs a distinct clip |
| Backward heavy | Defensive retreating heavy cut (design suggestion; preview required) | [Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Heavy/Axe_Heavy.fbx>) — shared placeholder; needs a distinct clip |
| Left heavy | Wide left power sweep (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_03.fbx>) — shared placeholder; needs a distinct clip |
| Right heavy | Wide right power sweep (design suggestion; preview required) | [Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx](<D:/UnityProjects/Tapasya/Assets/Animations/Player/Combat/Light/Axe_Light_02.fbx>) — shared placeholder; needs a distinct clip |

Priority: eight distinct directional attack clips, then dedicated neutral combo finishers where a different move is intended. Four neutral axe strikes plus eight directional slots require twelve distinct clips; currently those twelve slots use four source clips. Slash_Advance is an additional special combo clip, not currently the assigned forward-heavy animation. Preserve the two existing counter clips as their own attack entries.

Pickup and throw are implemented for small/light props. Armature@Throw Object.fbx is assigned from Assets/Animations/Player/Interaction; pickup and carrying use hand attachment. A dedicated pickup/carry pose remains an optional visual improvement. See CombatImpacts.md and the latest recording manifest for current assignments.

Dedicated guard impact, player death, and enemy get-up clips would also replace current procedural/shared solutions. These are suggestions, with no new animation files created or assigned in this task.
