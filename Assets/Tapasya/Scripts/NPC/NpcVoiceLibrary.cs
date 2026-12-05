using UnityEngine;

namespace Tapasya.NPC
{
    public sealed class NpcVoiceLibrary : ScriptableObject
    {
        public NpcDialogue.SpokenLine[] lines = new NpcDialogue.SpokenLine[0];
        public AudioClip Find(string text)
        {
            foreach (var line in lines) if (line.text == text && line.clip) return line.clip;
            return null;
        }
    }
}
