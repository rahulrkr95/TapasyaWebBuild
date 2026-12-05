#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    // Opt-in, Play-mode-only regression review. Never saves the Arena scene.
    [InitializeOnLoad]
    public sealed class AstraEruptionValidation : MonoBehaviour
    {
        const string Folder = "Artifacts/AstraEruptions";
        static AstraEruptionValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("AstraEruptions.Run", false)) return;
                SessionState.SetBool("AstraEruptions.Run", false);
                new GameObject("Transient Astra review").AddComponent<AstraEruptionValidation>();
            };
        }
        public static void Begin()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            Directory.CreateDirectory(Folder);
            SessionState.SetBool("AstraEruptions.Background", Application.runInBackground);
            Application.runInBackground = true;
            SessionState.SetBool("AstraEruptions.Run", true);
            EditorApplication.isPlaying = true;
        }
        readonly List<string> report = new List<string>();
        ShastraCombatController player;
        Camera camera;
        float oldScale;
        int oldCaptureRate;
        Keyboard keyboard;
        Mouse mouse;
        bool oldBackground;
        void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
            report.Add("PASS: " + message);
        }
        IEnumerator Start()
        {
            oldScale = Time.timeScale; oldBackground = SessionState.GetBool("AstraEruptions.Background", false);
            oldCaptureRate = Time.captureFramerate;
            Application.runInBackground = true; Time.timeScale = 1;
            Time.captureFramerate = 60;
            var routine = Run();
            while (true)
            {
                object current;
                try { if (!routine.MoveNext()) break; current = routine.Current; }
                catch (Exception error) { Finish(error); yield break; }
                yield return current;
            }
            Finish(null);
        }
        CombatHealth Dummy(string name, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.name = name;
            go.transform.position = position + Vector3.up;
            // Keep the health root at ground height, matching real enemy prefabs.
            var root = new GameObject(name + " health"); root.transform.position = position;
            go.transform.SetParent(root.transform, true);
            var health = root.AddComponent<CombatHealth>(); health.SetMaximum(1000); health.RestoreFullHealth();
            root.AddComponent<EnemyDamageReceiver>();
            // Two colliders must still receive only one damage application per pulse.
            var second = root.AddComponent<BoxCollider>(); second.center = Vector3.up; second.size = new Vector3(.5f, 1.5f, .5f);
            return health;
        }
        void Capture(string name)
        {
            var rt = RenderTexture.GetTemporary(1280, 720, 24);
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            File.WriteAllBytes(Folder + "/" + name + ".png", texture.EncodeToPNG());
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            RenderTexture.ReleaseTemporary(rt); Destroy(texture);
        }
        IEnumerator Tap(UnityEngine.InputSystem.Key key)
        {
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
            yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            yield return null; yield return null;
        }
        IEnumerator Run()
        {
            yield return new WaitForSeconds(1);
            int frame = Time.frameCount;
            yield return null;
            Check(Time.frameCount > frame, "Player loop is advancing");
            player = FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None).First(p => p.ArenaUnlocked);
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Transient Astra test ground";
            floor.transform.position = new Vector3(0, 249.5f, 0); floor.transform.localScale = new Vector3(35, 1, 35);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = new Color(.22f, .19f, .15f); floor.GetComponent<Renderer>().material = material;
            var motor = player.GetComponent<CharacterController>(); motor.enabled = false;
            player.transform.SetPositionAndRotation(new Vector3(0, 250.02f, 0), Quaternion.identity); motor.enabled = true;
            var input = player.GetComponent<StarterAssets.StarterAssetsInputs>(); input.MoveInput(Vector2.zero); input.LookInput(Vector2.zero);
            player.Interrupt(); player.Health.RestoreFullHealth();
            camera = new GameObject("Astra review camera").AddComponent<Camera>();
            var cameraData = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.requiresDepthTexture = true; cameraData.requiresColorTexture = true;
            camera.tag = "MainCamera";
            camera.transform.SetPositionAndRotation(new Vector3(0, 251.4f, -3), Quaternion.identity);
            camera.fieldOfView = 52;
            camera.backgroundColor = new Color(.08f, .08f, .1f); camera.clearFlags = CameraClearFlags.SolidColor;
            var direct = Dummy("Direct target", new Vector3(0, 250, 6));
            var splash = Dummy("Splash target", new Vector3(1.6f, 250, 6));
            var shielded = Dummy("Shielded target", new Vector3(0, 250, 8));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Transient blast shield";
            wall.transform.position = new Vector3(0, 251, 7.1f); wall.transform.localScale = new Vector3(4, 2, .2f);
            yield return new WaitForSeconds(.2f);
            Check(player.GetComponent<CombatInput>().AcceptsTouch, "Physical/GUI Astra input is ready");
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            player.GetComponent<PlayerInput>().SwitchCurrentControlScheme("KeyboardMouse", keyboard, mouse);
            var controls = player.GetComponent<SimpleCombatControls>();
            player.Devotion.Add(player.Devotion.AstraCost(SimpleCombatControls.AgneyastraIndex));
            yield return Tap(Key.E);
            Check(controls.Sequence == "C", "Keyboard Cast enters the Agneyastra prefix");
            yield return Tap(Key.J);
            Check(controls.Sequence == "CP", "Keyboard Light extends the Agneyastra prefix");
            yield return Tap(Key.T);
            Check(player.Bow.IsAgneyastra, $"Agneyastra draws the bow through E J T (feedback: {controls.Feedback}, phase: {player.Bow.CurrentPhase})");
            float deadline = Time.time + 6;
            AstraSphere projectile = null;
            while (!projectile && Time.time < deadline)
            {
                projectile = FindObjectsByType<AstraSphere>(FindObjectsSortMode.None).FirstOrDefault(sphere => sphere.IsAgneyastraArrow);
                if (!projectile) yield return null;
            }
            Check(projectile && projectile.IsAgneyastraArrow, "Agneyastra releases a red arrow from the bow animation");
            camera.tag = "Untagged";
            camera.transform.position = new Vector3(8, 255, -6);
            camera.transform.LookAt(new Vector3(0, 251, 3));
            Capture("agneyastra-arrow");
            while (projectile && projectile.IsAgneyastraArrow && Time.time < deadline) yield return null;
            Check(projectile && !projectile.IsAgneyastraArrow, "The arrow becomes a fireball in flight");
            Check(projectile.transform.GetChild(0).localScale.x >= 2, "Agneyastra fireball enlarged");
            yield return new WaitForSeconds(.12f);
            Capture("agneyastra-fireball");
            while (AstraGroundEffect.ExplosionCount == 0 && Time.time < deadline) yield return null;
            Check(AstraGroundEffect.ExplosionCount == 1, "Agneyastra explodes exactly once on contact");
            Check(Mathf.Approximately(direct.Current, 965) && Mathf.Approximately(splash.Current, 965), "Direct and splash targets each take 35 once despite multiple colliders");
            Check(Mathf.Approximately(shielded.Current, 1000), "Wall blocks explosion damage");
            yield return new WaitForSeconds(.08f); Capture("agneyastra-explosion");
            while ((player.IsBusy || player.Bow.IsActive) && Time.time < deadline) yield return null;
            Destroy(direct.transform.gameObject); Destroy(splash.transform.gameObject); Destroy(shielded.transform.gameObject); Destroy(wall);
            yield return null;
            Vector3 closeOrigin = player.transform.position + Vector3.up * 1.2f + Vector3.right * 5;
            var closeTarget = Dummy("Close arrow target", closeOrigin - Vector3.up * 1.2f + Vector3.forward * .75f);
            Physics.SyncTransforms();
            AstraSphere.ReleaseAgneyastra(player, closeOrigin, Vector3.forward, 0);
            deadline = Time.time + 2;
            while (AstraGroundEffect.ExplosionCount < 2 && Time.time < deadline) yield return null;
            Check(AstraGroundEffect.ExplosionCount == 2 && Mathf.Approximately(closeTarget.Current, 965),
                "An arrow that hits before transforming applies one explosion");
            Destroy(closeTarget.gameObject);
            yield return new WaitForSeconds(.5f);
            var burnVictim = Dummy("Burn target", new Vector3(0, 250, 3.6f));
            float playerHealth = player.Health.Current;
            player.SetParashuAway(true, silent: true);
            foreach (char key in "CCPP")
                yield return Tap(key == 'C' ? UnityEngine.InputSystem.Key.E : UnityEngine.InputSystem.Key.J);
            Check(player.ActiveMoveName == "Invoke Bhookamp", "Bhookamp casts on the final physical J in E E J J");
            deadline = Time.time + 8;
            while (AstraGroundEffect.PoundCount < 1 && Time.time < deadline) yield return null;
            Check(AstraGroundEffect.PoundCount == 1, "First animation contact creates a ground eruption");
            Check(!FindObjectsByType<AstraGroundEffect>(FindObjectsSortMode.None).Any(e => e.IsBurning), "Early strikes create no burning ground");
            yield return new WaitForSeconds(.2f); Capture("parvata-boulders");
            string rockName = Resources.Load<AstraVisualLibrary>("AstraVisuals").boulder.name + "(Clone)";
            Transform[] Rocks(AstraGroundEffect effect) => effect.transform.Cast<Transform>().Where(child => child.name == rockName).ToArray();
            var eruption = FindObjectsByType<AstraGroundEffect>(FindObjectsSortMode.None).Single(e => e.name == "Parvata ground eruption");
            var rocks = Rocks(eruption);
            Check(rocks.Length > 0, "First pound spawns the rocks");
            var firstHeights = rocks.Select(rock => rock.position.y).ToArray();
            while (AstraGroundEffect.PoundCount < 2 && Time.time < deadline) yield return null;
            yield return new WaitForSeconds(.2f);
            var secondRocks = Rocks(eruption);
            Check(rocks.All(rock => secondRocks.Contains(rock)) && rocks.Select((rock, i) => rock.position.y > firstHeights[i]).All(raised => raised),
                "Second pound raises the original rocks and expands the eruption");
            var secondHeights = rocks.Select(rock => rock.position.y).ToArray();
            while (AstraGroundEffect.PoundCount < 3 && Time.time < deadline) yield return null;
            Check(AstraGroundEffect.PoundCount == 3 && !eruption.IsBurning, "The third fast pound creates an eruption before the fire finisher");
            while (AstraGroundEffect.PoundCount < 4 && Time.time < deadline) yield return null;
            Check(AstraGroundEffect.PoundCount == 4, "All four authored animation contacts create eruptions");
            var patch = FindObjectsByType<AstraGroundEffect>(FindObjectsSortMode.None).Single(e => e.IsBurning);
            yield return new WaitForSeconds(.2f);
            var finalRocks = Rocks(patch);
            Check(patch == eruption && rocks.All(rock => finalRocks.Contains(rock)) &&
                rocks.Select((rock, i) => rock.position.y > secondHeights[i]).All(raised => raised), "Final pound fully raises the original rocks");
            Check(patch.GetComponentsInChildren<ParticleSystem>().Length > 0, "Final strike creates the assigned ground-fire VFX");
            Check(patch.GetComponentsInChildren<Collider>().All(c => !c.enabled), "Raised rocks and fire cannot block characters");
            burnVictim.transform.position = new Vector3(patch.transform.position.x, burnVictim.transform.position.y, patch.transform.position.z);
            Physics.SyncTransforms();
            float beforeBurn = burnVictim.Current;
            yield return new WaitForSeconds(.25f); Capture("parvata-ground-fire");
            yield return new WaitForSeconds(.85f);
            Check(burnVictim.Current < beforeBurn, "Standing in ground fire takes periodic damage");
            float afterInside = burnVictim.Current; burnVictim.transform.position += Vector3.right * 10;
            yield return new WaitForSeconds(.6f);
            Check(Mathf.Approximately(afterInside, burnVictim.Current), "Leaving the fire stops burn damage");
            Check(Mathf.Approximately(player.Health.Current, playerHealth), "Caster is unaffected by own eruptions and fire");
            while (patch && patch.IsBurning && Time.time < deadline + 4) yield return null;
            Check(AstraGroundEffect.BurnTickCount == 8, "Four-second fire runs exactly eight half-second ticks");
            yield return new WaitForSeconds(2.2f);
            Check(FindObjectsByType<AstraGroundEffect>(FindObjectsSortMode.None).Length == 0, "Temporary rock, explosion and fire effects clean up");
            player.Interrupt();
            Check(player.RequestAstra(SimpleCombatControls.BhookampIndex), "Bhookamp can be cast again after recovery");
            yield return new WaitForSeconds(.2f); player.Interrupt();
            yield return new WaitForSeconds(3.5f);
            Check(AstraGroundEffect.PoundCount == 4, "Interrupting before first contact cancels all later eruptions");
            Check(!player.IsBusy, "Player returns to normal actions");
            player.Devotion.Add(player.Devotion.AstraCost(SimpleCombatControls.HimaIndex));
            Check(player.RequestRangedCombo(SimpleCombatControls.HimaIndex) && player.Bow.IsActive,
                "Himastra starts through the bow cast path");
        }
        void Finish(Exception error)
        {
            if (error != null) report.Add("FAIL: " + error);
            File.WriteAllLines(Folder + "/validation.txt", report);
            SessionState.SetString("AstraEruptions.Result", error == null ? "PASS" : error.Message);
            Time.timeScale = oldScale; Application.runInBackground = oldBackground;
            Time.captureFramerate = oldCaptureRate;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            Debug.Log("AstraEruptions: " + (error == null ? "PASS" : error.Message));
        }
    }
}
#endif
