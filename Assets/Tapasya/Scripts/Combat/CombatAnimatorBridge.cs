using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    // Gameplay follows real clip progress; no fallback timer or dummy clip.
    [DefaultExecutionOrder(100)]
    public sealed class CombatAnimatorBridge : MonoBehaviour
    {
        public Animator animator;
        public int layer;
        public const string EquipmentLayer = "Equipment Upper Body";
        public const string GuardLayer = "Guard Upper Body";
        private int GuardLayerIndex => animator && GetComponent<ShastraCombatController>() ? animator.GetLayerIndex(GuardLayer) : -1;
        private bool maskedGuard;
        private int BlockLayer => maskedGuard && GuardLayerIndex >= 0 ? GuardLayerIndex : layer;
        private int activeLayer;
        public string blockParameter = "CombatBlock";
        public string activeParameter = "CombatActive";
        public string blockState = "Base Layer.Combat.Block";
        public void SetCombatStyle(bool unarmed)
        {
            SetBool("CombatUnarmed", unarmed);
            if (!animator || !animator.runtimeAnimatorController) return;
            foreach (var parameter in animator.parameters)
                if (parameter.name == "CombatStyle" && parameter.type == AnimatorControllerParameterType.Float)
                    animator.SetFloat(parameter.nameHash, unarmed ? 1 : 0);
        }
        private int activeHash;
        private bool requested;
        private int requestedFrame;
        private bool clipObserved;
        private bool blockRequested;
        private float recoilStarted, recoilDuration;
        private Transform chest;
        public void RecoilGuard(float duration)
        { recoilStarted = Time.time; recoilDuration = Mathf.Max(.01f, duration); }
        public void PlayGuardBreak()
        {
            recoilDuration = 0;
            int hash = Animator.StringToHash("Base Layer.Combat.Stagger");
            if (animator && animator.isActiveAndEnabled && animator.HasState(layer, hash))
                animator.CrossFadeInFixedTime(hash, .05f, layer, 0);
        }
        public void PlayHitReaction()
        {
            int hash = Animator.StringToHash("Base Layer.Combat.LightHit");
            if (animator && animator.isActiveAndEnabled && animator.HasState(layer, hash))
                animator.CrossFadeInFixedTime(hash, .04f, layer, 0);
        }
        public void EndGuardBreak()
        {
            int hash = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
            if (animator && animator.isActiveAndEnabled && animator.HasState(layer, hash))
                animator.CrossFadeInFixedTime(hash, .1f, layer, 0);
        }
        private void LateUpdate()
        {
            // Refresh while guard is held so changing direction input also changes the pose layer.
            if (blockRequested) SetBlock(true);
            if (!blockRequested || recoilDuration <= 0 || !animator || !animator.isActiveAndEnabled || !animator.isHuman) return;
            float t = (Time.time - recoilStarted) / recoilDuration;
            if (t >= 1) { recoilDuration = 0; return; }
            if (!chest) chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest)
            {
                // Fast compression at contact, then settle back into the sampled guard.
                float weight = t < .2f ? t / .2f : (1 - t) / .8f;
                chest.localRotation *= Quaternion.Euler(-12 * weight, 0, 3 * weight);
            }
        }
        private int BlockHash
        {
            get
            {
                string state = blockState ?? "";
                return Animator.StringToHash(maskedGuard && GuardLayerIndex >= 0 ? GuardLayer + "." + state.Substring(state.LastIndexOf('.') + 1) : state);
            }
        }
        public bool IsBlockPoseReady => blockRequested && animator && animator.isActiveAndEnabled &&
            animator.GetCurrentAnimatorStateInfo(BlockLayer).fullPathHash == BlockHash &&
            animator.GetCurrentAnimatorStateInfo(BlockLayer).normalizedTime >= .04f &&
            animator.GetCurrentAnimatorClipInfoCount(BlockLayer) > 0;
        private Animator cachedAnimator;
        private RuntimeAnimatorController cachedController;
        private readonly System.Collections.Generic.HashSet<int> boolParameters = new System.Collections.Generic.HashSet<int>();
        private void OnEnable()
        {
            cachedAnimator = null; cachedController = null;
            boolParameters.Clear(); requested = false; blockRequested = false; maskedGuard = false; playingMove = null;
            recoilDuration = 0; chest = null;
            int guardLayer = GuardLayerIndex;
            if (guardLayer >= 0) animator.SetLayerWeight(guardLayer, 0);
        }
        private bool normalizeAttackSpeed, attackSpeedNormalized;
        private CombatMove playingMove;
        private RuntimeAnimatorController sourceController;
        private AnimatorOverrideController moveController;
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> originalClips = new();
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> overriddenClips = new();
        private readonly Dictionary<int, (AnimationClip slot, AnimationClip clip)> moveClipsByLayer = new();
        private sealed class ClipSequence
        {
            public CombatMove Move;
            public readonly List<AnimationClip> Clips = new();
            public float Duration, CompletedTime;
            public int Index, RestartFrame = -1;
        }
        private readonly Dictionary<int, ClipSequence> clipSequences = new();
        internal bool IsPlayingSequence => requested && clipSequences.ContainsKey(activeLayer);
        internal bool HasClipSequence(int playLayer) => clipSequences.ContainsKey(playLayer);
