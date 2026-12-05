# Chapters and scene organization

- `Assets/Tapasya/Scenes/MainMenu.unity` is the startup menu.
- `Assets/Tapasya/Scenes/ForestArena.unity` is the standalone sacred forest combat arena.
- `Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity` is Chapter 1: Jamadagni's Ashram.
- `Assets/Tapasya/Scenes/Chapters/Chapter2AkhandTapasya.unity` is Chapter 2: Akhand Tapasya. It retains the former Chapter 3 mountain environment, terraces, wildlife, shrine/havan, cliff-fall rules, baked navigation, colour profile and its own minimap.

The former Chapter 2 Antaryatra card and Chapter 3 card are consolidated into one Chapter 2: Akhand Tapasya card. Chapter 2 remains locked, as before; it is enabled in Build Settings for development. Chapter 1 and Arena keep their existing loading behavior and gameplay restrictions. Scene moves preserve asset GUIDs and references. Chapter scenes live together under `Scenes/Chapters`; menu and arena remain in `Scenes`.

Unused recovery snapshots under `Assets/_Recovery` were removed after checking for scene GUID references. Imported vendor demo scenes and the tech-tree preview are retained as development content outside the player build. Historical review captures under `Artifacts` retain their original names.
