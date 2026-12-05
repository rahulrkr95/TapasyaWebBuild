#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Tapasya.UI;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace Tapasya.Combat
{
    public sealed class ComboAstraRecording : MonoBehaviour
    {
        MediaEncoder encoder;
        RenderTexture target;
        Texture2D pixels;
        bool recording;
        int previousRate;
        StreamWriter report;
        public static void Begin() => new GameObject("Combo Astra verification video").AddComponent<ComboAstraRecording>().StartCoroutine("Run");
        IEnumerator Run()
        {
            Directory.CreateDirectory("Artifacts/ComboAstra");
            var combat = FindFirstObjectByType<ShastraCombatController>();
            var hud = FindFirstObjectByType<CombatAbilityHUD>();
            foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            previousRate = Time.captureFramerate; Time.captureFramerate = 30;
            target = new RenderTexture(1280,720,0); pixels = new Texture2D(1280,720,TextureFormat.RGBA32,false);
            encoder = new MediaEncoder(Path.GetFullPath("Artifacts/ComboAstra/combos-and-astras.mp4"), new VideoTrackAttributes { width=1280,height=720,frameRate=new MediaRational(30),includeAlpha=false });
            report = new StreamWriter("Artifacts/ComboAstra/verification.txt") { AutoFlush = true };
            recording = true; StartCoroutine(Capture());
            for (int stance = 0; stance < 2; stance++)
            {
                if (combat.IsUnarmed != (stance == 1)) { combat.RequestToggleWeapon(); yield return new WaitForSeconds(2); }
                report.WriteLine("Stance: " + (combat.IsUnarmed ? "Unarmed" : "Armed") + "; unlocked: " + combat.UnlockedComboCount);
                var sequences = new System.Collections.Generic.List<string> { "LLL" };
                foreach (var combo in combat.AvailableCombos) sequences.Add(combo.sequence);
                foreach (var sequence in sequences)
                {
                    combat.Interrupt();
                    combat.Devotion.Add(10000);
                    bool accepted = hud.Trigger(sequence);
                    report.WriteLine(sequence + " HUD accepted=" + accepted);
                    string last = "";
                    for (int f=0; f<360; f++)
                    {
                        if (last != combat.ActiveMoveName) { last = combat.ActiveMoveName; report.WriteLine("  " + Time.frameCount + " " + last); }
                        yield return null;
                        if (f > 30 && !hud.IsRunning && !combat.IsBusy) break;
                    }
                    yield return new WaitForSeconds(.5f);
                }
                combat.Devotion.Add(10000);
                report.WriteLine("Aerial HUD accepted=" + hud.TriggerAerial());
                yield return new WaitForSeconds(4);
            }
            for (int i=0; i<4; i++)
            {
                combat.Interrupt();
                report.WriteLine("Astra " + i + " cast=" + combat.RequestRangedCombo(i, SimpleCombatControls.RecipeCharge(i)));
                int seen = 0;
                string invocation = combat.Bow && combat.Bow.IsActive ? "Bow draw and release" : combat.ActiveMoveName;
                for (int frame = 0; frame < 100; frame++) { seen = Mathf.Max(seen, FindObjectsByType<AstraSphere>(FindObjectsSortMode.None).Length); yield return null; }
                report.WriteLine("  animation=" + invocation + "; spheres observed=" + seen);
            }
            recording = false; encoder.Dispose(); encoder = null;
            report.WriteLine("COMPLETE"); report.Dispose(); report = null;
            Time.captureFramerate = previousRate;
            SessionState.SetString("ComboAstra.Result", "Complete");
            Destroy(gameObject);
        }
        IEnumerator Capture()
        {
            while (recording)
            {
                yield return new WaitForEndOfFrame();
                if (!recording) break;
                var screen = ScreenCapture.CaptureScreenshotAsTexture(); Graphics.Blit(screen,target); Destroy(screen);
                var old = RenderTexture.active; RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0); pixels.Apply(); RenderTexture.active=old;
                encoder.AddFrame(pixels);
            }
        }
        void OnDestroy()
        {
            encoder?.Dispose(); report?.Dispose(); Time.captureFramerate = previousRate;
            if(target) { target.Release(); Destroy(target); } if(pixels) Destroy(pixels);
        }
    }
}
#endif
