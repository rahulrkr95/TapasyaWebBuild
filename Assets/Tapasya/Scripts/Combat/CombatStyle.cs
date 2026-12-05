using UnityEngine;

namespace Tapasya.Combat
{
    [CreateAssetMenu(menuName = "Tapasya/Combat/Weapon Style")]
    public sealed class CombatStyle : ScriptableObject
    {
        public bool unarmed;
        public CombatMove[] lightCombo;
        [Tooltip("When assigned, the second ground tap plays both follow-up lights and the third tap plays this finisher.")]
        public CombatMove groundChainFinisher, recallFollowUp;
        [Min(1), Tooltip("Playback multiplier for the two attacks triggered by the second ground tap.")]
        public float groundChainDoubleStrikeSpeed = 1;
        [Range(0, 1), Tooltip("Earliest normalized time to blend from the first swing of tap two into the second.")]
        public float groundChainDoubleStrikeBlendStart;
        [Min(0), Tooltip("Crossfade duration for the two swings of tap two. Zero uses the next move's default.")]
        public float groundChainDoubleStrikeBlendDuration;
        public CombatMove[] airLightCombo;
        public CombatMove airHeavy;
        [Tooltip("Optional grounded unarmed long-press move. Defaults to the third light move.")]
        public CombatMove chargedLauncher;
        [Tooltip("Optional style-specific dodge move. Defaults to the player dodge.")]
        public CombatMove evade;
        public CombatMove heavy, counter, counterAlternative;
        public ShastraCombatController.AttackCombo[] attackCombos;
        [Min(.1f)] public float lungeReach = 1.5f;
        [Tooltip("Optional guard state. Supply an unarmed guard before enabling fist blocking.")]
        public string blockState = "Base Layer.Combat.Block";
    }
}
