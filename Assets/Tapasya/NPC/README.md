# Chapter 1 NPCs

The Chapter1JamadagnisAshram scene contains nine Arena mannequins: Jamadagni, Renuka, four elder brothers, the disciple, forest dweller, and mountain sage. No character models or animation clips were generated.

Use the existing **PickupThrow / Interact** input or tap the dialogue panel. Interact opens dialogue; interact again accepts or completes the quest. Escape leaves without accepting. NPCs face the player, pause navigation, and resume their previous route afterward. Quest progress lasts for the current play session.

## Availability and chapter progression

Green means available for interaction; grey means unavailable. `NpcDialogue` is the source of availability for both visuals and prompts. Configure `interactible`, `minimumChapterStage`, `maximumChapterStage` (-1 = unlimited), `requiredCompletedQuest`, and `unavailableAfterQuest`. Empty quest conditions impose no restriction. All current NPCs start available; no story unlock order is imposed.

Call `ChapterOneQuests.SetStage(int)` or complete quests through the journal to update colors immediately. Call `NpcDialogue.SetInteractible(bool)` for scripted overrides. A conversation closes if its NPC becomes unavailable. NPCs without dialogue render grey when using `NpcAppearance`.

## Components and reuse

- `NpcActivity`: Animator states and NavMeshAgent patrol/dwell behavior. Empty routes keep quest givers stationary. Assign ordered route Transforms in the scene.
- `NpcDialogue`: role, dialogue, quest IDs, availability conditions.
- `ChapterOneQuests`: session objective counts, acceptance/completion events, chapter stage.
- `NpcObjective`: exploration/training markers and three single-use gathering bundles.
- `NpcInteractor`: existing player input integration, proximity/visibility checks, dialogue UI.
- `NpcAppearance`: color overrides without changing shared Arena materials.

`ChapterOneNPC.prefab` is the reusable base. Role prefabs contain their dialogue configuration; scene instances own route references. The copied Starter Assets Animator controller uses imported Idle01, Walk01_Forward, Talk01 (Basic Motions), and Gathering01 (Crafting). Nonlooping talk clips replay while conversing.

Missing and intentionally omitted: giving/receiving, meditation, sleeping, sweeping, and ritual preparation clips. Handover currently completes quest logic and returns to Waiting without a dedicated animation. Farming clips are available, but no plow activity is configured.

**Tools > Tapasya > Chapter 1 > Populate NPCs** rebuilds the NPC group and scene placements; use it only when deliberately regenerating the setup. Save other scene work first. Navigation is baked from physical terrain/structure colliders within the Chapter 1 NPC volume. Re-bake after changing walkable terrain or structures. Unreachable patrol destinations are skipped rather than moving through geometry.
