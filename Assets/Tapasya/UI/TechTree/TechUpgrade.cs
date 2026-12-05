using UnityEngine;

namespace Tapasya.TechTree
{
    public enum TechBranch { PhysicalAbility = 0, Astra = 1, Shastra = 2 }
    public enum PhysicalUpgradeEffect { None, Health, Devotion, Regeneration }

    [CreateAssetMenu(menuName = "Tapasya/Tech Tree/Upgrade")]
    public sealed class TechUpgrade : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string shortDescription;
        [TextArea(3, 8)] public string description;
        public TechBranch branch;
        [Range(1, 10)] public int tier = 1;
        public Sprite icon;
        public string[] prerequisiteIds = System.Array.Empty<string>();
        public bool majorStoryMilestone;
        public bool branchFinale;
        public bool descriptionProvisional = true;
        [Min(1)] public int maxRank = 1;
        public PhysicalUpgradeEffect physicalEffect;
        [Min(0)] public float amountPerRank;
        public bool increasingGains;

        public float GainAtRank(int rank) => amountPerRank * (increasingGains ? rank : 1);
        public float TotalAtRank(int rank) => amountPerRank * (increasingGains ? rank * (rank + 1) / 2f : rank);
    }
}
