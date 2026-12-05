using System;
using System.Collections.Generic;
using Tapasya.Audio;
using UnityEngine;
using UnityEngine.Events;

namespace Tapasya.Combat
{
    public sealed class EnemyWaveController : MonoBehaviour
    {
        [Serializable] public sealed class Wave
        {
            public string name;
            public EnemyAI[] enemies;
            public EnemyAI prefab;
            [Tooltip("Optional enemy type for each spawn position. Overrides the single prefab when populated.")]
            public EnemyAI[] prefabs;
            public Vector3[] positions;
            public Quaternion[] rotations;
            [Tooltip("Zero uses the controller's group size.")]
            [Min(0)] public int groupSize;
            [Tooltip("Negative uses the controller's spawn interval.")]
            public float spawnInterval = -1;
            public bool UsesPrefabs => positions != null && ((prefabs != null && prefabs.Length > 0) || prefab);
            public EnemyAI PrefabAt(int index) => prefabs != null && prefabs.Length > 0 ? (index < prefabs.Length ? prefabs[index] : null) : prefab;
        }
        [Serializable] public sealed class BossEncounter
        {
            [Min(1)] public int waveNumber;
            public Wave phase;
        }
        public Wave[] waves;
        public BossEncounter[] bossEncounters;
        [SerializeField] private EndlessArenaRun endlessRun;
        [SerializeField] private Material bossDustMaterial;
        private const float BossIntroDuration = 2f;
        private const string BossDustKey = "Giant entrance dust";
        public bool IsEndless => endlessRun && endlessRun.enabled;
        public string LocationName => IsEndless ? endlessRun.LocationName : "";
        public string NextLocationName => IsEndless ? endlessRun.NextLocationName : "";
        public bool IsAwayFromForest => IsEndless && endlessRun.IsAwayFromForest;
        public Wave ActivePhase { get; private set; }
        public bool IsBossPhase { get; private set; }
        public bool IsBossIntro => bossIntroUntil > 0 && Time.time < bossIntroUntil;
        public bool IsBossVisible => IsBossPhase && isActiveAndEnabled &&
            (!IsEndless || !endlessRun.PlayerFallen) && RemainingEnemies > 0;
        public IReadOnlyList<CombatHealth> BossHealth => bossHealth;
        public Wave UpcomingBossPhase
        {
            get
            {
                if (IsBossPhase || CurrentWaveIndex < 0 || CurrentWaveIndex >= waves.Length ||
                    bossEncounters == null || (IsEndless && CurrentWaveIndex >= EndlessArenaRun.WavesPerLocation)) return null;
                foreach (var encounter in bossEncounters)
                    if (encounter != null && encounter.waveNumber == CurrentWaveIndex + 1) return encounter.phase;
                return null;
            }
        }
        public UnityEvent<int> onWaveStarted = new UnityEvent<int>();
        public UnityEvent onArenaCleared = new UnityEvent();
        [Min(0)] public float corpseLifetime = 3;
        [Min(0)] public float spawnDelay = 1.5f;
        [Min(0)] public float initialDelay = 3, waveDelay = 5;
        [Min(1)] public int groupSize = 2;
        public bool IsWaiting => advancePending;
        public float Countdown => advancePending ? Mathf.Max(0, nextSpawnTime - Time.time) : 0;
        public int SpawnedEnemies => nextSpawnIndex;
        public int WaveEnemyCount => current.Count;
        public int CurrentWaveIndex { get; private set; } = -1;
        public bool IsComplete { get; private set; }
        public bool IsReady => started;
        public int RemainingEnemies
        {
            get
            {
                int count = 0;
                foreach (var enemy in current) if (enemy && !enemy.Health.IsDead) count++;
                return count;
            }
        }
        private readonly List<EnemyAI> current = new List<EnemyAI>();
        private readonly List<CombatHealth> bossHealth = new List<CombatHealth>(2);
        private readonly Dictionary<EnemyAI, Stack<EnemyAI>> pools = new Dictionary<EnemyAI, Stack<EnemyAI>>();
        private readonly Dictionary<EnemyAI, EnemyAI> origins = new Dictionary<EnemyAI, EnemyAI>();
        private readonly List<EnemyAI> corpses = new List<EnemyAI>();
        private readonly List<float> returnTimes = new List<float>();
        private bool started, advancePending;
        private int nextSpawnIndex;
        private float nextSpawnTime;
        private float bossIntroUntil;
        private CombatHealth playerHealth;
        private ArenaWarmup warmup;
        internal int MaximumPhaseSize { get; private set; }

