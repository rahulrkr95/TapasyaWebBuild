# Audio pass

The runtime audio service starts automatically in Tapasya scenes. No scene or
prefab setup is required. CombatAudio is added by the player and enemy controllers,
including enemies instantiated or reused by the wave pool.

- Swings play once at the move's hitStart, including combos and counters.
- Contact impacts play only after accepted damage. Dodged/ignored attacks stay silent.
- Blocking, perfect parries, counters, rolling, weapon handoff, hurt and death have cues.
- Enemies have distance-based footsteps; player footsteps retain animation-event timing.
- Wave start/clear, arena victory, player defeat, menu activation and focus have cues.
- Main menu and arena have different original music loops; the arena has quiet wind,
  occasional distant bird calls, and its existing positional fire audio.
- Pause freezes world audio and ducks music while menu audio remains available.
- Music and effects sliders are in the main menu and pause/death menu. Values persist
  through scene transitions and application restarts.

The shared pool has 18 spatial SFX voices and two reserved UI voices. Music, wind,
and the existing fire loops are separate. Random clip/pitch variation uses its own
random generator, so it does not change gameplay's UnityEngine.Random sequence.
Short sounds are warmed at startup; crowds cannot create unbounded audio objects.

Sources and licenses: Assets/Tapasya/Resources/Audio/CREDITS.md.
Original synthesis recipe: Artifacts/AudioSources/generate_audio.py (numpy).
Replace clips in the existing Audio resource folders to revise the sound palette.

## User-provided background music

Resources/Audio/Music/Playlist.asset references the original MP3s in
Assets/Tapasya/Audio without duplicating them:

- Main menu: Kshatriya Dhwani (loops).
- Combat: Divine Wrath, then Sangam Yuddham, alternating continuously.
- Combat tracks fade in and out over 1.5 seconds at track boundaries.

The three recordings use Unity's Streaming load type and retain the existing
music-volume and pause-ducking controls. The synthesized menu/combat WAVs remain
available as a fallback if a playlist reference is removed.

## Verification

The runtime scripts were compiled against this project's Unity assemblies using
Unity's bundled Roslyn compiler. Audio files and UXML receive a separate asset
sanity check in Artifacts/AudioSources/verify_audio.py.
Live Unity Play-mode checks passed for automatic startup, one active listener,
decoded SFX, music and wind playback, accepted versus ignored hits, parry wiring,
volume muting, pause behavior, menu audio during pause, and bounded sound bursts.
The arena-to-menu transition retained one audio service and selected menu music.
Detailed results are saved in Artifacts/AudioSources/runtime-verification.json.
Listening balance, mobile-device playback, and visual menu layout still need review.
