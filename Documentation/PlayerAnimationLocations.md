# Player animation locations

The player Animator, Arena override, and combat move assets reference 68 current animation source assets in `Assets/Animations/Player`. No unreferenced animation assets are kept in that folder. This includes all clips referenced by controller states and blend trees.

Unused former player animations are preserved in `Assets/AnimationArchive/Unused/Player`. The shared Animator also references two clips kept in the enemy library. Moves preserve their original Unity GUIDs and clip IDs.

Run `node Tools/OrganizePlayerAnimations.cjs --check` to audit the folder. Use `--write-inventory` to refresh this inventory.

| Category | Animation file |
|---|---|
| Combat/Astras | [Bhookamp_Four_Ground_Pounds.anim](<../Assets/Animations/Player/Combat/Astras/Bhookamp_Four_Ground_Pounds.anim>) |
| Combat/Astras | [HumanM@MagicAttackDirect1H01_L.fbx](<../Assets/Animations/Player/Combat/Astras/HumanM@MagicAttackDirect1H01_L.fbx>) |
| Combat/Astras | [HumanM@MagicAttackDirect1H01_R.fbx](<../Assets/Animations/Player/Combat/Astras/HumanM@MagicAttackDirect1H01_R.fbx>) |
| Combat/Astras | [HumanM@MagicAttackDirect2H01.fbx](<../Assets/Animations/Player/Combat/Astras/HumanM@MagicAttackDirect2H01.fbx>) |
| Combat/Astras | [Narayanastra_levitate.fbx](<../Assets/Animations/Player/Combat/Astras/Narayanastra_levitate.fbx>) |
| Combat/Bow | [HumanM@BowShot01 - Hold.fbx](<../Assets/Animations/Player/Combat/Bow/HumanM@BowShot01 - Hold.fbx>) |
| Combat/Bow | [HumanM@BowShot01 - Load.fbx](<../Assets/Animations/Player/Combat/Bow/HumanM@BowShot01 - Load.fbx>) |
| Combat/Bow | [HumanM@BowShot01 - Release.fbx](<../Assets/Animations/Player/Combat/Bow/HumanM@BowShot01 - Release.fbx>) |
| Combat/Bow | [Standing Disarm Bow.fbx](<../Assets/Animations/Player/Combat/Bow/Standing Disarm Bow.fbx>) |
| Combat/Bow | [Standing Equip Bow.fbx](<../Assets/Animations/Player/Combat/Bow/Standing Equip Bow.fbx>) |
| Combat/Dodge | [Evade.fbx](<../Assets/Animations/Player/Combat/Dodge/Evade.fbx>) |
| Combat/Dodge | [Standing Dodge Backward.fbx](<../Assets/Animations/Player/Combat/Dodge/Standing Dodge Backward.fbx>) |
| Combat/Dodge | [Standing Dodge Forward.fbx](<../Assets/Animations/Player/Combat/Dodge/Standing Dodge Forward.fbx>) |
| Combat/Dodge | [Standing Dodge Left.fbx](<../Assets/Animations/Player/Combat/Dodge/Standing Dodge Left.fbx>) |
| Combat/Dodge | [Standing Dodge Right.fbx](<../Assets/Animations/Player/Combat/Dodge/Standing Dodge Right.fbx>) |
| Combat/Parashu | [Axe_360_jump_pound.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_360_jump_pound.fbx>) |
| Combat/Parashu | [Axe_Air_Dash.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Air_Dash.fbx>) |
| Combat/Parashu | [Axe_Block.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Block.fbx>) |
| Combat/Parashu | [Axe_Heavy_Arena.anim](<../Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Arena.anim>) |
| Combat/Parashu | [Axe_Heavy_Backward.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Backward.fbx>) |
| Combat/Parashu | [Axe_Heavy_Forward_InPlace.anim](<../Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Forward_InPlace.anim>) |
| Combat/Parashu | [Axe_Heavy_Left.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Left.fbx>) |
| Combat/Parashu | [Axe_Heavy_Neutral.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Heavy_Neutral.fbx>) |
| Combat/Parashu | [Axe_Light_Backward.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Light_Backward.fbx>) |
| Combat/Parashu | [Axe_Light_Forward.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Light_Forward.fbx>) |
| Combat/Parashu | [Axe_Light_Left.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Light_Left.fbx>) |
| Combat/Parashu | [Axe_Light_Legacy.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Light_Legacy.fbx>) |
| Combat/Parashu | [Axe_Light_Neutral.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Light_Neutral.fbx>) |
| Combat/Parashu | [Axe_Light_Right.fbx](<../Assets/Animations/Player/Combat/Parashu/Axe_Light_Right.fbx>) |
| Combat/Parashu | [Counter_AxeJab.fbx](<../Assets/Animations/Player/Combat/Parashu/Counter_AxeJab.fbx>) |
| Combat/Parashu/Light Combo Finishers | [Axe_Attack_Downward.fbx](<../Assets/Animations/Player/Combat/Parashu/Light Combo Finishers/Axe_Attack_Downward.fbx>) |
| Combat/Parashu | [Light2.fbx](<../Assets/Animations/Player/Combat/Parashu/Light2.fbx>) |
| Combat/Parashu | [Rising Cleave.fbx](<../Assets/Animations/Player/Combat/Parashu/Rising Cleave.fbx>) |
| Combat/Parashu | [Standing Disarm Underarm.fbx](<../Assets/Animations/Player/Combat/Parashu/Standing Disarm Underarm.fbx>) |
| Combat/Parashu | [Unarmed Equip Underarm.fbx](<../Assets/Animations/Player/Combat/Parashu/Unarmed Equip Underarm.fbx>) |
| Combat/Parashu | [armed LL strike - in air.fbx](<../Assets/Animations/Player/Combat/Parashu/armed LL strike - in air.fbx>) |
| Combat/Reactions | [Hit_B.anim](<../Assets/Animations/Player/Combat/Reactions/Hit_B.anim>) |
| Combat/Reactions | [Hit_F.anim](<../Assets/Animations/Player/Combat/Reactions/Hit_F.anim>) |
| Combat/Reactions | [HumanM@CombatDeath01.anim](<../Assets/Animations/Player/Combat/Reactions/HumanM@CombatDeath01.anim>) |
| Combat/Unarmed | [Atk_K_1.fbx](<../Assets/Animations/Player/Combat/Unarmed/Atk_K_1.fbx>) |
| Combat/Unarmed | [Atk_K_2.fbx](<../Assets/Animations/Player/Combat/Unarmed/Atk_K_2.fbx>) |
| Combat/Unarmed | [Atk_P_1.fbx](<../Assets/Animations/Player/Combat/Unarmed/Atk_P_1.fbx>) |
| Combat/Unarmed | [Atk_P_2.fbx](<../Assets/Animations/Player/Combat/Unarmed/Atk_P_2.fbx>) |
| Combat/Unarmed | [Atk_P_3.fbx](<../Assets/Animations/Player/Combat/Unarmed/Atk_P_3.fbx>) |
| Combat/Unarmed | [Counter_Kick.fbx](<../Assets/Animations/Player/Combat/Unarmed/Counter_Kick.fbx>) |
| Combat/Unarmed | [Fight_Idle.fbx](<../Assets/Animations/Player/Combat/Unarmed/Fight_Idle.fbx>) |
| Combat/Unarmed | [Guard_Idle.anim](<../Assets/Animations/Player/Combat/Unarmed/Guard_Idle.anim>) |
| Combat/Unarmed | [Stomp.fbx](<../Assets/Animations/Player/Combat/Unarmed/Stomp.fbx>) |
| Combat/Unarmed | [Unarmed LL(in air) - flip.fbx](<../Assets/Animations/Player/Combat/Unarmed/Unarmed LL(in air) - flip.fbx>) |
| Combat/Unarmed | [Unarmed-INAir-LL.fbx](<../Assets/Animations/Player/Combat/Unarmed/Unarmed-INAir-LL.fbx>) |
| Combat/Unarmed | [Unarmed-INAir-LLL.fbx](<../Assets/Animations/Player/Combat/Unarmed/Unarmed-INAir-LLL.fbx>) |
| Combat/Unarmed | [Walk_B.fbx](<../Assets/Animations/Player/Combat/Unarmed/Walk_B.fbx>) |
| Combat/Unarmed | [Walk_F.fbx](<../Assets/Animations/Player/Combat/Unarmed/Walk_F.fbx>) |
| Interaction/Throws | [HumanM@ThrowBall01_R - Hold.fbx](<../Assets/Animations/Player/Interaction/Throws/HumanM@ThrowBall01_R - Hold.fbx>) |
| Interaction/Throws | [HumanM@ThrowBall01_R.fbx](<../Assets/Animations/Player/Interaction/Throws/HumanM@ThrowBall01_R.fbx>) |
| Interaction/Throws | [HumanM@ThrowBoomerang01_R - Catch.fbx](<../Assets/Animations/Player/Interaction/Throws/HumanM@ThrowBoomerang01_R - Catch.fbx>) |
| Interaction/Throws | [HumanM@ThrowBoomerang01_R - Wait.fbx](<../Assets/Animations/Player/Interaction/Throws/HumanM@ThrowBoomerang01_R - Wait.fbx>) |
| Interaction/Throws | [HumanM@ThrowWeapon01_R.fbx](<../Assets/Animations/Player/Interaction/Throws/HumanM@ThrowWeapon01_R.fbx>) |
| Locomotion/StarterAssets | [Jump--InAir.anim.fbx](<../Assets/Animations/Player/Locomotion/StarterAssets/Jump--InAir.anim.fbx>) |
| Locomotion/StarterAssets | [Jump--Jump.anim.fbx](<../Assets/Animations/Player/Locomotion/StarterAssets/Jump--Jump.anim.fbx>) |
| Locomotion/StarterAssets | [Locomotion--Run_N.anim.fbx](<../Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N.anim.fbx>) |
| Locomotion/StarterAssets | [Locomotion--Run_N_Land.anim.fbx](<../Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Run_N_Land.anim.fbx>) |
| Locomotion/StarterAssets | [Locomotion--Walk_N.anim.fbx](<../Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N.anim.fbx>) |
| Locomotion/StarterAssets | [Locomotion--Walk_N_Land.anim.fbx](<../Assets/Animations/Player/Locomotion/StarterAssets/Locomotion--Walk_N_Land.anim.fbx>) |
| Locomotion/StarterAssets | [Stand--Idle.anim.fbx](<../Assets/Animations/Player/Locomotion/StarterAssets/Stand--Idle.anim.fbx>) |
| Locomotion | [Strafe_Left.fbx](<../Assets/Animations/Player/Locomotion/Strafe_Left.fbx>) |
| Locomotion | [Strafe_Right.fbx](<../Assets/Animations/Player/Locomotion/Strafe_Right.fbx>) |
| Locomotion | [Walk_Backward.fbx](<../Assets/Animations/Player/Locomotion/Walk_Backward.fbx>) |
