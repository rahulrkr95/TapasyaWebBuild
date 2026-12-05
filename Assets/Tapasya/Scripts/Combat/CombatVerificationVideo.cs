#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tapasya.Combat
{
    [InitializeOnLoad]
    public sealed class CombatVerificationVideo : MonoBehaviour
    {
        const int Width = 1280, Height = 720, Fps = 24;
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        public string Folder { get; private set; }
        public string Status { get; private set; } = "Starting";
        public int Frames { get; private set; }
        ShastraCombatController player;
        SimpleCombatControls controls;
        EnemyAI enemy;
        CombatMove enemyAttack;
        Camera aim, view;
        Label caption;
        Vector3 home, forward, right;
        Quaternion facing;
        MediaEncoder encoder;
        RenderTexture target;
        Texture2D pixels;
        StreamWriter events;
        readonly List<string> proofs = new List<string>();
        readonly List<string> chapters = new List<string>();
        readonly HashSet<string> observed = new HashSet<string>();
        string sceneLabel, videoName, title, keys, previousMove;
        bool recording, finished;
        bool elevated;
        int stage, startFrame, parries, counters;
        float damageAtStart, maxArrow, maxSpell;
        bool sawAir, sawEmbed;
        GameObject fire;
        CombatStyle savedStyle, counterStyle;
        CombatMove savedAdditional;

        static CombatVerificationVideo()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CombatVideo.Run", false))
                {
                    SessionState.SetBool("CombatVideo.Run", false);
                    var go = new GameObject("Transient current combat videos");
                    DontDestroyOnLoad(go); go.AddComponent<CombatVerificationVideo>();
                }
            };
        }
        public static void Begin(bool chapterOnly = false)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            SessionState.SetBool("CombatVideo.ChapterOnly", chapterOnly);
            SessionState.SetBool("CombatVideo.Run", true); EditorApplication.isPlaying = true;
        }
        IEnumerator Start()
        {
            Folder = "Artifacts/CurrentCombatVideos/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory("Artifacts/CurrentCombatVideos");
            File.WriteAllText("Artifacts/CurrentCombatVideos/latest.txt", Path.GetFullPath(Folder));
            Application.runInBackground = true; Time.timeScale = 1; Time.captureFramerate = Fps;
            target = new RenderTexture(Width, Height, 24); target.Create();
            pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            events = new StreamWriter(Folder + "/events.csv"); events.WriteLine("video,frame,stage,title,event,move,enemyHealth");
            ArrowProjectile.DebugSweep += Arrow; AstraSphere.DebugSweep += Spell;
            StartCoroutine(Capture());
            var run = Run();
            while (true)
            {
                object next;
                try { if (!run.MoveNext()) break; next = run.Current; }
                catch (Exception error) { proofs.Add("FAIL: " + error); Finish(); yield break; }
                yield return next;
            }
            Finish();
        }
        void Arrow(Vector3 a, Vector3 b, float radius, float damage) { maxArrow = Mathf.Max(maxArrow, damage); }
        void Spell(Vector3 a, Vector3 b, float radius, float damage) { maxSpell = Mathf.Max(maxSpell, damage); }
        void Check(bool pass, string text)
        {
            proofs.Add((pass ? "PASS: " : "FAIL: ") + sceneLabel + " / " + title + " / " + text);
            Mark((pass ? "PASS " : "FAIL ") + text);
            File.WriteAllLines(Folder + "/progress.txt", proofs);
        }
        void Mark(string what)
        {
            events.WriteLine($"{videoName},{Frames},{stage},\"{title}\",\"{what}\",\"{player?.ActiveMoveName}\",{(enemy ? enemy.Health.Current : 0)}");
            events.Flush();
        }
        IEnumerator Prepare(bool chapter)
        {
            if (SceneManager.GetActiveScene().name != (chapter ? "Chapter1JamadagnisAshram" : "ForestArena"))
                yield return SceneManager.LoadSceneAsync(chapter ? "Chapter1JamadagnisAshram" : "ForestArena");
            yield return new WaitForSeconds(1);
            sceneLabel = chapter ? "CHAPTER 1: UNARMED + BOW" : "ARENA: FULL COMBAT";
            videoName = chapter ? "chapter-1-attacks" : "arena-attacks";
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            foreach (var existing in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) existing.gameObject.SetActive(false);
            foreach (var story in FindObjectsByType<Tapasya.NPC.ChildhoodStoryScene>(FindObjectsSortMode.None)) story.enabled = false;
            player = FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None).First(p => p.gameObject.scene == SceneManager.GetActiveScene());
            controls = player.GetComponent<SimpleCombatControls>();
            home = player.transform.position; facing = player.transform.rotation; forward = player.transform.forward; right = player.transform.right;
            player.Devotion.SetMaximum(1000); player.Devotion.Add(1000);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chapter ? "Assets/Tapasya/Enemies/BareFistBrawler.prefab" : "Assets/Tapasya/Enemies/Swordsman.prefab");
            enemy = Instantiate(prefab).GetComponent<EnemyAI>(); enemyAttack = enemy.attack;
            enemy.Health.maximum = 10000; enemy.Health.RestoreFullHealth();
            enemy.moveSpeed = 0; enemy.attack = enemy.heavyAttack = null; enemy.target = player;
            player.onParry.AddListener(Parried); player.onCounterStarted.AddListener(Countered);
            aim = Camera.main;
            foreach (var behaviour in aim.GetComponents<Behaviour>()) if (behaviour != aim && behaviour.GetType().Name.Contains("CinemachineBrain")) behaviour.enabled = false;
            view = new GameObject("Transient fixed review camera").AddComponent<Camera>();
            view.CopyFrom(aim); view.tag = "Untagged"; view.targetTexture = null; view.depth = 100; view.fieldOfView = 46;
            var sourceData = aim.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            var reviewData = view.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (sourceData) { reviewData.renderPostProcessing = sourceData.renderPostProcessing; reviewData.volumeLayerMask = sourceData.volumeLayerMask; }
            aim.cullingMask = 0; aim.depth = -100; aim.enabled = true;
            if (sourceData) sourceData.renderType = UnityEngine.Rendering.Universal.CameraRenderType.Overlay;
            var hud = FindFirstObjectByType<Tapasya.UI.ShastraMobileHUD>();
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            caption = new Label { pickingMode = PickingMode.Ignore };
            caption.style.position = Position.Absolute; caption.style.top = 20;
            caption.style.left = Length.Percent(27); caption.style.right = Length.Percent(21);
            caption.style.fontSize = 30; caption.style.whiteSpace = WhiteSpace.Normal;
            caption.style.color = Color.white; caption.style.backgroundColor = new Color(.025f, .04f, .06f, .94f);
            caption.style.paddingTop = caption.style.paddingBottom = 12;
            caption.style.paddingLeft = caption.style.paddingRight = 16;
            caption.style.unityTextAlign = TextAnchor.MiddleCenter; root.Add(caption);
            Frames = 0; stage = 0; chapters.Clear();
            encoder = new MediaEncoder(Path.GetFullPath(Folder + "/" + videoName + ".mp4"),
                new VideoTrackAttributes { width = Width, height = Height, frameRate = new MediaRational(Fps), includeAlpha = false });
            recording = true;
            yield return Reset();
        }
        void Parried() { parries++; }
        void Countered() { counters++; }
        IEnumerator Reset(bool unarmed = false)
        {
            controls.ResetPresses(); player.GetComponent<CombatInput>().TouchBlock(false); player.SetBlockHeld(false); player.Interrupt();
            var recall = player.GetComponent<ParashuRecall>();
            if (recall.IsAway && !unarmed)
            {
                player.SetBlockHeld(true, allowParry: false);
                recall.Recall();
                yield return new WaitForSeconds(1);
            }
            player.Health.RestoreFullHealth();
            var motor = player.GetComponent<CharacterController>(); motor.enabled = false;
            player.transform.SetPositionAndRotation(home, facing); motor.enabled = true;
            player.GetComponent<StarterAssets.StarterAssetsInputs>().MoveInput(Vector2.zero);
            player.GetComponent<StarterAssets.ThirdPersonController>().BeginCombatSlam();
            enemy.enabled = true; enemy.ResetForSpawn(); enemy.attack = enemy.heavyAttack = null;
            enemy.Health.RestoreFullHealth(); enemy.moveSpeed = 0;
            var em = enemy.GetComponent<CharacterController>(); em.enabled = false;
            enemy.transform.SetPositionAndRotation(home + forward * (player.AxeCombatAvailable ? 1.2f : .65f), Quaternion.LookRotation(-forward)); em.enabled = true;
            player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
            foreach (var orb in FindObjectsByType<AstraSphere>(FindObjectsSortMode.None)) Destroy(orb.gameObject);
            foreach (var ground in FindObjectsByType<AstraGroundEffect>(FindObjectsSortMode.None)) Destroy(ground.gameObject);
            if (player.Bow.ProjectilePool) foreach (var arrow in player.Bow.ProjectilePool.arrows) if (arrow && arrow.IsFlying) arrow.ReturnToPool();
            yield return new WaitForSeconds(.55f);
        }
        void Entry(string name, string input)
        {
            stage++; title = name; keys = input; Status = sceneLabel + " / " + stage + ": " + name;
            startFrame = Frames; chapters.Add($"{Frames}\t{name}\t{input}");
            observed.Clear(); previousMove = ""; sawAir = sawEmbed = false; maxArrow = maxSpell = 0;
            parries = counters = 0; damageAtStart = enemy.Health.Current; Mark("BEGIN");
        }
        IEnumerator End(float hold = .35f)
        {
            yield return new WaitForSeconds(hold);
            Check(Frames > startFrame + 3, "Live frames recorded");
            File.WriteAllBytes(Folder + "/" + videoName + "-" + stage.ToString("D2") + ".png", pixels.EncodeToPNG());
            Mark("END");
        }
        IEnumerator Press(char key, float hold = .075f)
        {
            Mark("PRESS " + key);
            if (key == 'P') controls.TouchMelee(true); else if (key == 'B') controls.TouchBow(true); else controls.TouchAstra(true);
            yield return new WaitForSeconds(hold);
            if (key == 'P') controls.TouchMelee(false); else if (key == 'B') controls.TouchBow(false); else controls.TouchAstra(false);
            Mark("RELEASE " + key); yield return null;
        }
        IEnumerator WaitReady(float timeout = 5)
        {
            float until = Time.time + timeout;
            while ((player.IsBusy || player.Bow.IsActive || controls.CastPending) && Time.time < until) yield return null;
        }
        IEnumerator LightChain()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return Press('P');
                float until = Time.time + 2;
                while (player.IsBusy && player.ActionProgress < .38f && Time.time < until) yield return null;
            }
            yield return WaitReady();
            Check(observed.Count(x => x.StartsWith("Fist") || x.StartsWith("Light")) >= 3, "All three melee stages played");
            Check(enemy.Health.Current < damageAtStart, "Melee damage connected");
        }
        IEnumerator AirCombo(bool unarmed)
        {
            yield return Press('P', .36f);
            float until = Time.time + 3;
            while (!player.IsAirborne && Time.time < until) yield return null;
            Check(player.IsAirborne && enemy.IsAirborne, "Rising strike launches the enemy and lifts the player during the attack");
            if (player.IsAirborne)
            {
                yield return new WaitForSeconds(.28f);
                player.RequestJump();
                var airMoves = player.CurrentStyle.airLightCombo;
                for (int i = 0; i < 3; i++)
                {
                    yield return Press('P');
                    float startedBy = Time.time + 1;
                    while (!observed.Contains(airMoves[i].name) && player.IsAirborne && Time.time < startedBy) yield return null;
                    if (i < 2)
                        while (player.IsBusy && player.ActionProgress < .28f && player.IsAirborne) yield return null;
                }
                Check(airMoves.Take(2).All(m => observed.Contains(m.name)), "Launcher-follow-up aerial stages played");
            }
            // If the chain has landed, show the fresh hold from a separate normal jump.
            if (!player.IsAirborne)
            {
                yield return WaitReady();
                float landedBy = Time.time + 3;
                while (player.IsAirborne && Time.time < landedBy) yield return null;
                player.RequestJump(); yield return new WaitForSeconds(.18f);
            }
            yield return Press('P', .36f);
            float landedUntil = Time.time + 3;
            while (player.IsAirborne && Time.time < landedUntil) yield return null;
            yield return new WaitForSeconds(.2f);
            Check(observed.Contains(unarmed ? "Unarmed Diving Strike" : "Parashu Descending Slam"), "Aerial hold finisher played");
            Check(!player.IsAirborne, "Finisher landed");
        }
        IEnumerator BowShot(bool charged, bool burning = false)
        {
            if (burning)
            {
                fire = new GameObject("Transient nearby fire for arrow ignition", typeof(ParticleSystem));
                fire.transform.position = home + right + Vector3.up;
                var ps = fire.GetComponent<ParticleSystem>(); var main = ps.main;
                main.startColor = new Color(1, .3f, .02f); main.startSize = .12f; main.startLifetime = .4f;
                ps.Play(); yield return new WaitForSeconds(.2f);
            }
            yield return Press('B', charged ? 1.25f : .08f);
            yield return WaitReady(6);
            Check(maxArrow >= (charged ? 55 : burning ? 36 : 24), "Arrow released with expected damage: " + maxArrow);
            Check(enemy.Health.Current < damageAtStart, "Arrow hit training target");
            if (fire) { Destroy(fire); fire = null; }
        }
        IEnumerator FullAirChain()
        {
            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = "Transient elevated aerial training platform";
            platform.transform.position = home + Vector3.up * 1.5f;
            platform.transform.localScale = new Vector3(.8f, 3, .8f);
            elevated = true;
            var motor = player.GetComponent<CharacterController>(); motor.enabled = false;
            player.transform.position = home + Vector3.up * 3.05f; motor.enabled = true;
            player.GetComponent<StarterAssets.ThirdPersonController>().BeginCombatSlam();
            yield return new WaitForSeconds(.3f);
            var movement = player.GetComponent<StarterAssets.StarterAssetsInputs>();
            movement.MoveInput(Vector2.up); player.RequestJump();
            yield return new WaitForSeconds(.4f); movement.MoveInput(Vector2.zero);
            player.RequestJump(); yield return null;
            var airMoves = player.CurrentStyle.airLightCombo;
            for (int i = 0; i < airMoves.Length; i++)
            {
                yield return Press('P');
                float by = Time.time + 1.5f;
                while (!observed.Contains(airMoves[i].name) && player.IsAirborne && Time.time < by) yield return null;
                if (i < airMoves.Length - 1)
                    while (player.IsBusy && player.ActionProgress < .28f && player.IsAirborne) yield return null;
            }
            Check(airMoves.All(m => observed.Contains(m.name)), "All three distinct aerial attacks played through normal input");
            yield return WaitReady();
            float landedBy = Time.time + 4;
            while (player.IsAirborne && Time.time < landedBy) yield return null;
            Destroy(platform); elevated = false;
        }
        IEnumerator Counter(CombatMove selected = null)
        {
            if (selected)
            {
                savedStyle = player.CurrentStyle; counterStyle = Instantiate(savedStyle);
                counterStyle.counter = selected; counterStyle.counterAlternative = null;
                if (player.IsUnarmed) player.unarmedStyle = counterStyle; else player.weaponStyle = counterStyle;
                var field = typeof(ShastraCombatController).GetField("additionalAxeCounter", Private);
                savedAdditional = (CombatMove)field.GetValue(player); field.SetValue(player, null);
            }
            enemy.attack = enemyAttack; enemy.heavyAttackProbability = 0;
            float until = Time.time + 7; bool pressed = false;
            while (Time.time < until && counters == 0)
            {
                if (!pressed && enemy.CurrentState == EnemyAI.State.Attack && enemy.animationBridge.TryReadProgress(out float progress, out _) && progress < enemy.hitTiming)
                {
                    var state = enemy.animationBridge.animator.GetCurrentAnimatorStateInfo(0);
                    var clips = enemy.animationBridge.animator.GetCurrentAnimatorClipInfo(0);
                    float duration = clips.Length > 0 ? clips[0].clip.length / Mathf.Max(.01f, state.speed * state.speedMultiplier * enemy.animationBridge.animator.speed) : 1;
                    if ((enemy.hitTiming - progress) * duration <= .18f)
                    { player.GetComponent<CombatInput>().TouchBlock(true); pressed = true; Mark("TIMED BLOCK"); }
                }
                yield return null;
            }
            yield return new WaitForSeconds(.85f);
            player.GetComponent<CombatInput>().TouchBlock(false); enemy.attack = null;
            Check(parries > 0 && counters > 0, "Enemy contact parried; automatic counter played");
            if (selected) Check(observed.Contains(selected.name), "Named counter animation observed");
            RestoreCounter();
        }
        void RestoreCounter()
        {
            if (!savedStyle || !player) return;
            if (player.IsUnarmed) player.unarmedStyle = savedStyle; else player.weaponStyle = savedStyle;
            typeof(ShastraCombatController).GetField("additionalAxeCounter", Private).SetValue(player, savedAdditional);
            Destroy(counterStyle); savedStyle = counterStyle = null;
        }
        IEnumerator Chord()
        {
            var input = player.GetComponent<CombatInput>();
            if (!input.GuardToggled) input.TouchBlock(true);
            yield return null;
            yield return Press('P'); player.GetComponent<CombatInput>().TouchBlock(false);
        }
        IEnumerator Mobility()
        {
            player.GetComponent<CombatInput>().TouchBlock(true); yield return new WaitForSeconds(.5f);
            Check(player.IsBlocking, "Guard held"); player.GetComponent<CombatInput>().TouchBlock(false);
            player.GetComponent<CombatInput>().TouchDodge(); yield return new WaitForSeconds(.8f);
            Check(observed.Contains("Dodge"), "Dodge played");
            yield return WaitReady();
            player.RequestJump(); yield return new WaitForSeconds(.22f); player.RequestJump();
            yield return new WaitForSeconds(.2f); Check(FindFirstObjectByType<JumpPlatform>(), "Second jump platform appeared");
            yield return new WaitForSeconds(1.4f);
        }
        IEnumerator Run()
        {
            bool chapterOnly = SessionState.GetBool("CombatVideo.ChapterOnly", false);
            SessionState.SetBool("CombatVideo.ChapterOnly", false);
            if (!chapterOnly)
            {
            yield return Prepare(false);
            Entry("Parashu: three-hit light chain", "P > P > P (tap)"); yield return LightChain(); yield return End();
            yield return Reset(); Entry("Parashu: launch, aerial chain, descending slam", "Hold P > platform JUMP > air P P P > fresh hold P"); yield return AirCombo(false); yield return End();
            yield return Reset(); Entry("Parashu: full three-stage aerial chain", "Elevated training setup > JUMP > JUMP > air P P P"); yield return FullAirChain(); yield return End();
            yield return Reset(); Entry("Bow: quick arrow", "Tap B"); yield return BowShot(false); yield return End();
            yield return Reset(); Entry("Bow: full-charge piercing arrow", "Hold B 1.25 seconds, release"); yield return BowShot(true); yield return End();
            yield return Reset(); Entry("Bow: fire arrow", "Tap B near fire"); yield return BowShot(false, true); yield return End();
            yield return Reset(); Entry("Basic magic shot", "C alone (ASTRA button)"); yield return Press('C'); yield return WaitReady(); Check(maxSpell == 12, "Weak standalone magic shot released"); yield return End();
            for (int i = 0; i < SimpleCombatControls.ComboRecipes.Length; i++)
            {
                yield return Reset(); Entry(SimpleCombatControls.ComboNames[i] + " invocation", string.Join(" > ", SimpleCombatControls.ComboRecipes[i].Select(c => c.ToString())));
                int pounds = AstraGroundEffect.PoundCount;
                foreach (char key in SimpleCombatControls.ComboRecipes[i]) { yield return Press(key); yield return new WaitForSeconds(.08f); }
                yield return WaitReady(7); yield return new WaitForSeconds(.6f);
                Check(i == NarayanastraCast.Index ? enemy.Health.Current < enemy.Health.maximum :
                    i == 4 ? AstraGroundEffect.PoundCount > pounds : i == 3 ? maxArrow > 12 : maxSpell >= 25, "Astra effect released");
                yield return End(i == 4 ? 1.3f : .35f);
            }
            var additional = (CombatMove)typeof(ShastraCombatController).GetField("additionalAxeCounter", Private).GetValue(player);
            foreach (var counter in new[] { player.weaponStyle.counter, player.weaponStyle.counterAlternative, additional }.Where(m => m).Distinct())
            {
                yield return Reset(); Entry("Parashu parry: " + counter.name, "Timed BLOCK; automatic counter"); yield return Counter(counter); yield return End();
            }
            yield return Reset(); Entry("Parashu throw: impact and enemy embedding", "BLOCK + P while armed"); yield return Chord();
            yield return new WaitForSeconds(.55f);
            var recall = player.GetComponent<ParashuRecall>();
            Check(recall.IsEmbedded && recall.EmbeddedTarget == enemy.transform, "Axe embedded in actual enemy");
            Check(player.IsUnarmed, "Player switched to unarmed");
            enemy.GetComponent<CharacterController>().Move(right * .35f); yield return new WaitForSeconds(.65f); yield return End();
            yield return Reset(true); Entry("Axe away: unarmed three-hit chain", "P > P > P while axe is embedded"); yield return LightChain(); yield return End();
            yield return Reset(true); Entry("Axe away: rising strike, air chain, diving strike", "Hold P > platform JUMP > air P P P > fresh hold P"); yield return AirCombo(true); yield return End();
            yield return Reset(true); Entry("Axe away: full unarmed aerial chain", "Elevated training setup > JUMP > JUMP > air P P P"); yield return FullAirChain(); yield return End();
            yield return Reset(true); Entry("Axe away: unarmed parry counter", "Timed BLOCK; automatic counter kick"); yield return Counter(player.unarmedStyle.counter); yield return End();
            yield return Reset(true); Entry("Damaging recall and return to armed combat", "BLOCK + P while unarmed");
            yield return Chord(); yield return new WaitForSeconds(1);
            Check(!recall.IsAway && !player.IsUnarmed, "Parashu caught and armed mode restored");
            Check(enemy.Health.Current < damageAtStart, "Recall damaged enemy"); yield return End();
            yield return Reset(); Entry("Guard, dodge and platform double jump", "Hold BLOCK > DODGE > JUMP > JUMP"); yield return Mobility(); yield return End();
            CloseVideo();
            }
            yield return Prepare(true);
            Entry("Chapter 1: unarmed three-hit chain", "P > P > P (no Parashu acquired)");
            var childController = player.GetComponent<CharacterController>();
            var childHair = player.GetComponentInChildren<Tapasya.SageHairPhysics>();
            Check(Mathf.Abs(childController.height - 1.2f) < .001f && Mathf.Abs(childController.radius - .16f) < .001f, "Smaller child controller loaded from saved scene");
            Check(childHair && childHair.enabled && childHair.bodyColliders.Length == 4 && childHair.preserveAnchoredVertices && Mathf.Abs(childHair.stiffness - 550) < .01f, "Arena-style child hair physics active with four body collision capsules");
            yield return LightChain(); yield return End();
            yield return Reset(); Entry("Chapter 1: rising strike, air chain, diving strike", "Hold P > platform JUMP > air P P P > fresh hold P"); yield return AirCombo(true); yield return End();
            yield return Reset(); Entry("Chapter 1: full unarmed aerial chain", "Elevated training setup > JUMP > JUMP > air P P P"); yield return FullAirChain(); yield return End();
            yield return Reset(); Entry("Chapter 1: quick bow shot", "Tap B"); yield return BowShot(false); yield return End();
            yield return Reset(); Entry("Chapter 1: charged piercing arrow", "Hold B 1.25 seconds, release"); yield return BowShot(true); yield return End();
            yield return Reset(); Entry("Chapter 1: fire arrow", "Tap B near fire"); yield return BowShot(false, true); yield return End();
            yield return Reset(); Entry("Chapter 1: unarmed parry counter", "Timed BLOCK; automatic counter kick"); yield return Counter(player.unarmedStyle.counter); yield return End();
            yield return Reset(); Entry("Chapter 1: guard, dodge and platform jump", "Hold BLOCK > DODGE > JUMP > JUMP"); yield return Mobility(); yield return End();
            yield return Reset(); Entry("Chapter 1: no axe or magic before acquisition", "C and BLOCK + P: no magic / no axe summon");
            yield return Press('C'); yield return Chord(); yield return new WaitForSeconds(.8f);
            Check(player.IsUnarmed && !player.AstrasAvailable && !recallIsAway() && maxSpell == 0, "Chapter lockouts retained"); yield return End();
            Check(childHair.MaximumMotion > 0 && childHair.MaximumMotion < .05f, "Child hair simulated during attacks without excessive motion: " + childHair.MaximumMotion);
            CloseVideo();
        }
        bool recallIsAway() => player.GetComponent<ParashuRecall>().IsAway;
        void LateUpdate()
        {
            if (!player || !view) return;
            float lift = Mathf.Clamp(player.transform.position.y - home.y, 0, elevated ? 10 : 3);
            float tracking = elevated ? .9f : .55f;
            view.transform.position = home - forward * 4.3f + right * 5.8f + Vector3.up * (3.3f + lift * tracking);
            view.transform.LookAt(home + forward * .8f + Vector3.up * (1.15f + lift * tracking));
            aim.transform.position = home - forward * 4 + Vector3.up * 1.6f;
            aim.transform.LookAt(enemy.transform.position + Vector3.up * 1.05f);
            if (caption != null) caption.text = sceneLabel + "\n" + stage.ToString("D2") + "  " + title + "\n" + keys + "\nTarget damage this entry: " + Mathf.RoundToInt(damageAtStart - enemy.Health.Current);
            var hud = FindFirstObjectByType<Tapasya.UI.ShastraMobileHUD>();
            if (hud)
            {
                var root = hud.GetComponent<UIDocument>().rootVisualElement;
                if (root.Q("chapterLocation") is VisualElement location) location.style.display = DisplayStyle.None;
                if (root.Q("missionJournal") is VisualElement journal) journal.style.display = DisplayStyle.None;
            }
            if (!recording) return;
            string move = player.ActiveMoveName;
            if (!string.IsNullOrEmpty(move) && move != previousMove)
            { observed.Add(move); previousMove = move; Mark("OBSERVED MOVE"); }
            sawAir |= player.IsAirborne; sawEmbed |= player.GetComponent<ParashuRecall>().IsEmbedded;
        }
        IEnumerator Capture()
        {
            while (!finished)
            {
                yield return new WaitForEndOfFrame();
                if (!recording || encoder == null) continue;
                try
                {
                    var screen = ScreenCapture.CaptureScreenshotAsTexture(); Graphics.Blit(screen, target); Destroy(screen);
                    var prior = RenderTexture.active; RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); pixels.Apply(); RenderTexture.active = prior;
                    if (!encoder.AddFrame(pixels)) throw new Exception("Video encoder rejected frame");
                    Frames++;
                    if (Frames % 120 == 0) File.WriteAllText(Folder + "/status.txt", Status + " | frames=" + Frames);
                }
                catch (Exception error) { proofs.Add("FAIL: capture " + error); Finish(); }
            }
        }
        void CloseVideo()
        {
            recording = false; encoder?.Dispose(); encoder = null;
            File.WriteAllLines(Folder + "/" + videoName + "-chapters.tsv", chapters);
            File.WriteAllText(Folder + "/" + videoName + "-frames.txt", Frames.ToString());
            player.onParry.RemoveListener(Parried); player.onCounterStarted.RemoveListener(Countered);
        }
        void Finish()
        {
            if (finished) return; finished = true; recording = false;
            encoder?.Dispose(); encoder = null; events?.Dispose(); events = null;
            ArrowProjectile.DebugSweep -= Arrow; AstraSphere.DebugSweep -= Spell;
            Time.captureFramerate = 0; Time.timeScale = 1; RestoreCounter();
            string result = proofs.Any(x => x.StartsWith("FAIL")) ? "FAIL: review verification.txt" : "PASS: Both current-scene attack videos recorded";
            File.WriteAllLines(Folder + "/verification.txt", new[] { result }.Concat(proofs));
            File.WriteAllText(Folder + "/status.txt", result); Status = result;
            Debug.Log(result + " at " + Folder);
        }
        void OnDestroy()
        {
            encoder?.Dispose(); events?.Dispose();
            ArrowProjectile.DebugSweep -= Arrow; AstraSphere.DebugSweep -= Spell;
            Time.captureFramerate = 0;
            if (target) { target.Release(); Destroy(target); } if (pixels) Destroy(pixels);
        }
    }
}
#endif
