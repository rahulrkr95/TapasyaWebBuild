# Hima snow burst

Hima uses P C P (LMB, E, LMB). Because this is also the beginning of Bhargavastra, leave a 2.5-second gap after the last press to invoke Hima, or continue the longer recipe.

At the invocation release frame, snowflakes expand out from the player's body over 0.65 seconds, reaching a spherical 5-metre radius centered one metre above the cast position. The burst deals the existing 25 damage once to each enemy and freezes surviving enemies for exactly 5 gameplay seconds. Walls block the wave. The player and civilian NPCs are excluded. No Hima projectile is created; the basic magic shot remains a projectile.

Frozen enemies cannot move, turn, attack, be launched or be knocked back; they can still take damage and die. Their animation pauses and small frost flakes remain visible. Recasting refreshes the freeze without shortening an existing freeze. Pause also pauses the timer. Death, disable and pooled reuse restore animation speed and clear the frost effect.

The existing Astra1 casting clip is retained. Snowflakes use a procedural six-arm texture and a URP particle material; the outward burst is capped at 450 particles and each frozen target at 60. Effects have bounded lifetimes and do not create physics obstacles.

Runtime source: Assets/Tapasya/Scripts/Combat/HimaSnowBurst.cs. Freeze state is owned by EnemyAI. Invocation routing is in AstraSphere.Release.
