using System.Collections.Generic;
using UnityEngine;
namespace Tapasya.Combat
{
    public sealed class ParashuRecall : MonoBehaviour
    {
        public static event System.Action<Vector3, Vector3, float, float> DebugSweep;
        public bool IsAway => visual;
        public bool IsReturning { get; private set; }
        public bool IsEmbedded { get; private set; }
        public Transform EmbeddedTarget => embeddedTarget;
        public const string AnimationLayer = "Parashu Upper Body";
        public const string SpeedParameter = "ParashuPlaybackSpeed";
        const float ThrowRange = 18f;
        const float CatchDistance = 2f;
        const float ReturnSpeed = 30f;
        public bool IsAnimating => phase != AnimationPhase.None;
        public bool IsFollowUpWindowOpen => IsReturning && phase == AnimationPhase.Catch &&
            !followUpQueued && combat.HasRecallFollowUp && !combat.Health.IsDead && Time.timeScale > 0;
        enum AnimationPhase { None, Throw, Recall, Catch }
        AnimationPhase phase;
        Animator animator;
        int animationLayer = -1, animationHash, requestedFrame;
        bool observed, launched, recallStarted, followUpQueued, caught;
        AxeAttackTrail flightTrail;
        CombatCameraShake feedback;
        ShastraCombatController combat;
        HandWeaponMount mount;
        Transform visual, embeddedTarget;
        Vector3 direction;
        float travelled, returnAge;
        Vector3 commandHeading;
        CombatHealth throwTarget;
        CharacterController returnWaypoint;
        Transform returnAttachment;
        readonly HashSet<CombatHealth> victims = new HashSet<CombatHealth>();
        void Awake() { combat = GetComponent<ShastraCombatController>(); mount = GetComponent<HandWeaponMount>(); animator = combat.animationBridge ? combat.animationBridge.animator : null; feedback = GetComponent<CombatCameraShake>(); }
        void OnEnable() { combat.onHit.AddListener(StopAnimation); }
        bool PlayAnimation(string state, AnimationPhase next)
        {
            if (!animator || !animator.isActiveAndEnabled) return false;
            animationLayer = animator.GetLayerIndex(AnimationLayer);
            int hash = Animator.StringToHash(AnimationLayer + "." + state);
            if (animationLayer < 0 || !animator.HasState(animationLayer, hash)) return false;
            combat.SetBlockHeld(false);
            animationHash = hash; phase = next; observed = false; requestedFrame = Time.frameCount;
            animator.SetLayerWeight(animationLayer, 1);
            animator.SetFloat(SpeedParameter, next == AnimationPhase.Throw ? .8f : 1);
            animator.CrossFadeInFixedTime(hash, .08f, animationLayer, 0);
            return true;
        }
        void StopAnimation() => FinishAnimation(false);

        void FinishAnimation(bool completed)
        {
            bool continueCombo = completed && phase == AnimationPhase.Catch && caught && followUpQueued;
            followUpQueued = caught = false;
            phase = AnimationPhase.None;
            throwTarget = null;
            if (animator && animationLayer >= 0)
            {
                animator.SetLayerWeight(animationLayer, 0);
                animator.SetFloat(SpeedParameter, 1);
                animator.Play(AnimationLayer + ".Empty", animationLayer);
            }
            if (continueCombo) combat.RequestRecallFollowUp();
        }

        internal bool TryQueueFollowUp()
        {
            if (!IsFollowUpWindowOpen) return false;
            followUpQueued = true;
            return true;
        }

        public bool Throw()
        {
            if (!combat.IsBlocking || !CanThrow()) return false;
            throwTarget = GetComponent<CombatTargeting>()?.ActiveTarget;
            if (!PlayAnimation("Throw", AnimationPhase.Throw)) return false;
            launched = false;
            return true;
        }
        bool CanThrow() => !IsAway && !IsAnimating && !combat.IsUnarmed && CanAnimate() && mount && mount.grip;
        bool CanAnimate() => isActiveAndEnabled && combat.AxeCombatAvailable && !combat.Health.IsDead && !combat.IsBusy && !combat.IsGuardBroken && !combat.IsParryCounterProtected &&
            !(combat.Bow && combat.Bow.IsActive) && !(combat.Props && (combat.Props.Held || combat.Props.IsThrowing)) && Time.timeScale > 0;
        void Launch()
        {
            launched = true;
            var root = new GameObject("Thrown Parashu"); visual = root.transform;
            visual.position = mount.grip.position; visual.rotation = mount.grip.rotation;
            foreach (var mesh in mount.grip.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = mesh.GetComponent<MeshRenderer>(); if (!source) continue;
                var piece = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(visual, false);
                piece.transform.position = mesh.transform.position; piece.transform.rotation = mesh.transform.rotation;
                piece.transform.localScale = mesh.transform.lossyScale;
                piece.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                piece.GetComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
            }
            flightTrail = root.AddComponent<AxeAttackTrail>();
            flightTrail.lifetime = .09f;
            flightTrail.UseGoldenFlightStyle(.28f);
            flightTrail.SetEmitting(true);
            Tapasya.Audio.GameAudio.Play("Swing", visual.position, .65f, pitch: .8f);
            feedback?.ThrowKick(.035f);
            direction = GetTargetOffset(throwTarget, visual.position, out var offset) ? offset.normalized : transform.forward;
            travelled = returnAge = 0; IsReturning = IsEmbedded = false; embeddedTarget = null; victims.Clear();
            combat.SetParashuAway(true); mount.SetAstraHidden(true);
        }
        Vector3 ReadCommandHeading()
        {
            var motor = GetComponent<StarterAssets.ThirdPersonController>();
            if (motor && motor.FixedViewHeading.HasValue &&
                TryGetComponent<StarterAssets.StarterAssetsInputs>(out var input) && input.move.sqrMagnitude > .01f)
                return Quaternion.Euler(0, motor.MovementHeading, 0) *
                    new Vector3(input.move.x, 0, input.move.y).normalized;
            return Quaternion.Euler(0, transform.eulerAngles.y, 0) * Vector3.forward;
        }

