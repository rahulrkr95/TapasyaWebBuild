#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Combat
{
    [InitializeOnLoad]
    public sealed class PashupatastraValidation : MonoBehaviour
    {
        const string Folder = "Artifacts/Pashupatastra/";
        static PashupatastraValidation()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Pashupata.Verify", false)) {
                    SessionState.SetBool("Pashupata.Verify", false);
                    new GameObject("Pashupatastra validation").AddComponent<PashupatastraValidation>();
                }
            };
        }
        public static void Begin()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            SessionState.SetBool("Pashupata.Verify", true); EditorApplication.isPlaying = true;
        }
        void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
            File.AppendAllText(Folder + "result.txt", "PASS: " + message + "\n");
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(Folder); File.WriteAllText(Folder + "result.txt", "Pashupatastra verification\n");
            var run = Verify();
            while (true) {
                object step;
                try { if (!run.MoveNext()) break; step = run.Current; }
                catch (Exception ex) { File.AppendAllText(Folder + "result.txt", "FAIL: " + ex + "\n"); EditorApplication.isPlaying = false; yield break; }
                yield return step;
            }
            File.AppendAllText(Folder + "result.txt", "VERIFICATION PASSED\n"); EditorApplication.isPlaying = false;
        }
        ShastraCombatController Player(Vector3 point)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            var go = Instantiate(prefab, point, Quaternion.identity, transform);
            var movement = go.GetComponent<StarterAssets.ThirdPersonController>();
            movement.Grounded = true; movement.enabled = false;
            var player = go.GetComponent<ShastraCombatController>();
            player.Devotion.SetMaximum(500); player.Devotion.Add(500);
            go.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return player;
        }
        CombatHealth Target(Vector3 point)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.transform.SetParent(transform);
            go.transform.position = point;
            var health = go.AddComponent<CombatHealth>(); health.maximum = 500; health.RestoreFullHealth();
            go.AddComponent<EnemyDamageReceiver>();
            var second = new GameObject("Second hurtbox", typeof(BoxCollider)); second.transform.SetParent(go.transform, false);
            return health;
        }
        IEnumerator Verify()
        {
            var origin = new Vector3(0, 1000, 0);
            var player = Player(origin);
            yield return null;
            player.SetParashuAway(false, true);
            float cost = player.Devotion.Current;
            Check(!player.RequestAstra(7) && player.Devotion.Current == cost, "Armed cast rejected without Devotion spending");
            player.SetParashuAway(true, true);
            player.Devotion.Spend(player.Devotion.Current);
            Check(!player.RequestAstra(7), "Insufficient Devotion rejected");
            player.Devotion.Add(500);
            Check(player.RequestAstra(7), "Unarmed invocation accepted");
            player.Interrupt();
            yield return new WaitForSeconds(2.6f);
            Check(!player.IsBusy && player.GetComponent<PashupatastraAbility>().CooldownRemaining == 0,
                "Interrupted invocation produces no release and starts no cooldown");
            var front = Target(origin + new Vector3(0, 1.2f, 5));
            var behind = Target(origin + new Vector3(0, 1.2f, 8));
            Physics.SyncTransforms(); player.Devotion.Add(500);
            var controls = player.GetComponent<SimpleCombatControls>();
            Check(SimpleCombatControls.FindRecipe("CCCP") == 7, "Unarmed CCCP combo registered");
            Check(SimpleCombatControls.FindRecipe("CCPP") == 4 && SimpleCombatControls.FindRecipe("PCCP") == 5,
                "Bhookamp and Narayanastra recipes preserved");
            foreach (char key in "CCCP") controls.RecordAttack(key);
            Check(controls.Feedback == "Pashupatastra", "Input recognizer selects Pashupatastra");
            cost = player.Devotion.Current; controls.Tick(false, false);
            Check(player.ActiveMoveName == "Invoke Pashupatastra", "Combo starts actual invocation animation");
            Check(Mathf.Approximately(cost - player.Devotion.Current, 80), "Invocation costs 80 Devotion once");
            float deadline = Time.realtimeSinceStartup + 8;
            while (front.Current == 500 && Time.realtimeSinceStartup < deadline) yield return null;
            Check(front.Current == 350 && behind.Current == 500, "One 150-damage strike; no piercing or repeated hurtbox damage");
            Check(player.GetComponent<PashupatastraAbility>().CooldownRemaining > 18, "Released strike starts 20-second cooldown");
            var animator = player.GetComponentInChildren<Animator>();
            Check(animator.GetCurrentAnimatorStateInfo(0).fullPathHash == Animator.StringToHash("Base Layer.Combat.Astra7"),
                "Dedicated Pashupatastra animation state active at release");
            yield return new WaitForSeconds(.15f); Capture(origin);
            while (player.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
            cost = player.Devotion.Current;
            Check(!player.RequestAstra(7) && player.Devotion.Current == cost, "Cooldown blocks recast without spending Devotion");

            var wallPlayer = Player(origin + Vector3.right * 40);
            yield return null; wallPlayer.SetParashuAway(true, true);
            var protectedTarget = Target(wallPlayer.transform.position + new Vector3(0, 1.2f, 7));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.SetParent(transform);
            wall.transform.position = wallPlayer.transform.position + new Vector3(0, 1.2f, 3);
            wall.transform.localScale = new Vector3(4, 4, .3f); Physics.SyncTransforms();
            Check(wallPlayer.RequestAstra(7), "Independent unarmed caster can invoke");
            yield return new WaitForSeconds(3);
            Check(protectedTarget.Current == 500, "Solid wall blocks focused strike");
        }
        static void Capture(Vector3 origin)
        {
            var go = new GameObject("Pashupatastra preview", typeof(Camera));
            var camera = go.GetComponent<Camera>();
            camera.transform.position = origin + new Vector3(-5, 3, -3);
            camera.transform.LookAt(origin + new Vector3(0, 1.2f, 3));
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.025f,.025f,.05f);
            camera.farClipPlane = 35;
            var rt = new RenderTexture(1280, 720, 24); var previous = RenderTexture.active;
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
            File.WriteAllBytes(Folder + "cast.png", image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = previous;
            Destroy(image); Destroy(rt); Destroy(go);
        }
    }
}
#endif
