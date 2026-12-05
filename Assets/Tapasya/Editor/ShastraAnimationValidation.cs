using System;
using System.Collections.Generic;
using System.Reflection;
using StarterAssets;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ShastraAnimationValidation
    {
        public static int LastCheckCount { get; private set; }
        static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); LastCheckCount++; }
        static void Set(object o, string name, object value) => o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, value);
        static void Tick(ShastraCombatController combat) => combat.GetType().GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(combat, null);
        static void Settle(Animator animator) { for (int i = 0; i < 12; i++) animator.Update(.02f); }
        [MenuItem("Tools/Tapasya/Validate Imported Animations in Play Mode")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            LastCheckCount = 0;
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var animator = player.animationBridge.animator; var movement = player.GetComponent<ThirdPersonController>();
            var origin = player.transform.position; var rotation = player.transform.rotation;
            var target = GameObject.CreatePrimitive(PrimitiveType.Sphere); target.transform.localScale = Vector3.one * .15f;
            var health = target.AddComponent<CombatHealth>(); target.AddComponent<EnemyDamageReceiver>();
            try
            {
                player.Interrupt(); player.SetBlockHeld(false); Set(player, "readyAt", 0f); movement.Grounded = true;
                Check(animator.isHuman && animator.avatar.isValid && !animator.applyRootMotion, "Humanoid retarget/root settings invalid");
                Check(AssetDatabase.GetAssetPath(player.GetComponent<HandWeaponMount>().weaponPrefab) == ShastraAnimationSetup.WeaponPath, "Real battle axe missing");
                Check(player.hitbox.volumeRoot != null, "Blade volume not attached");
                Check(player.RequestLight(), "Light attack did not start");
                var queued = new HashSet<int>(); var visited = new HashSet<int>();
                for (int frame = 0; frame < 900 && player.IsBusy; frame++)
                {
                    animator.Update(1f / 60); var state = animator.GetCurrentAnimatorStateInfo(0);
                    visited.Add(state.fullPathHash);
                    target.transform.position = player.hitbox.WorldCenter; Physics.SyncTransforms(); Tick(player);
                    if (player.IsBusy && state.normalizedTime >= .6f && state.normalizedTime < .8f && queued.Add(state.fullPathHash)) player.RequestLight();
                    if (state.normalizedTime < player.lightCombo[0].hitStart && visited.Count == 1) Check(health.Current == 100, "Damage before active strike window");
                }
                Check(!player.IsBusy && visited.Count == 3, "Three-clip combo did not finish");
                Check(Mathf.Approximately(health.Current, 50), "Combo damage did not match one hit per clip");
                Settle(animator); Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle Walk Run Blend"), "Combo did not return to locomotion");
                Set(player, "readyAt", 0f); health.RestoreFullHealth(); Check(player.RequestHeavy(), "Heavy failed to start");
                for (int i = 0; i < 400 && player.IsBusy; i++) { animator.Update(1f / 60); target.transform.position = player.hitbox.WorldCenter; Physics.SyncTransforms(); Tick(player); }
                Check(!player.IsBusy && health.Current == 65, "Heavy clip damage/completion failed");
                Settle(animator); Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle Walk Run Blend"), "Heavy did not return to locomotion");
                var input = player.GetComponent<StarterAssetsInputs>();
                var savedMove = input.move;
                var dodgeOrigin = player.transform.position;
                var dodgeFacing = player.transform.rotation;
                var camera = Camera.main;
                var cameraSpace = Quaternion.Euler(0, camera ? camera.transform.eulerAngles.y : player.transform.eulerAngles.y, 0);
                var dodgeTests = new[]
                {
                    (Vector3.forward, player.dodge.animationClip),
                    (Vector3.back, player.dodge.dodgeBackwardClip),
                    (Vector3.left, player.dodge.dodgeLeftClip),
                    (Vector3.right, player.dodge.dodgeRightClip)
                };
                try
                {
                    foreach (var (localDirection, clip) in dodgeTests)
                    {
                        player.transform.SetPositionAndRotation(dodgeOrigin, dodgeFacing);
                        Physics.SyncTransforms();
                        var worldDirection = dodgeFacing * localDirection;
                        var cameraDirection = Quaternion.Inverse(cameraSpace) * worldDirection;
                        input.MoveInput(new Vector2(cameraDirection.x, cameraDirection.z));
                        Set(player, "readyAt", 0f);
                        Check(player.RequestDodge(), $"Dodge {localDirection} failed to start");
                        animator.Update(1f / 60);
                        Check(clip && Array.Exists(animator.GetCurrentAnimatorClipInfo(0), info => info.clip == clip),
                            $"Dodge {localDirection} played the wrong clip");
                        for (int i = 0; i < 400 && player.IsBusy; i++) { animator.Update(1f / 60); Tick(player); }
                        Check(!player.IsBusy && Vector3.Dot(player.transform.position - dodgeOrigin, worldDirection) > .5f,
                            $"Dodge {localDirection} did not move in the clip's direction");
                    }
                }
                finally
                {
                    input.MoveInput(savedMove);
                    player.transform.SetPositionAndRotation(dodgeOrigin, dodgeFacing);
                }
                Settle(animator); Set(player, "readyAt", 0f); player.SetBlockHeld(true); Settle(animator);
                Check(player.IsBlocking && animator.GetCurrentAnimatorStateInfo(0).IsName("Block"), "Guard clip did not enter");
                player.SetBlockHeld(false); Settle(animator);
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle Walk Run Blend"), "Guard did not release to locomotion");
                Set(player, "readyAt", 0f); Check(player.RequestLight(), "Attack restart failed"); animator.Update(.2f); player.Interrupt(); Settle(animator);
                Check(!player.IsBusy && animator.GetCurrentAnimatorStateInfo(0).IsName("Idle Walk Run Blend"), "Interrupt did not close attack and restore locomotion");
                Check(movement.enabled && player.GetComponent<UnityEngine.InputSystem.PlayerInput>().inputIsActive, "Starter movement/input disabled");
                Debug.Log("Imported combat animation validation passed: " + LastCheckCount + " checks.");
            }
            finally { player.Interrupt(); player.SetBlockHeld(false); player.transform.SetPositionAndRotation(origin, rotation); player.Health.RestoreFullHealth(); UnityEngine.Object.DestroyImmediate(target); }
        }
    }
}
