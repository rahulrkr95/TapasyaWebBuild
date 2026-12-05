# Arena character fixes

Unity 6000.3.8f1, URP 17.5, Starter Assets CharacterController, custom ShastraCombatController and humanoid Animator. Existing Pipeline connection is available through Unity CLI. Chapter 1 character replacement is planned; these fixes target ForestArena only.

ArenaCharacter assets override the regular AxeHeavy clip. Original RootT.z travels about 1.55 humanoid units; baking it into the pose caused visual displacement without motor displacement. The Arena override flattens horizontal pose curves and stores monotonic forward displacement in its own CombatMove. Existing AdvanceAttackLunge applies curve differences via CharacterController.Move, retaining position and respecting collisions. Arena's own CombatStyle maps heavy combo references to this move.

Arena upper-arm meshes shrink individual beads to 85% radius around their original centers, preserving band placement. Shared sources and Chapter 1 references are not intentionally edited.

Validation: Unity script compilation/execution passed; 602 horizontal curve samples constant; 247 displacement keys monotonically nondecreasing; override and combo references verified; two Arena mesh assignments verified; scene saved cleanly. Play-mode attack/obstacle/cancellation and visual checks remain pending.

Janeyu discussion only: Arena currently has a two-bone SkinnedMeshRenderer plus Cloth. Recommend removing cloth simulation, using a thicker tubular cord fitted with clearance, and following torso deformation with controlled skin weights. A completely rigid cord cannot guarantee clearance in all torso poses.