#if UNITY_EDITOR
        internal bool PreviewAnimatorOverride { get; set; }
#endif

        internal bool TryBeginMoveAnimation(CombatMove move, int playLayer, AnimationClip clipOverride = null)
        {
            AnimationClip first = clipOverride ? clipOverride : move.animationClip;
            bool useSequence = move.HasAnimationSequence;
#if UNITY_EDITOR
            useSequence &= !PreviewAnimatorOverride;
#endif
            if (!useSequence)
            {
                if (!TryApplyMoveAnimation(move, playLayer, first)) return false;
                clipSequences.Remove(playLayer);
                return true;
            }

            if (!first) first = move.AnimationSlot;
            if (!first || first.length <= 0)
            {
                Debug.LogError($"Combat Move '{move.name}' needs a first animation clip to play the sequence.", move);
                return false;
            }
            foreach (var clip in move.additionalAnimationClips)
                if (clip && clip.length <= 0)
                {
                    Debug.LogError($"Combat Move '{move.name}' contains an empty animation clip.", move);
                    return false;
                }
            if (!TryApplyMoveAnimation(move, playLayer, first)) return false;

            if (!clipSequences.TryGetValue(playLayer, out var sequence))
                clipSequences[playLayer] = sequence = new ClipSequence();
            sequence.Move = move;
            sequence.Index = 0;
            sequence.RestartFrame = -1;
            sequence.CompletedTime = 0;
            sequence.Clips.Clear();
            sequence.Clips.Add(first);
            sequence.Duration = first.length;
            foreach (var clip in move.additionalAnimationClips)
            {
                if (!clip) continue;
                sequence.Clips.Add(clip);
                sequence.Duration += clip.length;
            }
            return true;
        }

        private bool TryApplyMoveAnimation(CombatMove move, int playLayer, AnimationClip clip)
        {
#if UNITY_EDITOR
            if (PreviewAnimatorOverride) return true;
#endif
            if (!animator || !animator.runtimeAnimatorController || !move) return false;
            var controller = animator.runtimeAnimatorController;
            if (moveController && controller != moveController)
            {
                Destroy(moveController);
                moveController = null;
                moveClipsByLayer.Clear();
            }
            if (sourceController != controller && !moveController)
            {
                sourceController = controller;
                originalClips.Clear();
                if (controller is AnimatorOverrideController existing) existing.GetOverrides(originalClips);
            }

            var slot = move.AnimationSlot;
            if (!moveController && (!clip || slot && clip == OriginalClip(slot))) return true;
            if (clip && (!slot || !ContainsSlot(slot)))
            {
                Debug.LogError($"Combat Move '{move.name}' has no clip binding for Animator state '{move.stateName}'.", move);
                return false;
            }
            if (clip == OriginalClip(slot)) clip = null;
            if (!moveController)
            {
                var baseController = controller is AnimatorOverrideController existing
                    ? existing.runtimeAnimatorController : controller;
                moveController = new AnimatorOverrideController(baseController);
                if (originalClips.Count == 0) moveController.GetOverrides(originalClips);
            }
            if (moveClipsByLayer.TryGetValue(playLayer, out var current) && current == (slot, clip)) return true;
            if (!clip && !moveClipsByLayer.ContainsKey(playLayer)) return true;
            if (clip) moveClipsByLayer[playLayer] = (slot, clip);
            else moveClipsByLayer.Remove(playLayer);
            overriddenClips.Clear();
            overriddenClips.AddRange(originalClips);
            foreach (var binding in moveClipsByLayer.Values)
            {
                int index = overriddenClips.FindIndex(pair => pair.Key == binding.slot);
                if (index >= 0) overriddenClips[index] = new(binding.slot, binding.clip);
            }
            moveController.ApplyOverrides(overriddenClips);
            if (animator.runtimeAnimatorController != moveController) animator.runtimeAnimatorController = moveController;
            return true;
        }

        private bool ContainsSlot(AnimationClip slot)
        {
            if (sourceController is AnimatorOverrideController || moveController)
                return originalClips.Exists(pair => pair.Key == slot);
            return System.Array.IndexOf(sourceController.animationClips, slot) >= 0;
        }

        private AnimationClip OriginalClip(AnimationClip slot)
        {
            int index = originalClips.FindIndex(pair => pair.Key == slot);
            return index >= 0 && originalClips[index].Value ? originalClips[index].Value : slot;
        }

        private void OnDestroy()
        {
            if (!moveController) return;
            if (animator && animator.runtimeAnimatorController == moveController)
                animator.runtimeAnimatorController = sourceController;
            Destroy(moveController);
        }
        private float requestedPlaybackSpeed, requestedWindup, requestedContact;
        private float playbackTimeScale = 1;

        internal void SetPlaybackTimeScale(float scale)
        {
            if (animator) animator.speed *= scale / playbackTimeScale;
            playbackTimeScale = scale;
        }

        private void NormalizeAttackSpeed(AnimatorStateInfo state)
        {
            if (!normalizeAttackSpeed || attackSpeedNormalized || state.fullPathHash != activeHash) return;
            var clips = animator.GetCurrentAnimatorClipInfo(layer);
            if (clips.Length == 0) return;
            float rate = requestedPlaybackSpeed;
            if (requestedWindup > 0)
            {
                float duration = clipSequences.TryGetValue(activeLayer, out var sequence) ? sequence.Duration : clips[0].clip.length;
                rate = Mathf.Min(rate, duration * requestedContact / requestedWindup);
            }
            // Enemy overrides reuse the player's accelerated attack states. Cancel that
            // state multiplier so enemy windups use real seconds, independent of player tuning.
            animator.speed = playbackTimeScale * rate / Mathf.Max(.01f, Mathf.Abs(state.speed * state.speedMultiplier));
            attackSpeedNormalized = true;
        }
        public bool TryPlay(CombatMove move, bool normalizeStateSpeed = false, float minimumWindup = 0, float contact = .35f, float playbackMultiplier = 1, float entryBlendOverride = 0, AnimationClip clipOverride = null, float? playbackSpeedOverride = null)
        {
            if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController || !move || string.IsNullOrEmpty(move.stateName)) return false;
            int hash = Animator.StringToHash(move.stateName);
            int playLayer = move.stateName.StartsWith(EquipmentLayer + ".") ? animator.GetLayerIndex(EquipmentLayer) : layer;
            if (playLayer < 0 || playLayer >= animator.layerCount || !animator.HasState(playLayer, hash)) return false;
            if (!TryBeginMoveAnimation(move, playLayer, clipOverride)) return false;
            bool replacingBlend = requested && activeLayer == playLayer && animator.IsInTransition(playLayer);
            activeLayer = playLayer;
            playingMove = move;
            activeHash = hash; requested = true; requestedFrame = Time.frameCount; clipObserved = false;
            SetBool(activeParameter, activeLayer == layer); SetBlock(false);
            if (activeLayer != layer) animator.SetLayerWeight(activeLayer, 1);
            requestedPlaybackSpeed = Mathf.Max(.1f, playbackSpeedOverride ?? move.playbackSpeed * playbackMultiplier);
            animator.speed = playbackTimeScale * requestedPlaybackSpeed;
            normalizeAttackSpeed = normalizeStateSpeed; attackSpeedNormalized = false;
            requestedWindup = minimumWindup; requestedContact = contact;
            float blendDuration = entryBlendOverride > 0 ? entryBlendOverride : move.entryBlendDuration;
            // A fast follow-up can arrive while the previous crossfade is still in flight.
            // Enter the new state directly when replacing that blend.
            if (blendDuration > 0 && !normalizeStateSpeed && !replacingBlend)
                animator.CrossFadeInFixedTime(hash, blendDuration, activeLayer, 0);
            else animator.Play(hash, activeLayer, 0);
            if (normalizeStateSpeed)
            {
                animator.Update(0);
                NormalizeAttackSpeed(animator.GetCurrentAnimatorStateInfo(activeLayer));
            }
            return true;
        }
        public bool TryReadProgress(out float progress, out bool interrupted)
        {
            progress = 0; interrupted = false;
            if (!requested) return false;
            if (!animator || !animator.isActiveAndEnabled) { interrupted = true; return false; }
            var state = animator.GetCurrentAnimatorStateInfo(activeLayer);
            if (animator.IsInTransition(activeLayer))
            {
                var next = animator.GetNextAnimatorStateInfo(activeLayer);
                if (next.fullPathHash == activeHash)
                {
                    clipObserved = true;
                    return TryReadSequenceProgress(next.normalizedTime, out progress, out interrupted);
                }
            }
            // A LateUpdate Play request can expose the previous state or an empty clip list
            // during the next Animator evaluation. Wait briefly without authorizing damage.
            if (state.fullPathHash != activeHash || animator.GetCurrentAnimatorClipInfoCount(activeLayer) == 0)
            {
                interrupted = clipObserved || Time.frameCount > requestedFrame + 2;
                return false;
            }
            clipObserved = true;
            NormalizeAttackSpeed(state);
            if (!TryReadSequenceProgress(state.normalizedTime, out progress, out interrupted)) return false;
            if (!normalizeAttackSpeed && playingMove)
                animator.speed = playbackTimeScale * requestedPlaybackSpeed * (progress >= playingMove.RecoveryProgress ? Mathf.Max(1, playingMove.recoverySpeed) : 1);
            return true;
        }
        private bool TryReadSequenceProgress(float normalized, out float progress, out bool interrupted)
        {
            interrupted = !TryAdvanceMoveAnimation(activeLayer, activeHash, normalized, out progress, out bool restarted);
            if (restarted)
            {
                requestedFrame = Time.frameCount;
                clipObserved = false;
            }
            return !interrupted;
        }

        internal float MoveAnimationProgress(int playLayer, float normalized)
        {
            float progress = Mathf.Clamp01(normalized);
            if (!clipSequences.TryGetValue(playLayer, out var sequence)) return progress;
            if (sequence.RestartFrame == Time.frameCount && normalized >= 1) return sequence.CompletedTime / sequence.Duration;
            return Mathf.Clamp01((sequence.CompletedTime + progress * sequence.Clips[sequence.Index].length) / sequence.Duration);
        }

        internal bool TryAdvanceMoveAnimation(int playLayer, int stateHash, float normalized, out float progress, out bool restarted)
        {
            restarted = false;
            progress = MoveAnimationProgress(playLayer, normalized);
            if (!clipSequences.TryGetValue(playLayer, out var sequence) || normalized < 1 ||
                sequence.RestartFrame == Time.frameCount) return true;
            if (sequence.Index + 1 == sequence.Clips.Count)
            {
                progress = 1;
                return true;
            }
            if (!TryApplyMoveAnimation(sequence.Move, playLayer, sequence.Clips[sequence.Index + 1])) return false;
            sequence.CompletedTime += sequence.Clips[sequence.Index].length;
            sequence.Index++;
            sequence.RestartFrame = Time.frameCount;
            animator.Play(stateHash, playLayer, 0);
            restarted = true;
            return true;
        }
        public void FinishRecovery(float blendDuration)
        {
            Cancel();
            int hash = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
            if (animator && animator.isActiveAndEnabled && animator.HasState(layer, hash))
                animator.CrossFadeInFixedTime(hash, blendDuration, layer, 0);
        }
        public void PlayAirFall()
        {
            int hash = Animator.StringToHash("Base Layer.InAir");
            if (animator && animator.isActiveAndEnabled && animator.HasState(0, hash))
                animator.CrossFadeInFixedTime(hash, .08f, 0, 0);
        }
        public void SetBlock(bool value)
        {
            bool entering = value && !blockRequested;
            int guardLayer = GuardLayerIndex;
            var combat = GetComponent<ShastraCombatController>();
            var input = GetComponent<StarterAssets.StarterAssetsInputs>();
            bool useMask = value && guardLayer >= 0 &&
                (!combat || combat.IsUnarmed || (input && input.move != Vector2.zero));
            bool changingLayer = value && blockRequested && maskedGuard != useMask;
            bool leavingFullBody = blockRequested && !maskedGuard && (!value || useMask);
            maskedGuard = useMask;
            blockRequested = value;
            if (!value) recoilDuration = 0;
            SetBool(blockParameter, value && !useMask);
            if (guardLayer >= 0) animator.SetLayerWeight(guardLayer, useMask ? 1 : 0);
            if (leavingFullBody && useMask && animator && animator.isActiveAndEnabled)
            {
                int locomotion = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
                if (animator.HasState(layer, locomotion))
                    animator.CrossFadeInFixedTime(locomotion, .1f, layer, 0);
            }
            if ((entering || changingLayer) && animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController &&
                BlockLayer >= 0 && BlockLayer < animator.layerCount && animator.HasState(BlockLayer, BlockHash))
            {
                requested = false; SetBool(activeParameter, false);
                animator.speed = playbackTimeScale;
                animator.Play(BlockHash, BlockLayer, 0);
            }
        }
        private void SetBool(string name, bool value)
        {
            // Inactive pooled animators can expose an empty parameter list before initialization.
            if (!animator || !animator.isInitialized || !animator.runtimeAnimatorController) return;
            if (cachedAnimator != animator || cachedController != animator.runtimeAnimatorController)
            {
                cachedAnimator = animator; cachedController = animator.runtimeAnimatorController;
                boolParameters.Clear();
                foreach (var p in animator.parameters) if (p.type == AnimatorControllerParameterType.Bool) boolParameters.Add(p.nameHash);
            }
            int hash = Animator.StringToHash(name);
            if (boolParameters.Contains(hash)) animator.SetBool(hash, value);
        }
        public void Cancel()
        {
            if (animator)
            {
                if (requested) animator.speed = playbackTimeScale;
                int equipment = animator.GetLayerIndex(EquipmentLayer);
                if (equipment >= 0) animator.SetLayerWeight(equipment, 0);
            }
            requested = false; playingMove = null; SetBool(activeParameter, false);
        }
        private void Reset() { animator = GetComponent<Animator>(); }
    }
}
