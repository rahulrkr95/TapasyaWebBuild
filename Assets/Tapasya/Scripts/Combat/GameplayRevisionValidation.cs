#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using Tapasya.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
namespace Tapasya.Validation
{
    public sealed class GameplayRevisionValidation : MonoBehaviour
    {
        const string Folder = "Artifacts/GameplayRevision";
        StreamWriter report;
        public static void Begin() { if (FindFirstObjectByType<GameplayRevisionValidation>()) return; var go = new GameObject("Gameplay revision validation"); DontDestroyOnLoad(go); go.AddComponent<GameplayRevisionValidation>().StartCoroutine("Run"); }
        void Click(Button button) { using (var evt = NavigationSubmitEvent.GetPooled()) { evt.target = button; button.SendEvent(evt); } }
        void Check(bool value, string message) { report.WriteLine((value ? "PASS: " : "FAIL: ") + message); if (!value) throw new Exception(message); }
        IEnumerator Run()
        {
            Directory.CreateDirectory(Folder); report = new StreamWriter(Folder + "/validation.txt") { AutoFlush = true };
            var menu = FindFirstObjectByType<MainMenuController>();
            Check(menu != null, "Start from home screen");
            menu.StartEndless();
            yield return null;
            Check(menu.GetComponent<UIDocument>().rootVisualElement.Q("loadingScreen") != null, "Home to Arena displays loading screen");
            ScreenCapture.CaptureScreenshot(Folder + "/loading.png");
            float deadline = Time.realtimeSinceStartup + 60;
            while (SceneManager.GetActiveScene().name != "ForestArena" && Time.realtimeSinceStartup < deadline) yield return null;
            Check(SceneManager.GetActiveScene().name == "ForestArena", "Arena loaded");
            var waves = FindFirstObjectByType<EnemyWaveController>();
            while (waves && !waves.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
            Check(waves && waves.IsReady, "Arena enemies and effects finished warming before gameplay");
            foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
            var player = FindFirstObjectByType<ShastraCombatController>();
            Check(player && player.ArenaUnlocked && player.AstrasAvailable && player.AxeCombatAvailable, "Arena abilities unlocked");
            var motor = player.GetComponent<StarterAssets.ThirdPersonController>();
            deadline = Time.realtimeSinceStartup + 10;
            while (!motor.Grounded && Time.realtimeSinceStartup < deadline) yield return null;
            Check(player.RequestJump(), "Ground jump accepted");
            yield return new WaitForSeconds(.2f);
            float height = player.transform.position.y;
            Check(player.RequestJump(), "Second airborne jump accepted");
            Check(!player.RequestJump(), "Third jump rejected");
            yield return new WaitForSeconds(.2f);
            Check(player.transform.position.y > height + .15f, "Second jump increases height");
            yield return new WaitForSeconds(2);
            var hud = FindFirstObjectByType<ShastraMobileHUD>();
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            Check(root.Q("jumpButton").resolvedStyle.display != DisplayStyle.None, "GUI jump visible in armed stance");
            var buttons = root.Query<Button>().ToList();
            Check(!buttons.Any(x => x.text.StartsWith("ASTRA") || x.text.StartsWith("CAST")), "Astra HUD controls are absent; invocation requires sequences");
            var combo = player.GetComponent<AstraComboInput>();
            combo.Press('L'); combo.Cast();
            Check(!player.IsBusy, "Incomplete Astra sequence rejected");
            for (int index = 0; index < 4; index++)
            {
                foreach (char key in AstraComboInput.Sequences[index]) combo.Press(key);
                Check(combo.Sequence == AstraComboInput.Sequences[index], "Entered sequence " + AstraComboInput.Sequences[index]);
                combo.Cast();
                Check(player.IsBusy, "Sequence cast started Astra " + index);
                int seen = 0; deadline = Time.realtimeSinceStartup + 6;
                while (Time.realtimeSinceStartup < deadline)
                {
                    seen = Mathf.Max(seen, index == 3 ? player.Bow.ProjectilePool.ActiveCount : FindObjectsByType<AstraSphere>(FindObjectsSortMode.None).Length);
                    if (seen > 0 && !player.IsBusy) break;
                    yield return null;
                }
                Check(seen > 0, index == 3 ? "Rapid volley spawned pooled arrows" : "Imported spell VFX projectile released " + index);
                ScreenCapture.CaptureScreenshot(Folder + "/astra" + index + ".png");
                while (player.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
                yield return new WaitForSeconds(.4f);
            }
            yield return SceneManager.LoadSceneAsync("Chapter1JamadagnisAshram");
            yield return new WaitForSeconds(1);
            player = FindFirstObjectByType<ShastraCombatController>();
            Check(player && !player.AstrasAvailable && !player.AxeCombatAvailable, "Chapter 1 capability restrictions");
            Check(!player.RequestAstra(0) && !player.RequestRangedCombo(3) && !player.RequestToggleWeapon() && !player.RequestLight() && !player.RequestHeavy(), "Chapter 1 rejects Astras, axe switching and melee");
            Check(player.Bow && player.Bow.RequestShoot(), "Chapter 1 bow shot accepted");
            root = FindFirstObjectByType<ShastraMobileHUD>().GetComponent<UIDocument>().rootVisualElement;
            Check(root.Q("lightButton").resolvedStyle.display == DisplayStyle.None && root.Q("weaponButton").resolvedStyle.display == DisplayStyle.None, "Chapter 1 hides melee and axe GUI");
            Check(root.Q("jumpButton").resolvedStyle.display != DisplayStyle.None, "Chapter 1 GUI jump visible");
            ScreenCapture.CaptureScreenshot(Folder + "/chapter1.png");
            report.WriteLine("COMPLETE"); report.Dispose(); report = null;
            UnityEditor.SessionState.SetString("GameplayRevision.Validation", "PASS");
            yield return new WaitForSeconds(.3f);
            UnityEditor.EditorApplication.isPlaying = false;
        }
        void OnDestroy() { report?.Dispose(); }
    }
}
#endif
