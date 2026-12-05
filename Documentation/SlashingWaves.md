# Parashu slash waves

Each swing that launches a wave has one **OnSlashRelease** animation event. Place it on the frame where the slash should appear, start travelling, and play its blade swish. Add one release marker per swing for a multi-swing clip. Leave the event off a Parashu melee clip to omit both the wave and the blade swish.

Open the attack's **Combat Move** ScriptableObject and expand **Parashu Slash Releases**. Add one list entry per `OnSlashRelease` marker. The first marker uses Element 0, the second uses Element 1, and so on. Leave the event parameters at their defaults. A new move starts from Element 0. An empty list or an extra marker without a matching entry produces no wave or blade swish.

The same asset's **Animation Clip** field selects the first clip. Use **Additional Animation Clips** for clips that should play in order within one attack. Damage, cancel and recovery timing for that attack is normalized over the entire sequence. When replacing clips, match those timings and the release markers to the new swings.

Armed Light 2 (`Assets/Tapasya/Combat/Moves/Light2.asset`) plays `Light2.fbx` as one clip at 1.5× speed. Its slash settings are available for release markers you add to that clip. Unarmed Light 2 (`Assets/Tapasya/Combat/Unarmed/FistHookReturn.asset`) uses **Animation Clip** and **Ground Follow Up Clip**. Its **Ground Follow Up** holds the second strike's damage, hitbox and timing.

| Setting | Effect |
|---|---|
| Slash Length | Full width of the crescent and its damage box in metres. Zero derives the width from the X half extent. |
| Tilt From Horizontal | Roll of the crescent and damage box. Zero is flat and 90° is vertical. |
| Travel Yaw | Direction relative to the fighter at release. Positive angles turn right. |
| Travel Elevation | Angle above or below level. Positive angles move upward. |
| Travel Speed | Fixed speed in metres per second. |
| Travel Distance, Damage | Maximum travel distance and damage per hit. |
| Knockback Distance | Requested enemy push distance in metres, subject to the existing hit reaction. |

For a four-metre crescent that travels forward and slightly upward at 12 m/s, use **Length 4**, **Tilt 45°**, **Yaw 0°**, **Elevation 10°** and **Speed 12**. The wave starts at the configured spawn offset and follows the direction sampled at release. It stops at its travel limit or a solid obstruction and damages each target at most once.

For FBX clips, edit events in the model importer's **Animation** tab and apply the change. For standalone animation clips, use the **Animation** window.

## Current Arena clips

The starter settings live in these **Combat Move** assets. The ground and aerial moves have their own lists even when they share a clip. The release positions below are percentages of the source clips.

| Arena attack | Combat Move asset | Clip | Release |
|---|---|---|---:|
| Ground tap 1 and aerial tap 1 | `Light1.asset`, `AxeAir1.asset` | `Axe_Light_Neutral.fbx` | 26.1% |
| Ground tap 2 | `Light2.asset` | `Light2.fbx` | Add markers in Unity |
| Aerial tap 2 | `AxeAir2.asset` | `Axe_Light_Left.fbx` | 28.0% |
| Aerial tap 3 | `AxeAir3.asset` | `Axe_Light_Right.fbx` | 36.5% |
| Held ground attack / rising launcher | `AxeCounter.asset` | `Rising Cleave.fbx` | 40.0% |

The ground three-tap finisher uses `Axe_360_jump_pound.fbx` and deals damage through its ground impact. The parry counter uses `Counter_AxeJab.fbx` and its counter hitbox. Both are gated out of slash-wave emission.

For several waves in one animation, add a marker at each release frame and the same number of entries to the move's list. Each entry has its own sliders. For example, set Element 0's yaw to −12° and Element 1's to +12° for a leftward wave followed by a rightward wave. The animation must reach a marker for its wave to release. A released wave keeps moving if the attack is cancelled.

## Movement and Dodge

Unarmed free locomotion uses the normal idle/walk clips and turns with movement, while retaining target selection for attacks. Guarding retains the previous guard layer, facing and directional movement. Aim and shooting use the existing upper-body layers; object throwing also leaves movement free. Jumping retains horizontal movement. Dodge cannot restart while its animation is active; its HUD button is disabled for that duration and resets on completion or interruption. Other combat buttons retain their behavior.

Play Mode regression checks: `Tapasya.Editor.SlashingWaveValidation.Run()`.

## Arena Parashu animation locations

| In-game use | Animator state | Unity project asset |
|---|---|---|
| Ground tap 1 and aerial tap 1 | `RpgLightNeutral` | `Assets/Animations/Player/Combat/Parashu/Axe_Light_Neutral.fbx` |
| Ground tap 2 | `RpgLightLeft` | `Assets/Animations/Player/Combat/Parashu/Light2.fbx` |
| Aerial tap 2 | `RpgLightLeft` | `Assets/Animations/Player/Combat/Parashu/Axe_Light_Left.fbx` |
| Aerial tap 3 | `RpgLightRight` | `Assets/Animations/Player/Combat/Parashu/Axe_Light_Right.fbx` |
| Held ground attack | `AxeLightForward` | `Assets/Animations/Player/Combat/Parashu/Rising Cleave.fbx` |
| Ground three-tap finisher | `AxeHeavyRight` | `Assets/Animations/Player/Combat/Parashu/Axe_360_jump_pound.fbx` |
| Parry counter | `CounterJab` | `Assets/Animations/Player/Combat/Parashu/Counter_AxeJab.fbx` |
| Parashu throw | `Parashu Upper Body.Throw` | `Assets/Animations/Player/Interaction/Throws/HumanM@ThrowWeapon01_R.fbx` |
| Parashu recall | `Parashu Upper Body.Recall` | `Assets/Animations/Player/Interaction/Throws/HumanM@ThrowBoomerang01_R - Wait.fbx` |
| Parashu catch | `Parashu Upper Body.Catch` | `Assets/Animations/Player/Interaction/Throws/HumanM@ThrowBoomerang01_R - Catch.fbx` |
