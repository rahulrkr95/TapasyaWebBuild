#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Combat
{
    [InitializeOnLoad]
    public sealed class DevotionValidation : MonoBehaviour
    {
        const string Folder = "Artifacts/Devotion";
        static DevotionValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Devotion.Validate", false)) return;
                SessionState.SetBool("Devotion.Validate", false);
                new GameObject("Devotion verification").AddComponent<DevotionValidation>();
            };
        }
        public static void Begin()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            Directory.CreateDirectory(Folder);
            SessionState.SetBool("Devotion.Validate", true);
            EditorApplication.isPlaying = true;
        }
        public static void BeginBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch verification creates an unsaved test scene; run with -batchmode.");
            Directory.CreateDirectory(Folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool("Devotion.Validate", true);
            EditorApplication.isPlaying = true;
        }
        readonly List<string> results = new List<string>();
        void Check(bool condition, string message)
        {
            results.Add((condition ? "PASS: " : "FAIL: ") + message);
            if (!condition) throw new InvalidOperationException(message);
        }
        IEnumerator Start()
        {
            var run = Run();
            while (true)
            {
                object next;
                try { if (!run.MoveNext()) break; next = run.Current; }
                catch (Exception error) { results.Add("FAIL: " + error); break; }
                yield return next;
            }
            File.WriteAllLines(Folder + "/validation.txt", results);
            Debug.Log(string.Join("\n", results));
            if (Application.isBatchMode) EditorApplication.Exit(results.Exists(x => x.StartsWith("FAIL:")) ? 1 : 0);
            else EditorApplication.isPlaying = false;
        }
        IEnumerator Run()
        {
            Application.runInBackground = true; EditorApplication.isPaused = false;
            Time.timeScale = 1;
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                foreach (var root in UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects()) if (root != gameObject) root.SetActive(false);
            var testScene = UnityEngine.SceneManagement.SceneManager.CreateScene("Devotion verification");
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(testScene);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0, -.5f, 10); floor.transform.localScale = new Vector3(100, 1, 100);
            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)); camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 2, -6); camera.transform.rotation = Quaternion.identity;
            var player = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab")).GetComponent<ShastraCombatController>();
            player.transform.position = Vector3.zero;
            yield return new WaitForSeconds(1);
            var devotion = player.Devotion;
            devotion.SetMaximum(1000); devotion.Spend(devotion.Current);
            Check(!devotion.Spend(1) && devotion.Current == 0, "Insufficient Devotion cannot spend or go negative");
            Check(player.RequestLight(), "Parashu attack works with zero Devotion");
            player.Interrupt();
            Check(!player.RequestRangedCombo(0) && !player.Bow.RequestVolleyCombo() && !player.Bow.RequestNagapasha(), "Zero Devotion gates paid combos");
            Check(player.RequestBasicSpell() && devotion.Current == 0, "Basic spell works with zero Devotion");
            player.Interrupt();
            Check(player.Bow.BeginCharge(), "Bow charge starts with zero Devotion");
            player.Bow.ReleaseCharge(1);
            Check(devotion.Current == 0, "Charged arrow release is free");
            player.Bow.Cancel();
            Check(player.Bow.RequestShoot() && devotion.Current == 0, "Quick shot works with zero Devotion");
            player.Bow.Cancel();
            Check(devotion.AstraCost(SimpleCombatControls.BhookampIndex) == 0, "Bhookamp is free");
            devotion.Add(100); float before = devotion.Current;
            Check(player.RequestRangedCombo(0) && Mathf.Approximately(devotion.Current, before - devotion.AstraCost(0)), "Accepted Agneyastra draw charges exactly once");
            float paid = devotion.Current;
            Check(!player.RequestRangedCombo(0) && devotion.Current == paid, "Rejected busy draw does not charge");
            player.Interrupt();
            player.SetParashuAway(true);
            yield return new WaitForSeconds(.2f);
            devotion.Spend(devotion.Current);
            Check(player.RequestLight(), "Unarmed chain works with zero Devotion");
            player.Interrupt(); player.SetParashuAway(false);
            devotion.BreakChain();
            var hit = new DamageInfo(player.gameObject, Vector3.zero, 1, styleId: "Test strike");
            devotion.ConfirmHit(hit, false, false, Vector3.zero); int first = devotion.ChainScore;
            devotion.ConfirmHit(hit, false, false, Vector3.zero); int repeated = devotion.ChainScore - first;
            Check(repeated < first && devotion.Hits == 2, "Repeated attacks earn less style; actual hits build combo");
            int previous = devotion.ChainScore;
            devotion.ConfirmHit(new DamageInfo(player.gameObject, Vector3.zero, 1, aerialAttack: true, styleId: "Air finisher"), false, true, Vector3.zero);
            Check(devotion.ChainScore - previous > repeated, "Aerial variety earns a style bonus");
            float flow = devotion.Flow; player.onHit.Invoke();
            Check(devotion.Hits == 0 && devotion.Flow <= flow * .5f, "Taking a hit breaks combo and reduces Flow");
            var enemy = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab")).GetComponent<EnemyAI>();
            enemy.transform.position = new Vector3(0, 0, 1.4f); enemy.Health.SetMaximum(1000); enemy.Health.RestoreFullHealth();
            yield return null;
            AstraGroundEffect.Pound(player, Resources.Load<AstraVisualLibrary>("AstraVisuals"), 0, false);
            Check(enemy.IsAirborne, "Parvatastra eruption launches a surviving enemy");
            float height = enemy.transform.position.y;
            yield return new WaitForSeconds(.2f);
            Check(enemy.transform.position.y > height, "Launched enemy rises under the collision-aware air motor");
            var enemyMotor = enemy.GetComponent<CharacterController>(); enemyMotor.enabled = false;
            enemy.transform.position = new Vector3(0, enemy.transform.position.y, 5); enemyMotor.enabled = true;
            var motor = player.GetComponent<StarterAssets.ThirdPersonController>();
            var movementInput = player.GetComponent<StarterAssets.StarterAssetsInputs>();
            motor.BeginCombatRise(6, null); movementInput.MoveInput(Vector2.up);
            float gap = Vector3.ProjectOnPlane(enemy.transform.position - player.transform.position, Vector3.up).magnitude;
            yield return new WaitForSeconds(.2f);
            Check(Vector3.ProjectOnPlane(enemy.transform.position - player.transform.position, Vector3.up).magnitude < gap - .5f, "Aimed forward air movement approaches an airborne enemy");
            camera.transform.rotation = Quaternion.Euler(0, 180, 0);
            yield return null; yield return null;
            var chase = typeof(StarterAssets.ThirdPersonController).GetField("airChaseTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(motor);
            Check(chase == null, "Turning away releases airborne enemy approach");
            camera.transform.rotation = Quaternion.identity; movementInput.MoveInput(Vector2.zero); motor.BeginCombatSlam();
            enemy.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 2000, aerialAttack: true, styleId: "Air finisher"));
            int orbCount = FindObjectsByType<DevotionPickup>(FindObjectsSortMode.None).Length;
            Check(enemy.Health.IsDead && orbCount > 1, "Aerial kill creates multiple Devotion orbs");
            enemy.GetComponent<EnemyDamageReceiver>().ReceiveDamage(hit);
            Check(FindObjectsByType<DevotionPickup>(FindObjectsSortMode.None).Length == orbCount, "Dead enemy cannot grant duplicate drops");
            yield return new WaitForSeconds(1.5f);
            Check(devotion.Current == orbCount && FindObjectsByType<DevotionPickup>(FindObjectsSortMode.None).Length == 0,
                "Nearby Devotion orbs home to the player and grant one point each");
            Destroy(enemy.gameObject);
            devotion.Add(100); player.Interrupt();
            var target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            target.transform.position = player.transform.position + Vector3.forward * 18 + Vector3.up;
            var targetHealth = target.AddComponent<CombatHealth>(); targetHealth.SetMaximum(1000); targetHealth.RestoreFullHealth();
            target.AddComponent<EnemyDamageReceiver>();
            yield return null;
            var bow = player.Bow; before = devotion.Current;
            Check(player.RequestRangedCombo(3), "Bhargavastra accepts a funded invocation");
            Check(Mathf.Approximately(devotion.Current, before - devotion.AstraCost(3)), "Bow finisher charges its full cost once");
            float until = Time.time + 8;
            int peakArrows = 0;
            while (Time.time < until)
            {
                peakArrows = Mathf.Max(peakArrows, bow.ProjectilePool.ActiveCount);
                yield return null;
            }
            Check(peakArrows > 1, "Bhargavastra splits its ballistic seed into pooled rain arrows");
            Check(bow.ProjectilePool.ActiveCount == 0, "Rain arrows return to their pool after impact");
            Check(targetHealth.Current < targetHealth.maximum, "Falling arrows inflict area damage in the aimed landing zone");
            targetHealth.RestoreFullHealth();
            target.GetComponent<Collider>().enabled = false;
            var movingTarget = target.AddComponent<CharacterController>();
            movingTarget.center = Vector3.zero;
            movingTarget.Move(Vector3.right * 6 * Time.deltaTime);
            Vector3 predicted = ArrowProjectile.PredictRainTarget(targetHealth, target.transform.position, 1);
            Check(predicted.x > target.transform.position.x + 5, "Rain prediction leads a target moving at six metres per second");
            Vector3 rainOrigin = target.transform.position + Vector3.up * 16;
            var pool = bow.ProjectilePool;
            pool.BeginRain(player.gameObject, rainOrigin, target.transform.position, targetHealth, 6);
            Check(pool.ActiveCount == ArrowPool.RainArrowCount, "All rain arrows launch together");
            var flying = new bool[pool.Capacity];
            int rainArrows = 0;
            float movingUntil = Time.time + 6;
            while (Time.time < movingUntil)
            {
                for (int i = 0; i < pool.Capacity; i++)
                {
                    bool active = pool.arrows[i] && pool.arrows[i].IsFlying;
                    if (active && !flying[i]) rainArrows++;
                    flying[i] = active;
                }
                movingTarget.Move(Vector3.right * 6 * Time.deltaTime);
                yield return null;
            }
            Check(rainArrows == ArrowPool.RainArrowCount, "The invocation releases one volley with no follow-up waves");
            Check(targetHealth.Current < targetHealth.maximum, "Predicted rain damages a continuously moving target beyond the old fixed impact area");
            Check(pool.ActiveCount == 0, "Expanded moving-target rain returns every arrow to the pool");
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Tapasya/UI/Mobile/ShastraMobileControls.uxml").CloneTree();
            Check(layout.Q<Label>("flowRank") != null && layout.Q("devotionFill") != null && layout.Q("staminaFill") == null, "HUD exposes Devotion and Flow; stamina is absent");
            var ui = new GameObject("Devotion HUD preview"); ui.SetActive(false);
            var doc = ui.AddComponent<UIDocument>();
            var panel = Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Tapasya/UI/Mobile/ShastraMobilePanel.asset"));
            var texture = new RenderTexture(1280, 720, 0); texture.Create(); panel.targetTexture = texture; panel.clearColor = true; panel.colorClearValue = new Color(.025f, .035f, .045f, 1);
            doc.panelSettings = panel; doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Tapasya/UI/Mobile/ShastraMobileControls.uxml");
            var hud = ui.AddComponent<Tapasya.UI.ShastraMobileHUD>();
            hud.movementInput = movementInput; hud.combatInput = player.GetComponent<CombatInput>(); hud.playerInput = player.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            ui.AddComponent<Tapasya.UI.GameplayMenuController>(); ui.SetActive(true);
            devotion.ConfirmHit(new DamageInfo(player.gameObject, Vector3.zero, 1, aerialAttack: true, styleId: "Aerial offering"), false, true, Vector3.zero);
            yield return new WaitForSeconds(.3f);
            Check(doc.rootVisualElement.Q<Label>("devotionText").text.Contains("/"), "HUD binds live Devotion state");
            var fill = doc.rootVisualElement.Q("devotionFill");
            Check(Mathf.Abs(fill.resolvedStyle.width / fill.parent.contentRect.width - devotion.Current / devotion.maximum) < .02f, "Devotion bar fill matches the live resource fraction");
            var image = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            var previousTexture = RenderTexture.active; RenderTexture.active = texture;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply(); RenderTexture.active = previousTexture;
            File.WriteAllBytes(Folder + "/hud.png", image.EncodeToPNG());
            Destroy(ui); Destroy(image); texture.Release(); Destroy(texture); Destroy(panel);
        }
    }
}
#endif