        internal bool IsThrowReady(CombatHealth target) =>
            target && combat.IsBlocking && CanThrow() && GetTargetOffset(target, mount.grip.position, out _);

        static bool GetTargetOffset(CombatHealth target, Vector3 origin, out Vector3 offset)
        {
            offset = default;
            if (!target || !target.isActiveAndEnabled || target.IsDead) return false;
            Vector3 point = target.TryGetComponent<CharacterController>(out var body) && body.enabled
                ? body.bounds.center : target.transform.position + Vector3.up;
            offset = point - origin;
            return offset.sqrMagnitude > .0001f && offset.sqrMagnitude <= ThrowRange * ThrowRange;
        }

        public void Recall()
        {
            if (!combat.IsBlocking || !IsAway || IsReturning || IsAnimating || !CanAnimate()) return;
            commandHeading = ReadCommandHeading();
            if (PlayAnimation("Recall", AnimationPhase.Recall)) recallStarted = false;
        }
        void BeginReturn()
        {
            recallStarted = true;
            victims.Clear();
            var health = embeddedTarget ? embeddedTarget.GetComponentInParent<CombatHealth>() : null;
            returnAttachment = embeddedTarget;
            visual.SetParent(null, true);
            IsReturning = true; IsEmbedded = false; embeddedTarget = null; returnAge = 0;
            if (health && !health.IsDead && victims.Add(health))
                Strike(health, transform.position, transform.position - visual.position);
            var targeting = GetComponent<CombatTargeting>();
            var waypoint = targeting ? targeting.ActiveTarget : null;
            if (!waypoint && targeting && mount && mount.grip)
                waypoint = targeting.FindDirectionalTarget(mount.grip.position, commandHeading, ThrowRange,
                    out _, returnAttachment, health);
            returnWaypoint = waypoint && !victims.Contains(waypoint) ? waypoint.GetComponent<CharacterController>() : null;
            if (flightTrail)
            {
                flightTrail.SetEmitting(false);
                flightTrail.SetEmitting(true);
            }
        }
        bool TryGetReturnWaypoint(out Vector3 point)
        {
            point = default;
            if (!returnWaypoint || !returnWaypoint.enabled || !returnWaypoint.gameObject.activeInHierarchy ||
                !returnWaypoint.TryGetComponent<CombatHealth>(out var health) ||
                !health.isActiveAndEnabled || health.IsDead || victims.Contains(health)) return false;

            point = returnWaypoint.bounds.center;
            Vector3 offset = point - visual.position;
            foreach (var hit in Physics.SphereCastAll(visual.position, .35f, offset.normalized, offset.magnitude,
                ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(returnWaypoint.transform) ||
                    (returnAttachment && hit.transform.IsChildOf(returnAttachment)) ||
                    hit.collider.GetComponentInParent<CombatHealth>()) continue;
                return false;
            }
            return true;
        }
        void Embed(RaycastHit hit)
        {
            IsEmbedded = true;
            if (flightTrail) flightTrail.SetEmitting(false);
            visual.position = hit.point - direction * .12f;
            var health = hit.collider.GetComponentInParent<CombatHealth>();
            embeddedTarget = health ? health.transform : hit.transform;
            Transform attachment = hit.collider.transform;
            if (health && attachment == health.transform)
            {
                var targetAnimator = health.GetComponentInChildren<Animator>();
                if (targetAnimator && targetAnimator.isHuman && targetAnimator.avatar && targetAnimator.avatar.isValid)
                    attachment = targetAnimator.GetBoneTransform(HumanBodyBones.Spine) ?? attachment;
            }
            visual.SetParent(attachment, true);
        }
        void Update()
        {
            if (combat.Health.IsDead) { Recover(); StopAnimation(); return; }
            if (IsEmbedded && !visual) { Recover(); StopAnimation(); return; }
            UpdateAnimation();
            if (!visual || IsEmbedded) return;
            Vector3 target = mount && mount.grip ? mount.grip.position : transform.position + Vector3.up * 1.2f;
            Vector3 waypoint = default;
            bool routing = IsReturning && TryGetReturnWaypoint(out waypoint);
            if (!routing) returnWaypoint = null;
            Vector3 destination = routing ? waypoint : target;
            Vector3 offset = IsReturning ? destination - visual.position : direction * 100;
            float step = Mathf.Min((IsReturning ? ReturnSpeed : 24) * Time.deltaTime, offset.magnitude);
            if (IsReturning && !routing && phase == AnimationPhase.Recall && offset.magnitude - step < CatchDistance)
                PlayAnimation("Catch", AnimationPhase.Catch);
            if (!IsReturning) step = Mathf.Min(step, ThrowRange - travelled);
            Vector3 forward = offset.normalized;
            DebugSweep?.Invoke(visual.position, visual.position + forward * step, .35f, 24);
            var hits = Physics.SphereCastAll(visual.position, .35f, forward, step, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.transform.IsChildOf(transform)) continue;
                var health = hit.collider.GetComponentInParent<CombatHealth>();
                if (health && !health.IsDead && victims.Add(health))
                    Strike(health, hit.point, forward);
                if (!IsReturning) { Embed(hit); return; }
                if (routing && returnWaypoint && hit.transform.IsChildOf(returnWaypoint.transform))
                {
                    step = hit.distance;
                    returnWaypoint = null;
                    break;
                }
            }
            visual.position += forward * step;
            visual.Rotate(Vector3.right, 1000 * Time.deltaTime, Space.Self); travelled += step;
            if (!IsReturning && travelled >= ThrowRange) { IsEmbedded = true; if (flightTrail) flightTrail.SetEmitting(false); }
            if (IsReturning)
            {
                returnAge += Time.deltaTime;
                if (routing && step >= offset.magnitude) returnWaypoint = null;
                bool atHand = !routing && Vector3.Distance(visual.position, target) < .15f;
                bool catchReady = phase != AnimationPhase.Catch || (observed && animator.GetCurrentAnimatorStateInfo(animationLayer).normalizedTime >= .45f);
                if (atHand && catchReady)
                {
                    caught = phase == AnimationPhase.Catch;
                    Recover();
                }
                else if (returnAge > 5) { Recover(); StopAnimation(); }
            }
        }
        void UpdateAnimation()
        {
            if (!IsAnimating) return;
            if (combat.IsBusy || combat.IsGuardBroken || combat.IsParryCounterProtected) { StopAnimation(); return; }
            var state = animator.GetCurrentAnimatorStateInfo(animationLayer);
            if (state.fullPathHash != animationHash || animator.GetCurrentAnimatorClipInfoCount(animationLayer) == 0)
            {
                if (!animator.IsInTransition(animationLayer) && (observed || Time.frameCount > requestedFrame + 2)) StopAnimation();
                return;
            }
            observed = true;
            if (phase == AnimationPhase.Throw && !launched && state.normalizedTime >= .36f) Launch();
            if (phase == AnimationPhase.Throw)
                animator.SetFloat(SpeedParameter, state.normalizedTime < .28f ? .8f : state.normalizedTime < .62f ? 1.6f : 1.1f);
            if (phase == AnimationPhase.Recall && !recallStarted && state.normalizedTime >= .15f) BeginReturn();
            if (phase != AnimationPhase.Recall && state.normalizedTime >= .98f) FinishAnimation(true);
        }
        void Strike(CombatHealth health, Vector3 contact, Vector3 pushDirection)
        {
            var result = health.GetComponent<IDamageReceiver>()?.ReceiveDamage(new DamageInfo(gameObject, contact, 24, knockbackDistance: .8f, heavyAttack: true, guardBreakChance: 0, classifyByDamage: false, skipImpactSlowMotion: true, styleId: IsReturning ? "Parashu recall" : "Parashu throw", pushDirection: pushDirection.normalized));
            if (result == DamageResult.Hit) feedback?.Hit(true);
        }
        void LateUpdate()
        {
            if (IsAway && mount) mount.SetAstraHidden(true);
        }
        void Recover()
        {
            returnWaypoint = null;
            returnAttachment = null;
            if (visual && IsReturning)
            {
                feedback?.ThrowKick(.055f);
                Tapasya.Audio.GameAudio.Play("Weapon", transform.position, .55f, pitch: .8f);
            }
            if (visual) Destroy(visual.gameObject); visual = null;
            IsReturning = IsEmbedded = false; embeddedTarget = null;
            if (combat) combat.SetParashuAway(false, !isActiveAndEnabled);
            if (mount) mount.SetAstraHidden(combat && combat.Bow && combat.Bow.IsActive);
        }
        void OnDisable() { if (combat) combat.onHit.RemoveListener(StopAnimation); Recover(); StopAnimation(); }
    }
}
