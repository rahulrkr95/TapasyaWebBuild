#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    // Opt-in checks create only temporary play-mode objects and never save scenes or progress.
    [InitializeOnLoad]
    public sealed class RequestedFeaturesValidation : MonoBehaviour
    {
        const string Folder = "Artifacts/RequestedFeatures";
        readonly List<string> results = new List<string>();
        static RequestedFeaturesValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("RequestedFeatures.Run", false))
                {
                    SessionState.SetBool("RequestedFeatures.Run", false);
                    new GameObject("Transient requested feature checks").AddComponent<RequestedFeaturesValidation>();
                }
            };
        }
        public static void Begin()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first");
            Directory.CreateDirectory(Folder); SessionState.SetBool("RequestedFeatures.Run", true);
            EditorApplication.isPlaying = true;
        }
        void Check(bool pass, string message)
        { results.Add((pass ? "PASS: " : "FAIL: ") + message); File.WriteAllLines(Folder + "/validation.txt", results); }
        IEnumerator Start()
        {
            Application.runInBackground = true;
            var run = Run();
            while (true)
            {
                object next;
                try { if (!run.MoveNext()) break; next = run.Current; }
                catch (Exception e) { Check(false, e.ToString()); break; }
                yield return next;
            }
            File.WriteAllText(Folder + "/complete.txt", "Finished");
        }
        IEnumerator Run()
        {
            var playerGo = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab"));
            playerGo.transform.position = new Vector3(0, 100, 0);
            var player = playerGo.GetComponent<ShastraCombatController>();
            var controls = playerGo.GetComponent<SimpleCombatControls>();
            if (!controls) controls = playerGo.AddComponent<SimpleCombatControls>();
            yield return null;
            playerGo.GetComponent<StarterAssets.ThirdPersonController>().enabled = false;
            var input = playerGo.GetComponent<CombatInput>();
            // Run input-buffer checks synchronously so gameplay cannot consume pending invocations.
            for (int i = 0; i < SimpleCombatControls.ComboRecipes.Length; i++)
            {
                controls.ClearCombo();
                foreach (char key in SimpleCombatControls.ComboRecipes[i]) controls.RecordAttack(key);
                bool deferred = SimpleCombatControls.CanContinueRecipe(SimpleCombatControls.ComboRecipes[i]);
                Check(deferred ? controls.ReadyCombo == i && !controls.CastPending : controls.Feedback == SimpleCombatControls.ComboNames[i] && controls.CastPending,
                    "Recipe resolves without prefix/suffix theft: " + SimpleCombatControls.ComboNames[i]);
            }
            controls.ClearCombo(); controls.RecordAttack('B'); Check(controls.Sequence == "" && !controls.CastPending, "Shoot excluded from Astra buffer");
            foreach (char key in "CCB") controls.RecordAttack(key);
            Check(controls.Feedback == "Himastra" && controls.CastPending, "Shoot completes the Himastra bow recipe");
            controls.ClearCombo(); input.enabled = false; player.Interrupt();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = new Vector3(0, 99.4f, 0); floor.transform.localScale = new Vector3(30, 1, 30);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab");
            var near = Instantiate(prefab).GetComponent<EnemyAI>(); near.transform.position = new Vector3(2, 100, 0); near.target = player;
            var far = Instantiate(prefab).GetComponent<EnemyAI>(); far.transform.position = new Vector3(8, 100, 0); far.moveSpeed = 0; far.target = player;
            var blocked = Instantiate(prefab).GetComponent<EnemyAI>(); blocked.transform.position = new Vector3(-3, 100, 0); blocked.moveSpeed = 0; blocked.target = player;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = new Vector3(-1.5f, 101.5f, 0); wall.transform.localScale = new Vector3(.3f, 4, 4);
            near.Health.maximum = 500; near.Health.RestoreFullHealth(); Physics.SyncTransforms();
            HimaSnowBurst.ReleaseAt(player, player.transform.position + Vector3.up);
            yield return new WaitForSeconds(.2f);
            Capture(player.transform.position, "hima-snow.png");
            yield return new WaitForSeconds(.25f);
            Check(near.IsFrozen && near.GetComponent<Animator>().speed == 0, "Hima freezes nearby enemy and animation");
            yield return new WaitForSeconds(.3f);
            Check(!far.IsFrozen && !blocked.IsFrozen, "Himastra freezes only the inner area and respects walls");
            Check(far.IsFrostSlowed,
                "Frost slows enemies in the outer area without freezing them");
            Check(near.Health.Current == 475, "Hima deals damage once despite compound colliders");
            Vector3 frozenPosition = near.transform.position;
            yield return new WaitForSeconds(4.1f);
            Check(near.IsFrozen && Vector3.Distance(frozenPosition, near.transform.position) < .01f, "Enemy stays immobile before five seconds");
            yield return new WaitForSeconds(1);
            Check(!near.IsFrozen && near.GetComponent<Animator>().speed > 0, "Enemy thaws and animation resumes after five seconds");
            Check(!far.IsFrostSlowed && !blocked.IsFrostSlowed, "Outer frost expires and does not travel through a wall");
            near.Freeze(5); near.gameObject.SetActive(false); near.gameObject.SetActive(true);
            Check(!near.IsFrozen && near.GetComponent<Animator>().speed > 0, "Disable/reuse clears freeze and restores animation");
            var dialogue = new GameObject("Transient voice test").AddComponent<Tapasya.NPC.NpcDialogue>();
            var clip = AudioClip.Create("Test voice", 4800, 1, 48000, false);
            dialogue.spokenLines = new[] { new Tapasya.NPC.NpcDialogue.SpokenLine { text = "Test line", clip = clip } };
            Check(dialogue.VoiceFor("Test line") == clip && !dialogue.VoiceFor("Missing"), "Voice lookup matches dialogue and missing clips are optional");
            var rig = new GameObject("Transient dialogue camera");
            var vcam = rig.AddComponent<Unity.Cinemachine.CinemachineCamera>();
            var focus = rig.AddComponent<Tapasya.NPC.DialogueCameraFocus>();
            focus.Focus(near.transform, player.transform);
            var callback = typeof(Tapasya.NPC.DialogueCameraFocus).GetMethod("PostPipelineStageCallback", BindingFlags.Instance | BindingFlags.NonPublic);
            var state = Unity.Cinemachine.CameraState.Default; state.RawPosition = player.transform.position + Vector3.back * 8;
            object[] args = { vcam, Unity.Cinemachine.CinemachineCore.Stage.Finalize, state, .5f };
            callback.Invoke(focus, args); var focused = (Unity.Cinemachine.CameraState)args[2];
            Check(Vector3.Distance(state.RawPosition, focused.RawPosition) > 1, "Dialogue camera focuses on speaker");
            focus.Release(); args[2] = state; callback.Invoke(focus, args);
            Check(Vector3.Distance(state.RawPosition, ((Unity.Cinemachine.CameraState)args[2]).RawPosition) < .001f, "Dialogue camera releases original follow output");
            Destroy(rig);
            Destroy(dialogue.gameObject); Destroy(clip); Destroy(playerGo); Destroy(near.gameObject); Destroy(far.gameObject); Destroy(blocked.gameObject); Destroy(floor); Destroy(wall);
        }
        static void Capture(Vector3 center, string name)
        {
            var camera = new GameObject("Transient Hima review camera").AddComponent<Camera>(); camera.enabled = false;
            camera.backgroundColor = new Color(.04f,.07f,.12f); camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = center + new Vector3(7, 5, -8); camera.transform.LookAt(center + Vector3.up);
            var light = new GameObject("Transient preview light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 2; light.transform.rotation = Quaternion.Euler(45, -30, 0);
            var rt = new RenderTexture(1000, 700, 24); camera.targetTexture = rt; camera.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var pixels = new Texture2D(1000, 700, TextureFormat.RGB24, false); pixels.ReadPixels(new Rect(0,0,1000,700),0,0); pixels.Apply(); RenderTexture.active = old;
            File.WriteAllBytes(Folder + "/" + name, pixels.EncodeToPNG()); rt.Release(); Destroy(rt); Destroy(pixels); Destroy(camera.gameObject); Destroy(light.gameObject);
        }
    }
}
#endif
