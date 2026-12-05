using System;
using UnityEditor;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class EnemyObstacleValidation
    {
        [MenuItem("Tools/Tapasya/Validate Enemy Obstacle Steering")]
        public static void Run() => Debug.Log(Validate());

        public static string Validate()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var root = new GameObject("Obstacle steering validation") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                root.transform.position = new Vector3(10000, 10000, 10000);
                var actor = new GameObject("Actor"); actor.transform.SetParent(root.transform, false);
                var motor = actor.AddComponent<CharacterController>();
                motor.height = 2; motor.radius = .3f; motor.center = Vector3.up;
                var target = new GameObject("Target"); target.transform.SetParent(root.transform, false);
                target.transform.localPosition = Vector3.forward * 8;
                target.AddComponent<BoxCollider>();
                var wall = new GameObject("Wall"); wall.transform.SetParent(root.transform, false);
                wall.transform.localPosition = new Vector3(0, 1.5f, 3);
                var box = wall.AddComponent<BoxCollider>(); box.size = new Vector3(4, 3, 1);
                var steering = new EnemyObstacleSteering();
                Physics.SyncTransforms();
                Vector3 initial = steering.GetDirection(motor, target.transform, Vector3.forward, 1.5f, ~0);
                Check(Vector3.Dot(initial, Vector3.forward) > .99f, "Clear approach should be direct.");
                bool detoured = false;
                for (int step = 0; step < 400; step++)
                {
                    Vector3 delta = target.transform.position - actor.transform.position;
                    if (delta.magnitude < .95f) break;
                    Vector3 direction = steering.GetDirection(motor, target.transform, delta.normalized, Mathf.Min(1.5f, delta.magnitude), ~0);
                    detoured |= Mathf.Abs(direction.x) > .1f;
                    motor.Move(direction * .08f);
                    Physics.SyncTransforms();
                }
                Check(detoured, "Enemy never steered around the wall.");
                // Stop outside the solid target's collider, as the live AI does at attack range.
                Check(Vector3.Distance(actor.transform.position, target.transform.position) < .95f, "Enemy failed to reach target around a wall: " + actor.transform.localPosition);
                motor.enabled = false; actor.transform.localPosition = new Vector3(0, 0, 1.5f); motor.enabled = true;
                box.isTrigger = true; steering.Reset(); Physics.SyncTransforms();
                Check(steering.GetDirection(motor, target.transform, Vector3.forward, 1.5f, ~0) == Vector3.forward, "Trigger incorrectly blocked navigation.");
                box.isTrigger = false; box.size = new Vector3(4, .1f, 1); wall.transform.localPosition = new Vector3(0, .05f, 3);
                Physics.SyncTransforms();
                Check(steering.GetDirection(motor, target.transform, Vector3.forward, 1.5f, ~0) == Vector3.forward, "Traversable step incorrectly blocked navigation.");
                Check(steering.GetDirection(motor, target.transform, Vector3.forward, 1.5f, 0) == Vector3.forward, "Layer mask was ignored.");
                return "PASS: direct approach, wall detour and arrival, target collider, trigger filtering, traversable step, layer mask.";
            }
            finally { UnityEngine.Object.DestroyImmediate(root); Physics.SyncTransforms(); }
        }

        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
