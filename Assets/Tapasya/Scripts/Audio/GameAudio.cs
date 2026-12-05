using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Audio
{
    // A bounded shared pool keeps crowds and combos from creating AudioSources every hit.
    public sealed class GameAudio : MonoBehaviour
    {
        private sealed class Voice
        {
            public AudioSource source;
            public double until;
            public float gain;
            public bool ui;
        }
        private static GameAudio instance;
        private readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        private readonly Dictionary<string, int> lastClip = new Dictionary<string, int>();
        private readonly Dictionary<string, float> nextAllowed = new Dictionary<string, float>();
        private readonly List<AudioSource> fires = new List<AudioSource>();
        private readonly List<float> fireVolumes = new List<float>();
        private readonly System.Random variation = new System.Random();
        private readonly Voice[] voices = new Voice[20];
        private AudioSource music, ambience;
        private MusicPlaylist playlist;
        private int combatTrack = -1;
        private float nextBird, musicBlend;
        private bool arena;
        private bool arenaMusic;
        private bool bossMusic;
        private bool musicSuspended;
        public static float MusicVolume { get; private set; } = .5f;
        public static float EffectsVolume { get; private set; } = .8f;
        public static int PlayedCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null; PlayedCount = 0;
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
        }
        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.path.StartsWith("Assets/Tapasya/Scenes/", StringComparison.Ordinal)) return;
            Ensure(); instance.ConfigureScene(scene);
        }
        private static void Ensure()
        {
            if (instance) return;
            instance = new GameObject("Tapasya Audio").AddComponent<GameAudio>();
            DontDestroyOnLoad(instance.gameObject);
        }
        private void Awake()
        {
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Tapasya.Music", .5f));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Tapasya.Effects", .8f));
            for (int i = 0; i < voices.Length; i++)
                voices[i] = new Voice { source = NewSource("SFX " + i) };
            music = NewSource("Music"); music.loop = true; music.ignoreListenerPause = true;
            playlist = Resources.Load<MusicPlaylist>("Audio/Music/Playlist");
            ambience = NewSource("Courtyard wind"); ambience.loop = true;
            foreach (string group in new[] { "Swing", "UnarmedSwing", "Roll", "Weapon", "AxeHit", "PunchHit", "HeavyHit", "Block", "Parry", "Counter", "Voice", "BodyFall", "Footstep", "UI", "UIFocus", "Wave", "WaveClear", "Victory", "Defeat", "Ambience", "Bird" })
                foreach (var clip in Bank(group)) clip.LoadAudioData();
        }
        private AudioSource NewSource(string label)
        {
            var go = new GameObject(label); go.transform.SetParent(transform);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false; source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3; source.maxDistance = 24;
            return source;
        }
        float quietBlend = 1;
        bool sceneQuiet;

        public static void SetSceneQuiet(bool quiet)
        {
            if (instance) instance.sceneQuiet = quiet;
        }

        private void ConfigureScene(Scene scene)
        {
            AudioListener.pause = false;
            foreach (var voice in voices) { voice.source.Stop(); voice.until = 0; }
            nextAllowed.Clear(); fires.Clear(); fireVolumes.Clear();
            arena = scene.name != "MainMenu";
            arenaMusic = scene.name == "ForestArena";
            bossMusic = false;
            music.Stop();
            musicSuspended = false;
            sceneQuiet = false;
            quietBlend = 1;
            music.loop = !arenaMusic;
            music.clip = arenaMusic ? NextCombatTrack() : playlist
                ? scene.name == "MainMenu" ? playlist.menu
                    : scene.name == "Chapter1JamadagnisAshram" ? playlist.chapterOne : null
                : null;
            musicBlend = 0; music.volume = 0;
            if (music.clip) music.Play();
            ambience.clip = First("Ambience"); ambience.volume = .035f * EffectsVolume;
            if (arena && ambience.clip) ambience.Play(); else ambience.Stop();
            nextBird = Time.time + 8;
            // Keep the existing positional fires; apply the same effects volume control.
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (source.gameObject.scene == scene && source.loop && source.clip && source.clip.name.StartsWith("SFX_Fire", StringComparison.Ordinal))
                { fires.Add(source); fireVolumes.Add(source.volume); source.volume *= EffectsVolume; }
        }
        private void Update()
        {
            bool paused = arena && Time.timeScale == 0;
            AudioListener.pause = paused;
            if (!paused && musicSuspended)
            {
                music.UnPause();
                musicSuspended = false;
            }
            musicBlend = Mathf.MoveTowards(musicBlend, paused ? 0 : 1, Time.unscaledDeltaTime * 1.5f);
            quietBlend = Mathf.MoveTowards(quietBlend, sceneQuiet ? .04f : 1f, Time.unscaledDeltaTime * .45f);
            music.volume = MusicVolume * (bossMusic ? .27f : arena ? .17f : .4f) * musicBlend * quietBlend;
            ambience.volume = .035f * EffectsVolume * quietBlend;
            if (paused && musicBlend == 0 && music.isPlaying)
            {
                music.Pause();
                musicSuspended = true;
            }
            if (arenaMusic && !bossMusic && music.clip)
            {
                // Fade at track boundaries, then alternate the combat tracks.
                music.volume *= Mathf.Min(1, Mathf.Min(music.time / 1.5f, Mathf.Max(0, music.clip.length - music.time) / 1.5f));
                if (!music.isPlaying && !paused)
                {
                    music.clip = NextCombatTrack();
                    music.volume = 0;
                    if (music.clip) music.Play();
                }
            }
            if (arena && !paused && Time.time >= nextBird)
            {
                var camera = Camera.main;
                if (camera) Play("Bird", camera.transform.position + new Vector3(9, 5, 12), .07f);
                nextBird = Time.time + 12 + (float)variation.NextDouble() * 15;
            }
        }
        public static void RestartCurrentMusic()
        {
            if (!instance || !instance.music.isPlaying) return;
            instance.music.Stop();
            instance.music.volume = 0;
            instance.music.Play();
        }
        public static void SetBossMusic(bool active)
        {
            if (!instance || !instance.arenaMusic || !instance.playlist ||
                !instance.playlist.arenaBoss || instance.bossMusic == active) return;
            var audio = instance;
            audio.bossMusic = active;
            audio.music.Stop();
            audio.musicSuspended = false;
            audio.music.loop = active;
            audio.music.clip = active ? audio.playlist.arenaBoss : audio.NextCombatTrack();
            audio.musicBlend = 0;
            audio.music.volume = 0;
            if (audio.music.clip) audio.music.Play();
        }
        private AudioClip First(string group)
        {
            var bank = Bank(group); return bank.Length > 0 ? bank[0] : null;
        }
        private AudioClip NextCombatTrack()
        {
            if (playlist && playlist.combat != null && playlist.combat.Length > 0)
                for (int i = 0; i < playlist.combat.Length; i++)
                {
                    combatTrack = (combatTrack + 1) % playlist.combat.Length;
                    if (playlist.combat[combatTrack]) return playlist.combat[combatTrack];
                }
            return Resources.Load<AudioClip>("Audio/Music/combat");
        }
        private AudioClip[] Bank(string group)
        {
            if (!clips.TryGetValue(group, out var bank))
            {
                bank = Resources.LoadAll<AudioClip>("Audio/" + group);
                Array.Sort(bank, (a, b) => string.CompareOrdinal(a.name, b.name));
                clips.Add(group, bank);
            }
            return bank;
        }
        public static void Play(string group, Vector3 position, float gain = .6f, bool ui = false, float delay = 0, float pitch = 1)
        {
            Ensure(); instance.Emit(group, position, gain, ui, delay, pitch);
        }
        private void Emit(string group, Vector3 position, float gain, bool ui, float delay, float pitch)
        {
            var bank = Bank(group);
            if (bank.Length == 0 || EffectsVolume <= 0) return;
            // Limit crowd bursts, but allow separate world positions to contribute.
            string key = group + (ui ? "UI" : Mathf.RoundToInt(position.x * 2) + ":" + Mathf.RoundToInt(position.z * 2));
            if (nextAllowed.TryGetValue(key, out float time) && Time.unscaledTime < time) return;
            nextAllowed[key] = Time.unscaledTime + (group == "Voice" ? .45f : .045f);
            if (nextAllowed.Count > 512) nextAllowed.Clear();
            Voice slot = null;
            double now = ui ? Time.realtimeSinceStartupAsDouble : UnityEngine.AudioSettings.dspTime;
            // Reserve two slots for menus. UI uses real time because DSP time freezes on pause.
            for (int i = ui ? voices.Length - 2 : 0; i < (ui ? voices.Length : voices.Length - 2); i++)
                if (voices[i].until <= now) { slot = voices[i]; break; }
            if (slot == null) return;
            int index = variation.Next(bank.Length);
            if (bank.Length > 1 && lastClip.TryGetValue(group, out int previous) && index == previous)
                index = (index + 1) % bank.Length;
            lastClip[group] = index;
            var source = slot.source;
            source.Stop(); source.transform.position = position;
            source.clip = bank[index]; source.spatialBlend = ui ? 0 : 1;
            source.ignoreListenerPause = ui;
            source.pitch = ui ? 1 : Mathf.Clamp(pitch, .25f, 2) * (.94f + (float)variation.NextDouble() * .12f);
            slot.gain = Mathf.Clamp01(gain); slot.ui = ui;
            source.volume = slot.gain * EffectsVolume;
            slot.until = now + delay + source.clip.length / source.pitch + .03;
            if (delay > 0) source.PlayDelayed(delay); else source.Play();
            PlayedCount++;
        }
        public static void SetVolumes(float musicLevel, float effectsLevel)
        {
            Ensure();
            MusicVolume = Mathf.Clamp01(musicLevel); EffectsVolume = Mathf.Clamp01(effectsLevel);
            PlayerPrefs.SetFloat("Tapasya.Music", MusicVolume);
            PlayerPrefs.SetFloat("Tapasya.Effects", EffectsVolume);
            foreach (var voice in instance.voices) voice.source.volume = voice.gain * EffectsVolume;
            instance.ambience.volume = .035f * EffectsVolume;
            for (int i = 0; i < instance.fires.Count; i++)
                if (instance.fires[i]) instance.fires[i].volume = instance.fireVolumes[i] * EffectsVolume;
        }
        private void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
        private void OnApplicationQuit() { PlayerPrefs.Save(); }
        private void OnDestroy()
        {
            if (instance != this) return;
            AudioListener.pause = false; instance = null;
        }
    }
}
