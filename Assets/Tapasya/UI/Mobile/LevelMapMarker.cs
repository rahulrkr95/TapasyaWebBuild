using UnityEngine;

namespace Tapasya.UI
{
    [DisallowMultipleComponent]
    public sealed class LevelMapMarker : MonoBehaviour
    {
        public string label = "Place";
        public Color color = new Color(1, .77f, .38f);
        void OnDrawGizmosSelected() { Gizmos.color = color; Gizmos.DrawWireSphere(transform.position, 1); }
    }
}
