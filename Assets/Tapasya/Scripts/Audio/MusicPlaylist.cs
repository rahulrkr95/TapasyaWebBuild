using UnityEngine;

namespace Tapasya.Audio
{
    [CreateAssetMenu(menuName = "Tapasya/Audio/Music Playlist")]
    public sealed class MusicPlaylist : ScriptableObject
    {
        public AudioClip menu;
        public AudioClip chapterOne;
        public AudioClip arenaBoss;
        public AudioClip[] combat;
    }
}
