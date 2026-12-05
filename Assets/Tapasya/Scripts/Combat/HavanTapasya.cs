using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Tapasya.Combat
{
    public sealed class HavanTapasya : MonoBehaviour
    {
        public static void EnsureBoundary(Transform shrine)
        {
            var boundary = shrine.Find("Invisible havan boundary");
            if (!boundary)
            {
                boundary = new GameObject("Invisible havan boundary").transform;
                boundary.SetParent(shrine, false);
            }
            var collider = boundary.GetComponent<BoxCollider>();
            if (!collider) collider = boundary.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger = false;
            collider.center = new Vector3(0, 1.75f, 0);
            collider.size = new Vector3(3.4f, 4.5f, 3.4f);
        }
        private ShastraCombatController owner;
        private void Awake()
        {
            owner = GetComponent<ShastraCombatController>();
            if (!owner) EnsureBoundary(transform);
        }
        public float radius = 3.5f, duration = 12;
        private static readonly List<HavanTapasya> Shrines = new List<HavanTapasya>();
        private ShastraCombatController player;
        private Func<bool> storyAvailable;
        private Action storyStarted, storyCompleted;
        private PlayableGraph graph;
        private AnimationClipPlayable pose;
        private AnimationClip startClip;
        private float progress;

        private string message;
        private void OnEnable()
        {
            if (!owner) Shrines.Add(this);
        }

        private void OnDisable()
        {
            Shrines.Remove(this);
            Cancel();
        }

        public void ConfigureStory(Func<bool> available, Action started, Action completed)
        {
            storyAvailable = available;
            storyStarted = started;
            storyCompleted = completed;
            radius = 7f;
        }

        private bool IsAvailable => storyAvailable != null ? storyAvailable() : gameObject.scene.name != "Chapter1JamadagnisAshram";

        public static HavanTapasya Nearby(ShastraCombatController actor)
        {
            HavanTapasya nearest = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var shrine in Shrines)
            {
                if (!shrine || shrine.gameObject.scene != actor.gameObject.scene || !shrine.IsAvailable) continue;
                float distance = (actor.transform.position - shrine.transform.position).sqrMagnitude;
                if (distance > shrine.radius * shrine.radius || distance >= bestDistance) continue;
                nearest = shrine;
                bestDistance = distance;
            }
            return nearest;
        }

        internal bool TryBegin(ShastraCombatController actor)
        {
            if (player || actor.ActiveTapasya || !actor.CanBeginRanged || actor.IsAirborne ||
                (owner ? actor != owner : !IsSafe(actor))) return false;
            var animator = actor.animationBridge ? actor.animationBridge.animator : null;
            if (!animator || !animator.isHuman || !animator.isActiveAndEnabled) return false;
            if (!startClip)
                startClip = Array.Find(Resources.LoadAll<AnimationClip>("Tapasya/Tapasya_start"),
                    clip => clip.humanMotion && !clip.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (!startClip)
            {
                Debug.LogError("The humanoid Tapasya start animation could not be loaded.", this);
                return false;
            }

            player = actor;
            actor.ActiveTapasya = this;
            progress = 0f;
            message = null;
            graph = PlayableGraph.Create("Tapasya start");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            pose = AnimationClipPlayable.Create(graph, startClip);
            pose.SetSpeed(0);
            var output = AnimationPlayableOutput.Create(graph, "Tapasya pose", animator);
            output.SetSourcePlayable(pose);
            graph.Play();
            graph.Evaluate(0f);
            storyStarted?.Invoke();
            return true;
        }

        private void Update()
        {
            if (!player)
            {
                if (graph.IsValid()) Cancel();
                return;
            }
            if (!player.isActiveAndEnabled || player.Health.IsDead || (!owner && (!IsAvailable ||
                (player.transform.position - transform.position).sqrMagnitude > radius * radius || !IsSafe(player))))
            {
                Cancel();
                return;
            }
            if (Time.deltaTime <= 0) return;

            progress = owner ? Mathf.Min(progress + Time.deltaTime, startClip.length) : progress + Time.deltaTime;
            pose.SetTime(Math.Min(progress, Math.Max(0, startClip.length - .001f)));
            graph.Evaluate(0f);
            if (owner || progress < duration) return;

            var actor = player;
            Cancel();
            if (storyCompleted != null) storyCompleted();
            else
            {
                int before = actor.UnlockedComboCount;
                actor.UnlockNextCombo();
                message = actor.UnlockedComboCount > before ? "Tapasya complete: a new combo is unlocked." : "All combos mastered.";
            }
        }

        private bool IsSafe(ShastraCombatController actor)
        {
            var input = actor.GetComponent<StarterAssets.StarterAssetsInputs>();
            if (input && input.move.sqrMagnitude > .01f) return false;
            if (storyAvailable != null) return true;
            foreach (var enemy in EnemyAI.ActiveEnemies)
                if (enemy && enemy.Health && !enemy.Health.IsDead &&
                    (enemy.transform.position - actor.transform.position).sqrMagnitude < 64f) return false;
            return true;
        }

        internal void Cancel()
        {
            if (graph.IsValid()) graph.Destroy();
            if (player && player.ActiveTapasya == this) player.ActiveTapasya = null;
            player = null;
            progress = 0f;
        }

        private void OnGUI()
        {
            if (!player)
            {
                if (message == null) return;
                var nearbyPlayer = FindFirstObjectByType<ShastraCombatController>();
                if (!nearbyPlayer || !nearbyPlayer.Health || nearbyPlayer.Health.IsDead || Nearby(nearbyPlayer) != this) return;
            }
            string prompt = owner ? "Tapasya\nHold Cast to leave"
                : message ?? $"Tapasya  {Mathf.FloorToInt(progress / duration * 100)}%\nHold Cast to cancel";
            GUI.Box(new Rect(Screen.width / 2f - 200, Screen.height - 150, 400, 54), prompt);
        }
    }
}
