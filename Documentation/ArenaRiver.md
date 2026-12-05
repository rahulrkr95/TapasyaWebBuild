# Arena river and waterfall

The Melee Enemy Arena has a roughly 6 m wide river outside its eastern side, flowing over a roughly 20 m waterfall into a lower river. The water center is around X=39 m; the nearest surface edge is beyond X=34 m. The original arena is not reduced: all original terrain vertices at X<=26 m are preserved exactly, including the full clearing and its rim. The shrine, havan, banyan and original arena scenery are restored from the pre-river scene. Only scenery beyond X=26 m is cleared for the river and its dry approach.

A dry approach around Z=6 m joins the existing rim to the near riverbank. Only the hidden perimeter blockers at this approach are opened; the rest of the original boundary is retained. Neither player nor ordinary arena enemies need to cross water. Physics checks found ground at all 12 sampled positions between X=22 and X=33 and no obstacles in a capsule sweep along the approach. The new ramp beyond X=26 rises gently to the dry bank. Two empty transforms under `Future riverside enemy arrival points` mark a possible water-emergence point and a dry-bank arrival point. They do not spawn enemies or change the waves.

Water reuses the shared Chapter 1 Sacred Valley materials `Flowing turquoise river.mat` and `One Click waterfall.mat`, with the existing One Click water Shader Graph, Normalmap.png and NoiseTex1.png. These shared materials and textures were not edited. The arena camera requests depth and opaque textures for the existing water shader. A small looping spray system supplies mist at the foot of the falls.

`Assets/Tapasya/Editor/ArenaRiverSetup.cs` provides **Tools > Tapasya > Add Arena River And Waterfall** to rebuild this environment in the saved Melee Enemy Arena in Edit mode. Water mesh winding and tangents match the chapter shaders. No packages or gameplay scripts are required.

The wave configuration was compared with the pre-environment scene and is unchanged. Enemies and the proposed tapasya encounter remain a separate design discussion.

Validation: after the relocation, 15,402 terrain vertices covering X<=26 m matched the original mesh with zero changes. The water and waterfall surfaces begin beyond X=34 m. The environment script compiled in Unity. The first environment pass also checked both shared water shaders (zero shader errors), missing scripts (zero), and advancing Play mode with sustained mist emission. Updated overview, riverbank and waterfall images were inspected. Android device performance, swimming and waterfall traversal are not validated.

Review images and the pre-river scene backup are under `Artifacts/ArenaRiver`. `Tools/CaptureArenaRiver.cs` captures the three review angles through the local Editor evaluation helper.
