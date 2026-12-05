using UnityEngine;
using UnityEngine.Events;

namespace Tapasya.Combat
{
    [RequireComponent(typeof(CombatHealth))]
    public sealed class EnemyDamageReceiver : MonoBehaviour, IDamageReceiver
    {
        private Coroutine burn;
        private GameObject burnGlow;
        internal bool IsBurning => burn != null;
        public UnityEvent onHit = new UnityEvent();
        private CombatHealth health;
        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            health.Died += ClearBurn;
        }

        internal void Ignite(GameObject owner, float damage)
        {
            ClearBurn();
            burnGlow = ArrowElementImpact.StatusGlow(transform, Vector3.up, ArrowElementImpact.Ember, .2f);
            burn = StartCoroutine(Burn(owner, damage));
        }

        private System.Collections.IEnumerator Burn(GameObject owner, float damage)
        {
            var interval = new WaitForSeconds(.5f);
            for (int tick = 0; tick < 6; tick++)
            {
                yield return interval;
                if (!owner || health.IsDead) break;
                float amount = TryGetComponent<Tapasya.NPC.ChapterOneGuardian>(out var guardian)
                    ? damage * guardian.DamageMultiplier : damage;
                health.ApplyDamage(amount / 6);
            }
            burn = null;
            ClearBurn();
        }

        internal bool ConsumeBurn()
        {
            if (burn == null) return false;
            ClearBurn();
            return true;
        }

        internal void ClearBurn()
        {
            if (burn != null) StopCoroutine(burn);
            burn = null;
            if (burnGlow) { burnGlow.SetActive(false); Destroy(burnGlow); }
            burnGlow = null;
        }

        private void OnDisable() => ClearBurn();
        private void OnDestroy() { if (health) health.Died -= ClearBurn; }
        public DamageResult ReceiveDamage(DamageInfo info)
        {
            if (!enabled || health.IsDead || info.amount <= 0 || float.IsNaN(info.amount) || float.IsInfinity(info.amount) || info.source == gameObject) return DamageResult.Ignored;
            var attacker = info.source ? info.source.GetComponent<ShastraCombatController>() : null;
            var enemy = GetComponent<EnemyAI>();
            bool melee = attacker && info.meleeMove;
            bool directionalPush = info.pushDirection != Vector3.zero;
            Vector3 pushOrigin = directionalPush ? transform.position - info.pushDirection : info.origin;
            var guard = enemy ? enemy.ResolveMeleeGuard(info) : DamageResult.Ignored;
            if (guard == DamageResult.Blocked)
            {
                health.ApplyDamage(info.amount * .25f);
                enemy.KnockBack(pushOrigin, .25f, .15f, preserveGuard: true);
                return DamageResult.Blocked;
            }
            bool airborne = enemy && enemy.IsAirborne;
            float amount = TryGetComponent<Tapasya.NPC.ChapterOneGuardian>(out var guardian) ? info.amount * guardian.DamageMultiplier : info.amount;
            bool lethal = amount >= health.Current;
            bool divineImpact = info.styleId == NarayanastraCast.MoveName;
            bool shatteredIce = melee && enemy && enemy.TryShatterIce();
            if (shatteredIce)
                ArrowElementImpact.Shatter(attacker.gameObject, transform.position, this);
            if (attacker && attacker.Devotion) attacker.Devotion.ConfirmHit(info, lethal, airborne, transform.position);
            if (divineImpact) Tapasya.Audio.GameAudio.Play("Voice", transform.position, .55f, pitch: .86f);
            health.ApplyDamage(amount); onHit.Invoke();
            Tapasya.Audio.GameAudio.Play(info.IsHeavy ? "HeavyHit" : attacker && attacker.IsUnarmed ? "PunchHit" : "AxeHit", transform.position, info.IsHeavy ? .78f : .48f, pitch: info.IsHeavy ? .72f : 1);
            if (info.IsHeavy && attacker && !info.skipImpactSlowMotion) HeavyImpact.Connect();
            if (!divineImpact && !health.IsDead) GetComponent<Tapasya.Audio.CombatAudio>()?.Voice();
            if (health.IsDead)
                GetComponent<DeathRagdoll>()?.ApplyKnockback(pushOrigin, info.IsHeavy ? Mathf.Max(2.8f, info.HitPushDistance) : info.HitPushDistance, info.knockbackDuration);
            if (!health.IsDead)
            {
                if (divineImpact && enemy && enemy.IsTerrified) return DamageResult.Hit;
                if (enemy && (guard == DamageResult.Hit || info.meleeMove && info.meleeMove.groundedStagger && !airborne))
                {
                    enemy.ApplyGroundedStagger(pushOrigin, info.HitPushDistance, info.knockbackDuration,
                        guard == DamageResult.Hit ? .6f : info.knockbackDuration);
                    return DamageResult.Hit;
                }
                if (enemy && info.launchSpeed > 0)
                {
                    if (enemy.Launch(info.launchSpeed))
                    {
                        if (shatteredIce) health.ApplyDamage(8f);
                        if (melee && !health.IsDead)
                            enemy.KnockBack(pushOrigin, info.HitPushDistance, info.knockbackDuration, preserveAirborne: true);
                        if (attacker && !health.IsDead)
                        {
                            attacker.OnEnemyLaunched(enemy);
                            if (info.aerialAttack) attacker.OnAirHit(enemy, info.airSuspension);
                        }
                    }
                    return DamageResult.Hit;
                }
                if (enemy && enemy.IsAirborne)
                {
                    if (melee || directionalPush)
                        enemy.KnockBack(pushOrigin, info.HitPushDistance, info.knockbackDuration, preserveAirborne: true);
                    enemy.SustainAir(info.airSuspension, playHitReaction: true);
                    if (attacker && info.aerialAttack) attacker.OnAirHit(enemy, info.airSuspension);
                    return DamageResult.Hit;
                }
                if (info.IsHeavy || info.knockdownDuration > 0) enemy?.KnockDown(pushOrigin, info.IsHeavy ? Mathf.Max(2.4f, info.HitPushDistance) : info.HitPushDistance, info.IsHeavy ? .32f : info.knockbackDuration, Mathf.Max(info.IsHeavy ? 1.5f : 0, info.knockdownDuration));
                else enemy?.KnockBack(pushOrigin, info.HitPushDistance, info.IsHeavy ? Mathf.Max(.6f, info.knockbackDuration) : info.knockbackDuration);
            }
            return DamageResult.Hit;
        }
    }
}
