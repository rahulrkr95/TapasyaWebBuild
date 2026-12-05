# Attack damage-window review

The 38-entry attack recording now labels the actual runtime animation filename, clip name, and role (light, heavy, directional, counter, equipment or movement). It does not use fictional move names. animations.tsv maps every segment to its CombatMove or action.

Full-clip pose sheets in Artifacts/AttackPoseAudit cover 0–95% of each axe, counter and active unarmed clip in 5% steps. Read each sheet left-to-right, then top-to-bottom. They informed the broad attack ranges below; recovery is excluded.

| Animation file | Normalized damage ranges |
| --- | --- |
| Light Melle.fbx | 12–62% |
| Light Melle - Forward.fbx | 12–68% |
| Light Melee - Back.fbx | 10–58% |
| Light Melee - Left.fbx | 8–74% |
| Light Melee - Right.fbx | 16–64% |
| Heavy Melee.fbx | 14–44%, 56–76% |
| Heavy Melee - Front.fbx | 14–82% |
| Heavy Melee - Back.fbx | 18–68% |
| Heavy Melee - Left.fbx | 12–62% |
| Heavy Melee - Right.fbx | 12–66% |
| Armature@Axe Counter.fbx | 14–44%, 56–76% |
| Counter_AxeJab.fbx | 16–65% |
| Counter_Kick.fbx | 26–64% |
| Atk_P_1.anim (retargeted unarmed light) | 16–68% |
| Atk_K_2.anim (retargeted unarmed heavy) | 18–74% |

The old Judgment window ended at 43%, before the late overhead slam near 65%. All moves using that heavy animation now include the late strike phase. CombatMove.additionalDamageWindows adds independent phases without leaving the gap active. Trails follow each phase; combo continuation waits for the last phase to finish. Damage remains once per target per move, preserving existing damage values.

The recording checks that every configured damage phase produced real physics queries, rather than merely checking that each attack had at least one query. MultiStrikeWindowValidation additionally checks a target entering only for the late strike, the closed gap, repeated-sample deduplication, a frame spanning both phases, and interruption during a damage callback. No phase transition resets the per-move target set.

Tools > Tapasya > Apply Reviewed Attack Damage Windows reapplies the reviewed configuration. The all-attacks recorder applies it before recording. Red outlines show the actual interpolated overlap boxes, arrow collision sweeps and flying prop colliders. Higher damage uses darker red. They are not decorative colliders.

Recordings use fresh dated output folders to avoid Windows preview locks. Artifacts/AllAttacksReview/latest.txt identifies the current folder.
