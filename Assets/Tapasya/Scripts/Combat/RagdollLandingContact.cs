using UnityEngine;

namespace Tapasya.Combat
{
    internal sealed class RagdollLandingContact : MonoBehaviour
    {
        internal DeathRagdoll Owner { get; set; }

        private void OnCollisionEnter(Collision collision) => Owner.OnFallCollision(collision);
        private void OnCollisionStay(Collision collision) => Owner.OnFallCollision(collision);
    }
}
