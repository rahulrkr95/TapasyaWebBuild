#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace Tapasya.Editor
{
    // Transient Play mode fixture. Observes real attack queries; no saved scene changes.
    [DefaultExecutionOrder(1200)]
    public sealed class AllAttacksRecording : MonoBehaviour
    {
        string Folder = "Artifacts/AllAttacksReview";
        string focus;
        bool topDown, targetShowcase, megaShowcase;
        readonly List<EnemyAI> fixtureEnemies = new List<EnemyAI>();
        static readonly Color HurtboxColor = new Color(.12f, .9f, 1f);
        Quaternion arenaViewRotation;
        float arenaViewSize;
        int reviewEndIndex;
        int showcaseFrameOffset;
        int poseStep = -1;
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        const int Width = 1280, Height = 720;
        sealed class Entry
        {
            public string title, role, kind;
            public string state;
            public Vector2 direction;
            public bool requested, unarmed, group;
            public ArrowElement element;
            public string followUp;
            public Entry GroupTake() { var take = (Entry)MemberwiseClone(); take.group = true; return take; }
            public int astraIndex;
            public string sequence;
            public CombatMove[] chain;
            public CombatMove move;
            public AnimationClip previewClip;
            public bool sampled;
            public bool[] sampledWindows;
            public bool[] savedWindows;
        }
        readonly List<Entry> entries = new List<Entry>();
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        readonly List<string> completed = new List<string>();
        readonly List<string> attackTable = new List<string>();
        ShastraCombatController player;
        StarterAssets.StarterAssetsInputs input;
        Camera capture;
        RenderTexture target;
        RenderTexture previewTarget, previousMainTarget;
        Camera mainCamera;
        int previousMainMask;
        Rect sharedReleaseBounds;
        bool sawBowReleaseUI, sawObjectReleaseUI;
        Texture2D pixels;
        MediaEncoder encoder;
        RuntimeAnimatorController previewOriginalController;
        AnimatorOverrideController previewController;
        AnimationClip previewSourceClip;
        AnimationClip previewBowDrawClip, previewBowShootClip;
        StreamWriter events;
        Material lineMaterial;
        Text heading, detail, status, footer;
        Vector3 origin, forward, right;
        Quaternion facing;
        int frame, index = -1, reviewStartIndex, entryFrame, idleFrames, lineCount, sampleCount, totalSamples;
        bool started, ready, finished, jumped, arrowSeen, posterSaved;
        bool airStarted, doubleJumped;
        int poundBefore, rainImpacts, visibleRainImpacts;
        bool nagapashaBoundSeen;
        int bowFinisherImpacts;
        int elementalEffectFrame, elementalFollowUpFrame;
        bool sawVajraBlind;
        readonly List<string> chapters = new List<string>();
        int observedFrame;
        EnemyAI counterEnemy;
        CombatStyle counterOriginalStyle, counterFixtureStyle;
        bool parrySent, counterStarted;
        int chainStep;
        bool chainQueued;
        int previousComboUnlocks;
        bool showcaseUnlocks;
        GameObject demoFire;
        LightThrowable demoProp;
        float drawDamage, frameDamage, maxInPlaceDrift;
        Vector3 actionOrigin, walkStart, inPlaceBodyStart;
        bool bodyObserved;
        Entry Current => index >= 0 && index < entries.Count ? entries[index] : null;
        readonly MethodInfo startMove = typeof(ShastraCombatController).GetMethod("StartMove", Private);
        System.Collections.IEnumerator Start()
        {
            // The regular arena startup warms effects and blocks combat until it finishes.
            float deadline = Time.realtimeSinceStartup + 120;
            while (ArenaWarmup.Current && !ArenaWarmup.Current.Ready && Time.realtimeSinceStartup < deadline)
                yield return null;
            try
            {
                if (ArenaWarmup.Current && !ArenaWarmup.Current.Ready)
                    throw new InvalidOperationException("Forest Arena did not finish preparing combat effects.");
                Setup();
            }
            catch (Exception e) { Fail(e); }
        }
        void Setup()
        {
            focus = SessionState.GetString("AllAttacks.Focus", "");
            targetShowcase = SessionState.GetBool("AllAttacks.TargetShowcase", false);
            SessionState.EraseBool("AllAttacks.TargetShowcase");
            megaShowcase = SessionState.GetBool("AllAttacks.MegaShowcase", false);
            SessionState.EraseBool("AllAttacks.MegaShowcase");
            showcaseFrameOffset = SessionState.GetInt("AllAttacks.ShowcaseFrameOffset", 0);
            SessionState.EraseInt("AllAttacks.ShowcaseFrameOffset");
            topDown = SessionState.GetBool("AllAttacks.TopDown", false);
            SessionState.EraseBool("AllAttacks.TopDown");
            if (!string.IsNullOrEmpty(focus)) Folder = focus == "ReviewAll" ? "Artifacts/AllMovesHitAreas" : focus == "RangedRevision" ? "Artifacts/RangedAimRevision/LiveReview" : focus == "AttackCandidates" ? "Artifacts/AttackCandidatesLiveReview" : focus == "AttackB2" ? "Artifacts/AttackB2LiveReview" : focus == "Props" ? "Artifacts/ThrowReview" : "Artifacts/JudgmentReview";
            bool changedMoves = focus == "ReviewAll" && SessionState.GetBool("AllAttacks.ChangedMoves", false);
            SessionState.EraseBool("AllAttacks.ChangedMoves");
            if (changedMoves) Folder = "Artifacts/CombatChangesShowcase";
            if (topDown)
            {
                Folder = "Artifacts/IsometricCombatShowcase";
                var arenaView = FindFirstObjectByType<GameplayCameraView>();
                if (!arenaView) throw new InvalidOperationException("Arena gameplay camera settings are missing.");
                var cameraSettings = new SerializedObject(arenaView);
                arenaViewRotation = Quaternion.Euler(cameraSettings.FindProperty("pitch").floatValue,
                    cameraSettings.FindProperty("heading").floatValue, 0);
                arenaViewSize = arenaView.OrthographicSize;
            }
            if (targetShowcase) Folder = "Artifacts/TargetAttackShowcase";
            if (megaShowcase)
            {
                Folder = "Artifacts/MegaCombatShowcase/" + (topDown ? "Isometric" : "ThirdPerson");
                Directory.CreateDirectory(Folder);
            }
            string latest = Folder + "/latest.txt";
            Folder += "/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            Directory.CreateDirectory(Folder);
            File.WriteAllText(latest, Path.GetFullPath(Folder));
            player = FindFirstObjectByType<ShastraCombatController>();
            if (!player) throw new InvalidOperationException("Arena player missing.");
            if (player.weaponStyle.counter && player.weaponStyle.counter.stateName.EndsWith("CounterKick") || player.weaponStyle.counterAlternative && player.weaponStyle.counterAlternative.stateName.EndsWith("CounterKick"))
                throw new InvalidOperationException("Counter Kick must be exclusive to unarmed combat.");
            mainCamera = Camera.main;
            if (mainCamera && focus != "RangedRevision")
            {
                previousMainTarget = mainCamera.targetTexture;
                previousMainMask = mainCamera.cullingMask;
                previewTarget = new RenderTexture(320, 180, 24); previewTarget.Create();
                mainCamera.targetTexture = previewTarget;
                mainCamera.cullingMask = 0;
            }
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
            if (focus == "ReviewAll")
                foreach (var weather in FindObjectsByType<Tapasya.Environment.ForestWeatherCycle>(FindObjectsSortMode.None))
                    weather.phaseDuration = Mathf.Max(weather.phaseDuration, 600);
            if (focus != "RangedRevision") foreach (var hud in FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
            player.GetComponent<CombatInput>().enabled = focus == "RangedRevision";
            input = player.GetComponent<StarterAssets.StarterAssetsInputs>();
            input.MoveInput(Vector2.zero); input.SprintInput(false); input.JumpInput(false);
            player.Interrupt(); player.SetBlockHeld(false);
            player.Devotion.maximum = 10000;
            player.Devotion.Add(10000);
            // Endless Arena can start in any realm. Use the same open arena for both passes.
            if (megaShowcase && FindFirstObjectByType<EndlessArenaRun>() is { IsAwayFromForest: true } run)
                typeof(EndlessArenaRun).GetMethod("EnterLocation", Private).Invoke(run, new object[] { 0 });
            origin = player.transform.position; facing = player.transform.rotation;
            forward = player.transform.forward; right = player.transform.right;
            MultiStrikeWindowValidation.Run(player);
            typeof(ShastraCombatController).GetMethod("SetWeaponMode", Private).Invoke(player, new object[] { true });
            if (focus == "ReviewAll")
            {
                BuildArenaAttacks();
                if (targetShowcase && !megaShowcase)
                {
                    var catalog = entries.ToArray();
                    entries.Clear();
                    foreach (var entry in catalog)
                    {
                        entries.Add(entry);
                        if (entry.kind != "dodge" && entry.kind != "bowElement") entries.Add(entry.GroupTake());
                    }
                }
                if (changedMoves)
                {
                    entries.RemoveAll(e => !(e.kind == "arenaLight" && !e.unarmed && e.sequence == "LLL" ||
                        e.kind == "arenaAir" && e.sequence.Length >= 2 || e.kind == "chargedRise" && e.unarmed));
                    foreach (var (label, direction) in new[] { ("Left", Vector2.left), ("Backward", Vector2.down), ("Right", Vector2.right), ("Forward", Vector2.up) })
                        entries.Add(new Entry { title = "Unarmed / " + label + " evade",
                            role = direction.x < 0 || direction.y < 0 ? "Mirrored evade" : "Original evade",
                            kind = "dodge", direction = direction, unarmed = true });
                }
                reviewStartIndex = Mathf.Clamp(SessionState.GetInt("AllAttacks.ReviewStartIndex", 0), 0, entries.Count - 1);
                SessionState.EraseInt("AllAttacks.ReviewStartIndex");
            }
            else
            {
                AddStyle(player.weaponStyle, "Axe");
                foreach (string field in new[] { "forwardLight", "backwardLight", "leftLight", "rightLight", "forwardHeavy", "backwardHeavy", "leftHeavy", "rightHeavy" })
                    AddMove((CombatMove)typeof(ShastraCombatController).GetField(field).GetValue(player), "Axe", field.Replace("Light", " light").Replace("Heavy", " heavy"));
                AddMove(Resources.Load<CombatMove>("CombatStyles/AxeCounter"), "Axe", "held rising cleave animation");
                entries.Add(new Entry { title = "Sheathe axe", kind = "toggle", role = "Enter simple unarmed state" });
                AddMove(player.unarmedStyle.lightCombo[0], "Unarmed", "Light attack");
                AddMove(player.unarmedStyle.heavy, "Unarmed", "Heavy attack");
                entries.Add(new Entry { title = "Unarmed / Block", kind = "block", role = "Hold guard; no combo or automatic counter" });
                entries.Add(new Entry { title = "Unarmed / Dodge", kind = "dodge", role = "Shared dodge animation" });
                entries.Add(new Entry { title = "Unarmed / Jump", kind = "jump", role = "Space / gamepad A / HUD Jump" });
                entries.Add(new Entry { title = "Draw axe", kind = "toggle", role = "Restore axe state" });
                entries.Add(new Entry { title = "Bow / Draw and shoot", kind = "bow", role = "Arrow collision sweep: radius 0.06 m" });
                BuildRequestedOrder();
            }
            if (focus == "FullCombat")
            {
                previousComboUnlocks = PlayerPrefs.GetInt("Tapasya.ComboUnlocks.v1", 0);
                showcaseUnlocks = true;
                PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1", 100);
                Folder = "Artifacts/CombatShowcase/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                Directory.CreateDirectory(Folder);
                File.WriteAllText("Artifacts/CombatShowcase/latest.txt", Path.GetFullPath(Folder));
                entries.RemoveAll(e => e.kind.StartsWith("bow") || e.kind == "pickup" || e.kind == "throw" || e.kind == "jump" || e.kind == "dodge");
                void Chain(string label, string sequence, CombatMove[] moves, bool unarmed)
                {
                    entries.Add(new Entry { title = label, role = "FULL COMBO / " + string.Join(" → ", sequence.Select(c => c == 'L' ? "LMB" : "E")), kind = "combo", sequence = sequence, chain = moves, unarmed = unarmed });
                }
                entries.Add(new Entry { title = "Draw axe for combos", role = "Armed combo sequences", kind = "toggle", state = player.unsheathe.stateName });
                Chain("Armed / Three-hit light chain", "LLL", player.weaponStyle.lightCombo, false);
                foreach (var combo in player.weaponStyle.attackCombos ?? Array.Empty<ShastraCombatController.AttackCombo>())
                    if (ShastraCombatController.IsAllowedCombo(combo)) Chain("Armed / " + combo.name, combo.sequence, combo.moves, false);
                entries.Add(new Entry { title = "Sheathe axe for fist combo", role = "Unarmed combo sequence", kind = "toggle", state = player.sheathe.stateName, unarmed = true });
                Chain("Unarmed / Three-hit light chain", "LLL", player.unarmedStyle.lightCombo, true);
            }
            if (focus == "AttackB2" || focus == "AttackCandidates")
            {
                typeof(ShastraCombatController).GetMethod("SetWeaponMode", Private).Invoke(player, new object[] { false });
                var light = player.weaponStyle.lightCombo[0];
                previewSourceClip = ClipFor(light.stateName);
                previewBowDrawClip = ClipFor(Resources.Load<CombatMove>("Archery/Draw").stateName);
                previewBowShootClip = ClipFor(Resources.Load<CombatMove>("Archery/Shoot").stateName);
                var animator = player.animationBridge.animator;
                previewOriginalController = animator.runtimeAnimatorController;
                previewController = new AnimatorOverrideController(previewOriginalController);
                animator.runtimeAnimatorController = previewController;
                player.animationBridge.PreviewAnimatorOverride = true;
                entries.Clear();
                foreach (var candidate in focus == "AttackCandidates" ? new[] { "B_2", "B_3", "A_1", "A_2", "A_3" } : new[] { "B_2" })
                {
                    string path = "Assets/Animations/Player/Combat/Axe/Light/1Hand_Up_Attack_" + candidate + "_InPlace.fbx";
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
                    for (int repeat = 0; repeat < (focus == "AttackCandidates" ? 2 : 3); repeat++)
                        entries.Add(new Entry { title = "Attack " + candidate.Replace("_", "") + " - InPlace",
                            role = $"LIVE PLAY MODE / {Mathf.RoundToInt(clip.length * clip.frameRate)} frames / {clip.length:F2}s / Take {repeat + 1}",
                            kind = "attack", move = light, requested = true, direction = Vector2.zero, previewClip = clip });
                }
                if (focus == "AttackCandidates")
                    foreach (string candidate in new[] { "Bow_Attack_A_1_All", "Bow_Attack_B_1_All", "Bow_Idle_B" })
                    {
                        string path = AssetDatabase.FindAssets(candidate + " t:Model", new[] { "Assets/Animations/RPG/DoubleL/FBX Unity/Bow", "Assets/Animations/Player/Combat/Archery" })
                            .Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileNameWithoutExtension(p) == candidate);
                        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
                        for (int repeat = 0; repeat < 2; repeat++)
                            entries.Add(new Entry { title = candidate,
                                role = $"LIVE PLAY MODE / {Mathf.RoundToInt(clip.length * clip.frameRate)} frames / {clip.length:F2}s / Take {repeat + 1}",
                                kind = candidate == "Bow_Idle_B" ? "bowCandidateIdle" : "bowCandidateShoot", previewClip = clip });
                    }
            }
            else if (focus == "RangedRevision")
            {
                entries.RemoveAll(e => !e.kind.StartsWith("bow") && e.kind != "pickup" && e.kind != "throw");
                int at = entries.FindIndex(e => e.kind == "throw");
                string state = Resources.Load<CombatMove>("Interaction/ThrowObject").stateName;
                entries.Insert(at++, new Entry { title = "Object / Aim", role = "Q / shared aim control / object stays in hand", kind = "propAim", state = state });
                entries.Insert(at++, new Entry { title = "Object / Aim and walk", role = "Q + W / upper body aim with locomotion", kind = "propWalk", state = state });
                entries.Insert(at, new Entry { title = "Object / Cancel aim", role = "Q again / keep held object / no throw", kind = "propCancel", state = state });
            }
            else if (focus == "Props") entries.RemoveAll(e => e.kind != "pickup" && e.kind != "throw");
            else if (!string.IsNullOrEmpty(focus) && focus != "FullCombat" && focus != "ReviewAll") entries.RemoveAll(e => !e.move || e.move.name != focus);
            foreach (var entry in entries)
            {
                if (focus == "ReviewAll") continue;
                if (entry.kind == "basicCast" || entry.kind == "chargedRise" || entry.kind == "recall" || entry.kind == "bowCharged") continue;
                if (entry.kind == "combo" || entry.kind == "reviewCombo" || entry.kind == "doubleJump" || entry.kind == "astra" || entry.kind == "walkReview" || entry.kind == "sprintReview") continue;
                if (entry.previewClip && !entry.move) continue;
                if (entry.move && entry.move.groundImpactRadius <= 0)
                {
                    entry.sampledWindows = new bool[1 + (entry.move.additionalDamageWindows?.Length ?? 0)];
                    entry.savedWindows = new bool[entry.sampledWindows.Length];
                }
                else if (!entry.move)
                {
                    string state = entry.state ?? (entry.kind == "toggle" ? (entry.title.StartsWith("Sheathe") ? player.sheathe.stateName : player.unsheathe.stateName)
                        : entry.kind == "block" ? player.unarmedStyle.blockState : entry.kind == "dodge" ? player.dodge.stateName
                        : entry.kind == "jump" ? "JumpStart" : Resources.Load<CombatMove>("Archery/Shoot").stateName);
                    var clip = ClipFor(state);
                    if (clip) { entry.role += " | Clip: " + clip.name; entry.title = Path.GetFileName(AssetDatabase.GetAssetPath(clip)); }
                    if (entry.kind == "bow")
                    {
                        var draw = ClipFor(Resources.Load<CombatMove>("Archery/Draw").stateName);
                        if (draw) entry.role += " | Draw: " + Path.GetFileName(AssetDatabase.GetAssetPath(draw)) + " (" + draw.name + ")";
                    }
                }
            }
            using (var manifest = new StreamWriter(Folder + "/animations.tsv"))
                foreach (var entry in entries) manifest.WriteLine(TakeTitle(entry) + "\t" + entry.role + "\t" + (entry.move ? AssetDatabase.GetAssetPath(entry.move) : entry.kind));
            WriteAttackTable();
            capture = new GameObject("Transient Attack Capture Camera").AddComponent<Camera>();
            reviewEndIndex = Mathf.Clamp(SessionState.GetInt("AllAttacks.ReviewEndIndex", entries.Count), reviewStartIndex + 1, entries.Count);
            SessionState.EraseInt("AllAttacks.ReviewEndIndex");
            capture.transform.SetParent(transform);
            capture.fieldOfView = 40; capture.nearClipPlane = .1f; capture.farClipPlane = 200;
            capture.enabled = false; PositionCamera(false);
            target = new RenderTexture(Width, Height, 24); target.Create(); capture.targetTexture = target;
            pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            encoder = new MediaEncoder(Path.GetFullPath(Folder + "/all-attacks-hitboxes.mp4"),
                new VideoTrackAttributes { width = Width, height = Height, frameRate = new MediaRational(30), includeAlpha = false });
            lineMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            lineMaterial.SetColor("_BaseColor", Color.white);
            CreateOverlay();
            events = new StreamWriter(Folder + "/events.csv");
            events.WriteLine("frame,entry,progress,actualQuerySamples,playerY");
            player.hitbox.DebugSampledVolume += Box;
            player.hitbox.DebugGroundImpact += GroundArea;
            ArrowProjectile.DebugSweep += Arrow;
            ArrowProjectile.DebugRainImpact += RainImpact;
            ParashuRecall.DebugSweep += Arrow;
            AstraSphere.DebugSweep += AstraSweep;
            SlashingWave.DebugVolume += WaveVolume;
            AstraGroundEffect.DebugDamageArea += GroundArea;
            HimaSnowBurst.DebugDamageArea += GroundArea;
            VarunaSurge.DebugParticleHit += GroundArea;
            PashupatastraAbility.DebugSweep += AstraSweep;
            BowArrowImpact.DebugDamageArea += BowFinisherImpact;
            ArrowElementImpact.DebugFollowUp += ElementalFollowUp;
            LightThrowable.DebugCollider += PropCollider;
            player.onCounterStarted.AddListener(CounterBegan);
            Time.captureFramerate = 30; Time.timeScale = 1;
            observedFrame = Time.frameCount;
            ready = true;
            Debug.Log("ALL ATTACKS recording started: " + entries.Count + " entries.");
        }
        void BuildArenaAttacks()
        {
            foreach (bool unarmed in new[] { false, true })
            {
                var style = unarmed ? player.unarmedStyle : player.weaponStyle;
                string name = unarmed ? "Unarmed" : "Parashu";

                void AddTaps(CombatMove[] moves, bool air)
                {
                    for (int i = 0; i < moves.Length; i++)
                    {
                        var move = !air && i == 2 && style.groundChainFinisher
                            ? style.groundChainFinisher : moves[i];
                        entries.Add(new Entry {
                            title = name + (air ? " / Aerial " : " / Ground ") + (i + 1) + (i == 0 ? " tap" : " taps"),
                            role = (air ? "While airborne: " : "") + string.Join(" > ", Enumerable.Repeat("ATTACK", i + 1)),
                            kind = air ? "arenaAir" : "arenaLight", move = move, sequence = new string('L', i + 1), unarmed = unarmed
                        });
                    }
                }

                if (targetShowcase && unarmed)
                {
                    var hook = Resources.Load<CombatMove>("CombatStyles/UnarmedBodyHook");
                    var driving = Resources.Load<CombatMove>("CombatStyles/UnarmedDrivingStrike");
                    void AddUnarmedChain(string title, string role, CombatMove move, string sequence) =>
                        entries.Add(new Entry { title = "Unarmed / " + title, role = role,
                            kind = "unarmedChain", move = move, sequence = sequence, unarmed = true });
                    AddUnarmedChain("Jab", "Tap ATTACK", style.lightCombo[0], "L");
                    AddUnarmedChain("Jab into body hook", "Tap ATTACK twice", hook, "LL");
                    AddUnarmedChain("Jab, hook and turning kick", "Tap ATTACK early during the body hook", style.heavy, "LLK");
                    AddUnarmedChain("Jab, hook and stomp", "Tap ATTACK late during the body hook", style.lightCombo[1], "LLS");
                    AddUnarmedChain("Jab, hook and driving strike", "Hold ATTACK during the body hook", driving, "LLH");
                }
                else if (targetShowcase && style.groundChainFinisher && style.recallFollowUp)
                {
                    var secondSlash = style.lightCombo.Length >= 3 && style.lightCombo[2]
                        ? style.lightCombo[2] : style.lightCombo[1];
                    void AddParashuChain(string title, string role, CombatMove move, string sequence) =>
                        entries.Add(new Entry { title = "Parashu / " + title, role = role,
                            kind = "parashuChain", move = move, sequence = sequence });
                    AddParashuChain("Opening slash", "Tap ATTACK", style.lightCombo[0], "L");
                    AddParashuChain("Double slash", "Tap ATTACK twice", secondSlash, "LL");
                    AddParashuChain("Early finisher", "Tap ATTACK early during the second strike", style.groundChainFinisher, "LLE");
                    AddParashuChain("Sweep finisher", "Tap ATTACK late during the second strike", style.recallFollowUp, "LLS");
                    AddParashuChain("Sweep into lunging jab", "Tap ATTACK again after queuing the sweep",
                        Resources.Load<CombatMove>("CombatStyles/ParashuLungingJab"), "LLSJ");
                    AddParashuChain("Delayed opener finisher", "Delay the second ATTACK tap, then tap again", style.lightCombo[1], "LLD");
                }
                else AddTaps(style.lightCombo, false);
                entries.Add(new Entry { title = name + " / Rising launcher", role = "Hold ATTACK on the ground", kind = "chargedRise", unarmed = unarmed });
                AddTaps(style.airLightCombo, true);
                if (style.counter)
                    entries.Add(new Entry { title = name + " / Parry counter", role = "Time BLOCK just before enemy contact",
                        kind = "counter", move = style.counter, unarmed = unarmed });
                if (targetShowcase && style.counterAlternative && style.counterAlternative != style.counter)
                    entries.Add(new Entry { title = name + " / Alternate parry counter", role = "Time BLOCK just before enemy contact",
                        kind = "counter", move = style.counterAlternative, unarmed = unarmed });
                if (targetShowcase && unarmed && style.counter)
                    entries.Add(new Entry { title = "Unarmed / Parry counter into stomp", role = "Tap ATTACK during the counter",
                        kind = "counter", move = style.counter, unarmed = true, sequence = "L" });
            }

            entries.Add(new Entry { title = "Parashu / Throw and recall", role = "BLOCK + ATTACK to aim, ATTACK to throw, BLOCK + ATTACK to recall", kind = "recall" });
            if (topDown || targetShowcase)
                entries.Add(new Entry { title = "Parashu / Recall sweep", role = "Tap ATTACK during the catch window", kind = "recall", sequence = "L" });
            entries.Add(new Entry { title = "Bow / Quick shot", role = "Tap SHOOT", kind = "bowQuick" });
            entries.Add(new Entry { title = "Bow / Fully charged piercing shot", role = "Hold SHOOT until fully charged, then release", kind = "bowCharged" });
            entries.Add(new Entry { title = "Bow / Fire arrow", role = "Tap SHOOT near fire", kind = "bowQuickFire" });
            entries.Add(new Entry { title = "Bow / Vayavyastra", role = "Tap SHOOT twice", kind = "bowFinishers", sequence = "BB" });
            if (topDown || targetShowcase)
                entries.Add(new Entry { title = "Bow / Kalastambhanastra", role = "While airborne, tap SHOOT twice", kind = "bowTimeStop" });
            entries.Add(new Entry { title = "Bow / Vajra", role = "Double-tap SHOOT, pause, then tap SHOOT", kind = "bowFinishers", sequence = SimpleCombatControls.VajraInputs });
            AddElementalTake(ArrowElement.Fire, "Fire spread and detonation", "Charged Fire arrow → quick arrow", "quick");
            AddElementalTake(ArrowElement.Fire, "Fire spread into Agneyastra", "Charged Fire arrow → Agneyastra", "agni");
            AddElementalTake(ArrowElement.Frost, "Frost into Parashu shatter", "Charged Frost arrow → Parashu hit", "melee");
            AddElementalTake(ArrowElement.Frost, "Himastra into unarmed shatter", "Himastra → jab, hook and stomp", "hima", unarmed: true);
            entries[^1].sequence = "LLS";
            entries[^1].move = player.unarmedStyle.lightCombo[1];
            AddElementalTake(ArrowElement.Poison, "Poison cloud", "Charged Poison arrow");
            AddElementalTake(ArrowElement.Shadow, "Shadow impact", "Charged Shadow arrow");
            AddElementalTake(ArrowElement.Radiance, "Radiance blindness", "Charged Radiance arrow");
            entries.Add(new Entry { title = "Basic cast / Arcane bolt", role = "Tap ASTRA", kind = "basicCast" });
            for (int i = 0; i < SimpleCombatControls.ComboRecipes.Length; i++)
            {
                var move = i == SimpleCombatControls.AgneyastraIndex
                    ? Resources.Load<CombatMove>("Archery/Shoot")
                    : Resources.Load<CombatMove>("AstraInvocations/Astra" + i);
                if (!move && i != NarayanastraCast.Index && i != SimpleCombatControls.NagapashaIndex) throw new InvalidOperationException("Missing Arena invocation " + i);
                entries.Add(new Entry {
                    title = SimpleCombatControls.ComboNames[i],
                    role = SimpleCombatControls.RecipeCategory(i) + " recipe: " + SimpleCombatControls.ComboRecipes[i] +
                        (i == NarayanastraCast.Index ? " / Direct target damage" :
                            i == SimpleCombatControls.NagapashaIndex ? " / Binding arrow" :
                            SimpleCombatControls.RequiresUnarmed(i) ? " / Unarmed" : "") + " | P = ATTACK, B = SHOOT, C = ASTRA",
                    kind = "astra", astraIndex = i, state = move ? move.stateName : "",
                    unarmed = SimpleCombatControls.RequiresUnarmed(i)
                });
            }
            if (topDown || targetShowcase)
            {
                foreach (var (label, direction) in new[] { ("Left", Vector2.left), ("Backward", Vector2.down), ("Right", Vector2.right), ("Forward", Vector2.up) })
                    entries.Add(new Entry { title = "Unarmed / " + label + " evade", role = "Move + ROLL",
                        kind = "dodge", direction = direction, unarmed = true });
                entries.Add(new Entry { title = "Aimed prop throw", role = "Pick up a light prop, then aim and throw",
                    kind = "throw", unarmed = true });
            }
        }
        void BuildRequestedOrder()
        {
            var extras = entries.Where(e => e.kind == "attack" && e.role.StartsWith("Axe")).ToArray();
            entries.Clear();
            void Action(string kind, string role, string state, bool unarmed = false) => entries.Add(new Entry { title = role, role = role, kind = kind, state = state, unarmed = unarmed });
            string draw = Resources.Load<CombatMove>("Archery/Draw").stateName, shoot = Resources.Load<CombatMove>("Archery/Shoot").stateName;
            Action("bowAim", "Bow and arrow / Aim", draw);
            Action("bowWalk", "Bow and arrow / Aim + walk", draw);
            Action("bowShoot", "Bow and arrow / Shoot", shoot);
            Action("bowFire", "Bow and arrow / Shoot fire arrow", shoot);
            Action("bowUnequip", "Bow and arrow / Unequip", "Bow Upper Body.BowUnequip");
            Action("toggle", "Equip axe", player.unsheathe.stateName);
            void Attack(CombatMove move, string role, Vector2 direction, bool unarmed = false)
            {
                AddMove(move, unarmed ? "Unarmed" : "Armed", role);
                var e = entries[entries.Count - 1]; e.direction = direction; e.requested = true; e.unarmed = unarmed;
            }
            Attack(player.weaponStyle.lightCombo[0], "Light", Vector2.zero);
            Attack(player.forwardLight, "Light + W / forward", Vector2.up);
            Attack(player.backwardLight, "Light + S / backward", Vector2.down);
            Attack(player.leftLight, "Light + A / left", Vector2.left);
            Attack(player.rightLight, "Light + D / right", Vector2.right);
            Attack(player.weaponStyle.heavy, "Heavy", Vector2.zero);
            Attack(player.forwardHeavy, "Heavy + W / forward / in place", Vector2.up);
            Attack(player.backwardHeavy, "Heavy + S / backward", Vector2.down);
            Attack(player.leftHeavy, "Heavy + A / left", Vector2.left);
            Attack(player.rightHeavy, "Heavy + D / right", Vector2.right);
            Action("block", "Armed / Block", player.weaponStyle.blockState);
            void Counter(CombatMove move, string label, bool unarmed = false)
            {
                if (!move) return;
                Action("counter", label + " / After a timed parry", move.stateName, unarmed);
                entries[entries.Count - 1].move = move;
            }
            Counter(player.weaponStyle.counter, "Armed / Counter 1");
            Counter(player.weaponStyle.counterAlternative, "Armed / Counter 2");
            Action("toggle", "Unequip axe", player.sheathe.stateName, true);
            Attack(player.unarmedStyle.lightCombo[0], "Light", Vector2.zero, true);
            Attack(player.unarmedStyle.heavy, "Heavy", Vector2.zero, true);
            Action("block", "Unarmed / Block", player.unarmedStyle.blockState, true);
            Counter(player.unarmedStyle.counter, "Unarmed / Counter", true);
            Counter(player.unarmedStyle.counterAlternative, "Unarmed / Alternative counter", true);
            var used = new HashSet<CombatMove>(entries.Where(e => e.move).Select(e => e.move));
            var remaining = extras.Where(e => !used.Contains(e.move)).ToArray();
            if (remaining.Length > 0)
            {
                Action("toggle", "Remaining moves / Equip axe", player.unsheathe.stateName);
                foreach (var e in remaining) { e.role = "Remaining / " + e.role; entries.Add(e); }
                Action("toggle", "Remaining moves / Unequip axe", player.sheathe.stateName, true);
            }
            Action("dodge", "Remaining / Unarmed dodge", player.dodge.stateName, true);
            Action("jump", "Remaining / Unarmed jump", "JumpStart", true);
            Action("pickup", "Remaining / Pick up a light object (hand attachment)", "Base Layer.Combat.FistBlock", true);
            Action("throw", "Remaining / Throw light object", "Base Layer.Combat.ThrowObject", true);
        }
        bool StartIsolatedMove() =>
            (bool)startMove.Invoke(player, new object[] { Current.move, -1, false, 0f, false, 1f, 0f, null });

        void AddStyle(CombatStyle style, string prefix)
        {
            if (!style) throw new InvalidOperationException("Missing " + prefix + " style");
            for (int i = 0; i < style.lightCombo.Length; i++) AddMove(style.lightCombo[i], prefix, "Light " + (i + 1));
            AddMove(style.heavy, prefix, "Heavy");
            AddMove(style.counter, prefix, "Counter"); AddMove(style.counterAlternative, prefix, "Alternative counter");
            foreach (var combo in style.attackCombos ?? Array.Empty<ShastraCombatController.AttackCombo>())
                for (int i = 0; i < combo.moves.Length; i++)
                    AddMove(combo.moves[i], prefix, combo.sequence + (i == combo.moves.Length - 1 ? " finisher" : " step " + (i + 1)));
        }
        void AddMove(CombatMove move, string prefix, string role)
        {
            if (!move) return;
            var existing = entries.Find(e => e.move == move);
            if (existing != null) { if (!existing.role.Contains(role) && !role.Contains(" step ")) existing.role += " / " + role; return; }
            var clip = move.animationClip ? move.animationClip : ClipFor(move.stateName);
            entries.Add(new Entry { title = clip ? Path.GetFileName(AssetDatabase.GetAssetPath(clip)) : move.stateName, role = prefix + " / " + role + (clip ? " | Clip: " + clip.name : ""), kind = "attack", move = move });
        }
        AnimationClip ClipFor(string stateName)
        {
            string name = stateName.Split('.').Last();
            var controller = player.animationBridge.animator.runtimeAnimatorController;
            var overrides = controller as AnimatorOverrideController;
            if (overrides) controller = overrides.runtimeAnimatorController;
            var clip = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller))
                .OfType<AnimatorState>().FirstOrDefault(s => s.name == name)?.motion as AnimationClip;
            return overrides && clip ? overrides[clip] : clip;
        }
        void ResetPosition()
        {
            var motor = player.GetComponent<CharacterController>(); motor.enabled = false;
            player.transform.SetPositionAndRotation(origin, facing); motor.enabled = true;
            input.MoveInput(Vector2.zero); input.JumpInput(false);
        }
        bool IsBhargavastra => Current?.kind == "astra" && Current.astraIndex == 3;

        void PositionCamera(bool bow)
        {
            if (topDown)
            {
                bool wide = Current?.kind == "astra" || bow;
                bool aerial = Current?.kind == "arenaAir";
                capture.orthographic = true;
                capture.orthographicSize = wide ? arenaViewSize * 1.65f : arenaViewSize;
                Vector3 travel = aerial ? Vector3.ProjectOnPlane(player.transform.position - origin, Vector3.up) : Vector3.zero;
                Vector3 arenaFocus = origin + travel + Vector3.up * 1.2f + (wide ? forward * 3f : Vector3.zero);
                capture.transform.SetPositionAndRotation(
                    arenaFocus - arenaViewRotation * Vector3.forward * 25f, arenaViewRotation);
                return;
            }
            if (focus == "ReviewAll")
            {
                if (megaShowcase)
                {
                    bool wideTake = bow || Current?.kind == "astra" || Current?.kind == "recall";
                    Vector3 follow = player.transform.position + Vector3.up * 1.4f;
                    capture.transform.position = follow - forward * (wideTake ? 8f : 4.8f)
                        + right * (wideTake ? 2.8f : 1.65f) + Vector3.up * (wideTake ? 3.2f : 1.4f);
                    capture.transform.LookAt(follow + forward * (wideTake ? 4.5f : 1.4f));
                    capture.fieldOfView = wideTake ? 62f : 53f;
                    return;
                }
                bool wideTargets = targetShowcase && (bow || Current?.kind == "astra" || Current?.kind == "recall");
                float airHeight = targetShowcase && Current?.kind == "arenaAir" ? Mathf.Max(0, player.transform.position.y - origin.y) : 0;
                Vector3 fixedCenter = origin + Vector3.up * (1.15f + airHeight * .6f) + forward * (wideTargets ? 2.7f : 1.2f);
                Vector3 fixedPosition = origin + right * 6.8f + forward * 5.5f + Vector3.up * 3.2f;
                // Follow the cast with a side view that frames the seed's apex and the whole landing zone.
                if (wideTargets) fixedPosition += right * 3f;
                if (airHeight > 0) fixedPosition += Vector3.up * (airHeight * .5f);
                float wide = IsBhargavastra ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(32, 54, entryFrame)) : 0;
                float landing = IsBhargavastra ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(93, 116, entryFrame)) : 0;
                Vector3 rainCenter = origin + forward * Mathf.Lerp(4.7f, 5.5f, landing) + Vector3.up * Mathf.Lerp(7.1f, 3.8f, landing);
                Vector3 rainPosition = origin + right * Mathf.Lerp(18, 15.5f, landing) + forward * 2.2f + Vector3.up * Mathf.Lerp(10, 11.5f, landing);
                capture.transform.position = Vector3.Lerp(fixedPosition, rainPosition, wide);
                capture.transform.LookAt(Vector3.Lerp(fixedCenter, rainCenter, wide));
                capture.fieldOfView = Mathf.Lerp(48, Mathf.Lerp(54, 50, landing), wide);
                return;
            }
            Vector3 center = (player ? player.transform.position : origin) + Vector3.up * 1.05f;
            if (Current?.kind == "astra")
            {
                capture.transform.position = center + right * 7 + forward * -5 + Vector3.up * 2;
                capture.transform.LookAt(center + forward * 3); capture.fieldOfView = 60; return;
            }
            capture.fieldOfView = 40;
            // Sweep continuously during each action so front, side and rear poses are visible.
            float arc = -65f + Mathf.PingPong(Mathf.Max(0, entryFrame - 15) / 30f * 80f, 190f);
            if (focus == "AttackCandidates") arc += index % 2 == 0 ? -45 : 70;
            Vector3 offset = right * (bow ? 2 : 3.9f) + forward * (bow ? -5.7f : 5.5f);
            capture.transform.position = center + Quaternion.AngleAxis(arc, Vector3.up) * offset + Vector3.up * 1.1f;
            capture.transform.LookAt(center + (bow ? forward * 1.5f : Vector3.zero));
        }
        void Update()
        {
            if (!ready || finished) return;
            try
            {
                if (index < 0) { if (frame >= 24) Next(); return; }
                entryFrame++;
                if (!started && entryFrame >= 15 && player.GetComponent<StarterAssets.ThirdPersonController>().Grounded) StartEntry();
                if (!started) return;
                bool done = false;
                if (player.Bow && player.Bow.ProjectilePool && player.Bow.ProjectilePool.ActiveCount > 0) arrowSeen = true;
                switch (Current.kind)
                {
                    case "bowFinishers":
                        var controls = player.GetComponent<SimpleCombatControls>();
                        int tapFrame = entryFrame - 15;
                        bool vajra = Current.sequence == SimpleCombatControls.VajraInputs;
                        int pausedTap = 5 + Mathf.RoundToInt(Time.captureFramerate *
                            ((SimpleCombatControls.VajraPauseMin + SimpleCombatControls.VajraPauseMax) * .5f));
                        controls.TouchBow(vajra ? tapFrame == 0 || tapFrame == 4 || tapFrame == pausedTap
                            : tapFrame < Current.sequence.Length * 4 && tapFrame % 4 == 0);
                        if (vajra && fixtureEnemies.Any(enemy => enemy && enemy.IsBlinded)) sawVajraBlind = true;
                        done = bowFinisherImpacts > 0 && (!vajra || sawVajraBlind) && !player.Bow.IsActive && entryFrame > 150;
                        break;
                    case "bowElement": done = AdvanceElementalTake(); break;
                    case "basicCast": done = arrowSeen && !player.IsBusy && entryFrame > 90; break;
                    case "chargedRise": done = !player.IsBusy && entryFrame > 60; break;
                    case "recall":
                        var recall = player.GetComponent<ParashuRecall>();
                        if (entryFrame > 90 && recall.IsAway && !recall.IsAnimating && !recall.IsReturning)
                        {
                            player.SetBlockHeld(true, allowParry: false);
                            recall.Recall();
                        }
                        if (Current.sequence == "L" && recall.IsFollowUpWindowOpen)
                            chainQueued = recall.TryQueueFollowUp();
                        done = entryFrame > 90 && !recall.IsAway && !recall.IsAnimating && arrowSeen &&
                            (Current.sequence != "L" || chainQueued && !player.IsBusy);
                        break;
                    case "bowTimeStop":
                        if (player.IsAirborne && !chainQueued)
                        {
                            chainQueued = player.Bow.BeginCharge() && player.Bow.ReleaseCharge(0, BowArrowFinisher.Kalastambhanastra);
                            if (!chainQueued) throw new InvalidOperationException("Aerial bow finisher rejected");
                        }
                        done = chainQueued && arrowSeen && !player.Bow.IsActive && entryFrame > 85;
                        break;
                    case "bowCharged": case "bowQuick": case "bowQuickFire":
                        bool fullCharge = Current.kind == "bowCharged";
                        if (player.Bow.IsCharging && entryFrame >= (fullCharge ? 50 : 18))
                            player.Bow.ReleaseCharge(fullCharge ? 1 : 0);
                        if (targetShowcase && arrowSeen && player.Bow.CurrentPhase == BowCombat.Phase.Drawing) player.Bow.Cancel();
                        done = arrowSeen && !player.Bow.IsActive && entryFrame > 75;
                        if (!targetShowcase && arrowSeen && entryFrame > 65) player.Bow.Cancel();
                        break;
                    case "parashuChain": done = AdvanceParashuChain(); break;
                    case "unarmedChain": done = AdvanceUnarmedChain(); break;
                    case "arenaLight": case "arenaAir":
                        bool air = Current.kind == "arenaAir";
                        if (air && !doubleJumped && entryFrame >= 23 && player.IsAirborne)
                        {
                            doubleJumped = player.RequestJump();
                            if (!doubleJumped) throw new InvalidOperationException("Arena double jump rejected");
                        }
                        if (chainQueued && player.AttackSequence == "LL")
                        {
                            chainQueued = false;
                            if (chainStep == Current.sequence.Length && player.ActiveMoveName != Current.move.name)
                                throw new InvalidOperationException("Queued air attack selected the wrong move: " + Current.title);
                        }
                        if (!chainQueued && (!air || doubleJumped && player.IsAirborne) &&
                            chainStep < Current.sequence.Length && entryFrame >= (air ? 27 : 15) + chainStep * 5)
                        {
                            if (targetShowcase && air && chainStep == 0) SpawnCounterEnemy(1f);
                            chainStep++;
                            if (!player.RequestLight())
                                throw new InvalidOperationException("Arena attack input rejected: " + Current.title);
                            chainQueued = air && !Current.unarmed && chainStep == 2 && player.AttackSequence == "L";
                            if (!chainQueued && (player.AttackSequence.Length != chainStep ||
                                chainStep == Current.sequence.Length && player.ActiveMoveName != Current.move.name))
                                throw new InvalidOperationException("Arena attack selected the wrong move: " + Current.title);
                        }
                        done = !chainQueued && chainStep == Current.sequence.Length && !player.IsBusy && (!air || !player.IsAirborne);
                        break;
                    case "walkReview": case "sprintReview": done = entryFrame > 55; break;
                    case "reviewCombo":
                        if (!player.IsBusy && chainStep + 1 < Current.sequence.Length)
                        {
                            if (!RequestChainInput(Current.sequence[++chainStep])) throw new InvalidOperationException("Combo follow-up rejected");
                            Current.move = (CombatMove)typeof(ShastraCombatController).GetField("active", Private).GetValue(player);
                        }
                        done = chainStep == Current.sequence.Length - 1 && !player.IsBusy;
                        break;
                    case "airAttack":
                        if (!airStarted && entryFrame >= 24)
                        {
                            airStarted = StartIsolatedMove();
                            if (!airStarted) throw new InvalidOperationException("Air attack rejected: " + Current.title);
                        }
                        done = airStarted && !player.IsBusy && player.GetComponent<StarterAssets.ThirdPersonController>().Grounded;
                        break;
                    case "doubleJump":
                        var jumpMotor = player.GetComponent<StarterAssets.ThirdPersonController>();
                        if (!doubleJumped && !jumpMotor.Grounded && entryFrame >= 24)
                        { doubleJumped = player.RequestJump(); if (!doubleJumped) throw new InvalidOperationException("Double jump rejected"); }
                        done = doubleJumped && jumpMotor.Grounded;
                        break;
                    case "astra":
                        if (Current.astraIndex == SimpleCombatControls.BhookampIndex)
                        {
                            int strikes = AstraGroundEffect.PoundCount - poundBefore;
                            done = strikes == 4 && !player.IsBusy && !FindObjectsByType<AstraGroundEffect>(FindObjectsSortMode.None).Any(e => e.IsBurning) && entryFrame > 180;
                            if (!player.IsBusy && strikes < 4 && entryFrame > 180) throw new InvalidOperationException("Bhookamp did not produce all four ground strikes");
                        }
                        else if (Current.astraIndex == PashupatastraAbility.Index)
                        {
                            done = arrowSeen && !player.IsBusy && entryFrame > 120;
                            if (done && counterEnemy.Health.Current >= counterEnemy.Health.maximum)
                                throw new InvalidOperationException("Pashupatastra did not damage its target.");
                        }
                        else if (Current.astraIndex == NarayanastraCast.Index)
                        {
                            done = !player.IsBusy && player.ActionProgress >= 1;
                            if (done && counterEnemy.Health.Current >= counterEnemy.Health.maximum)
                                throw new InvalidOperationException("Narayanastra did not damage its target.");
                        }
                        else if (Current.astraIndex == SimpleCombatControls.NagapashaIndex)
                        {
                            bool bound = counterEnemy && counterEnemy.IsNagapashaBound;
                            nagapashaBoundSeen |= bound;
                            done = nagapashaBoundSeen && !bound && !player.Bow.IsActive;
                        }
                        else if (Current.astraIndex == 3)
                        {
                            done = rainImpacts > 0 && entryFrame > 330 && player.Bow.ProjectilePool.ActiveCount == 0;
                            if (done && (visibleRainImpacts != rainImpacts || counterEnemy.Health.Current >= counterEnemy.Health.maximum))
                                throw new InvalidOperationException($"Bhargavastra framing or aim missed: {visibleRainImpacts}/{rainImpacts} impacts in frame; target health {counterEnemy.Health.Current}.");
                        }
                        else done = !player.IsBusy && !(player.Bow && player.Bow.IsActive) && arrowSeen &&
                            entryFrame > (Current.astraIndex == 1 ? 195 : 120);
                        break;
                    case "combo":
                        if (player.IsBusy && player.ActiveMoveName == Current.chain[chainStep].name && !chainQueued && chainStep + 1 < Current.chain.Length)
                        {
                            float delay = .18f;
                            var branch = player.weaponStyle.attackCombos?.FirstOrDefault(c => c.sequence == Current.sequence);
                            if (branch != null) delay = Mathf.Max(delay, branch.minimumFinalInputDelay + .04f);
                            var clip = ClipFor(Current.chain[chainStep].stateName);
                            if (player.ActionProgress * clip.length / Current.chain[chainStep].playbackSpeed >= delay)
                                chainQueued = RequestChainInput(Current.sequence[chainStep + 1]);
                        }
                        if (chainQueued && player.ActiveMoveName == Current.chain[chainStep + 1].name)
                        { chainStep++; chainQueued = false; }
                        done = chainStep == Current.chain.Length - 1 && !player.IsBusy;
                        break;
                    case "attack": case "toggle": case "dodge": done = !player.IsBusy && entryFrame > 20; break;
                    case "block":
                        if (entryFrame > 100) { player.SetBlockHeld(false); done = true; }
                        break;
                    case "counter":
                        if (!parrySent && player.animationBridge.IsBlockPoseReady)
                        {
                            parrySent = true;
                            if (player.ReceiveDamage(new DamageInfo(counterEnemy.gameObject, counterEnemy.transform.position, 8)) != DamageResult.Parried)
                                throw new InvalidOperationException("Counter fixture failed to parry.");
                            player.SetBlockHeld(false);
                        }
                        if (targetShowcase && counterStarted && player.IsBusy && Current.sequence == "L" && !chainQueued)
                        {
                            chainQueued = player.RequestLight();
                            if (!chainQueued) throw new InvalidOperationException("Counter stomp input rejected.");
                        }
                        done = counterStarted && !player.IsBusy && !player.IsParryCounterProtected;
                        break;
                    case "bowAim": case "bowWalk": case "bowShoot": case "bowFire": case "bowCandidateShoot": case "bowCandidateIdle": case "bowUnequip":
                        if (player.Bow.CurrentPhase == BowCombat.Phase.Aiming)
                        {
                            if (Current.kind == "bowWalk") input.MoveInput(Vector2.up);
                            if (Current.kind == "bowUnequip") player.Bow.CancelAim();
                            if (Current.kind == "bowShoot" || Current.kind == "bowCandidateShoot" || (Current.kind == "bowFire" && player.Bow.FireArrow)) player.Bow.RequestShoot();
                        }
                        if (Current.kind == "bowUnequip") done = !player.Bow.IsActive && entryFrame > 50;
                        else if (Current.kind == "bowAim" || Current.kind == "bowCandidateIdle") done = player.Bow.CurrentPhase == BowCombat.Phase.Aiming && entryFrame > 150;
                        else if (Current.kind == "bowWalk") done = Vector3.Distance(walkStart, player.transform.position) > 1.3f;
                        else
                        {
                            done = arrowSeen && (!player.Bow.IsActive || player.Bow.CurrentPhase == BowCombat.Phase.Drawing) && entryFrame > 50;
                            if (done && idleFrames == 0) player.Bow.Cancel();
                        }
                        break;
                    case "pickup": done = player.Props.Held && entryFrame > 60; break;
                    case "propAim": done = player.Props.CurrentPhase == PlayerPropInteraction.Phase.Aiming && entryFrame > 90; break;
                    case "propWalk":
                        done = player.Props.CurrentPhase == PlayerPropInteraction.Phase.Aiming && Vector3.Distance(walkStart, player.transform.position) > .7f;
                        break;
                    case "propCancel":
                        if (!player.Props.Held || player.Props.IsAiming || player.Props.IsThrowing) throw new InvalidOperationException("Cancelling aim must retain the object without throwing it.");
                        done = entryFrame > 50; break;
                    case "throw": done = !player.Props.IsThrowing && !player.Props.Held && counterEnemy.Health.Current < 10000 && player.GetComponent<CombatCameraShake>().HitFeedbackCount > throwFeedbackBefore && entryFrame > 60; break;
                    case "jump":
                        var movement = player.GetComponent<StarterAssets.ThirdPersonController>();
                        if (player.transform.position.y > origin.y + .15f) jumped = true;
                        // Starter Assets can still be in its landing cooldown after the
                        // fixture resets from a dodge. Keep the request until takeoff.
                        if (jumped) input.JumpInput(false);
                        done = jumped && movement.Grounded && entryFrame > 45;
                        break;
                    case "bow":
                        if (player.Bow.CurrentPhase == BowCombat.Phase.Aiming) player.Bow.RequestShoot();
                        done = arrowSeen && (!player.Bow.IsActive || player.Bow.CurrentPhase == BowCombat.Phase.Drawing) && entryFrame > 50;
                        if (done) player.Bow.Cancel();
                        break;
                }
                if (targetShowcase && done)
                    done = !player.IsBusy && sampleCount == 0 &&
                        (!player.Bow.ProjectilePool || player.Bow.ProjectilePool.ActiveCount == 0);
                if (done) { if (++idleFrames >= (targetShowcase ? 60 : 24)) Next(); } else idleFrames = 0;
                if (entryFrame > 600) throw new InvalidOperationException("Timed out: " + Current.title + "; jumpEnabled=" + player.GetComponent<StarterAssets.ThirdPersonController>().EnableJump + "; grounded=" + player.GetComponent<StarterAssets.ThirdPersonController>().Grounded + "; input=" + input.jump + "; busy=" + player.IsBusy + "; jumped=" + jumped);
            }
            catch (Exception e) { Fail(e); }
        }
        void Next()
        {
            RestoreCounterStyle();
            bool keepHeld = Current?.kind == "pickup" || Current?.kind.StartsWith("prop") == true;
            if (Current != null)
            {
                if (Current.kind == "bowFinishers")
                {
                    player.GetComponent<SimpleCombatControls>().ResetPresses();
                    player.GetComponent<CombatInput>().enabled = false;
                }
                if (Current.move && Current.move.damage > 0 && !Current.sampled) throw new InvalidOperationException("No damage samples: " + Current.title);
                if (Current.sampledWindows != null && Current.sampledWindows.Any(sampled => !sampled)) throw new InvalidOperationException("A strike phase was never sampled: " + Current.title);
                completed.Add(TakeTitle(Current) + " | " + Current.role + (targetShowcase ? " | " + DamageSummary() : ""));
            }
            if (!keepHeld) player.Interrupt();
            player.SetBlockHeld(false); player.Bow.Cancel(); input.MoveInput(Vector2.zero); input.SprintInput(false);
            foreach (var enemy in fixtureEnemies)
                if (enemy) { enemy.gameObject.SetActive(false); Destroy(enemy.gameObject); }
            fixtureEnemies.Clear();
            counterEnemy = null;
            if (demoFire) { Destroy(demoFire); demoFire = null; }
            index = index < 0 ? reviewStartIndex : index + 1;
            if (index >= reviewEndIndex) { Finish(); return; }
            if (previewController && Current.previewClip)
            {
                previewController[previewSourceClip.name] = Current.kind == "attack" ? Current.previewClip : previewSourceClip;
                previewController[previewBowDrawClip.name] = Current.kind == "bowCandidateIdle" ? Current.previewClip : previewBowDrawClip;
                previewController[previewBowShootClip.name] = Current.kind == "bowCandidateShoot" ? Current.previewClip : previewBowShootClip;
            }
            if (focus == "ReviewAll" || Current.kind == "reviewCombo" || Current.kind == "airAttack" || Current.kind == "doubleJump" || Current.kind == "astra" || Current.kind == "dodge" || Current.kind == "jump" || Current.kind == "chargedRise" || Current.kind == "recall" || Current.kind == "basicCast")
                typeof(ShastraCombatController).GetMethod("SetWeaponMode", Private).Invoke(player, new object[] { Current.unarmed });
            Current.sampled = false;
            chapters.Add((frame / 30f).ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + "\t" + TakeTitle(Current) + " / " + Current.role.Split('|')[0]);
            airStarted = doubleJumped = false;
            ResetPosition(); PositionCamera(Current.kind.StartsWith("bow") || Current.kind.StartsWith("prop") || Current.kind == "pickup" || Current.kind == "throw");
            if (Current.kind.StartsWith("bow") || Current.kind.StartsWith("prop") || Current.kind == "pickup" || Current.kind == "throw")
            {
                var main = Camera.main; var brain = main ? main.GetComponent<Unity.Cinemachine.CinemachineBrain>() : null;
                if (brain) brain.enabled = false;
                if (main) main.transform.SetPositionAndRotation(capture.transform.position, Quaternion.LookRotation(forward));
            }
            parrySent = counterStarted = bodyObserved = false; maxInPlaceDrift = 0;
            entryFrame = idleFrames = 0; started = jumped = arrowSeen = posterSaved = false;
        }
        void AddElementalTake(ArrowElement element, string title, string role, string followUp = null, bool unarmed = false)
        {
            entries.Add(new Entry { title = "Bow / " + title, role = role, kind = "bowElement",
                element = element, followUp = followUp, unarmed = unarmed });
        }

        void ElementalFollowUp(ArrowElement element)
        {
            if (Current?.kind == "bowElement" && Current.element == element && chainQueued)
                elementalFollowUpFrame = entryFrame;
        }

        bool AdvanceElementalTake()
        {
            var bow = player.Bow;
            var receiver = counterEnemy.GetComponent<EnemyDamageReceiver>();
            if (!chainQueued && Current.followUp != "hima" && bow.IsCharging && entryFrame >= 69)
                bow.ReleaseCharge(1);

            if (elementalEffectFrame == 0)
            {
                bool observed = Current.element switch
                {
                    ArrowElement.Fire => receiver.IsBurning &&
                        fixtureEnemies.Any(enemy => enemy != counterEnemy && enemy.GetComponent<EnemyDamageReceiver>().IsBurning),
                    ArrowElement.Frost => counterEnemy.IsFrozen,
                    ArrowElement.Radiance => fixtureEnemies.Count(enemy => enemy.IsBlinded) >= 2,
                    ArrowElement.Poison or ArrowElement.Shadow => fixtureEnemies.Any(enemy =>
                        enemy != counterEnemy && enemy.Health.Current < enemy.Health.maximum),
                    _ => counterEnemy.Health.Current < counterEnemy.Health.maximum
                };
                if (!observed) return false;
                elementalEffectFrame = entryFrame;
                if (Current.element == ArrowElement.Radiance) return false;
            }

            if (Current.followUp == null)
                return entryFrame >= elementalEffectFrame + (Current.element == ArrowElement.Radiance ? 100 : 50);
            if (entryFrame >= 450 && elementalFollowUpFrame == 0)
                throw new InvalidOperationException(Current.title + " produced no follow-up; first effect frame " +
                    elementalEffectFrame + ", follow-up requested " + chainQueued + ", " + DamageSummary());
            if (Current.followUp == "hima" && chainStep > 0 && chainStep < Current.sequence.Length)
                AdvanceUnarmedChain();
            if (!chainQueued && entryFrame >= elementalEffectFrame + 6 && !player.IsBusy)
            {
                // Let the first projectile confirm contact, then start the next real combat action.
                if (bow.IsActive) bow.Cancel();
                AimAtFixture();
                chainQueued = Current.followUp switch
                {
                    "quick" => bow.BeginCharge() && bow.ReleaseCharge(0),
                    "agni" => player.RequestRangedCombo(SimpleCombatControls.AgneyastraIndex),
                    _ => player.RequestLight()
                };
                if (chainQueued && Current.followUp == "hima") chainStep = 1;
            }
            return elementalFollowUpFrame > 0 && entryFrame >= elementalFollowUpFrame + 35 &&
                !player.IsBusy && !bow.IsActive;
        }

        void StartEntry()
        {
            bool accepted;
            if (targetShowcase)
            {
                switch (Current.kind)
                {
                    case "arenaLight": case "unarmedChain": case "parashuChain": case "chargedRise": SpawnCounterEnemy(1.2f); break;
                    case "basicCast": case "bowQuick": case "bowCharged": case "bowQuickFire":
                        SpawnCounterEnemy(3.5f); AimAtFixture(); break;
                }
            }
            switch (Current.kind)
            {
                case "basicCast": accepted = player.RequestBasicSpell(); break;
                case "bowFinishers":
                    bowFinisherImpacts = 0;
                    sawVajraBlind = false;
                    var controls = player.GetComponent<SimpleCombatControls>();
                    controls.ResetPresses();
                    player.GetComponent<CombatInput>().enabled = true;
                    SpawnCounterEnemy(4f);
                    if (Current.sequence == SimpleCombatControls.VajraInputs && !Current.group)
                        SpawnFixtureEnemy(counterEnemy.transform.position + right * 1.1f);
                    AimAtFixture();
                    accepted = true;
                    break;
                case "bowElement":
                    elementalEffectFrame = elementalFollowUpFrame = 0;
                    chainStep = 0;
                    chainQueued = false;
                    float distance = Current.followUp == "hima" ? 1.05f :
                        Current.followUp == "melee" ? 1.45f : 3.5f;
                    SpawnCounterEnemy(distance);
                    SpawnFixtureEnemy(counterEnemy.transform.position + right * .95f + forward * .25f);
                    SpawnFixtureEnemy(counterEnemy.transform.position - right * .95f + forward * .25f);
                    AimAtFixture();
                    if (Current.followUp == "hima") accepted = player.RequestRangedCombo(SimpleCombatControls.HimaIndex);
                    else
                    {
                        accepted = player.Bow.BeginCharge();
                        if (accepted) player.Bow.SetShowcaseChargeElement(Current.element);
                    }
                    break;
                case "chargedRise": accepted = player.RequestChargedParashu(); break;
                case "bowTimeStop":
                    chainQueued = false;
                    SpawnCounterEnemy(4f);
                    AimAtFixture();
                    accepted = player.RequestJump();
                    break;
                case "recall":
                    chainQueued = false;
                    SpawnCounterEnemy(3.2f);
                    var main = Camera.main;
                    if (main) main.transform.LookAt(counterEnemy.transform.position + Vector3.up);
                    var recall = player.GetComponent<ParashuRecall>();
                    player.SetBlockHeld(true, allowParry: false);
                    accepted = recall.Throw();
                    break;
                case "bowQuickFire":
                    demoFire = new GameObject("Recording campfire");
                    demoFire.transform.position = player.transform.position + right + Vector3.up * .3f;
                    ArrowProjectile.AddFlame(demoFire.transform).name = "Recording fire flame";
                    typeof(BowCombat).GetField("fires", Private).SetValue(player.Bow, null);
                    goto case "bowQuick";
                case "bowCharged": case "bowQuick":
                    accepted = player.Bow.BeginCharge();
                    break;
                case "arenaLight": case "arenaAir":
                    chainStep = 0;
                    chainQueued = false;
                    accepted = Current.kind == "arenaLight" || player.RequestJump();
                    break;
                case "parashuChain":
                case "unarmedChain":
                    chainStep = 1;
                    chainQueued = false;
                    accepted = player.RequestLight();
                    break;
                case "walkReview": case "sprintReview": input.MoveInput(Current.direction); input.SprintInput(Current.kind == "sprintReview"); accepted = true; break;
                case "reviewCombo":
                    chainStep = 0; accepted = RequestChainInput(Current.sequence[0]);
                    Current.move = (CombatMove)typeof(ShastraCombatController).GetField("active", Private).GetValue(player);
                    break;
                case "airAttack": case "doubleJump": accepted = player.RequestJump(); break;
                case "astra":
                    poundBefore = AstraGroundEffect.PoundCount;
                    rainImpacts = 0;
                    visibleRainImpacts = 0;
                    nagapashaBoundSeen = false;
                    if (Current.astraIndex == PashupatastraAbility.Index)
                    {
                        SpawnCounterEnemy(4f);
                        AimAtFixture();
                        if (targetShowcase && player.TryGetComponent<PashupatastraAbility>(out var ability))
                        {
                            // Each take begins with the ability ready, independent of the prior take.
                            typeof(PashupatastraAbility).GetField("readyAt", Private).SetValue(ability, 0f);
                        }
                    }
                    if (Current.astraIndex == NarayanastraCast.Index || Current.astraIndex == SimpleCombatControls.NagapashaIndex)
                    {
                        SpawnCounterEnemy(3.2f);
                        counterEnemy.target = null;
                        counterEnemy.enabled = true;
                        accepted = player.RequestRangedCombo(Current.astraIndex, SimpleCombatControls.RecipeCharge(Current.astraIndex));
                    }
                    else
                    {
                        if (Current.astraIndex == SimpleCombatControls.BhookampIndex)
                        {
                            SpawnCounterEnemy(1.7f);
                            counterEnemy.target = null;
                            counterEnemy.enabled = true;
                        }
                        else if (Current.astraIndex < SimpleCombatControls.BhookampIndex)
                        {
                            SpawnCounterEnemy(Current.astraIndex == 3 ? 6f : 3.2f);
                            if (Current.astraIndex == 1 || IsBhargavastra)
                            {
                                counterEnemy.target = null;
                                counterEnemy.enabled = true;
                            }
                            if (IsBhargavastra)
                            {
                                var aimCamera = Camera.main;
                                if (aimCamera)
                                {
                                    var aimBrain = aimCamera.GetComponent<Unity.Cinemachine.CinemachineBrain>();
                                    if (aimBrain) aimBrain.enabled = false;
                                    aimCamera.transform.position = player.transform.position - forward * 3 + Vector3.up * 1.6f;
                                    aimCamera.transform.LookAt(counterEnemy.transform.position + Vector3.up * 1.2f);
                                }
                                player.GetComponent<CombatTargeting>().FocusTarget(counterEnemy.Health);
                            }
                        }
                        accepted = player.RequestRangedCombo(Current.astraIndex, SimpleCombatControls.RecipeCharge(Current.astraIndex));
                    }
                    break;
                case "combo":
                    chainStep = 0; chainQueued = false;
                    accepted = RequestChainInput(Current.sequence[0]);
                    break;
                case "attack":
                    input.MoveInput(Current.direction);
                    if (focus != "ReviewAll" && (Current.requested || player.IsUnarmed))
                        accepted = Current.move.heavyAttack ? player.RequestHeavy() : player.RequestLight();
                    else accepted = StartIsolatedMove();
                    input.MoveInput(Vector2.zero);
                    if (accepted && player.ActiveMoveName != Current.move.name) throw new InvalidOperationException("Wrong directional attack selected: " + Current.role);
                    break;
                case "toggle": accepted = player.RequestToggleWeapon(); break;
                case "dodge":
                    var dodgeMotor = player.GetComponent<StarterAssets.ThirdPersonController>();
                    float dodgeYaw = player.transform.eulerAngles.y - dodgeMotor.MovementHeading;
                    Vector3 dodgeInput = Quaternion.Euler(0, dodgeYaw, 0) * new Vector3(Current.direction.x, 0, Current.direction.y);
                    input.MoveInput(new Vector2(dodgeInput.x, dodgeInput.z));
                    accepted = player.RequestDodge();
                    input.MoveInput(Vector2.zero);
                    break;
                case "jump": accepted = player.RequestJump(); break;
                case "block": player.SetBlockHeld(true); accepted = player.IsBlocking; break;
                case "counter":
                    chainQueued = false;
                    if (counterEnemy) { player.SetBlockHeld(false); player.SetBlockHeld(true); accepted = player.IsBlocking; break; }
                    if (focus != "ReviewAll" || targetShowcase)
                    {
                        counterOriginalStyle = player.CurrentStyle;
                        counterFixtureStyle = Instantiate(counterOriginalStyle);
                        counterFixtureStyle.counter = Current.move; counterFixtureStyle.counterAlternative = null;
                        if (player.IsUnarmed) player.unarmedStyle = counterFixtureStyle; else player.weaponStyle = counterFixtureStyle;
                    }
                    SpawnCounterEnemy(1.05f);
                    typeof(ShastraCombatController).GetField("parryReadyAt", Private).SetValue(player, 0f);
                    typeof(ShastraCombatController).GetField("damageProtectedUntil", Private).SetValue(player, 0f);
                    player.SetBlockHeld(true); accepted = player.IsBlocking; break;
                case "bowAim": case "bowWalk": case "bowShoot": case "bowFire": case "bowCandidateShoot": case "bowCandidateIdle": case "bowUnequip":
                    if (Current.kind == "bowFire")
                    {
                        demoFire = new GameObject("Recording campfire"); demoFire.transform.position = player.transform.position + right + Vector3.up * .3f;
                        var flame = ArrowProjectile.AddFlame(demoFire.transform); flame.name = "Recording fire flame";
                        typeof(BowCombat).GetField("fires", Private).SetValue(player.Bow, null);
                    }
                    walkStart = player.transform.position;
                    accepted = player.Bow.BeginDraw(); break;
                case "pickup":
                    demoProp = LightThrowable.Available.FirstOrDefault(p => p && p.name.Contains("rock")) ?? LightThrowable.Available.FirstOrDefault();
                    if (!demoProp) throw new InvalidOperationException("No configured light props in the arena.");
                    demoProp.transform.position = origin + forward * .9f + Vector3.up * .3f;
                    demoProp.Body.position = demoProp.transform.position; demoProp.Body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
                    accepted = player.Props.Interact(); break;
                case "throw":
                    SpawnCounterEnemy(2.8f);
                    throwFeedbackBefore = player.GetComponent<CombatCameraShake>().HitFeedbackCount;
                    if (topDown || targetShowcase)
                    {
                        demoProp = LightThrowable.Available.FirstOrDefault(prop => prop && prop.CanPickup);
                        if (!demoProp)
                        {
                            var fixture = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            fixture.name = "Recording throwable";
                            fixture.transform.localScale = Vector3.one * .42f;
                            demoProp = fixture.AddComponent<LightThrowable>();
                        }
                        demoProp.Body.position = demoProp.transform.position = origin + forward * .8f + right * .25f + Vector3.up * .35f;
                        demoProp.Body.linearVelocity = Vector3.zero;
                        Physics.SyncTransforms();
                        if (!player.Props.Interact()) throw new InvalidOperationException("Recording prop pickup rejected");
                        if (Camera.main) Camera.main.transform.position = origin - forward * 3f + Vector3.up * 1.5f;
                        AimAtFixture();
                    }
                    else if (Camera.main) Camera.main.transform.LookAt(counterEnemy.transform.position + Vector3.up);
                    accepted = player.Bow.RequestShoot(); break;
                case "propAim":
                    if (player.Props.Interact()) throw new InvalidOperationException("Pickup must not release a held object.");
                    accepted = player.Bow.ToggleAim();
                    if (player.Bow.IsActive) throw new InvalidOperationException("Shared aim incorrectly activated the bow while holding an object.");
                    break;
                case "propWalk": walkStart = player.transform.position; input.MoveInput(Vector2.up); accepted = player.Props.IsAiming; break;
                case "propCancel": accepted = player.Bow.ToggleAim(); break;
                case "bow":
                    var bowCamera = Camera.main;
                    var brain = bowCamera ? bowCamera.GetComponent<Unity.Cinemachine.CinemachineBrain>() : null;
                    if (brain) brain.enabled = false;
                    if (bowCamera) bowCamera.transform.SetPositionAndRotation(capture.transform.position, Quaternion.LookRotation(forward));
                    accepted = player.Bow.BeginDraw(); break;
                default: accepted = false; break;
            }
            if (!accepted && Current.kind == "counter" && entryFrame < 75) return;
            if (!accepted) throw new InvalidOperationException("Action rejected: " + Current.title + "; airborne=" + player.IsAirborne + "; devotion=" + player.Devotion.Current + "; guardBroken=" + player.IsGuardBroken + "; busy=" + player.IsBusy);
            started = true;
            actionOrigin = player.transform.position;
            Debug.Log("RECORD ENTRY " + (index + 1) + "/" + entries.Count + ": " + Current.title);
        }
        int throwFeedbackBefore;
        bool RequestChainInput(char button)
        {
            int previous = PlayerPrefs.GetInt("Tapasya.ComboUnlocks.v1", 0);
            try
            {
                PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1", 100);
                return button == 'L' ? player.RequestLight() : player.RequestHeavy();
            }
            finally { PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1", previous); }
        }
        bool AdvanceParashuChain()
        {
            if (chainStep < Current.sequence.Length && entryFrame >= 20)
            {
                var active = (CombatMove)typeof(ShastraCombatController).GetField("active", Private).GetValue(player);
                bool inputReady = chainStep == 1 && active &&
                    (!Current.sequence.EndsWith("D") || player.ActionProgress >= active.comboStart);
                if (chainStep == 2 && active && (string)typeof(ShastraCombatController).GetField("attackSequence", Private).GetValue(player) == "LL")
                    inputReady = Current.sequence[2] != 'S' || player.ActionProgress >= active.comboStart;
                if (chainStep == 3) inputReady = true;
                if (inputReady)
                {
                    if (!player.RequestLight()) throw new InvalidOperationException("Parashu combo input rejected.");
                    chainStep++;
                }
            }
            chainQueued |= player.ActiveMoveName == Current.move.name;
            return chainStep == Current.sequence.Length && chainQueued && !player.IsBusy;
        }

        bool AdvanceUnarmedChain()
        {
            if (chainStep < Current.sequence.Length && entryFrame >= 20)
            {
                if (chainStep == 1)
                {
                    if (!player.RequestLight()) throw new InvalidOperationException("Body hook input rejected.");
                    chainStep++;
                }
                else if ((string)typeof(ShastraCombatController).GetField("attackSequence", Private).GetValue(player) == "LL")
                {
                    var hook = (CombatMove)typeof(ShastraCombatController).GetField("active", Private).GetValue(player);
                    char finisher = Current.sequence[2];
                    if (finisher != 'S' || player.ActionProgress >= hook.comboStart)
                    {
                        if (!player.BeginUnarmedMeleePress()) throw new InvalidOperationException("Unarmed finisher input rejected.");
                        player.ResolveUnarmedMeleePress(finisher == 'H');
                        chainStep++;
                    }
                }
            }
            chainQueued |= player.ActiveMoveName == Current.move.name;
            return chainStep == Current.sequence.Length && chainQueued && !player.IsBusy;
        }

        void SpawnCounterEnemy(float distance)
        {
            Vector3 center = player.transform.position + forward * distance;
            counterEnemy = SpawnFixtureEnemy(center);
            if (Current.kind == "counter") player.GetComponent<CombatTargeting>().FocusTarget(counterEnemy.Health);
            if (!targetShowcase || !Current.group) return;

            bool ranged = Current.kind.StartsWith("bow") || Current.kind == "basicCast" || Current.kind == "astra";
            float spread = ranged ? 1.1f : .68f;
            SpawnFixtureEnemy(center - right * spread + forward * .3f);
            SpawnFixtureEnemy(center + right * spread + forward * .3f);
        }

        EnemyAI SpawnFixtureEnemy(Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab");
            var enemy = Instantiate(prefab, position, Quaternion.LookRotation(-forward)).GetComponent<EnemyAI>();
            enemy.enabled = (targetShowcase || Current.kind == "bowElement") && Current.kind != "arenaAir";
            enemy.target = targetShowcase || Current.kind == "bowElement" ? null : player;
            enemy.Health.maximum = 10000;
            enemy.Health.RestoreFullHealth();
            fixtureEnemies.Add(enemy);
            return enemy;
        }

        string TakeTitle(Entry entry) => !targetShowcase || entry.kind == "dodge" || entry.kind == "bowElement" ? entry.title
            : entry.title + (entry.group ? " / Group" : " / Single target");

        string DamageSummary()
        {
            int hit = fixtureEnemies.Count(enemy => enemy && enemy.Health.Current < enemy.Health.maximum);
            float damage = fixtureEnemies.Sum(enemy => enemy ? enemy.Health.maximum - enemy.Health.Current : 0);
            return $"{hit}/{fixtureEnemies.Count} targets damaged  |  {damage:0.#} total damage";
        }

        void DrawHurtboxes()
        {
            foreach (var enemy in fixtureEnemies)
            {
                if (!enemy || !enemy.TryGetComponent<CharacterController>(out var capsule) ||
                    !capsule.enabled || capsule.GetComponentInParent<IDamageReceiver>() == null) continue;
                var tr = capsule.transform;
                Vector3 scale = tr.lossyScale;
                float radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
                float halfCylinder = Mathf.Max(0, capsule.height * Mathf.Abs(scale.y) * .5f - radius);
                Vector3 center = tr.TransformPoint(capsule.center);
                foreach (float side in new[] { -1f, 1f })
                {
                    var ring = new Vector3[33];
                    for (int i = 0; i < ring.Length; i++)
                    {
                        float angle = i * Mathf.PI / 16;
                        ring[i] = center + tr.up * (side * halfCylinder) +
                            (tr.right * Mathf.Cos(angle) + tr.forward * Mathf.Sin(angle)) * radius;
                    }
                    Draw(ring, HurtboxColor);
                }
                foreach (var axis in new[] { tr.right, tr.forward })
                {
                    var outline = new Vector3[35];
                    for (int i = 0; i < 17; i++)
                    {
                        float angle = i * Mathf.PI / 16;
                        Vector3 offset = axis * (Mathf.Cos(angle) * radius);
                        Vector3 top = tr.up * (halfCylinder + Mathf.Sin(angle) * radius);
                        outline[i] = center + offset + top;
                        outline[i + 17] = center - offset - top;
                    }
                    outline[34] = outline[0];
                    Draw(outline, HurtboxColor);
                }
            }
        }

        void CounterBegan()
        {
            if (Current?.kind != "counter") return;
            counterStarted = true;
            var expected = Current.move;
            Current.move = (CombatMove)typeof(ShastraCombatController).GetField("active", Private).GetValue(player);
            if (Current.move != expected) throw new InvalidOperationException("Wrong counter in recording");
            var clip = Current.move.animationClip ? Current.move.animationClip : ClipFor(Current.move.stateName);
            if (focus != "ReviewAll") Current.title = Path.GetFileName(AssetDatabase.GetAssetPath(clip));
            Current.role += " | Clip: " + clip.name;
            Current.sampledWindows = new bool[1 + (Current.move.additionalDamageWindows?.Length ?? 0)];
            Current.savedWindows = new bool[Current.sampledWindows.Length];
        }
        void AimAtFixture()
        {
            player.GetComponent<CombatTargeting>().FocusTarget(counterEnemy.Health);
            var camera = Camera.main;
            if (camera) camera.transform.LookAt(counterEnemy.transform.position + Vector3.up);
        }
        void LateUpdate()
        {
            if (!ready || finished) return;
            try
            {
                if (Time.frameCount <= observedFrame) return;
                observedFrame = Time.frameCount;
                PositionCamera(Current?.kind.StartsWith("bow") == true || Current?.kind.StartsWith("prop") == true || Current?.kind == "pickup" || Current?.kind == "throw");
                if (focus == "RangedRevision") ValidateSharedReleaseUI();
                if (focus != "FullCombat" && focus != "ReviewAll" && Current?.move && Current.move.inPlace && player.IsBusy)
                {
                    var body = player.animationBridge.animator.rootPosition;
                    if (!bodyObserved) { inPlaceBodyStart = body; bodyObserved = true; }
                    var delta = body - inPlaceBodyStart; delta.y = 0;
                    maxInPlaceDrift = Mathf.Max(maxInPlaceDrift, delta.magnitude);
                    if (Vector3.Distance(new Vector3(actionOrigin.x, 0, actionOrigin.z), new Vector3(player.transform.position.x, 0, player.transform.position.z)) > .01f || maxInPlaceDrift > .03f)
                        throw new InvalidOperationException("The stationary attack moved horizontally.");
                }
                heading.text = Current == null ? "ATTACK ANIMATION / HITBOX REVIEW" : TakeTitle(Current);
                float shownProgress = player.ActionProgress;
                if (Current?.kind.StartsWith("bow") == true) shownProgress = player.Bow.AnimationProgress;
                else if (Current?.kind == "throw" || Current?.kind.StartsWith("prop") == true) shownProgress = player.Props.AnimationProgress;
                detail.text = Current == null ? "Every assigned melee move, then simple unarmed actions and archery" : Current.role + $"  |  clip progress {shownProgress:P0}";
                status.text = sampleCount > 0 ? $"HITBOX ACTIVE  /  DAMAGE {frameDamage:0}  /  {sampleCount} physics samples"
                    : Current?.kind == "astra" && Current.astraIndex == NarayanastraCast.Index
                        ? "DIRECT TARGET DAMAGE / NO PHYSICS HITBOX"
                        : "HITBOX CLOSED";
                status.color = sampleCount > 0 ? new Color(1, .3f, .25f) : new Color(.7f, .75f, .8f);
                footer.text = $"{Mathf.Max(0, index + 1):00} / {entries.Count:00}  |  1x SPEED{(IsBhargavastra ? " / ARROW RAIN VIEW" : "")}  |  RED = active damage volumes  |  {frame / 30f:0.0}s";
                if (targetShowcase && Current != null)
                {
                    if (fixtureEnemies.Count > 0) detail.text += "\n" + DamageSummary();
                    footer.text = $"{index + 1:00} / {entries.Count:00}  |  RED = attack hitbox  /  CYAN = damageable collider  |  {(frame + showcaseFrameOffset) / 30f:0.0}s";
                    DrawHurtboxes();
                }
                Canvas.ForceUpdateCanvases(); capture.Render();
                var old = RenderTexture.active; RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); pixels.Apply(); RenderTexture.active = old;
                if (!encoder.AddFrame(pixels)) throw new InvalidOperationException("Encoder rejected frame " + frame);
                if (!string.IsNullOrEmpty(focus) && focus != "ReviewAll" && player.IsBusy && Mathf.FloorToInt(player.ActionProgress * 20) > poseStep)
                {
                    poseStep = Mathf.FloorToInt(player.ActionProgress * 20);
                    File.WriteAllBytes(Folder + "/pose-" + poseStep.ToString("D2") + ".png", pixels.EncodeToPNG());
                }
                if ((!posterSaved && Current != null && (sampleCount > 0 || (started && entryFrame >= 45 && Current.kind != "jump") || (Current.kind == "jump" && jumped))) || frame == 15)
                {
                    File.WriteAllBytes(Folder + "/sample-" + index.ToString("D2") + ".png", pixels.EncodeToPNG());
                    posterSaved = true;
                }
                events.WriteLine($"{frame},{index},{player.ActionProgress:F4},{sampleCount},{player.transform.position.y:F3}");
                foreach (var line in lines) line.enabled = false;
                lineCount = sampleCount = 0; frameDamage = 0;
                if (++frame % 120 == 0)
                {
                    events.Flush();
                    File.WriteAllText(Folder + "/progress.txt", $"{frame} frames; {index + 1}/{entries.Count}: {Current?.title}\n" +
                        $"Bow={player.Bow.CurrentPhase} progress={player.Bow.AnimationProgress:F3}; move={input.move}; pos={player.transform.position}; walkStart={walkStart}; movementSpeed={player.GetComponent<StarterAssets.ThirdPersonController>().MoveSpeed}; lock={player.LocksMovement}");
                }
            }
            catch (Exception e) { Fail(e); }
        }
        void Box(Vector3 center, Quaternion rotation, Vector3 half)
        {
            if (!ready || finished) return;
            sampleCount++; totalSamples++; if (Current != null) Current.sampled = true;
            drawDamage = Current?.move ? Current.move.damage : 0; frameDamage = Mathf.Max(frameDamage, drawDamage);
            if (Current?.move && Current.sampledWindows != null)
            {
                float p = player.ActionProgress;
                if (p >= Current.move.hitStart && p <= Current.move.hitEnd + .02f) Current.sampledWindows[0] = true;
                for (int i = 0; i < (Current.move.additionalDamageWindows?.Length ?? 0); i++)
                {
                    var window = Current.move.additionalDamageWindows[i];
                    if (p >= window.start && p <= window.end + .02f) Current.sampledWindows[i + 1] = true;
                }
            }
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++) corners[i] = center + rotation * new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
            int[] path = { 0, 1, 3, 2, 0, 4, 5, 1, 5, 7, 3, 7, 6, 2, 6, 4 };
            Draw(path.Select(i => corners[i]).ToArray());
        }
        void GroundArea(Vector3 center, float radius, float damage)
        {
            if (!ready || finished || Current == null) return;
            Current.sampled = true;
            sampleCount++; totalSamples++; drawDamage = damage; frameDamage = Mathf.Max(frameDamage, damage); arrowSeen = true;
            for (int axis = 0; axis < 3; axis++)
            {
                var points = new Vector3[49];
                for (int i = 0; i <= 48; i++)
                {
                    float angle = i * Mathf.PI * 2 / 48;
                    var v = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius;
                    points[i] = center + (axis == 0 ? v : axis == 1 ? new Vector3(v.x, 0, v.y) : new Vector3(0, v.x, v.y));
                }
                Draw(points);
            }
        }
        void AstraSweep(Vector3 a, Vector3 b, float radius, float damage) { Arrow(a, b, radius, damage); }
        void BowFinisherImpact(Vector3 center, float radius, float damage)
        {
            if (Current?.kind != "bowFinishers") return;
            bowFinisherImpacts++;
            GroundArea(center, radius, damage);
        }
        void RainImpact(Vector3 point, float radius, float damage)
        {
            if (Current?.kind != "astra" || Current.astraIndex != 3) return;
            rainImpacts++;
            Vector3 projected = capture.WorldToViewportPoint(point);
            if (projected.z > 0 && projected.x >= 0 && projected.x <= 1 && projected.y >= 0 && projected.y <= 1)
                visibleRainImpacts++;
            GroundArea(point, radius, damage);
        }
        void WaveVolume(Vector3 center, Quaternion rotation, Vector3 half, float damage)
        { drawDamage = damage; Box(center, rotation, half); frameDamage = Mathf.Max(frameDamage, damage); }
        void Arrow(Vector3 a, Vector3 b, float radius, float damage)
        {
            if (!ready || finished || Current == null || (!Current.kind.StartsWith("bow") && Current.kind != "astra" && Current.kind != "basicCast" && Current.kind != "recall")) return;
            arrowSeen = true; sampleCount++; totalSamples++;
            drawDamage = damage; frameDamage = Mathf.Max(frameDamage, damage);
            Vector3 axis = (b - a).normalized;
            Vector3 u = Vector3.Cross(axis, Vector3.up).normalized * radius;
            if (u.sqrMagnitude < .0001f) u = Vector3.right * radius;
            Vector3 v = Vector3.Cross(axis, u).normalized * radius;
            for (int end = 0; end < 2; end++)
            {
                var points = new Vector3[17];
                for (int i = 0; i <= 16; i++) points[i] = (end == 0 ? a : b) + u * Mathf.Cos(i * Mathf.PI / 8) + v * Mathf.Sin(i * Mathf.PI / 8);
                Draw(points);
            }
            Draw(new[] { a + u, b + u }); Draw(new[] { a - u, b - u });
            Draw(new[] { a + v, b + v }); Draw(new[] { a - v, b - v });
        }
        void Draw(Vector3[] points, Color? color = null)
        {
            if (lineCount >= lines.Count)
            {
                var line = new GameObject("Actual physics query").AddComponent<LineRenderer>(); line.transform.SetParent(transform);
                line.sharedMaterial = lineMaterial; line.useWorldSpace = true; line.widthMultiplier = .018f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
                lines.Add(line);
            }
            var current = lines[lineCount++]; current.enabled = true; current.positionCount = points.Length; current.SetPositions(points);
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color ?? Color.Lerp(new Color(1, .23f, .2f), new Color(.32f, .008f, .008f), Mathf.InverseLerp(10, 60, drawDamage)));
            current.SetPropertyBlock(properties);
        }
        void PropCollider(Collider collider, float damage)
        {
            if (!ready || finished || Current?.kind != "throw") return;
            drawDamage = damage; frameDamage = Mathf.Max(frameDamage, damage); sampleCount++; totalSamples++;
            Vector3 center, half; Quaternion rotation;
            if (collider is BoxCollider box) { center = box.transform.TransformPoint(box.center); half = Vector3.Scale(box.size * .5f, box.transform.lossyScale); rotation = box.transform.rotation; }
            else { center = collider.bounds.center; half = collider.bounds.extents; rotation = Quaternion.identity; }
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++) corners[i] = center + rotation * new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
            Draw(new[] { 0, 1, 3, 2, 0, 4, 5, 1, 5, 7, 3, 7, 6, 2, 6, 4 }.Select(i => corners[i]).ToArray());
        }
        void CreateOverlay()
        {
            var canvas = new GameObject("Recording captions", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = capture; canvas.planeDistance = .3f;
            canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvas.GetComponent<CanvasScaler>().referenceResolution = new Vector2(Width, Height);
            heading = Caption(canvas.transform, 30, new Vector2(30, -22), new Vector2(1220, 45));
            detail = Caption(canvas.transform, 19, new Vector2(30, -69), new Vector2(1220, 72));
            status = Caption(canvas.transform, 22, new Vector2(30, -148), new Vector2(1220, 35));
            footer = Caption(canvas.transform, 16, new Vector2(30, -676), new Vector2(1220, 30));
        }
        Text Caption(Transform parent, int size, Vector2 position, Vector2 dimensions)
        {
            var text = new GameObject("Caption", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow)).GetComponent<Text>();
            text.transform.SetParent(parent, false); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size; text.color = Color.white; text.alignment = TextAnchor.UpperLeft;
            text.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
            var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = dimensions;
            return text;
        }
        void Finish()
        {
            RestoreShowcaseUnlocks();
            if (focus == "RangedRevision" && (!sawBowReleaseUI || !sawObjectReleaseUI)) throw new InvalidOperationException("The shared shoot/throw HUD was not verified in both modes.");
            finished = true; encoder?.Dispose(); encoder = null; events?.Dispose(); events = null;
            File.WriteAllLines(Folder + "/chapters.tsv", chapters);
            File.WriteAllText(Folder + "/verification.txt", $"PASS: {completed.Count}/{reviewEndIndex - reviewStartIndex} actions completed; {frame} advancing gameplay frames; {totalSamples} actual damage query samples.\n" + string.Join("\n", completed));
            Debug.Log("ALL ATTACKS PASS: " + completed.Count + " entries, " + frame + " frames.");
            File.WriteAllLines(Folder + "/animations.tsv", entries.Select(e => TakeTitle(e) + "\t" + e.role + "\t" + (e.move ? AssetDatabase.GetAssetPath(e.move) : e.kind)));
            File.WriteAllLines(Folder + "/attack-table.md", attackTable);
            Time.captureFramerate = 0; Time.timeScale = 1;
            if (Application.isBatchMode) EditorApplication.Exit(0); else EditorApplication.isPlaying = false;
        }
        void ValidateSharedReleaseUI()
        {
            bool bowReady = Current?.kind == "bowAim" && player.Bow.CurrentPhase == BowCombat.Phase.Aiming;
            bool propReady = Current?.kind == "propAim" && player.Props.CurrentPhase == PlayerPropInteraction.Phase.Aiming;
            if (!bowReady && !propReady) return;
            var root = FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None)
                .Select(d => d.rootVisualElement).FirstOrDefault(r => r.Q<UnityEngine.UIElements.VisualElement>("shootButton") != null);
            if (root == null) throw new InvalidOperationException("Gameplay HUD missing.");
            var button = root.Q<UnityEngine.UIElements.VisualElement>("shootButton");
            if (button.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None || !button.enabledSelf) return;
            var label = root.Q<UnityEngine.UIElements.Label>("shootLabel");
            var icon = button.Q<Tapasya.UI.CombatIcon>();
            if (bowReady) { sharedReleaseBounds = button.worldBound; sawBowReleaseUI = true; }
            else
            {
                if (!sawBowReleaseUI || Vector2.Distance(button.worldBound.position, sharedReleaseBounds.position) > .5f)
                    throw new InvalidOperationException("Throw must use the arrow release button's position.");
                if (label.text != "THROW" || icon == null || icon.Symbol != "throw") throw new InvalidOperationException("Shared release button did not switch its label/icon to THROW.");
                sawObjectReleaseUI = true;
            }
        }
        void WriteAttackTable()
        {
            if (focus == "ReviewAll")
            {
                attackTable.Add("# Current Arena attacks");
                attackTable.Add("");
                attackTable.AddRange(entries.Select(e => "- " + TakeTitle(e) + " — " + e.role));
                File.WriteAllLines(Folder + "/attack-table.md", attackTable);
                return;
            }
            attackTable.Clear();
            attackTable.Add("# Attack controls and animation frames");
            attackTable.Add("");
            attackTable.Add("Default keyboard/mouse controls: L = left mouse; H = E; guard = right mouse; R equips/sheathe axe. Direction keys are held with the attack. Combo finishers require their upgrade unlock. Frame counts are source animation frames (duration × source FPS), with playback duration shown separately; video is 30 FPS. Counter variants are selected automatically after a successful timed guard. The review isolates assigned combo finishers and counter variants to make every animation visible.");
            attackTable.Add("");
            attackTable.Add("| Mode / move | Key sequence | Animation | Source frames | Source FPS | Playback seconds |");
            attackTable.Add("|---|---|---|---:|---:|---:|");
            foreach (var e in entries)
            {
                string keys = e.kind == "counter" ? "RMB just before impact → automatic counter variant"
                    : e.kind == "block" ? "Hold RMB" : e.kind == "toggle" ? "R"
                    : e.kind == "dodge" ? "Left Ctrl" : e.kind == "jump" ? "Space"
                    : e.kind == "pickup" ? "F near light object" : e.kind == "throw" ? "F pickup → Q aim → T throw"
                    : e.kind == "propAim" || e.kind == "propCancel" ? "Q" : e.kind == "propWalk" ? "Q, hold W"
                    : e.kind == "bowAim" ? "Q" : e.kind == "bowWalk" ? "Q, hold W"
                    : e.kind == "bowFire" ? "Q near fire, then T" : e.kind == "bowUnequip" ? "Q aim, then Q again / Escape" : e.kind.StartsWith("bow") ? "Q → T"
                    : e.move && e.move.heavyAttack ? "E" : "LMB";
                if (e.kind == "reviewCombo") keys = e.sequence;
                if (e.kind == "airAttack") keys = "Jump, then airborne attack (isolated strike)";
                if (e.kind == "doubleJump") keys = "Space, then Space while airborne";
                if (e.kind == "astra") keys = string.Join(" > ", SimpleCombatControls.ComboRecipes[e.astraIndex]
                    .Select(input => input == 'P' ? "ATTACK" : input == 'B' ? "SHOOT" : "CAST"));
                if (e.direction != Vector2.zero) keys = (e.direction == Vector2.up ? "W" : e.direction == Vector2.down ? "S" : e.direction == Vector2.left ? "A" : "D") + " + " + keys;
                if (e.kind == "attack" && !e.unarmed)
                {
                    var comboKeys = (player.weaponStyle.attackCombos ?? Array.Empty<ShastraCombatController.AttackCombo>())
                        .Where(c => ShastraCombatController.IsAllowedCombo(c) && c.moves.Last() == e.move)
                        .Select(c => string.Join(" → ", c.sequence.Select(k => k == 'L' ? "LMB" : "E"))).Distinct().ToArray();
                    if (comboKeys.Length > 0) keys = (e.requested ? keys + " / " : "") + string.Join(" / ", comboKeys) + " (unlocked)";
                    else if (!e.requested && e.role.Contains(" / Light ")) keys = "Assigned legacy slot; no distinct input in current combo router";
                }
                string state = e.move ? e.move.stateName : e.state;
                var clip = e.move && e.move.animationClip ? e.move.animationClip :
                    string.IsNullOrEmpty(state) ? null : ClipFor(state);
                float speed = e.move ? e.move.playbackSpeed : 1;
                if (e.kind.StartsWith("bow")) speed = Resources.Load<CombatMove>(e.kind == "bowAim" || e.kind == "bowWalk" ? "Archery/Draw" : "Archery/Shoot").playbackSpeed;
                attackTable.Add($"| {e.role.Split('|')[0].Trim()} | {keys} | {(clip ? clip.name : state)} | {(clip ? Mathf.RoundToInt(clip.length * clip.frameRate).ToString() : "—")} | {(clip ? clip.frameRate.ToString("0.##") : "—")} | {(clip ? (clip.length / Mathf.Max(.01f, speed)).ToString("0.000") : "—")} |");
            }
            File.WriteAllLines(Folder + "/attack-table.md", attackTable);
        }
        void Fail(Exception e)
        {
            RestoreShowcaseUnlocks();
            finished = true; encoder?.Dispose(); encoder = null; events?.Dispose(); events = null;
            Directory.CreateDirectory(Folder); File.WriteAllText(Folder + "/verification.txt", "FAIL: " + e);
            Debug.LogException(e); Time.captureFramerate = 0; Time.timeScale = 1;
            if (Application.isBatchMode) EditorApplication.Exit(1); else EditorApplication.isPlaying = false;
        }
        void OnDestroy()
        {
            RestoreShowcaseUnlocks();
            RestoreCounterStyle();
            if (previewController)
            {
                if (player && player.animationBridge && player.animationBridge.animator)
                {
                    player.animationBridge.PreviewAnimatorOverride = false;
                    player.animationBridge.animator.runtimeAnimatorController = previewOriginalController;
                }
                Destroy(previewController);
            }
            encoder?.Dispose(); events?.Dispose();
            if (player && player.hitbox)
            {
                player.hitbox.DebugSampledVolume -= Box;
                player.hitbox.DebugGroundImpact -= GroundArea;
            }
            ArrowProjectile.DebugSweep -= Arrow;
            ArrowProjectile.DebugRainImpact -= RainImpact;
            ParashuRecall.DebugSweep -= Arrow;
            AstraSphere.DebugSweep -= AstraSweep;
            SlashingWave.DebugVolume -= WaveVolume;
            AstraGroundEffect.DebugDamageArea -= GroundArea;
            HimaSnowBurst.DebugDamageArea -= GroundArea;
            VarunaSurge.DebugParticleHit -= GroundArea;
            PashupatastraAbility.DebugSweep -= AstraSweep;
            BowArrowImpact.DebugDamageArea -= BowFinisherImpact;
            ArrowElementImpact.DebugFollowUp -= ElementalFollowUp;
            LightThrowable.DebugCollider -= PropCollider;
            if (player) player.onCounterStarted.RemoveListener(CounterBegan);
            if (target) { target.Release(); Destroy(target); } if (pixels) Destroy(pixels); if (lineMaterial) Destroy(lineMaterial);
            if (mainCamera && previewTarget) { mainCamera.targetTexture = previousMainTarget; mainCamera.cullingMask = previousMainMask; }
            if (previewTarget) { previewTarget.Release(); Destroy(previewTarget); }
            Time.captureFramerate = 0; Time.timeScale = 1;
        }
        void RestoreCounterStyle()
        {
            if (!counterFixtureStyle || !player) return;
            if (counterOriginalStyle.unarmed) player.unarmedStyle = counterOriginalStyle; else player.weaponStyle = counterOriginalStyle;
            Destroy(counterFixtureStyle); counterFixtureStyle = null;
        }
        void RestoreShowcaseUnlocks()
        {
            if (!showcaseUnlocks) return;
            PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1", previousComboUnlocks);
            showcaseUnlocks = false;
        }
    }
}
#endif
