using StarterAssets;
using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.Audio
{
    [DisallowMultipleComponent]
    public sealed class CombatAudio : MonoBehaviour
    {
        private CombatHealth health;
        private ShastraCombatController player;
        private EnemyAI enemy;
        private CharacterController motor;
        private ThirdPersonController locomotion;
        private Vector3 lastPosition;
        private float travelled, nextVoice;
        private void Awake()
        {
            health = GetComponent<CombatHealth>(); player = GetComponent<ShastraCombatController>();
            enemy = GetComponent<EnemyAI>(); motor = GetComponent<CharacterController>();
            locomotion = GetComponent<ThirdPersonController>();
            if (locomotion && (locomotion.FootstepAudioClips == null || locomotion.FootstepAudioClips.Length == 0))
                locomotion.FootstepAudioClips = Resources.LoadAll<AudioClip>("Audio/Footstep");
            if (locomotion && !locomotion.LandingAudioClip)
                locomotion.LandingAudioClip = Resources.Load<AudioClip>("Audio/Landing/Player_Land");
        }
        private void OnEnable()
        {
            lastPosition = transform.position; travelled = 0; nextVoice = 0;
            health.Died += Died;
            if (player)
            {
                player.onParry.AddListener(Parry); player.onBlock.AddListener(Block);
                player.onHit.AddListener(Hurt); player.onCounterStarted.AddListener(Counter);
            }
        }
        private void OnDisable()
        {
            health.Died -= Died;
            if (!player) return;
            player.onParry.RemoveListener(Parry); player.onBlock.RemoveListener(Block);
            player.onHit.RemoveListener(Hurt); player.onCounterStarted.RemoveListener(Counter);
        }
        private void LateUpdate()
        {
            if (locomotion) locomotion.FootstepAudioVolume = .24f * GameAudio.EffectsVolume;
            var delta = transform.position - lastPosition; delta.y = 0;
            lastPosition = transform.position;
            if (!enemy || health.IsDead || !motor || !motor.isGrounded || enemy.CurrentState != EnemyAI.State.Chase)
            { travelled = 0; return; }
            if (delta.magnitude > 2) { travelled = 0; return; }
            travelled += delta.magnitude;
            if (travelled < 1.05f) return;
            travelled %= 1.05f;
            GameAudio.Play("Footstep", transform.position, .16f);
        }
        private void Parry() => GameAudio.Play("Parry", transform.position, .52f);
        private void Block() => GameAudio.Play(player.IsUnarmed ? "PunchHit" : "Block", transform.position, .5f);
        private void Counter() => GameAudio.Play("Counter", transform.position, .2f);
        private void Hurt()
        {
            if (health.IsDead) return;
            GameAudio.Play("PunchHit", transform.position, .48f);
            Voice();
        }
        public void Voice()
        {
            if (GetComponent<TigerEnemyVisuals>()) return;
            if (Time.time < nextVoice) return;
            nextVoice = Time.time + .8f;
            GameAudio.Play("Voice", transform.position, .26f);
        }
        private void Died()
        {
            if (!GetComponent<TigerEnemyVisuals>()) GameAudio.Play("Voice", transform.position, .32f);
            GameAudio.Play("BodyFall", transform.position, .38f, false, .3f);
            if (player) GameAudio.Play("Defeat", Vector3.zero, .32f, true);
        }
    }
}
