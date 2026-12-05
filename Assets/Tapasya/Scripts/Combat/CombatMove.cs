using UnityEngine;

namespace Tapasya.Combat
{
    [CreateAssetMenu(menuName = "Tapasya/Combat/Move")]
    public sealed class CombatMove : ScriptableObject
    {
        [Tooltip("First clip played for this move. Empty uses the Animator state's assigned clip.")]
        public AnimationClip animationClip;
        [Tooltip("Clips played in order after Animation Clip. Move timing uses the full sequence.")]
        public AnimationClip[] additionalAnimationClips = System.Array.Empty<AnimationClip>();
        [Tooltip("Separate combat settings for the second strike of a ground two-tap attack.")]
        public CombatMove groundFollowUp;
        [Tooltip("Clip for the second strike of a ground two-tap attack. Empty uses the follow-up move's clip.")]
        public AnimationClip groundFollowUpClip;
        public bool HasAnimationSequence => System.Array.Exists(
            additionalAnimationClips ?? System.Array.Empty<AnimationClip>(), clip => clip);
        public string stateName;
        [SerializeField, HideInInspector] private AnimationClip animationSlot;
        internal AnimationClip AnimationSlot => animationSlot;
        internal void CopyAnimationFrom(CombatMove move)
        {
            stateName = move.stateName;
            animationClip = move.animationClip;
            additionalAnimationClips = move.additionalAnimationClips;
            animationSlot = move.animationSlot;
        }
        [Min(.1f)] public float playbackSpeed = 1;
        public float damage = 15;
        [Min(1)] public int enemyGuardDamage = 1;
        public bool breaksEnemyGuard;
        public bool groundedStagger;
        [Header("Air combat")]
        [Min(0)] public float launchSpeed;
        [Tooltip("Ground impact radius in metres. A positive radius replaces blade sampling with one animation-triggered impact.")]
        [Min(0)] public float groundImpactRadius;
        public bool aerialAttack;
        [Tooltip("Use the player motor to descend and require ground contact for the impact.")]
        public bool slamToGround;
        [Min(0)] public float airSuspension = .32f;
        public bool heavyAttack;
        [Min(0)] public float cooldown = .15f;
        [Range(0, 1)] public float hitStart = .25f, hitEnd = .5f;
        [System.Serializable]
        public struct DamageWindow
        {
            [Range(0, 1)] public float start, end;
        }
        [Tooltip("Additional strike phases in the same clip. Targets still take damage once per move.")]
        public DamageWindow[] additionalDamageWindows = System.Array.Empty<DamageWindow>();
        public float LastDamageTime
        {
            get
            {
                float last = hitEnd;
                foreach (var window in additionalDamageWindows ?? System.Array.Empty<DamageWindow>()) last = Mathf.Max(last, window.end);
                return last;
            }
        }
        public bool DamageActive(float progress, float lead = 0)
        {
            if (progress >= hitStart - lead && progress <= hitEnd) return true;
            foreach (var window in additionalDamageWindows ?? System.Array.Empty<DamageWindow>())
                if (progress >= window.start - lead && progress <= window.end) return true;
            return false;
        }
        [Range(0, 1)] public float comboStart = .45f, comboEnd = .85f;
        [Header("Confirmed-hit cancels (normalized clip time)")]
        public bool allowHitCancels = true;
        [Range(0, 1)] public float cancelStart = .45f, cancelEnd = .95f;
        public bool cancelIntoAttack = true, cancelIntoDodge = true,
            cancelIntoJump = true, cancelIntoWeaponSwitch = true;
        public bool HitCancelActive(float progress) => allowHitCancels &&
            progress >= cancelStart && progress <= cancelEnd;
        [Header("Attack recovery")]
        [Tooltip("Accelerate only after this progress and the final damage window.")]
        [Range(0, 1)] public float recoveryStart = 1;
        [Tooltip("Return to locomotion at this progress, after all damage windows.")]
        [Range(0, 1)] public float recoveryEnd = 1;
        [Min(1)] public float recoverySpeed = 1;
        [Min(0)] public float entryBlendDuration;
        [Min(0)] public float exitBlendDuration = .12f;
        public float RecoveryProgress => Mathf.Max(recoveryStart, LastDamageTime);
        public float CompletionProgress => Mathf.Max(recoveryEnd, RecoveryProgress);
        [Range(0, 1)] public float invulnerableStart = .1f, invulnerableEnd = .65f;
        [Min(0)] public float dodgeDistance = 3;
        [Tooltip("Optional directional dodge clips. Animation Clip is the forward dodge.")]
        public AnimationClip dodgeBackwardClip, dodgeLeftClip, dodgeRightClip;
        public bool unblockable;
        [Tooltip("Conjure a second axe for this attack. Both blades share the swing's target deduplication.")]
        public bool dualAxes;
        [Header("Parashu grip (relative to the equipped grip)")]
        public Vector3 gripPositionOffset;
        public Vector3 gripEulerOffset;
        [Tooltip("Use a custom hand-local grip pose instead of offsets from the equipped grip.")]
        public bool useCustomGripPose;
        public Vector3 customGripLocalPosition;
        public Vector3 customGripLocalEulerAngles;
        [Tooltip("Finish the smooth grip change at this clip progress, capped at the first damage window.")]
        [Range(.01f, 1)] public float gripReadyProgress = .15f;
        [Tooltip("Keep the player at the attack's starting position instead of automatically lunging toward a target.")]
        public bool inPlace;
        [Tooltip("Authored forward displacement by normalized clip progress, at humanoid scale 1. The character motor applies this instead of target lunging.")]
        public AnimationCurve forwardDisplacement = new AnimationCurve();
        [Tooltip("Use a body bone for this move's hit volume instead of the equipped weapon.")]
        public bool useBodyHitbox;
        [Tooltip("Anchor this move's hit volume to the player's facing instead of the equipped weapon.")]
        public bool useForwardHitbox;
        public HumanBodyBones hitBone = HumanBodyBones.RightFoot;
        public Vector3 bodyHitCenter;
        public Vector3 bodyHitHalfExtents = new Vector3(.22f, .22f, .28f);
        [Tooltip("Push enemies along the attacker's horizontal motion, or facing when stationary.")]
        public bool pushAlongAttackerMotion;
        [Min(0)] public float knockbackDistance;
        [Min(.01f)] public float knockbackDuration = .2f;
        [Tooltip("Nonzero makes this move knock a surviving enemy down.")]
        [Min(0)] public float knockdownDuration;
        [Header("Parashu slash releases")]
        [Tooltip("One entry per OnSlashRelease marker, in timeline order. An empty list emits no waves.")]
        public SlashingWave.Settings[] slashReleases = System.Array.Empty<SlashingWave.Settings>();

        private void OnValidate()
        {
            hitEnd = Mathf.Max(hitStart, hitEnd);
            for (int i = 0; i < (additionalDamageWindows?.Length ?? 0); i++)
            {
                var window = additionalDamageWindows[i];
                window.start = Mathf.Clamp01(window.start); window.end = Mathf.Clamp(window.end, window.start, 1);
                additionalDamageWindows[i] = window;
            }
            comboEnd = Mathf.Max(comboStart, comboEnd);
            cancelEnd = Mathf.Max(cancelStart, cancelEnd);
            recoveryEnd = Mathf.Max(recoveryStart, recoveryEnd);
            invulnerableEnd = Mathf.Max(invulnerableStart, invulnerableEnd);
        }
    }
}
