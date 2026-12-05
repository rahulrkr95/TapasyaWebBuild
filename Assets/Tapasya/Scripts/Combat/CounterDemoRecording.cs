#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    // Editor-only staging. Gameplay damage and animation are handled by the real combat components.
    [DefaultExecutionOrder(1000)]
    public sealed class CounterDemoRecording : MonoBehaviour
    {
        private ShastraCombatController player;
        private EnemyAI enemy;
        private Camera capture;
        private RenderTexture target;
        private Texture2D pixels;
        private string folder;
        private int frame, parries;
        private float started;
        private string lastMove;
        private EnemyAI.State lastEnemyState;
        private float maxSpacing;
        private StreamWriter markers;
        private bool showedOrdinaryBlock;

        public static void Begin()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play mode required");
            var host = new GameObject("Transient Counter Demo Recorder");
            host.AddComponent<CounterDemoRecording>().Setup();
        }
        private void Setup()
        {
            player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var all = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            if (!player || all.Length == 0) throw new InvalidOperationException("Open the melee arena.");
            enemy = all[0];
            foreach (var e in all) { e.enabled = false; if (e != enemy) e.gameObject.SetActive(false); }
            foreach (var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            player.GetComponent<CombatInput>().enabled = false;
            var input = player.GetComponent<StarterAssets.StarterAssetsInputs>(); input.move = Vector2.zero; input.jump = false; input.sprint = false;
            player.Interrupt(); player.SetBlockHeld(false); player.Health.RestoreFullHealth();
            Vector3 forward = player.transform.forward;
            enemy.GetComponent<CharacterController>().enabled = false;
            enemy.transform.position = player.transform.position + forward * 1.45f;
            enemy.transform.rotation = Quaternion.LookRotation(-forward);
            enemy.ResetForSpawn(); enemy.enabled = false; enemy.target = player;
            enemy.Health.maximum = 300; enemy.Health.RestoreFullHealth(); enemy.damage = 8;
            player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
            foreach (var hud in UnityEngine.Object.FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
            var cameraObject = new GameObject("Transient Counter Demo Camera");
            cameraObject.transform.SetParent(transform);
            capture = cameraObject.AddComponent<Camera>(); capture.enabled = false;
            Vector3 center = player.transform.position + forward * .7f + Vector3.up * 1.05f;
            cameraObject.transform.position = center + player.transform.right * 4.5f - forward * 2.9f + Vector3.up * 1.4f;
            cameraObject.transform.LookAt(center);
            capture.fieldOfView = 42; capture.nearClipPlane = .1f; capture.farClipPlane = 100;
            target = new RenderTexture(960, 540, 24); target.Create(); capture.targetTexture = target;
            pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
            folder = Path.GetFullPath("Temp/CounterDemoFrames"); Directory.CreateDirectory(folder);
            markers = new StreamWriter(Path.Combine(folder, "events.csv"));
            markers.WriteLine("frame,event");
            player.onParry.AddListener(OnParry);
            player.onBlock.AddListener(OnBlock);
            enemy.Health.onHealthChanged.AddListener(OnEnemyHit);
            Time.timeScale = 1; Time.captureFramerate = 30; started = Time.time;
            Debug.Log("Counter demo recording started: " + folder);
        }
        private void OnParry()
        {
            parries++; markers.WriteLine(frame + ",PARRY_SPARK guardReady=" + player.animationBridge.IsBlockPoseReady); markers.Flush();
            player.SetBlockHeld(false);
        }
        private void OnBlock()
        {
            showedOrdinaryBlock = true;
            markers.WriteLine(frame + ",BLOCK_SPARK"); markers.Flush(); player.SetBlockHeld(false);
        }
        private void OnEnemyHit(float health)
        {
            markers.WriteLine(frame + ",HIT " + player.ActiveMoveName + " hp=" + health + " spacing=" + Vector3.Distance(player.transform.position, enemy.transform.position));
            markers.Flush();
        }
        private void Update()
        {
            if (!enemy || !player || !capture) return;
            if (Time.time - started > .8f && !enemy.enabled) enemy.enabled = true;
            if (enemy.CurrentState == EnemyAI.State.Attack && !player.IsBusy && !player.IsBlocking &&
                enemy.animationBridge.TryReadProgress(out float progress, out bool interrupted))
            {
                if (!showedOrdinaryBlock)
                { player.SetBlockHeld(true); markers.WriteLine(frame + ",BLOCK_PRESS"); markers.Flush(); return; }
                var animator = enemy.animationBridge.animator;
                var info = animator.GetCurrentAnimatorStateInfo(0);
                var clips = animator.GetCurrentAnimatorClipInfo(0);
                float duration = clips.Length > 0 ? clips[0].clip.length / Mathf.Max(.01f, info.speed * info.speedMultiplier) : 1;
                if ((enemy.hitTiming - progress) * duration <= .14f && progress <= enemy.hitTiming)
                {
                    player.SetBlockHeld(true);
                    markers.WriteLine(frame + ",BLOCK_PRESS"); markers.Flush();
                }
            }
        }
        private void LateUpdate()
        {
            if (!capture) return;
            string move = player.ActiveMoveName;
            if (move != lastMove) { markers.WriteLine(frame + "," + (string.IsNullOrEmpty(move) ? "IDLE" : move)); markers.Flush(); }
            maxSpacing = Mathf.Max(maxSpacing, Vector3.Distance(player.transform.position, enemy.transform.position));
            lastMove = move;
            if (lastEnemyState != enemy.CurrentState)
            { markers.WriteLine(frame + ",ENEMY " + enemy.CurrentState); markers.Flush(); }
            lastEnemyState = enemy.CurrentState;
            capture.Render();
            var previous = RenderTexture.active; RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); pixels.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, "frame_" + frame.ToString("D4") + ".png"), pixels.EncodeToPNG());
            frame++;
            if (frame < 360) return;
            markers.WriteLine(frame + ",END maxSpacing=" + maxSpacing); markers.Dispose(); markers = null;
            Debug.Log("Counter demo captured " + frame + " frames, " + parries + " real parries.");
            Time.captureFramerate = 0; Time.timeScale = 1;
            EditorApplication.isPlaying = false;
        }
        private void OnDestroy()
        {
            if (player) player.onParry.RemoveListener(OnParry);
            if (player) player.onBlock.RemoveListener(OnBlock);
            if (enemy) enemy.Health.onHealthChanged.RemoveListener(OnEnemyHit);
            if (markers != null) markers.Dispose();
            if (target) { target.Release(); Destroy(target); }
            if (pixels) Destroy(pixels);
            Time.captureFramerate = 0;
        }
    }
}
#endif
