using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.Environment
{
    public sealed class ChapterLocationLabels : MonoBehaviour
    {
        [System.Serializable] public struct Place
        {
            public string title, detail;
            public Vector3 center;
            public float radius;
        }
        public Transform player;
        public UIDocument document;
        public Place[] places;
        Label title, detail;
        int current = -2;
        float nextCheck;
        void Start()
        {
            title = document.rootVisualElement.Q<Label>("chapterLocationTitle");
            detail = document.rootVisualElement.Q<Label>("chapterLocationDetail");
            Refresh();
        }
        void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .2f;
            Refresh();
        }
        void Refresh()
        {
            if (!player || title == null || detail == null) return;
            int selected = -1;
            float best = float.MaxValue;
            for (int i = 0; i < places.Length; i++)
            {
                var delta = player.position - places[i].center; delta.y = 0;
                float distance = delta.sqrMagnitude;
                if (distance <= places[i].radius * places[i].radius && distance < best)
                { selected = i; best = distance; }
            }
            if (selected == current) return;
            current = selected;
            title.text = selected < 0 ? "Jamadagni's Forest" : places[selected].title;
            detail.text = selected < 0 ? "CHAPTER 1  /  WILDERNESS" : places[selected].detail;
        }
    }
}
