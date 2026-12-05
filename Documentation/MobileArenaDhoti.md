# Arena dhoti motion

The Arena player uses `MobileSageDhoti.asset`, a separate copy of the original
`FittedSageDhoti.asset`. The shared player prefab and original mesh are preserved.

The waistband retains its original weights. Lower center folds transfer 35% of
their leg influence toward the pelvis, weighted smoothly by height and distance
from the center. Three additional hip-child bones add limited movement to the
center and side folds. Their neutral bind poses match the hips. Each vertex has
at most four influences; weights use 1/16 increments, producing 365 reusable
skinning groups for 13,081 vertices.

`DhotiMobileSway` responds to horizontal velocity and acceleration, with a subtle
walking oscillation, exponential damping, and a four-degree angular limit.
It resets on teleports, long frame gaps, and visibility transitions, and stops
simulating offscreen. It runs before body collision.

The Arena collision component uses two local contact passes at up to 30 updates
per second, skips offscreen updates, and limits corrections to 15 mm in mesh
coordinates. Mobile mode omits the expensive overlapping-leg escape search.
Skin matrices and their inverses are shared by identical bone-weight groups.
Other instances retain the legacy behavior unless Mobile Budget is enabled.

## Verification

`Tools/VerifyMobileDhoti.cs` samples 55 poses from idle, walk, run, jump start,
in-air, roll, kick, and directional axe attacks. It compares the original and
improved meshes against the same simplified leg volumes and writes
`Artifacts/MobileDhotiReview/poses.csv` and close-up PNGs. All 55 corrected poses
had no increase in penetrating vertices; this is a proxy-volume check, not a
guarantee against visible clipping in every animation. Some penetration remains
because correction is deliberately limited to preserve the fit.

The initial full collision review averaged 30.49 ms per update in the Editor;
the optimized mobile review averaged 9.84 ms. These are synchronous Editor
measurements, not device profiling or total game frame times. A target-phone
development build still needs CPU/GPU and thermal profiling. The garment's
vertex count and texture costs have not been reduced.

Run `Tools/RestoreArenaDhoti.cs` through Unity CLI `eval_file` outside Play mode
to restore the original fitted mesh and five-bone setup. The mobile mesh is
retained for comparison. `ImproveArenaDhoti.cs` is the initial application script;
it intentionally refuses to overwrite an existing mobile mesh.
