# Varunastra

Varunastra replaces Surya in ability slot 2. The current CPPC combo and 25 Devotion cost are retained. The internal upgrade key `astra-surya`, asset GUID and `Base Layer.Combat.Astra2` state path are preserved for compatibility.

The old sideways twin solar projectiles are replaced by one forward water pulse: 9 m maximum reach, 0.75 m sweep radius, 25 damage per receiver and 1.5 m requested knockback. Two-legged enemies with humanoid rigs also receive 1.5 seconds of knockdown followed by the existing get-up sequence. Quadrupeds receive pushback without this knockdown. Charge scales damage using the existing Astra charge rule. Solid obstacles shorten both the damage sweep and beam. The pulse is instantaneous; lingering particles do not deal repeated damage.

Animation: Kevin Iglesias `HumanM@MagicAttackDirect2H01`, a forward two-handed push, replacing the sideways omnidirectional cast. Release follows actual Animator progress at 50%; interruption before release cancels the pulse. The cast remains in place.

VFX: the complete, original NamuFX StylizedWaterEffects `Water_Impact.prefab`, including all 13 particle systems. It is instantiated at native scale in front of the caster, with its authored child transforms, materials, emission and delays intact. Cleanup waits until the full hierarchy finishes; it is not cut off at two seconds. Source pack assets are not edited.

`Tools > Tapasya > Combat > Configure Varunastra` assigns the original full Water_Impact prefab, the shared visual library and Animator state. The tech tree uses a water droplet icon. Chapter 1 retains its existing restriction against Astras; Arena uses this replacement through shared combat code.

Run `VarunaSurgeVerification.Begin()` in the Editor bridge to exercise casting, animation, damage deduplication, wall occlusion, directionality, cleanup and interruption. Results and a cast capture are written to `Artifacts/Varunastra`.
