using UnityEngine;

namespace Tapasya.NPC
{
    [RequireComponent(typeof(NpcActivity))]
    public sealed class NpcDialogue : MonoBehaviour
    {
        public string displayName, role;
        [TextArea] public string introduction, reminder, thanks;
        public string questId, objectiveId;
        public bool requiresObject;
        [Min(1)] public int requiredCount = 1;
        public float interactionRange = 2.6f;
        [System.Serializable]
        public struct SpokenLine { public string text; public AudioClip clip; }
        [Header("Optional recordings; text must match the displayed dialogue")]
        public SpokenLine[] spokenLines = new SpokenLine[0];
        static NpcVoiceLibrary hindiVoices;
        public AudioClip VoiceFor(string text)
        {
            foreach (var line in spokenLines) if (line.text == text && line.clip) return line.clip;
            if (!hindiVoices) hindiVoices = Resources.Load<NpcVoiceLibrary>("HindiNpcVoices");
            return hindiVoices ? hindiVoices.Find(text) : null;
        }
        [Header("Chapter availability (green when available, grey otherwise)")]
        public bool interactible = true;
        [Min(0)] public int minimumChapterStage;
        [Tooltip("-1 means no upper limit")] public int maximumChapterStage = -1;
        public string requiredCompletedQuest, unavailableAfterQuest;
        public bool IsInteractible(ChapterOneQuests journal)
        {
            if (!interactible || !isActiveAndEnabled) return false;
            if (!journal) return minimumChapterStage == 0 && string.IsNullOrEmpty(requiredCompletedQuest);
            return journal.Stage >= minimumChapterStage && (maximumChapterStage < 0 || journal.Stage <= maximumChapterStage)
                && (string.IsNullOrEmpty(requiredCompletedQuest) || journal.IsComplete(requiredCompletedQuest))
                && (string.IsNullOrEmpty(unavailableAfterQuest) || !journal.IsComplete(unavailableAfterQuest));
        }
        public void SetInteractible(bool value) { interactible = value; GetComponent<NpcAppearance>()?.Refresh(); }
        void OnValidate() { GetComponent<NpcAppearance>()?.Refresh(); }
        public string Read(ChapterOneQuests journal)
        {
            if (journal && journal.chapter && journal.chapter.id == "childhood") return ChildhoodDialogue.Read(this, journal);
            if (string.IsNullOrEmpty(questId)) return introduction;
            if (journal.IsComplete(questId)) return thanks;
            if (!journal.IsActive(questId)) return introduction;
            return journal.Count(objectiveId) >= requiredCount ? thanks : reminder;
        }
        public bool Commit(ChapterOneQuests journal)
        {
            if (journal && journal.chapter && journal.chapter.id == "childhood") { ChildhoodDialogue.Commit(this, journal); return false; }
            if (string.IsNullOrEmpty(questId) || journal.IsComplete(questId)) return false;
            if (!journal.IsActive(questId)) { journal.Accept(questId); return false; }
            if (journal.Count(objectiveId) < requiredCount) return false;
            journal.Complete(questId); return requiresObject;
        }
    }
}

