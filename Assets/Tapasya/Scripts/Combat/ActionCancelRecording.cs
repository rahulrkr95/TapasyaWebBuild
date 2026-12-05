#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class ActionCancelRecordingMenu
    {
        static ActionCancelRecordingMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CancelDemo", false)) return;
                SessionState.SetBool("CancelDemo", false);
                new GameObject("Transient Action Cancel Recording").AddComponent<ActionCancelRecording>();
            };
        }
        [MenuItem("Tools/Tapasya/Record Action Cancellation")]
        public static void Record()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            SessionState.SetBool("CancelDemo", true);
            EditorApplication.isPlaying = true;
        }
    }

    [DefaultExecutionOrder(1100)]
    public sealed class ActionCancelRecording : MonoBehaviour
    {
        ShastraCombatController player;
        Camera capture;
        RenderTexture target;
        Texture2D pixels;
        StreamWriter events;
        string folder;
        int frame;
        int previousRate;
        void Start()
        {
            player = FindFirstObjectByType<ShastraCombatController>();
            if (!player) { Debug.LogError("Cancellation demo requires the arena player."); EditorApplication.isPlaying = false; return; }
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
            player.GetComponent<CombatInput>().enabled = false;
            var input = player.GetComponent<StarterAssets.StarterAssetsInputs>();
            input.move = Vector2.zero; input.jump = false; input.sprint = false;
            player.Interrupt(); player.SetBlockHeld(false);
            foreach (var hud in FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
            capture = new GameObject("Transient Capture Camera").AddComponent<Camera>();
            capture.transform.SetParent(transform);
            var center = player.transform.position + Vector3.up;
            capture.transform.position = center + player.transform.right * 4 - player.transform.forward * 5 + Vector3.up * 1.5f;
            capture.transform.LookAt(center); capture.fieldOfView = 42; capture.enabled = false;
            target = new RenderTexture(960, 540, 24); target.Create(); capture.targetTexture = target;
            pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
            folder = Path.GetFullPath("Temp/ActionCancelFrames_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(folder);
            File.WriteAllText("Temp/ActionCancelLatest.txt", folder);
            events = new StreamWriter(Path.Combine(folder, "events.csv")); events.WriteLine("frame,input,accepted,previousMove,previousProgress,newMove");
            previousRate = Time.captureFramerate; Time.captureFramerate = 30;
            Application.runInBackground = true;
        }
        void Update()
        {
            if (!player || events == null) return;
            string action = null;
            switch (frame)
            {
                case 30: action = "HEAVY"; break;
                case 38: action = "DODGE"; break;
                case 46: action = "LIGHT"; break;
                case 54: action = "BLOCK"; break;
                case 90: action = "RELEASE"; break;
                case 120: action = "DODGE"; break;
                case 128: action = "HEAVY"; break;
                case 136: action = "LIGHT"; break;
                case 144: action = "BLOCK"; break;
                case 180: action = "RELEASE"; break;
            }
            if (action == null) return;
            string before = player.ActiveMoveName; float progress = player.ActionProgress;
            bool accepted = true;
            if (action == "HEAVY") accepted = player.RequestHeavy();
            else if (action == "LIGHT") accepted = player.RequestLight();
            else if (action == "DODGE") accepted = player.RequestDodge();
            else { player.SetBlockHeld(action == "BLOCK"); accepted = action != "BLOCK" || player.IsBlocking; }
            events.WriteLine($"{frame},{action},{accepted},{before},{progress},{player.ActiveMoveName}"); events.Flush();
        }
        void LateUpdate()
        {
            if (!capture || events == null) return;
            capture.Render(); var old = RenderTexture.active; RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); pixels.Apply(); RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(folder, $"frame_{frame:D4}.png"), pixels.EncodeToPNG());
            if (++frame >= 210) { events.Dispose(); events = null; EditorApplication.isPlaying = false; }
        }
        void OnDestroy()
        {
            events?.Dispose(); Time.captureFramerate = previousRate;
            if (target) { target.Release(); Destroy(target); }
            if (pixels) Destroy(pixels);
        }
    }
}

#endif
