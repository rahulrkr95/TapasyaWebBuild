# Devotion and Divine Flow

Updated 19 November 2026. Supersedes stamina references in older combat documents.

Devotion replaces stamina. Melee, launchers, aerial chains, descending finishers,
guard, parry, dodge, jumping and recall are free. Devotion does not regenerate.
The player begins with 30 points and a base capacity of 100. The existing saved
capacity upgrade now increases Devotion capacity; its serialized enum value,
asset GUID and `physical-stamina` save ID are retained so purchased ranks survive.
Health regeneration only restores health.

| Action | Devotion |
|---|---:|
| Unarmed / normal Parashu combos | 0 |
| Arrow, including charged arrow | 0 |
| Parashu throw | 0 |
| Basic spell shot | 0 |
| Vayavyastra, BB on the ground | 15 |
| Kālastambhanāstra, BB in the air | 20 |
| Vajra, BB then a 0.25–0.6 s pause then B on the ground | 25 |
| Agneyastra, CPB | 15 |
| Hima, PCP | 20 |
| Varunastra, CPPC | 25 |
| Bhargavastra, PPB | 30 |
| Bhookamp, CCPP (unarmed only) | 0 |
| Narayanastra, PCCC | 60 |
| Nagapasha, PCB | 20 |
| Pashupatastra, CCPC (unarmed only) | 80 |

Costs are exposed on the player's automatically installed `CombatDevotion`
component. Only Bow and Astra / Cast combo finishers spend Devotion. The cost is charged once when the finisher starts. Rejected attempts and normal recipe inputs are free.

## Divine Flow

The HUD shows rank, progress to the next rank, confirmed hit count, chain score,
five-second continuation timer, latest feat and Devotion feedback. The ranks are
Awakening, Resolve, Fervor, Radiance, Divine and Transcendent, with thresholds of
0, 50, 130, 250, 400 and 600. Flow caps at 800.

Only confirmed hits and parries earn style. New moves, launchers, heavy hits,
aerial combat and kills award bonuses. Repeated use of the same move awards
diminishing points. Five seconds without a confirmed hit/parry ends the chain;
Flow starts decaying at 18 points/second after two seconds without scoring.
Taking a damaging hit breaks the chain and halves Flow.

Player-attributed enemy kills scatter one glowing purple orb per point of
Devotion earned. Rank, move variety, aerial death and heavy finishing damage
determine how many orbs drop. Each orb grants one point. Offerings linger
for 30 seconds, begin homing within seven metres after a short reveal, and
restore Devotion on collection, capped at capacity. Repeated hits on a corpse
cannot create additional drops. Delayed projectiles carry explicit move identity.

## Air approach and Bhookamp

While airborne, forward movement or an aerial attack can approach a living
airborne enemy within ten metres and a 28-degree camera aim cone. World
obstacles block acquisition. The existing character motor performs the approach
with collisions, stopping at melee distance. Turning away releases approach.
This does not reset jumps or indefinitely suspend gravity.

Bhookamp eruptions launch surviving enemies at speed 9; the final eruption
launches at 11. The damage volume extends six metres upward to catch previously
launched enemies during successive eruptions. Normal EnemyAI launch, aerial
hit suspension, collision and landing recovery govern juggling. A successful
launch enables the existing timed Jump follow-up; normal melee can continue
the aerial chain.

## Combat categories and Bhargavastra

Recipes have explicit categories independent of their input letters. Parashu
chains remain in the melee combo system. CPB (Agneyastra) is a Bow combo. PCP (Hima) and CPPC (Varunastra) are Astra combos. CCPP (Bhookamp) is a physical combo that requires unarmed combat. With
simplified controls, throw Parashu to enter unarmed mode, then tap Astra,
Astra, Unarmed Attack, Astra, Unarmed Attack. The final attack press invokes
Bhookamp. PPB (Bhargavastra) is a magical Bow combo,
dispatched through BowCombat rather than RequestAstra. Bow and Astra recipes
may both contain P at the start or in the middle. Controls and HUD layout are
unchanged. The pause Combo List shows Bhookamp under Physical Combos, arrow rain and Nagapasha under Bow Combos, and Narayanastra, Pashupatastra and the other cast finishers under Astra / Cast Combos.
The arrow-rain cost remains 30, using its existing serialized cost slot.

PPB aims the bow upward and fires a pooled seed arrow on a gravity-driven arc
toward an aimed enemy or ground point. Enemy targeting predicts horizontal
motion at release, then refreshes the predicted landing point at the seed's apex
using current CharacterController velocity and ballistic fall time. Missing
or dead targets retain the last landing point; ground aiming stays fixed.
At the apex, the seed returns to its pool and launches a single volley of up to
28 flaming arrows over a five-metre radius using the authored 32-slot pool.
Arrows follow fixed ballistic paths after release. Each falling arrow deals small area damage
within 1.4 metres on collision. World geometry blocks impacts and splash.
All arrows return to the existing pool; no live arrow is stolen when capacity
is exhausted. Aim a clear arc: a ceiling can stop the seed before it splits.

## Verification

`Tapasya.Combat.DevotionValidation.Begin()` runs isolated Play Mode checks in
the connected Editor and exits Play Mode afterward. It disables existing scene
roots only during Play Mode and creates temporary floor, camera, player and
enemy objects; it does not save scene assets or alter progression purchases.
Results are written to `Artifacts/Devotion/validation.txt`.

Validated on 18 November 2026 in Unity 6000.3.28f1: 28 Play Mode checks passed, covering resource
gating and single deductions, free melee, style accounting, launch motion,
aimed air approach and release, death-drop deduplication and collection,
ballistic seed splitting, rain area damage, prediction against a target moving
at six metres per second, all 84 rain arrows, pool return, live HUD binding and resource-bar fill.
`Artifacts/Devotion/hud.png` is the 1280x720 rendered HUD preview. Runtime and
Editor assemblies also compiled using Unity's Roslyn compiler and project
references. Device builds, mobile performance and combat-feel tuning were not
performed in this change.

Headless invocation: Unity `-batchmode -nographics -projectPath <project>
-executeMethod Tapasya.Combat.DevotionValidation.BeginBatch -logFile <log>`.
Do not start a second Unity instance against a project already open in an Editor.