        private void Awake()
        {
            if (gameObject.scene.name != ArenaWarmup.SceneName) return;
            warmup = gameObject.AddComponent<ArenaWarmup>();
            warmup.Initialize();
        }

        private System.Collections.IEnumerator Start()
        {
            if (warmup)
            {
                yield return warmup.Warm(this);
                if (!warmup.Ready) yield break;
            }
            else
            {
                var preparation = WarmEnemies();
                while (preparation.MoveNext()) { }
            }
            started = true;
            if (waves == null || waves.Length == 0) { Finish(); yield break; }
            advancePending = true;
            nextSpawnTime = Time.time + initialDelay;
        }

        internal System.Collections.IEnumerator WarmEnemies(Action<float> progress = null)
        {
            if (waves == null || waves.Length == 0) yield break;
            var player = FindFirstObjectByType<ShastraCombatController>();
            if (player) playerHealth = player.Health;
            var phases = new List<Wave>(waves);
            if (bossEncounters != null)
                foreach (var encounter in bossEncounters) phases.Add(encounter?.phase);
            if (IsEndless)
            {
                if (!endlessRun.Initialize(waves, bossEncounters)) endlessRun.enabled = false;
                else phases.AddRange(endlessRun.PrewarmWaves());
            }
            for (int i = 0; i < phases.Count; i++)
            {
                foreach (var step in Prewarm(phases[i])) yield return step;
                progress?.Invoke((i + 1f) / phases.Count);
            }
        }
        private System.Collections.IEnumerable Prewarm(Wave wave)
        {
            if (wave == null) yield break;
            if (wave.enemies != null) foreach (var enemy in wave.enemies) if (enemy) enemy.gameObject.SetActive(false);
            MaximumPhaseSize = Mathf.Max(MaximumPhaseSize, wave.UsesPrefabs ? wave.positions.Length : wave.enemies?.Length ?? 0);
            if (!wave.UsesPrefabs) yield break;
            foreach (var entry in CountPrefabs(wave))
            {
                if (!pools.TryGetValue(entry.Key, out var pool)) { pool = new Stack<EnemyAI>(); pools.Add(entry.Key, pool); }
                while (pool.Count < entry.Value)
                {
                    var enemy = Instantiate(entry.Key, transform);
                    // Initialize components once before the first rental, even for inactive prefabs.
                    enemy.gameObject.SetActive(true);
                    enemy.gameObject.SetActive(false);
                    origins.Add(enemy, entry.Key); pool.Push(enemy);
                    if (origins.Count % 2 == 0) yield return null;
                }
            }
        }
        private Coroutine transfer;
        public bool IsTransferring => IsEndless && endlessRun.IsTransferring;

