using RealSpellsDemo;
using UnityEngine;

namespace Tapasya.Combat
{
    public sealed class ArrowImpactVisuals : ScriptableObject
    {
        public GameObject fire, lightning;
        public SpellDefinition frost, poison, shadow;
        public SpellDefinition fireRelease, lightningRelease, neutralRelease;

        internal SpellDefinition ReleaseSpell(ArrowElement element) => element switch
        {
            ArrowElement.Fire => fireRelease,
            ArrowElement.Frost => frost,
            ArrowElement.Poison => poison,
            ArrowElement.Shadow => shadow,
            _ => neutralRelease
        };

        internal static ArrowImpactVisuals Library => Resources.Load<ArrowImpactVisuals>("Archery/ArrowImpactVisuals");
    }
}
