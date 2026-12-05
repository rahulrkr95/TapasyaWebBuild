using Tapasya.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ArenaWaveHUD : MonoBehaviour
    {
        private EnemyWaveController arena;
        private Label heading, detail;
        private VisualElement bossPanel, secondTrack, firstFill, secondFill;
        private int lastIndex, lastRemaining, lastSpawned, lastSeconds;
        private bool lastComplete, lastWaiting, lastBossPhase, lastBossIntro, hasState;
        private void OnEnable() { hasState = false; Bind(); }
        private void Bind()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null) return;
            heading = root.Q<Label>("waveHeading"); detail = root.Q<Label>("waveDetail");
            bossPanel = root.Q("bossHealth");
            secondTrack = root.Q("bossTrackTwo");
            firstFill = root.Q("bossFillOne");
            secondFill = root.Q("bossFillTwo");
            arena = FindFirstObjectByType<EnemyWaveController>();
            bool showWaves = arena && arena.isActiveAndEnabled && !arena.IsTransferring;
            heading?.EnableInClassList("wave-hidden", !showWaves);
            detail?.EnableInClassList("wave-hidden", !showWaves);
            hasState = false;
        }
        private void Update()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (!arena || heading == null || detail == null || heading.panel == null || heading != root?.Q<Label>("waveHeading")) Bind();
            if (heading == null || detail == null) return;
            bool showWaves = arena && arena.isActiveAndEnabled && !arena.IsTransferring;
            heading.EnableInClassList("wave-hidden", !showWaves);
            detail.EnableInClassList("wave-hidden", !showWaves);
            bool showBoss = showWaves && arena.IsBossVisible && arena.BossHealth.Count > 0;
            bossPanel?.EnableInClassList("wave-hidden", !showBoss);
            if (showBoss)
            {
                bool twins = arena.BossHealth.Count > 1;
                secondTrack?.EnableInClassList("wave-hidden", !twins);
                UpdateHealthBar(firstFill, arena.BossHealth[0]);
                if (twins) UpdateHealthBar(secondFill, arena.BossHealth[1]);
            }
            if (!showWaves) { hasState = false; return; }
            int index = arena.CurrentWaveIndex;
            int remaining = arena.RemainingEnemies, spawned = arena.SpawnedEnemies, seconds = Mathf.CeilToInt(arena.Countdown);
            if (hasState && index == lastIndex && remaining == lastRemaining && spawned == lastSpawned && seconds == lastSeconds && arena.IsComplete == lastComplete && arena.IsWaiting == lastWaiting && arena.IsBossPhase == lastBossPhase && arena.IsBossIntro == lastBossIntro) return;
            hasState = true;
            lastIndex = index; lastRemaining = remaining; lastSpawned = spawned; lastSeconds = seconds;
            lastComplete = arena.IsComplete; lastWaiting = arena.IsWaiting; lastBossPhase = arena.IsBossPhase;
            lastBossIntro = arena.IsBossIntro;
            if (arena.IsComplete)
            { heading.text = "ARENA CLEARED"; detail.text = "All waves defeated"; return; }
            if (index < 0)
            { heading.text = arena.IsEndless ? arena.LocationName.ToUpperInvariant() : "PREPARE FOR BATTLE"; detail.text = "First group in " + seconds + "s"; return; }
            heading.text = arena.IsBossPhase && remaining > 0
                ? arena.ActivePhase.name.ToUpperInvariant()
                : arena.IsEndless
                ? "WAVE " + (index + 1) + "  ·  " + arena.LocationName
                : "WAVE " + (index + 1) + " / " + arena.waves.Length + "  ·  " + arena.ActivePhase.name;
            if (showBoss)
            {
                detail.text = "WAVE " + (index + 1) + (arena.IsBossIntro ? "  ·  Boss approaching" :
                    spawned < arena.WaveEnemyCount ? "  ·  Reinforcements in " + seconds + "s" : "");
                return;
            }
            if (arena.IsWaiting && arena.RemainingEnemies == 0)
            {
                var boss = arena.UpcomingBossPhase;
                detail.text = boss != null ? boss.name + " incoming in " + seconds + "s"
                    : arena.EndsLocation(index + 1) ? arena.NextLocationName + " in " + seconds + "s"
                    : !arena.IsEndless && index + 1 == arena.waves.Length ? "Victory in " + seconds + "s"
                    : "Wave cleared · Next wave in " + seconds + "s";
            }
            else
                detail.text = remaining + " remaining" + (spawned < arena.WaveEnemyCount ? " · Reinforcements in " + seconds + "s"
                    : " · Defeat the group");
        }

        private static void UpdateHealthBar(VisualElement fill, CombatHealth health)
        {
            if (fill != null)
                fill.style.width = Length.Percent(health && health.maximum > 0
                    ? Mathf.Clamp01(health.Current / health.maximum) * 100 : 0);
        }
    }
}