        private void LateUpdate()
        {
            if (!started || IsTransferring) return;
            foreach (var enemy in current)
            {
                if (!enemy || !enemy.gameObject.activeSelf || !enemy.Health.IsDead || corpses.Contains(enemy)) continue;
                corpses.Add(enemy);
                returnTimes.Add(enemy.DiedAt + corpseLifetime);
            }
            for (int i = corpses.Count - 1; i >= 0; i--)
                if (Time.time >= returnTimes[i]) { Return(corpses[i]); corpses.RemoveAt(i); returnTimes.RemoveAt(i); }
            if (IsEndless && endlessRun.PlayerFallen)
            {
                advancePending = false;
                EndBossPresentation();
                return;
            }
            if (playerHealth && playerHealth.IsDead) EndBossPresentation();
            if (bossIntroUntil > 0 && !IsBossIntro)
            {
                bossIntroUntil = 0;
                if (bossHealth.Exists(health => health && !health.IsDead)) GameAudio.SetBossMusic(true);
            }
            // Wait until all health death callbacks have completed before reusing a body.
            if (advancePending && Time.time >= nextSpawnTime)
            {
                bool phaseEnded = nextSpawnIndex >= current.Count && RemainingEnemies == 0;
                // Keep corpses visible for their full lifetime before the next phase can rent them.
                if (phaseEnded && corpses.Count > 0) return;
                advancePending = false;
                if (CurrentWaveIndex < 0 || phaseEnded) AdvancePhase();
                else SpawnNextEnemy();
            }
            if (!IsTransferring && !advancePending && !IsComplete && CurrentWaveIndex >= 0 && nextSpawnIndex >= current.Count && RemainingEnemies == 0)
            { advancePending = true; nextSpawnTime = Time.time + waveDelay; }
        }
        private void Return(EnemyAI enemy)
        {
            if (!enemy) return;
            enemy.gameObject.SetActive(false);
            if (origins.TryGetValue(enemy, out var prefab)) pools[prefab].Push(enemy);
        }
        private static Dictionary<EnemyAI, int> CountPrefabs(Wave wave)
        {
            var counts = new Dictionary<EnemyAI, int>();
            for (int i = 0; i < wave.positions.Length; i++)
            {
                var prefab = wave.PrefabAt(i);
                if (!prefab) continue;
                counts.TryGetValue(prefab, out int count); counts[prefab] = count + 1;
            }
            return counts;
        }
        private void AdvancePhase()
        {
            Unbind();
            EndBossPresentation();
            current.Clear();
            nextSpawnIndex = 0;
            var boss = UpcomingBossPhase;
            if (PreparePhase(boss, IsAwayFromForest))
            {
                IsBossPhase = true;
                StartBossPhase(true);
                return;
            }
            if (IsEndless)
            {
                AdvanceEndless();
                return;
            }
            IsBossPhase = false;
            while (++CurrentWaveIndex < waves.Length)
            {
                if (!PreparePhase(waves[CurrentWaveIndex])) continue;
                onWaveStarted.Invoke(CurrentWaveIndex);
                StartPhase();
                return;
            }
            ActivePhase = null;
            Finish();
        }
        private void AdvanceEndless()
        {
            int nextWave = CurrentWaveIndex + 2;
            if (EndsLocation(CurrentWaveIndex + 1))
            {
                transfer = StartCoroutine(TransferThenAdvance(nextWave));
                return;
            }

            BeginEndlessWave(nextWave);
        }

        private System.Collections.IEnumerator TransferThenAdvance(int nextWave)
        {
            yield return endlessRun.Travel();
            transfer = null;
            if (!endlessRun.PlayerFallen) BeginEndlessWave(nextWave);
        }

        private void BeginEndlessWave(int nextWave)
        {

            CurrentWaveIndex++;
            IsBossPhase = EndlessArenaRun.IsMilestoneBossWave(nextWave);
            PreparePhase(endlessRun.CreateWave(nextWave));
            onWaveStarted.Invoke(CurrentWaveIndex);
            if (IsBossPhase) StartBossPhase(false);
            else StartPhase();
        }
        public bool EndsLocation(int waveNumber) =>
            IsEndless && waveNumber > 0 && waveNumber % EndlessArenaRun.WavesPerLocation == 0;

        private void StartBossPhase(bool authoredEncounter)
        {
            bossIntroUntil = Time.time + BossIntroDuration;
            foreach (var enemy in current)
            {
                if (!authoredEncounter && !endlessRun.IsGiant(origins[enemy])) continue;
                bossHealth.Add(enemy.Health);
                enemy.HoldBossEntranceUntil(bossIntroUntil);
                PlayBossEntrance(enemy.transform.position);
            }
            SpawnNextEnemy();
        }

        private void EndBossPresentation()
        {
            if (bossHealth.Count == 0) return;
            bossHealth.Clear();
            bossIntroUntil = 0;
            GameAudio.SetBossMusic(false);
        }

        private void PlayBossEntrance(Vector3 position)
        {
            GameAudio.Play("HeavyHit", position, .85f, pitch: .68f);
            if (!bossDustMaterial) return;
            position += Vector3.up * .2f;
            var effect = warmup ? warmup.Rent(BossDustKey, position, Quaternion.identity, 1.25f) : BuildBossDust();
            if (!effect) return;
            effect.transform.position = position;
            effect.SetActive(true);
            var dust = effect.GetComponent<ParticleSystem>();
            dust.Clear();
            dust.Play();
            dust.Emit(22);
            if (!warmup) Destroy(effect, 1.25f);
        }

