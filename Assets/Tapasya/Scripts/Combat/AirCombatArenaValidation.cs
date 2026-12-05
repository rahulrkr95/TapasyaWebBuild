#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    // Opt-in verification in the real arena. All setup changes are Play-mode only.
    [InitializeOnLoad, DefaultExecutionOrder(2000)]
    public sealed class AirCombatArenaValidation : MonoBehaviour
    {
        static string Folder => SessionState.GetBool("AirCombatArena.Fists", false) ? "Artifacts/AirCombatArena/Unarmed" : "Artifacts/AirCombatArena";
        const string ScenePath = "Assets/Tapasya/Scenes/ForestArena.unity";
        static AirCombatArenaValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("AirCombatArena.Run", false))
                {
                    SessionState.SetBool("AirCombatArena.Run", false);
                    new GameObject("Transient air combat verification").AddComponent<AirCombatArenaValidation>();
                }
            };
        }
        public static void Begin(bool unarmedAir = false)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before starting this review.");
            SessionState.SetBool("AirCombatArena.Fists", unarmedAir);
            Directory.CreateDirectory(Folder);
            var arena = SceneManager.GetSceneByPath(ScenePath);
            if (!arena.isLoaded) arena = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(arena);
            SessionState.SetBool("AirCombatArena.Run", true);
            EditorApplication.isPlaying = true;
        }
        readonly List<string> results = new List<string>();
        ShastraCombatController player;
        EnemyAI enemy;
        Camera reviewCamera;
        bool finished;
        bool previousRunInBackground;
        int startFrame;
        float launchY;
        void Check(bool condition, string text)
        {
            if (!condition) throw new InvalidOperationException(text);
            results.Add("PASS: " + text);
        }
        IEnumerator Start()
        {
            var run = Run();
            while (true)
            {
                object current;
                try { if (!run.MoveNext()) break; current = run.Current; }
                catch (Exception error) { Finish(error); yield break; }
                yield return current;
            }
            Finish(null);
        }
        IEnumerator Run()
        {
            Time.timeScale = 1; previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true; Time.captureFramerate = 30;
            startFrame = Time.frameCount;
            var arena = SceneManager.GetSceneByPath(ScenePath);
            foreach (var scene in Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt))
                if (scene != arena) foreach (var root in scene.GetRootGameObjects()) root.SetActive(false);
            player = FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None).First(p => p.gameObject.scene == arena);
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            foreach (var existing in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) existing.gameObject.SetActive(false);
            player.GetComponent<CombatInput>().enabled = false;
            player.GetComponent<StarterAssets.StarterAssetsInputs>().MoveInput(Vector2.zero);
            player.GetComponent<StarterAssets.StarterAssetsInputs>().LookInput(Vector2.zero);
            player.Devotion.SetMaximum(1000); player.Devotion.Add(1000);
            typeof(ShastraCombatController).GetMethod("SetWeaponMode", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, new object[] { false });
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab");
            enemy = Instantiate(prefab).GetComponent<EnemyAI>();
            enemy.Health.maximum = 1000; enemy.Health.RestoreFullHealth();
            enemy.moveSpeed = 0; enemy.attack = enemy.heavyAttack = null;
            var motor = enemy.GetComponent<CharacterController>(); motor.enabled = false;
            enemy.transform.position = player.transform.position + player.transform.forward * 1.15f;
            enemy.transform.rotation = Quaternion.LookRotation(-player.transform.forward);
            motor.enabled = true;
            player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
            reviewCamera = new GameObject("Transient air review camera").AddComponent<Camera>();
            reviewCamera.fieldOfView = 48;
            yield return new WaitForSeconds(.6f);
            Check(Time.frameCount > startFrame, "Arena frames advance");
            launchY = enemy.transform.position.y;
            var input = player.GetComponent<StarterAssets.StarterAssetsInputs>();
            input.MoveInput(new Vector2(0, -1));
            Check(player.RequestChargedParashu(), "Held attack launcher accepted through gameplay input");
            input.MoveInput(Vector2.zero);
            float deadline = Time.time + 3;
            while (!enemy.IsAirborne && Time.time < deadline) yield return null;
            Check(enemy.IsAirborne && enemy.Health.Current < 1000, "Real weapon contact deals damage and launches living enemy");
            Check(player.GetComponent<CombatTargeting>().Target == enemy.Health, "Launcher retains follow-up target");
            yield return null;
            Capture("01-launch");
            if (SessionState.GetBool("AirCombatArena.Fists", false))
            {
                while (enemy.IsAirborne && player.IsBusy && player.ActionProgress < .45f) yield return null;
                Check(player.RequestToggleWeapon() && player.IsUnarmed, "Confirmed-hit weapon switch enters fists before jump follow");
                Check(player.IsAirborne || player.RequestJump(), "Player follows the confirmed launcher into the air");
            }
            else
            {
                deadline = Time.time + 3;
                while (player.IsBusy && !player.IsAirborne && Time.time < deadline) yield return null;
                Check(player.IsBusy && player.ActionProgress < 1, "Rising Cleave lifts the player during the attack clip");
                Check(player.IsAirborne, "Rising Cleave starts the jump without jump input");
            }
            yield return new WaitForSeconds(.18f);
            float beforeAirHits = enemy.Health.Current;
            int accepted = 0;
            deadline = Time.time + 2.5f;
            float nextInput = 0;
            while (Time.time < deadline && enemy.IsAirborne)
            {
                if (Time.time >= nextInput)
                {
                    if (player.RequestLight()) accepted++;
                    nextInput = Time.time + .13f;
                }
                if (enemy.Health.Current < beforeAirHits - 12) break;
                yield return null;
            }
            results.Add("OBSERVED: accepted inputs=" + accepted + "; air damage=" + (beforeAirHits-enemy.Health.Current) + "; heights=" + player.transform.position.y + "/" + enemy.transform.position.y);
            Check(enemy.transform.position.y > launchY + .3f, "Enemy lifted clear of arena floor");
            Check(enemy.Health.Current < beforeAirHits - 12, "Multiple actual aerial weapon hits connect");
            Capture("02-air-combo");
            input.MoveInput(Vector2.zero);
            deadline = Time.time + 9;
            while ((enemy.IsAirborne || player.IsAirborne) && Time.time < deadline) yield return null;
            Check(!enemy.IsAirborne && !player.IsAirborne, "Both characters fall and land when attacks stop");
            Capture("03-landing");
            yield return new WaitForSeconds(3);
            Check(enemy.CurrentState != EnemyAI.State.KnockedDown && enemy.CurrentState != EnemyAI.State.GettingUp, "Enemy recovers after landing");
        }
        void Capture(string name)
        {
            Vector3 focus = (player.transform.position + enemy.transform.position) * .5f + Vector3.up;
            reviewCamera.transform.position = focus - player.transform.forward * 5 + player.transform.right * 4 + Vector3.up * 2;
            reviewCamera.transform.LookAt(focus);
            var rt = RenderTexture.GetTemporary(960, 540, 24);
            var old = RenderTexture.active;
            reviewCamera.targetTexture = rt; reviewCamera.Render(); RenderTexture.active = rt;
            var pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); pixels.Apply();
            File.WriteAllBytes(Folder + "/" + name + ".png", pixels.EncodeToPNG());
            reviewCamera.targetTexture = null; RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt); Destroy(pixels);
        }
        void Finish(Exception error)
        {
            if (finished) return; finished = true;
            Directory.CreateDirectory(Folder);
            results.Add(error == null ? "PASS: arena launcher/air-combo loop" : "FAIL: " + error);
            File.WriteAllLines(Folder + "/verification.txt", results);
            Time.captureFramerate = 0; Application.runInBackground = previousRunInBackground;
            if (error != null) Debug.LogException(error);
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
