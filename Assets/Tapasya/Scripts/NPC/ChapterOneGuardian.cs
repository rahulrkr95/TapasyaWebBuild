using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.NPC
{
    public sealed class ChapterOneGuardian : MonoBehaviour
    {
        enum Phase { Hunt, ChargeWindup, Charge, SlamWindup, Recovery }

        EnemyAI enemy;
        CharacterController motor;
        Renderer signal;
        ShastraCombatController player;
        Phase phase;
        float remaining;
        Vector3 direction;
        bool hit, slamNext;

        public float DamageMultiplier => phase == Phase.Recovery ? 1.65f : .8f;

        public void Initialize(EnemyAI actor, ShastraCombatController target, Renderer indicator)
        {
            enemy = actor;
            player = target;
            signal = indicator;
            motor = actor.GetComponent<CharacterController>();
            remaining = 2.5f;
        }

        public bool Tick(float deltaTime)
        {
            if (!player || player.Health.IsDead) return false;
            remaining -= deltaTime;
            Vector3 toPlayer = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
            switch (phase)
            {
                case Phase.Hunt:
                    if (remaining > 0 || toPlayer.sqrMagnitude > 144 || toPlayer.sqrMagnitude < .01f ||
                        (enemy.CurrentState != EnemyAI.State.Idle && enemy.CurrentState != EnemyAI.State.Chase &&
                         enemy.CurrentState != EnemyAI.State.Recover)) return false;
                    bool slam = enemy.Health.Current <= enemy.Health.maximum * .5f && slamNext;
                    slamNext = !slam;
                    direction = toPlayer.normalized;
                    transform.rotation = Quaternion.LookRotation(direction);
                    hit = false;
                    SetPhase(slam ? Phase.SlamWindup : Phase.ChargeWindup, slam ? 1.15f : .9f,
                        slam ? new Color(1, .35f, .15f) : new Color(1, .7f, .15f));
                    Tapasya.Audio.GameAudio.Play("Wave", transform.position, .6f);
                    break;
                case Phase.ChargeWindup:
                    if (remaining <= 0) SetPhase(Phase.Charge, .62f, new Color(1, .35f, .1f));
                    break;
                case Phase.Charge:
                    var collision = motor.Move((direction * 13f + Vector3.down * 4f) * deltaTime);
                    if (!hit && (player.transform.position - transform.position).sqrMagnitude < 4f)
                    {
                        hit = true;
                        player.ReceiveDamage(new DamageInfo(gameObject, transform.position, 19, knockbackDistance: 1.4f));
                    }
                    if (remaining <= 0 || (collision & CollisionFlags.Sides) != 0) Recover();
                    break;
                case Phase.SlamWindup:
                    if (remaining <= 0)
                    {
                        if (toPlayer.sqrMagnitude < 16f && Mathf.Abs(player.transform.position.y - transform.position.y) < 1.5f)
                            player.ReceiveDamage(new DamageInfo(gameObject, transform.position, 24, knockbackDistance: 2, heavyAttack: true));
                        Tapasya.Audio.GameAudio.Play("HeavyHit", transform.position, .7f);
                        Recover();
                    }
                    break;
                case Phase.Recovery:
                    if (remaining <= 0) SetPhase(Phase.Hunt, 3.5f, Color.clear);
                    break;
            }
            return phase != Phase.Hunt;
        }

        void Recover() => SetPhase(Phase.Recovery, 1.75f, new Color(.35f, 1, .65f));

        void SetPhase(Phase next, float duration, Color color)
        {
            phase = next;
            remaining = duration;
            signal.enabled = next != Phase.Hunt;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            signal.SetPropertyBlock(properties);
            signal.transform.localScale = next == Phase.SlamWindup ? new Vector3(4f, .03f, 4f) : new Vector3(.65f, .06f, .65f);
        }
    }
}
