using UnityEngine;

namespace Tapasya.NPC
{
    [ExecuteAlways]
    public sealed class NpcAppearance : MonoBehaviour
    {
        public ChapterOneQuests journal;
        public bool preserveCharacterMaterials;
        public Color interactibleColor = new Color(.12f, .72f, .25f);
        public Color unavailableColor = new Color(.48f, .48f, .48f);
        MaterialPropertyBlock properties;
        void OnEnable()
        {
            if (!journal) journal = FindFirstObjectByType<ChapterOneQuests>();
            if (journal) { journal.questCompleted.AddListener(OnQuest); journal.stageChanged.AddListener(OnStage); }
            Refresh();
        }
        void OnDisable()
        {
            if (journal) { journal.questCompleted.RemoveListener(OnQuest); journal.stageChanged.RemoveListener(OnStage); }
        }
        void OnQuest(string id) { Refresh(); }
        void OnStage(int stage) { Refresh(); }
        void OnValidate() { Refresh(); }
        public void Refresh()
        {
            if (preserveCharacterMaterials)
            {
                foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    renderer.SetPropertyBlock(null);
                return;
            }
            var dialogue = GetComponent<NpcDialogue>();
            var color = dialogue && dialogue.IsInteractible(journal) ? interactibleColor : unavailableColor;
            if (properties == null) properties = new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", color); properties.SetColor("_Color", color);
                properties.SetTexture("_BaseMap", Texture2D.whiteTexture); properties.SetTexture("_MainTex", Texture2D.whiteTexture);
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}
