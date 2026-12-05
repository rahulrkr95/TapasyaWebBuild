using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    public sealed class VarunaParticleContact : MonoBehaviour
    {
        readonly List<ParticleCollisionEvent> contacts = new List<ParticleCollisionEvent>();
        VarunaSurge surge;
        ParticleSystem particles;

        internal void Initialize(VarunaSurge owner, ParticleSystem system)
        {
            surge = owner;
            particles = system;
            var collision = particles.collision;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.High;
            collision.collidesWith = Physics.DefaultRaycastLayers;
            collision.enableDynamicColliders = true;
            collision.bounce = 0f;
            collision.sendCollisionMessages = true;
            collision.enabled = true;
        }

        void OnParticleCollision(GameObject other)
        {
            if (surge) surge.TryParticleHit(other, particles, contacts);
        }
    }
}
