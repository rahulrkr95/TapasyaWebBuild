using RealSpellsDemo;
using UnityEngine;
namespace Tapasya.Combat
{
    public sealed class AstraVisualLibrary : ScriptableObject
    {
        public GameObject[] projectiles;
        public SpellDefinition agniImpactSpell, himaBurstSpell, himaFrozenSpell, bhargavaLandingSpell;
        public SpellDefinition bhookampPoundSpell, divineImpactSpell, nagapashaBindSpell;
        public SpellDefinition bhookampGroundFireSpell;
        public GameObject fireExplosion;
        public GameObject fireBurst;
        public Material fireSpriteMaterial;
        public GameObject groundFire;
        public GameObject boulder;
        public GameObject varunaImpact;
        public GameObject pashupataInvocation, pashupataImpact;
        public GameObject himaBurst;
        public Shader himaParticleShader;
        public Material himaFrozenMaterial;
        [Min(.1f)] public float varunaRange = 9f;
        [Min(.1f)] public float varunaRadius = .75f;
        [Min(0)] public float varunaDamage = 25f;
        [Min(.1f)] public float agniVisualScale = 2.2f;
        [Min(.1f)] public float agniExplosionRadius = 3f;
        [Min(0)] public float agniDamage = 35f;
        [Min(.1f)] public float bhookampFirstRadius = 3f;
        [Min(.1f)] public float bhookampFinalRadius = 5f;
        [Min(.1f)] public float groundFireDuration = 4f;
        [Min(0)] public float groundFireDamagePerSecond = 8f;
        public float[] groundStrikeTimes = { .1401515f, .3219697f, .5037879f, .80303025f };
    }
}
