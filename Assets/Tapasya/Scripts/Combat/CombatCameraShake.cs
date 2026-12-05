using UnityEngine;
using Unity.Cinemachine;

namespace Tapasya.Combat
{
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public sealed class CombatCameraShake : MonoBehaviour
    {
        public float hitStrength = .13f, hurtStrength = .2f, parryStrength = .25f;
        private CinemachineImpulseSource source;
        private ShastraCombatController combat;
        private StarterAssets.ThirdPersonController movement;
        private float nextIsometricHit;
        public int HitFeedbackCount { get; private set; }
        private void Awake()
        {
            source = GetComponent<CinemachineImpulseSource>();
            combat = GetComponent<ShastraCombatController>();
            movement = GetComponent<StarterAssets.ThirdPersonController>();
            source.ImpulseDefinition.ImpulseChannel = 1;
            source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            source.ImpulseDefinition.ImpulseDuration = .18f;
            combat.onHit.AddListener(Hurt); combat.onParry.AddListener(Parry); combat.onBlock.AddListener(Block);
        }
        public void Hit(bool heavy)
        {
            if (!source) return;
            HitFeedbackCount++;
            if (movement && movement.FixedViewHeading.HasValue)
            {
                if (Time.unscaledTime < nextIsometricHit) return;
                float duration = heavy ? .14f : .1f;
                nextIsometricHit = Time.unscaledTime + duration;
                source.ImpulseDefinition.ImpulseDuration = duration;
                source.GenerateImpulseWithForce(heavy ? .55f : .32f);
                return;
            }
            source.ImpulseDefinition.ImpulseDuration = heavy ? .1f : .08f;
            source.GenerateImpulseWithForce(hitStrength * (heavy ? .55f : .35f));
        }
        public void ThrowKick(float strength)
        {
            if (!source) return;
            source.ImpulseDefinition.ImpulseDuration = .09f;
            source.GenerateImpulseWithForce(strength);
        }
        private void Hurt() => source.GenerateImpulseWithForce(hurtStrength);
        private void Parry() => source.GenerateImpulseWithForce(parryStrength);
        private void Block() => source.GenerateImpulseWithForce(hitStrength * .6f);
        private void OnDestroy() { if (combat) { combat.onHit.RemoveListener(Hurt); combat.onParry.RemoveListener(Parry); combat.onBlock.RemoveListener(Block); } }
    }
}
