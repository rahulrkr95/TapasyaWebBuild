using System.Collections;
using System.Linq;
using Tapasya.Audio;
using Tapasya.Combat;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Tapasya.NPC
{
    public sealed class ChildhoodStoryScene : MonoBehaviour
    {
        ChapterOneQuests journal;
        Transform player;
        NpcInteractor interactor;
        ShastraCombatController combat;
        ChapterOneActivities activities;
        Vector3 lastAllowed;
        public bool InCinematic { get; private set; }
        public bool HandlesDefeat => activities && activities.EncounterInProgress;
        public UnityEngine.Events.UnityEvent ritualStarted = new UnityEngine.Events.UnityEvent();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Chapter1JamadagnisAshram" && !FindFirstObjectByType<ChildhoodStoryScene>())
                new GameObject("Chapter 1 Story Progression").AddComponent<ChildhoodStoryScene>();
        }

        void Start()
        {
            journal = FindFirstObjectByType<ChapterOneQuests>();
            if (!journal) journal = gameObject.AddComponent<ChapterOneQuests>();
            interactor = FindFirstObjectByType<NpcInteractor>();
            if (!interactor)
            {
                var motor = FindFirstObjectByType<StarterAssets.ThirdPersonController>();
                if (!motor) return;
                interactor = motor.gameObject.AddComponent<NpcInteractor>();
            }
            interactor.journal = journal;
            player = interactor.transform;
            combat = player.GetComponent<ShastraCombatController>();
            ChapterOneBrotherLook.DressBrothers(combat);
            lastAllowed = player.position;
            foreach (var altar in FindObjectsByType<HavanTapasya>(FindObjectsSortMode.None))
                if (altar.gameObject.scene == gameObject.scene)
                    altar.ConfigureStory(() => this && !InCinematic && journal.IsActive("ritual") && journal.Count("ritual-wood") > 0,
                        () => ritualStarted.Invoke(), () => journal.RecordObjective("ritual"));
            foreach (var item in FindObjectsByType<NpcObjective>(FindObjectsSortMode.None))
                if (item.gameObject.scene == gameObject.scene &&
                    (item.objectiveId == "training-route" || item.objectiveId == "herbs" || item.objectiveId == "forest-clearing" || item.objectiveId == "rest"))
                    item.gameObject.SetActive(false);

            activities = gameObject.AddComponent<ChapterOneActivities>();
            activities.Initialize(this, journal, interactor, combat);
            interactor.RefreshTargets();
            gameObject.AddComponent<ChapterOneMissionPointer>().Initialize(journal, player);
            journal.chapterCompleted.AddListener(EndChapter);
            journal.questCompleted.AddListener(QuestReward);
            if (journal.Stage == 0 && journal.Count("meet-jamadagni") == 0)
                StartCoroutine(Opening());
        }

        IEnumerator Opening()
        {
            var family = FindObjectsByType<NpcDialogue>(FindObjectsSortMode.None);
            var father = family.FirstOrDefault(n => n.displayName.Contains("Jamadagni"));
            var mother = family.FirstOrDefault(n => n.displayName.Contains("Renuka"));
            if (!father || !mother) yield break;
            yield return Shot(father.transform.position, "Jamadagni\nRama, today begins with the work we share.", 2.4f);
            yield return Shot(mother.transform.position, "Renuka\nCome to the courtyard when you are ready.", 2.4f);
        }

        void QuestReward(string quest)
        {
            if (quest != "training") return;
            GameAudio.Play("WaveClear", player.position, .55f);
            StartCoroutine(Shot(player.position, "Training complete\nYour brother entrusts you with his bow.", 2f));
        }

        public bool TryGetActivityDestination(out Vector3 position, out string title)
        {
            if (activities) return activities.TryGetDestination(out position, out title);
            position = default;
            title = null;
            return false;
        }

        void Update()
        {
            if (!player || InCinematic) return;
            Vector3 p = player.position;
            bool locked = (!journal.AreaUnlocked("forest") && p.z > 32) ||
                (!journal.AreaUnlocked("mountain") && p.x > 38 && p.z > 15) ||
                (!journal.AreaUnlocked("havan") && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(90, 96)) < 5);
            if (locked) { MovePlayer(lastAllowed); return; }
            lastAllowed = p;
            if (journal.IsActive("ascent") && activities.CrossingComplete &&
                Vector2.Distance(new Vector2(p.x, p.z), new Vector2(90, 96)) < 14)
                journal.RecordObjective("summit");
        }

        public void MovePlayer(Vector3 point)
        {
            var controller = player.GetComponent<CharacterController>();
            bool wasEnabled = controller && controller.enabled;
            if (controller) controller.enabled = false;
            player.position = point;
            if (controller) controller.enabled = wasEnabled;
            lastAllowed = point;
        }

        public IEnumerator Shot(Vector3 focus, string line, float duration, Vector3? reveal = null, bool skippable = true)
        {
            if (InCinematic) yield break;
            InCinematic = true;
            var camera = Camera.main;
            var brain = camera ? camera.GetComponent<CinemachineBrain>() : null;
            var motor = player.GetComponent<StarterAssets.ThirdPersonController>();
            bool brainEnabled = brain && brain.enabled, motorEnabled = motor && motor.enabled, talkEnabled = interactor.enabled;
            var caption = interactor.caption;
            var playerInput = player.GetComponent<PlayerInput>();
            bool inputEnabled = playerInput && playerInput.enabled;
            if (playerInput) playerInput.enabled = false;
            Vector3 position = camera ? camera.transform.position : Vector3.zero;
            Quaternion rotation = camera ? camera.transform.rotation : Quaternion.identity;
            if (combat) { combat.Interrupt(); combat.SetBlockHeld(false); }
            if (motor) motor.enabled = false;
            interactor.enabled = false;
            if (interactor.actionButton) interactor.actionButton.gameObject.SetActive(false);
            if (brain) brain.enabled = false;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (caption) caption.text = line + (skippable ? "\n[Tap, Enter, or A to skip]" : "");
                if (camera)
                {
                    camera.transform.position = focus + Quaternion.Euler(0, elapsed * 5, 0) *
                        (reveal.HasValue ? new Vector3(0, 6, 9) : new Vector3(2, 2.2f, -4.5f));
                    camera.transform.LookAt(Vector3.Lerp(focus + Vector3.up * 1.2f, reveal ?? focus,
                        reveal.HasValue ? Mathf.SmoothStep(0, .88f, elapsed / duration) : 0));
                }
                if (skippable && elapsed > .2f &&
                    ((Keyboard.current?.enterKey.wasPressedThisFrame ?? false) ||
                     (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false) ||
                     (Touchscreen.current?.primaryTouch.press.wasPressedThisFrame ?? false))) break;
                yield return null;
            }
            if (camera) camera.transform.SetPositionAndRotation(position, rotation);
            if (brain) brain.enabled = brainEnabled;
            if (motor) motor.enabled = motorEnabled;
            interactor.enabled = talkEnabled;
            if (playerInput) playerInput.enabled = inputEnabled;
            InCinematic = false;
        }

        void EndChapter() => StartCoroutine(Ending());

        IEnumerator Ending()
        {
            GameAudio.SetSceneQuiet(true);
            yield return Shot(player.position, "Chapter 1 — Jamadagni’s Ashram\nRama’s journey begins.",
                7f, ChapterOneActivities.Ground(-26, -8), false);
            Tapasya.UI.MainMenuController.ReturnToChapterSelection();
        }

        void OnDestroy()
        {
            if (!journal) return;
            journal.chapterCompleted.RemoveListener(EndChapter);
            journal.questCompleted.RemoveListener(QuestReward);
        }
    }
}
