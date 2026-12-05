using System;
using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.TechTree
{
    [RequireComponent(typeof(ShastraCombatController), typeof(CombatHealth))]
    public sealed class PhysicalAbilityProgression : MonoBehaviour
    {
        private CombatHealth health;
        private ShastraCombatController combat;
        private TechUpgrade[] definitions;
        private float baseHealth, baseDevotion, healthRegeneration;
        private bool initialized;

        private void Start()
        {
            health = GetComponent<CombatHealth>();
            combat = GetComponent<ShastraCombatController>();
            baseHealth = health.maximum;
            if (!combat.Devotion) { Debug.LogError("Combat Devotion must be initialized before progression.", this); return; }
            baseDevotion = combat.Devotion.maximum;
            var branch = Resources.Load<TechBranchDefinition>("PhysicalAbilities");
            definitions = branch ? branch.upgrades : Array.Empty<TechUpgrade>();
            initialized = true;
            Refresh();
        }

        private void OnEnable() { TechProgression.Changed += Refresh; if (initialized) Refresh(); }
        private void OnDisable() { TechProgression.Changed -= Refresh; }

        private void Refresh()
        {
            if (!initialized) return;
            float healthBonus = 0, devotionBonus = 0, regeneration = 0;
            try
            {
                var ids = TechProgression.LoadUnlockedIds(TechProgression.ActivePlayerId);
                foreach (var upgrade in definitions)
                {
                    if (!upgrade) continue;
                    float value = upgrade.TotalAtRank(combat.ArenaUnlocked ? upgrade.maxRank : TechProgression.RankOf(upgrade, ids));
                    switch (upgrade.physicalEffect)
                    {
                        case PhysicalUpgradeEffect.Health: healthBonus += value; break;
                        case PhysicalUpgradeEffect.Devotion: devotionBonus += value; break;
                        case PhysicalUpgradeEffect.Regeneration: regeneration += value; break;
                    }
                }
            }
            catch (Exception error) { Debug.LogWarning(error.Message, this); return; }
            health.SetMaximum(baseHealth + healthBonus);
            combat.Devotion.SetMaximum(baseDevotion + devotionBonus);
            healthRegeneration = regeneration;
        }

        private void Update()
        {
            if (healthRegeneration > 0 && health && !health.IsDead && health.Current < health.maximum)
                health.Heal(healthRegeneration * Time.deltaTime);
        }
    }
}
