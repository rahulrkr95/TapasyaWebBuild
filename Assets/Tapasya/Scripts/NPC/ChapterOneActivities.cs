using System;
using System.Collections;
using System.Linq;
using Tapasya.Audio;
using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.NPC
{
    public sealed class ChapterOneActivities : MonoBehaviour
    {
        static readonly Vector2[] BridgeRoute = { new(25, 12), new(35, 12), new(44, 12) };
        static readonly Vector2[] CalfTrail = { new(11, -32), new(0, -33), new(-2, -18), new(7, -10), new(18, -7), new(23, 3) };
        static readonly Vector2[] Herbs = { new(5, 41), new(28, 82), new(12, 63) };
        static readonly Vector2 Clearing = new(7, 55), Entrance = new(7, 49);
        static readonly Vector2 LessonLine = new(-9, 23), LessonTarget = new(-10, 30);
        static readonly Vector2 BrothersPost = new(-4, 18), JamadagniPost = new(-12, -6);
        static readonly Vector2 Crossing = new(65, 39), CrossingExit = new(58, 50);
        readonly EnemyAI[] enemies = new EnemyAI[3];
        readonly ChapterOneClayTarget[] targets = new ChapterOneClayTarget[3];
        readonly Transform[] tracks = new Transform[CalfTrail.Length];
        ChildhoodStoryScene story;
        ChapterOneQuests journal;
        ShastraCombatController fighter;
        Transform player, calf;
        GameObject routeFlag, crossingFlag;
        GameObject looseRock, ritualWood;
        Material markerMaterial, clayMaterial;
        EnemyAI tigerPrefab;
        NpcObjective challenge;
        Vector3 calfHome;
        Vector3 checkpoint;
        int bridgeIndex, calfStep, calfTrailIndex, score;
        bool escorting, encounterStarted, revealing, retrying, challengeActive;
        float challengeRemaining, nextRock, nextPractice;
        int restoredStage;
        string restoredPlayer;
        Renderer lessonTarget;
        Transform timeTarget;
        Renderer timeTargetRenderer;
        Material timeStopMaterial;
        GameObject brothersPost, jamadagniPost;
        float timeTargetPhase, stoppedUntil;
        string timeShotProfile;
        public bool EncounterInProgress => encounterStarted && EncounterPending;
        public bool CrossingComplete => journal.Count("wind-crossing") > 0 || journal.Count("summit") > 0;

        public void Initialize(ChildhoodStoryScene owner, ChapterOneQuests quests, NpcInteractor interactor, ShastraCombatController combat)
        {
            story = owner;
            journal = quests;
            fighter = combat;
            player = interactor.transform;
            checkpoint = Ground(Entrance) + Vector3.up * .2f;
            markerMaterial = MakeMaterial(new Color(.82f, .68f, .35f));
            clayMaterial = MakeMaterial(new Color(.64f, .23f, .11f));
            tigerPrefab = Resources.Load<EnemyAI>("Tiger");

            Mark("Water for Renuka", Ground(-27, -10), "introduction", "water-drawn", "Draw water for Renuka",
                () => journal.Count("meet-renuka") > 0 && journal.Count("water-drawn") == 0);
            BuildCalf();
            routeFlag = Shape("Bridge training marker", PrimitiveType.Cylinder, BridgePoint(BridgeRoute[0]),
                new Vector3(.8f, .05f, .8f), markerMaterial);
            routeFlag.SetActive(false);
            for (int i = 0; i < targets.Length; i++) BuildTarget(i);
            brothersPost = BuildPracticePost("Brothers’ strike post", BrothersPost, false, "brother-strike");
            jamadagniPost = BuildPracticePost("Jamadagni’s timing post", JamadagniPost, true, "jamadagni-strike");
            challenge = Mark("Moving target challenge", Ground(44, 12), null, null, "Start moving-target challenge",
                () => journal.IsComplete("training") && !challengeActive,
                StartChallenge);
            for (int i = 0; i < Herbs.Length; i++)
            {
                int index = i;
                string[] names = { "Search the forest trail", "Search behind the waterfall", "Gather the herb beyond the clearing" };
                Mark("Sacred herb " + (i + 1), Ground(Herbs[i]), "gathering", "herbs", names[i],
                    () => NextHerb == index, source: "childhood/herb/" + index);
            }
            Mark("Waterfall overlook", Ground(25, 90), "exploration", "forest-clearing", "Look back over the valley",
                () => true, () => Reflect("forest-clearing", "A quiet ledge above the waterfall."));
            var banyan = FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .FirstOrDefault(item => item.name.StartsWith("Ancient Banyan", StringComparison.Ordinal));
            Vector3 banyanSpot = banyan ? Ground(banyan.position.x + 3, banyan.position.z) : Ground(-9, 5);
            Mark("The banyan story", banyanSpot, null, null, "Listen beneath the banyan", () => true,
                () => StartCoroutine(story.Shot(banyanSpot, journal.IsComplete("training") ?
                    "Elder brother\nFather used to send me across that bridge too. You handled the bow better than I did." :
                    "Elder brother\nWhen the river rose one year, we slept here among the banyan roots.", 4f)));
            Vector3 temple = Ground(0, -4);
            var bell = Shape("Shiva Temple bell", PrimitiveType.Sphere, temple + Vector3.up * 1.85f,
                new Vector3(.5f, .52f, .5f), markerMaterial);
            var clapper = Shape("Bell clapper", PrimitiveType.Sphere, temple + Vector3.up * 1.53f,
                new Vector3(.1f, .18f, .1f), clayMaterial);
            clapper.transform.SetParent(bell.transform, true);
            Mark("Ring the temple bell", temple, null, null, "Ring the temple bell", () => true,
                () => StartCoroutine(RingBell(bell.transform)));
            crossingFlag = Shape("Wind crossing", PrimitiveType.Cylinder, Ground(Crossing),
                new Vector3(.8f, .05f, .8f), markerMaterial);
            looseRock = Shape("Loose mountain stone", PrimitiveType.Sphere, Ground(Crossing),
                new Vector3(.55f, .4f, .45f), clayMaterial);
            crossingFlag.SetActive(false);
            looseRock.SetActive(false);
            Mark("Mountain reflection", Ground(74, 64), "meditation", "rest", "Rest and look down the valley",
                () => true, () => Reflect("rest", "The valley is quiet from here."));
            var woodPoint = Ground(88, 94);
            var woodMarker = Mark("Ritual wood", woodPoint, "ritual", "ritual-wood", "Place the wood at the Havan Kund",
                () => journal.Count("ritual-wood") == 0);
            ritualWood = new GameObject("Placed ritual wood");
            ritualWood.transform.SetParent(transform, false);
            for (int i = 0; i < 3; i++)
            {
                var wood = Shape("Wood bundle", PrimitiveType.Cylinder, woodPoint + new Vector3(i * .16f - .16f, .15f, .3f),
                    new Vector3(.15f, .46f, .15f), clayMaterial);
                wood.transform.rotation = Quaternion.Euler(90, -30, 0);
                wood.transform.SetParent(ritualWood.transform, true);
            }
            ritualWood.SetActive(journal.Count("ritual-wood") > 0);
            woodMarker.range = 3.6f;

            Mark("Bhargavastra firing line", Ground(LessonLine), "ascent", "bhargavastra-cast", "Cast Bhargavastra at the practice ground",
                () => LessonPending, PracticeBhargavastra);
            lessonTarget = Shape("Bhargavastra impact marker", PrimitiveType.Cylinder,
                Ground(LessonTarget) + Vector3.up * .05f, new Vector3(2, .03f, 2), clayMaterial).GetComponent<Renderer>();
            lessonTarget.enabled = false;
            timeTarget = Shape("Moving time practice target", PrimitiveType.Sphere,
                Ground(LessonTarget) + Vector3.up * 1.35f, new Vector3(1.15f, 1.1f, .45f), markerMaterial, true).transform;
            timeTargetRenderer = timeTarget.GetComponent<Renderer>();
            timeStopMaterial = Resources.Load<Material>("Archery/Time Stop Stone");
            var receiver = timeTarget.gameObject.AddComponent<ChapterOneClayTarget>();
            receiver.Archer = player.gameObject;
            receiver.TimeArrowHit = StopPracticeTarget;
            timeTarget.gameObject.SetActive(false);
            Mark("Kālastambhanāstra firing line", Ground(LessonLine), "ascent", "kalastambhanastra-cast",
                "Cast Kālastambhanāstra at the moving target", () => TimeLessonPending, PracticeTimeArrow);
            restoredStage = journal.Stage;
            restoredPlayer = Tapasya.TechTree.TechProgression.ActivePlayerId;
            if (journal.Count("clearing-checkpoint") > 0 && EncounterPending) story.MovePlayer(checkpoint);
        }

        bool EncounterPending => journal.IsActive("gathering") && journal.Count("herbs") >= 2 && journal.Count("guardian") == 0;
        int NextHerb => !journal.IsActive("gathering") || journal.Count("forest-request") == 0 || EncounterPending
            ? -1 : journal.Count("herbs");
        bool CalfPending => journal.IsActive("chores") && journal.Count("water") > 0 && journal.Count("cows") == 0;
        bool BrothersPractice => journal.IsActive("training") && journal.Count("meet-brother") > 0 && journal.Count("brother-strike") < 2;
        bool JamadagniPractice => journal.IsActive("training") && journal.Count("jamadagni-unarmed") > 0 && journal.Count("jamadagni-strike") == 0;
        bool BridgePending => journal.IsActive("training") && journal.Count("jamadagni-strike") > 0 && journal.Count("training-route") == 0;
        bool LessonPending => journal.IsActive("ascent") && journal.Count("bhargavastra-lesson") > 0 &&
            journal.Count("bhargavastra-cast") == 0;
        bool TimeLessonPending => journal.IsActive("ascent") && journal.Count("kalastambhanastra-lesson") > 0 &&
            journal.Count("kalastambhanastra-cast") == 0;
        bool TrialPending => journal.IsActive("training") && journal.Count("training-route") > 0;

        void Update()
        {
            if (!player || story.InCinematic || Time.timeScale <= 0) return;
            string activeProfile = Tapasya.TechTree.TechProgression.ActivePlayerId;
            if (activeProfile != restoredPlayer || journal.Stage < restoredStage)
            {
                restoredPlayer = activeProfile;
                bridgeIndex = calfTrailIndex = 0;
                escorting = challengeActive = false;
                if (calf) calf.position = Ground(CalfTrail[CalfTrail.Length - 1]);
                ClearEncounter();
                encounterStarted = false;
            }
            restoredStage = journal.Stage;
            UpdateCalf();
            UpdateTraining();
            UpdateEncounter();
            lessonTarget.enabled = LessonPending;
            brothersPost.SetActive(BrothersPractice);
            jamadagniPost.SetActive(JamadagniPractice);
            UpdateTimeTarget();
            ritualWood.SetActive(journal.Count("ritual-wood") > 0);
            UpdateCrossing();
        }

        void BuildCalf()
        {
            calfHome = Ground(11, -27);
            var adult = GameObject.Find("Ashram cow 1");
            if (adult)
            {
                calf = Instantiate(adult, transform).transform;
                calf.name = "Ashram calf";
                calf.localScale *= .6f;
                foreach (var collider in calf.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                foreach (var animator in calf.GetComponentsInChildren<Animator>()) animator.applyRootMotion = false;
            }
            else calf = Shape("Ashram calf", PrimitiveType.Capsule, calfHome, new Vector3(.45f, .45f, .7f), clayMaterial).transform;
            calf.position = journal.Count("cows") > 0 ? calfHome : Ground(CalfTrail[CalfTrail.Length - 1]);
            for (int i = 0; i < tracks.Length; i++)
            {
                Vector3 position = Ground(CalfTrail[i]);
                var print = Shape("Calf hoofprints", PrimitiveType.Cylinder, position + new Vector3(-.13f, .025f, 0),
                    new Vector3(.17f, .024f, .32f), markerMaterial);
                Shape("Paired hoofprint", PrimitiveType.Cylinder, position + new Vector3(.13f, .025f, .19f),
                    new Vector3(.17f, .024f, .32f), markerMaterial).transform.SetParent(print.transform, true);
                tracks[i] = print.transform;
            }
            Mark("Call to the calf", calf.position, null, null, "Call the calf",
                () => CalfPending && !escorting, () => { escorting = true; calfStep = CalfTrail.Length - 2; });
        }

        void UpdateCalf()
        {
            foreach (var track in tracks) track.gameObject.SetActive(CalfPending && !escorting);
            if (CalfPending && !escorting && calfTrailIndex < CalfTrail.Length - 1 && Near(Ground(CalfTrail[calfTrailIndex]), 3.5f))
                calfTrailIndex++;
            calf.gameObject.SetActive(CalfPending || journal.Count("cows") > 0);
            if (journal.Count("cows") > 0 && Near(calf.position, 5f))
            {
                Vector3 look = Vector3.ProjectOnPlane(player.position - calf.position, Vector3.up);
                if (look.sqrMagnitude > .1f)
                    calf.rotation = Quaternion.RotateTowards(calf.rotation, Quaternion.LookRotation(look), 65f * Time.deltaTime);
            }
            if (!escorting || !CalfPending || !Near(calf.position, 5f)) return;
            Vector3 destination = calfStep >= 0 ? Ground(CalfTrail[calfStep]) : calfHome;
            Vector3 step = Vector3.MoveTowards(calf.position, destination, 2.6f * Time.deltaTime);
            Vector3 travel = Vector3.ProjectOnPlane(destination - calf.position, Vector3.up);
            if (travel.sqrMagnitude > .01f) calf.rotation = Quaternion.LookRotation(travel);
            calf.position = Ground(step.x, step.z);
            if ((calf.position - destination).sqrMagnitude < .16f)
            {
                if (calfStep-- >= 0) return;
                escorting = false;
                GameAudio.Play("WaveClear", calf.position, .35f);
                journal.RecordObjective("cows");
            }
        }

        GameObject BuildPracticePost(string name, Vector2 position, bool heavy, string objective)
        {
            var post = Shape(name, PrimitiveType.Capsule, Ground(position) + Vector3.up * .9f,
                new Vector3(.65f, .9f, .65f), clayMaterial, true);
            post.AddComponent<CombatHealth>();
            var target = post.AddComponent<ChapterOnePracticePost>();
            target.Initialize(fighter, journal, objective, heavy);
            post.SetActive(false);
            return post;
        }

        void BuildTarget(int index)
        {
            var point = Ground(48 + index * 2f, 10);
            Shape("Clay target stand", PrimitiveType.Cube, point + Vector3.up * .65f,
                new Vector3(.1f, 1.3f, .1f), markerMaterial);
            var clay = Shape("Clay target " + (index + 1), PrimitiveType.Sphere, point + Vector3.up * 1.4f,
                new Vector3(.76f, 1.05f, .45f), clayMaterial, true);
            clay.SetActive(false);
            var target = clay.AddComponent<ChapterOneClayTarget>();
            target.Archer = player.gameObject;
            target.Hit = () =>
            {
                if (challengeActive) { score++; return; }
                journal.RecordObjective("clay-target", "childhood/clay/" + index);
            };
            targets[index] = target;
        }

        void UpdateTraining()
        {
            routeFlag.SetActive(BridgePending);
            if (BridgePending)
            {
                routeFlag.transform.position = BridgePoint(BridgeRoute[bridgeIndex]);
                if (Near(routeFlag.transform.position, 2.2f) && ++bridgeIndex == BridgeRoute.Length)
                {
                    bridgeIndex = calfTrailIndex = 0;
                    journal.RecordObjective("training-route");
                    GameAudio.Play("UIFocus", player.position, .6f);
                }
            }
            if (challengeActive)
            {
                challengeRemaining -= Time.deltaTime;
                if (challengeRemaining <= 0 || !Near(Ground(46, 12), 18f))
                {
                    int best = Mathf.Max(score, PlayerPrefs.GetInt(ScoreKey));
                    PlayerPrefs.SetInt(ScoreKey, best);
                    PlayerPrefs.Save();
                    challengeActive = false;
                    challenge.prompt = $"Moving-target challenge · Best: {best}";
                    StartCoroutine(story.Shot(player.position, $"Targets hit: {score}\nPersonal best: {best}", 2.2f));
                }
            }
            for (int i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                if (!challengeActive)
                {
                    target.gameObject.SetActive(TrialPending && !journal.HasSource("childhood/clay/" + i));
                    target.transform.position = TargetPoint(i);
                    continue;
                }
                target.gameObject.SetActive(true);
                target.transform.position = TargetPoint(i) + Vector3.right * Mathf.Sin(Time.time * (1.7f + i * .35f) + i) * 1.35f;
            }
        }

        string ScoreKey => "Tapasya.ChapterOne.ClayBest." + Tapasya.TechTree.TechProgression.ActivePlayerId;

        void StartChallenge()
        {
            score = 0;
            challengeRemaining = 20f;
            challengeActive = true;
            GameAudio.Play("Wave", player.position, .45f);
        }

        static Vector3 TargetPoint(int index) => Ground(48 + index * 2f, 10) + Vector3.up * 1.4f;

        void UpdateEncounter()
        {
            if (!EncounterPending || !fighter || !tigerPrefab) return;
            if (encounterStarted && !revealing)
            {
                if (fighter.Health.IsDead && !retrying) StartCoroutine(Retry());
                else if (!retrying && !Near(Ground(Clearing), 30f))
                {
                    ClearEncounter();
                    encounterStarted = false;
                }
                else if (!retrying && enemies.All(e => e && e.Health.IsDead))
                {
                    journal.RecordObjective("guardian");
                    GameAudio.Play("WaveClear", Ground(Clearing), .7f);
                }
                return;
            }
            if (!revealing && Near(checkpoint, 4f)) StartCoroutine(EnterEncounter());
        }

        IEnumerator EnterEncounter()
        {
            bool showReveal = journal.Count("clearing-checkpoint") == 0;
            journal.RecordObjective("clearing-checkpoint");
            revealing = true;
            encounterStarted = true;
            SpawnPack();
            if (showReveal)
            {
                foreach (var enemy in enemies) enemy.enabled = false;
                GameAudio.Play("Wave", Ground(Clearing), .8f);
                yield return story.Shot(enemies[0].transform.position, "Forest Guardian\nWatch for its charge.", 3.2f);
                foreach (var enemy in enemies) if (enemy) enemy.enabled = true;
            }
            revealing = false;
        }

        void SpawnPack()
        {
            Vector3 center = Ground(Clearing);
            var positions = new[] { center + Vector3.forward * 3, center + new Vector3(-3, 0, 0), center + new Vector3(3, 0, 0) };
            for (int i = 0; i < enemies.Length; i++)
            {
                var p = Ground(positions[i].x, positions[i].z);
                var enemy = Instantiate(tigerPrefab, p, Quaternion.LookRotation(Vector3.back), transform);
                enemy.name = i == 0 ? "Forest Guardian" : "Guardian pack " + i;
                enemy.target = fighter;
                enemy.detectionRange = 23;
                enemy.loseRange = 32;
                enemy.damage = i == 0 ? 13 : 6;
                enemy.Health.SetMaximum(i == 0 ? 180 : 30);
                enemy.Health.RestoreFullHealth();
                enemies[i] = enemy;
            }
            var boss = enemies[0];
            boss.transform.localScale *= 1.18f;
            var indicator = Shape("Guardian attack indicator", PrimitiveType.Cylinder,
                boss.transform.position + Vector3.up * .1f, new Vector3(.65f, .06f, .65f), markerMaterial);
            indicator.transform.SetParent(boss.transform, true);
            var signal = indicator.GetComponent<Renderer>();
            signal.enabled = false;
            var guardian = boss.gameObject.AddComponent<ChapterOneGuardian>();
            guardian.Initialize(boss, fighter, signal);
            boss.SetChapterGuardian(guardian);
        }

        IEnumerator Retry()
        {
            retrying = true;
            ClearEncounter();
            yield return new WaitForSeconds(1.5f);
            if (!EncounterPending) { retrying = false; encounterStarted = false; yield break; }
            fighter.Interrupt();
            fighter.SetBlockHeld(false);
            fighter.GetComponent<DeathRagdoll>()?.ResetPose();
            story.MovePlayer(checkpoint);
            fighter.Health.RestoreFullHealth();
            SpawnPack();
            retrying = false;
        }

        void ClearEncounter()
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i]) Destroy(enemies[i].gameObject);
                enemies[i] = null;
            }
        }

        bool bellRinging;
        IEnumerator RingBell(Transform bell)
        {
            if (bellRinging) yield break;
            bellRinging = true;
            GameAudio.Play("TempleBell", bell.position, .6f);
            for (float elapsed = 0; elapsed < 1.4f; elapsed += Time.deltaTime)
            {
                bell.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(17 * elapsed) * (1.4f - elapsed) * 14);
                yield return null;
            }
            bell.localRotation = Quaternion.identity;
            bellRinging = false;
        }

        void PracticeBhargavastra()
        {
            if (!LessonPending || !fighter || !fighter.Bow || Time.time < nextPractice) return;
            var profile = restoredPlayer;
            if (fighter.Bow.RequestBhargavastraPractice(Ground(LessonTarget), () =>
            {
                if (!this || !LessonPending || Tapasya.TechTree.TechProgression.ActivePlayerId != profile) return;
                journal.RecordObjective("bhargavastra-cast");
                GameAudio.Play("WaveClear", player.position, .5f);
            })) nextPractice = Time.time + 4.5f;
        }

        void PracticeTimeArrow()
        {
            if (!TimeLessonPending || !fighter || !fighter.Bow || Time.time < nextPractice) return;
            if (fighter.Bow.RequestKalastambhanastraPractice(timeTarget))
            {
                timeShotProfile = restoredPlayer;
                nextPractice = Time.time + 1.5f;
            }
        }

        void StopPracticeTarget()
        {
            if (!TimeLessonPending || timeShotProfile != Tapasya.TechTree.TechProgression.ActivePlayerId) return;
            stoppedUntil = Time.time + 4f;
            journal.RecordObjective("kalastambhanastra-cast");
            GameAudio.Play("Counter", timeTarget.position, .65f);
        }

        void UpdateTimeTarget()
        {
            bool stopped = Time.time < stoppedUntil;
            timeTarget.gameObject.SetActive(TimeLessonPending || stopped);
            if (!timeTarget.gameObject.activeSelf) return;
            timeTargetRenderer.sharedMaterial = stopped && timeStopMaterial ? timeStopMaterial : markerMaterial;
            if (stopped) return;
            timeTargetPhase += Time.deltaTime * 2.1f;
            timeTarget.position = Ground(LessonTarget) + Vector3.up * 1.35f +
                Vector3.right * (Mathf.Sin(timeTargetPhase) * 1.4f);
        }

        void UpdateCrossing()
        {
            bool active = journal.IsActive("ascent") && journal.Count("kalastambhanastra-cast") > 0 && !CrossingComplete;
            crossingFlag.SetActive(active);
            if (!active || !Near(Ground(Crossing), 16f)) { looseRock.SetActive(false); return; }
            if (Time.time >= nextRock)
            {
                nextRock = Time.time + 4f;
                GameAudio.Play("Ambience", Ground(Crossing), .35f);
            }
            float gust = 4f - (nextRock - Time.time);
            looseRock.SetActive(gust < 1.5f);
            float t = Mathf.Clamp01((gust - .45f) / 1.05f);
            Vector2 path = Vector2.Lerp(Crossing + new Vector2(-2, 4), Crossing + new Vector2(4, -2), t);
            looseRock.transform.position = Ground(path) + Vector3.up * .22f;
            if (gust > .55f && gust < 1.4f && Near(looseRock.transform.position, 1.35f))
            {
                story.MovePlayer(Ground(Crossing + new Vector2(-2, -2)) + Vector3.up * .15f);
                return;
            }
            if (Near(Ground(CrossingExit), 3.5f)) journal.RecordObjective("wind-crossing");
        }

        public bool TryGetDestination(out Vector3 position, out string title)
        {
            position = default;
            title = null;
            if (CalfPending)
            {
                position = escorting ? calf.position : Ground(CalfTrail[calfTrailIndex]);
                title = escorting ? "Stay close and guide the calf home" : "Follow the hoofprints to the calf";
            }
            else if (challengeActive) { position = Ground(46, 12); title = $"Moving targets · {score} hits · {Mathf.CeilToInt(challengeRemaining)}s"; }
            else if (BrothersPractice) { position = Ground(BrothersPost); title = $"Land two light strikes ({journal.Count("brother-strike")}/2)"; }
            else if (JamadagniPractice) { position = Ground(JamadagniPost); title = "Hold Unarmed Attack to land a heavy strike"; }
            else if (BridgePending) { position = BridgePoint(BridgeRoute[bridgeIndex]); title = "Run the bridge route"; }
            else if (TrialPending) { position = Ground(46, 12); title = $"Aim, hold Shoot to charge, then release ({journal.Count("clay-target")}/3)"; }
            else if (EncounterPending) { position = encounterStarted ? Ground(Clearing) : checkpoint; title = encounterStarted ? "Defeat the guardian and its pack" : "Enter the forest clearing"; }
            else if (NextHerb >= 0 && NextHerb < Herbs.Length)
            {
                position = Ground(Herbs[NextHerb]);
                title = NextHerb == 0 ? "Search the trail" : NextHerb == 1 ? "Search behind the waterfall" : "Collect the last herb";
            }
            else if (TimeLessonPending) { position = Ground(LessonLine); title = "Practice Kālastambhanāstra at the firing line"; }
            else if (LessonPending) { position = Ground(LessonLine); title = "Practice Bhargavastra at the marked firing line"; }
            else if (journal.IsActive("ascent") && journal.Count("kalastambhanastra-cast") > 0 && !CrossingComplete)
            { position = Near(Ground(Crossing), 10f) ? Ground(CrossingExit) : Ground(Crossing); title = "Cross between gusts"; }
            else if (journal.IsActive("ritual") && journal.Count("ritual-wood") == 0)
            { position = Ground(88, 94); title = "Place the ritual wood"; }
            return title != null;
        }

        void Reflect(string objective, string line)
        {
            journal.RecordObjective(objective);
            StartCoroutine(story.Shot(player.position, line, 3.5f, Ground(-25, -8)));
        }

        NpcObjective Mark(string name, Vector3 point, string quest, string objective, string prompt,
            Func<bool> available, Action use = null, string source = null)
        {
            var mark = Shape(name, PrimitiveType.Cylinder, point + Vector3.up * .12f,
                new Vector3(.6f, .09f, .6f), markerMaterial);
            var item = mark.AddComponent<NpcObjective>();
            item.questId = quest;
            item.objectiveId = objective;
            item.sourceId = source;
            item.prompt = prompt;
            item.range = 3f;
            item.condition = () => available() && (string.IsNullOrEmpty(quest) || journal.IsActive(quest));
            item.interaction = use;
            mark.GetComponent<Renderer>().enabled = item.Available(journal);
            return item;
        }

        Material MakeMaterial(Color color)
        {
            var template = Resources.Load<Material>("ChapterObjective");
            var material = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            return material;
        }

        GameObject Shape(string name, PrimitiveType primitive, Vector3 position, Vector3 scale, Material material, bool collider = false)
        {
            var shape = GameObject.CreatePrimitive(primitive);
            shape.name = name;
            shape.transform.SetParent(transform, true);
            shape.transform.position = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            shape.GetComponent<Collider>().enabled = collider;
            return shape;
        }

        bool Near(Vector3 point, float distance) => (player.position - point).sqrMagnitude <= distance * distance;
        static Vector3 BridgePoint(Vector2 p) => new(p.x, 26.42f, p.y);

        public static Vector3 Ground(float x, float z)
        {
            var terrain = Terrain.activeTerrain;
            Vector3 point = new(x, 0, z);
            if (terrain) point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
            return point;
        }

        static Vector3 Ground(Vector2 p) => Ground(p.x, p.y);

        void OnDestroy()
        {
            Destroy(markerMaterial);
            Destroy(clayMaterial);
        }
    }
}
