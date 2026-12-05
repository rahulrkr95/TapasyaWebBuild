using UnityEngine;

namespace Tapasya.TechTree
{
    [CreateAssetMenu(menuName = "Tapasya/Tech Tree/Branch")]
    public sealed class TechBranchDefinition : ScriptableObject
    {
        public TechBranch branch;
        public string displayName;
        public string subtitle;
        public TechUpgrade[] upgrades = System.Array.Empty<TechUpgrade>();
    }
}
