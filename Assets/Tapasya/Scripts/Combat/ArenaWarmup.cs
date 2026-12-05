using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    internal sealed class ArenaWarmup : MonoBehaviour
    {
        internal const string SceneName = "ForestArena";
        internal static ArenaWarmup Current { get; private set; }
        internal bool Ready { get; private set; }
        private bool failed, returningToMenu;
        private float progress = .65f;
        private string stage = "Preparing Arena";
        private readonly Dictionary<object, Bucket> buckets = new();
        private readonly Dictionary<GameObject, Bucket> rentals = new();
        private readonly Dictionary<GameObject, float> expires = new();
        private readonly List<GameObject> expired = new();
        private readonly List<GameObject> pendingReturns = new();
        private Transform storage;
        internal Transform Storage => storage;

        private sealed class Bucket
        {
            internal readonly Stack<GameObject> Idle = new();
            internal int InUse, Peak, Misses;
        }

        internal static bool Blocks(GameObject owner) =>
            Current && !Current.Ready && owner.scene == Current.gameObject.scene;

        internal void Initialize()
        {
            Current = this;
            var root = new GameObject("Inactive Arena effects");
            root.transform.SetParent(transform, false);
            root.SetActive(false);
            storage = root.transform;
        }

        internal IEnumerator Warm(EnemyWaveController waves)
        {
            yield return null;
            stage = "Preparing enemies";
            yield return RunSteps(waves.WarmEnemies(value => progress = Mathf.Lerp(.65f, .82f, value)));
            if (failed) yield break;
            stage = "Preparing Astra effects";
            progress = .82f;
            yield return RunSteps(WarmEffects(waves));
            if (!failed) Ready = true;
        }

        private IEnumerator RunSteps(IEnumerator steps)
        {
            using var disposable = steps as IDisposable;
            while (true)
            {
                bool more = false;
                try { more = steps.MoveNext(); }
                catch (Exception error)
                {
                    Debug.LogException(error, this);
                    failed = true;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                if (!more) yield break;
                yield return steps.Current;
            }
        }

        private IEnumerator WarmEffects(EnemyWaveController waves)
        {
            int enemyCount = waves.MaximumPhaseSize;
            var visuals = Resources.Load<AstraVisualLibrary>("AstraVisuals");
            if (!visuals) throw new InvalidOperationException("Arena requires the AstraVisuals library.");
            var player = FindFirstObjectByType<ShastraCombatController>();
            if (!player) throw new InvalidOperationException("Arena requires a combat player.");
            player.WarmArenaInvocations();
            if (player.Bow)
                foreach (var step in player.Bow.WarmArenaArrowAnchors()) yield return step;
            PashupatastraAbility.WarmArena(player);
            foreach (var step in AstraSpellVfx.WarmArena(visuals, enemyCount)) yield return step;
            progress += .17f / 13;
            foreach (var step in MysticCastVfx.WarmArena(this)) yield return step;
            progress += .17f / 13;
            foreach (var step in AstraSphere.WarmArena(this, visuals)) yield return step;
            progress += .17f / 13;
            foreach (var step in VarunaSurge.WarmArena(this, visuals)) yield return step;
            progress += .17f / 13;
            foreach (var step in NarayanastraCast.WarmArena(this, enemyCount)) yield return step;
            progress += .17f / 13;
            foreach (var step in PashupataVfx.WarmArena(this)) yield return step;
            progress += .17f / 13;
            foreach (var step in HimaSnowBurst.WarmArena(this)) yield return step;
            progress += .17f / 13;
            foreach (var step in AstraArrowTip.WarmArena(this)) yield return step;
            progress += .17f / 13;
            foreach (var step in NagapashaCoils.WarmArena(this, enemyCount)) yield return step;
            progress += .17f / 13;
            foreach (var step in BowArrowImpact.WarmArena(this)) yield return step;
            progress += .17f / 13;
            foreach (var step in ArrowElementImpact.WarmArena(this)) yield return step;
            progress += .17f / 13;
            foreach (var step in AstraGroundEffect.WarmArena(this, visuals, enemyCount)) yield return step;
            progress += .17f / 13;
            foreach (var step in waves.WarmBossDust()) yield return step;
            progress += .17f / 13;
        }

        internal IEnumerable WarmPool(object key, int count, Func<GameObject> create)
        {
            var bucket = new Bucket();
            buckets.Add(key, bucket);
            for (int i = 0; i < count; i++)
            {
                var item = create();
                item.SetActive(false);
                item.transform.SetParent(storage, false);
                bucket.Idle.Push(item);
                if ((i + 1) % 2 == 0) yield return null;
            }
        }

        internal GameObject Rent(object key, Vector3 position, Quaternion rotation, float lifetime = 0)
        {
            if (!buckets.TryGetValue(key, out var bucket)) return null;
            if (bucket.Idle.Count == 0)
            {
                if (++bucket.Misses == 1 && Debug.isDebugBuild)
                    Debug.LogWarning($"Arena effect pool exhausted: {key}", this);
                return null;
            }
            var item = bucket.Idle.Pop();
            item.transform.SetParent(transform, false);
            item.transform.SetPositionAndRotation(position, rotation);
            rentals.Add(item, bucket);
            bucket.Peak = Mathf.Max(bucket.Peak, ++bucket.InUse);
            if (lifetime > 0) expires.Add(item, Time.time + lifetime);
            return item;
        }

        internal bool HasSpace(object key) => buckets.TryGetValue(key, out var bucket) && bucket.Idle.Count > 0;

        internal static void Release(GameObject item)
        {
            if (Current && Current.rentals.Remove(item, out var bucket))
            {
                Current.expires.Remove(item);
                item.SetActive(false);
                item.transform.SetParent(Current.storage, false);
                bucket.InUse--;
                bucket.Idle.Push(item);
            }
            else if (item) Destroy(item);
        }

        internal static void ReleaseAfterDisable(GameObject item)
        {
            if (Current && Current.rentals.ContainsKey(item)) Current.pendingReturns.Add(item);
            else if (item) Destroy(item);
        }

        private void LateUpdate()
        {
            foreach (var item in pendingReturns)
                if (item && rentals.ContainsKey(item)) Release(item);
            pendingReturns.Clear();
            foreach (var entry in expires)
                if (Time.time >= entry.Value) expired.Add(entry.Key);
            foreach (var item in expired) Release(item);
            expired.Clear();
        }

        private void OnGUI()
        {
            if (Ready) return;
            DrawLoadingScreen(failed ? "Arena could not finish loading." : stage, progress);
            if (failed && !returningToMenu && GUI.Button(
                new Rect((Screen.width - 200) / 2f, Screen.height / 2f + 90, 200, 32), "Return to Main Menu"))
                returningToMenu = SceneManager.LoadSceneAsync("MainMenu") != null;
        }

        internal static void DrawLoadingScreen(string caption, float progress)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.depth = -1000;
            var previous = GUI.color;
            var gold = new Color(.9f, .73f, .4f);
            float width = Screen.width;
            float middle = Screen.height / 2f;
            float scale = Mathf.Clamp(Screen.height / 720f, .7f, 1.8f);
            GUI.color = new Color(.025f, .045f, .055f);
            GUI.DrawTexture(new Rect(0, 0, width, Screen.height), Texture2D.whiteTexture);
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(42 * scale) };
            GUI.color = gold;
            GUI.Label(new Rect(0, middle - 82 * scale, width, 52 * scale), "T A P A S Y A", label);
            label.fontSize = Mathf.RoundToInt(20 * scale);
            GUI.color = Color.white;
            GUI.Label(new Rect(0, middle - 25 * scale, width, 28 * scale), caption, label);
            var track = new Rect(width * .225f, middle + 22 * scale, width * .55f, 8 * scale);
            GUI.color = new Color(.15f, .2f, .22f);
            GUI.DrawTexture(track, Texture2D.whiteTexture);
            track.width *= Mathf.Clamp01(progress);
            GUI.color = gold;
            GUI.DrawTexture(track, Texture2D.whiteTexture);
            GUI.color = Color.white;
            label.fontSize = Mathf.RoundToInt(14 * scale);
            GUI.Label(new Rect(0, middle + 39 * scale, width, 24 * scale), Mathf.RoundToInt(progress * 100) + "%", label);
            GUI.color = previous;
        }

        private void OnDestroy()
        {
            if (Current != this) return;
            if (Debug.isDebugBuild)
                foreach (var entry in buckets)
                    Debug.Log($"Arena pool {entry.Key}: peak {entry.Value.Peak}, misses {entry.Value.Misses}");
            AstraSpellVfx.ReleaseArena();
            Current = null;
        }
    }
}
