using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.Environment
{
    public sealed class CliffsideArenaRules : MonoBehaviour
    {
        public Transform player;
        public Vector3 returnPoint = new Vector3(0, 22.15f, -20);
        public float returnBelowY = -18;
        float nextAttach;
        void Update()
        {
            if (Time.time >= nextAttach)
            {
                nextAttach = Time.time + .2f;
                foreach (var enemy in EnemyAI.ActiveEnemies)
                    if (enemy && !enemy.cliffside) enemy.gameObject.AddComponent<CliffsideCombatant>();
            }
            if (player && player.position.y < returnBelowY)
            {
                var motor = player.GetComponent<CharacterController>();
                if (!motor) return;
                motor.enabled = false;
                player.position = returnPoint;
                motor.enabled = true;
                var health = player.GetComponent<CombatHealth>();
                if (health && !health.IsDead) health.ApplyDamage(health.maximum * .25f);
            }
        }
    }
}