        internal System.Collections.IEnumerable WarmBossDust()
        {
            if (!bossDustMaterial) yield break;
            foreach (var step in warmup.WarmPool(BossDustKey, 2, BuildBossDust)) yield return step;
        }

        private GameObject BuildBossDust()
        {
            var effect = new GameObject(BossDustKey);
            effect.transform.SetParent(transform, false);
            var dust = effect.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(.45f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2.3f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dust.emission;
            emission.enabled = false;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.rotation = new Vector3(-90, 0, 0);
            shape.angle = 70;
            shape.radius = .75f;
            var fade = dust.colorOverLifetime;
            fade.enabled = true;
            var color = new Gradient();
            color.SetKeys(new[] { new GradientColorKey(new Color(.62f, .52f, .38f), 0) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.7f, .15f), new GradientAlphaKey(0, 1) });
            fade.color = color;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = bossDustMaterial;
            return effect;
        }
        private bool PreparePhase(Wave wave, bool useLocationSpawns = false)
        {
            if (wave == null) return false;
            if (wave.UsesPrefabs)
            {
                for (int i = 0; i < wave.positions.Length; i++)
                {
                    var prefab = wave.PrefabAt(i);
                    if (!prefab) continue;
                    var enemy = pools[prefab].Pop();
                    enemy.ResetForSpawn();
                    var (position, rotation) = useLocationSpawns
                        ? endlessRun.GetLocationSpawn(i)
                        : (wave.positions[i], wave.rotations != null && i < wave.rotations.Length ? wave.rotations[i] : Quaternion.identity);
                    enemy.transform.SetPositionAndRotation(position, rotation);
                    if (IsEndless) endlessRun.ConfigureEnemy(enemy);
                    current.Add(enemy);
                }
                wave.enemies = current.ToArray();
            }
            else if (wave.enemies != null)
                foreach (var enemy in wave.enemies) if (enemy) { enemy.gameObject.SetActive(false); current.Add(enemy); }
            if (current.Count == 0) return false;
            ActivePhase = wave;
            Bind();
            return true;
        }
        private void StartPhase()
        {
            Tapasya.Audio.GameAudio.Play("Wave", Vector3.zero, .32f, true);
            SpawnNextEnemy();
        }
        private void Bind()
        {
            foreach (var enemy in current)
            {
                if (!enemy) continue;
                enemy.ManagedByWave = true;
                enemy.Health.Died -= OnEnemyDied;
                enemy.Health.Died += OnEnemyDied;
            }
        }
        private void SpawnNextEnemy()
        {
            var wave = ActivePhase;
            int batchSize = wave.groupSize > 0 ? wave.groupSize : groupSize;
            int spawned = 0;
            while (nextSpawnIndex < current.Count && spawned < Mathf.Max(1, batchSize))
            {
                var enemy = current[nextSpawnIndex++];
                if (!enemy || enemy.Health.IsDead) continue;
                enemy.gameObject.SetActive(true); spawned++;
            }
            if (nextSpawnIndex < current.Count)
            { advancePending = true; nextSpawnTime = Time.time + Mathf.Max(0, wave.spawnInterval >= 0 ? wave.spawnInterval : spawnDelay); }
        }
        private void Unbind() { foreach (var enemy in current) if (enemy) enemy.Health.Died -= OnEnemyDied; }
        private void OnEnemyDied()
        {
            if (!isActiveAndEnabled || IsComplete) return;
            if (advancePending) return;
            if (nextSpawnIndex < current.Count || RemainingEnemies > 0) return;
            EndBossPresentation();
            Tapasya.Audio.GameAudio.Play("WaveClear", Vector3.zero, .28f, true);
            advancePending = true; nextSpawnTime = Time.time + waveDelay;
        }
        private void Finish() { IsComplete = true; onArenaCleared.Invoke(); Tapasya.Audio.GameAudio.Play("Victory", Vector3.zero, .4f, true); }
        private void OnEnable() { if (started && !IsComplete) Bind(); }
        private void OnDisable()
        {
            if (transfer != null) StopCoroutine(transfer);
            transfer = null;
            if (endlessRun) endlessRun.EndTravel();
            Unbind();
            EndBossPresentation();
        }
    }
}
