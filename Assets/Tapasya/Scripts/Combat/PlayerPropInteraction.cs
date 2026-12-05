using UnityEngine;
using UnityEngine.InputSystem;

namespace Tapasya.Combat
{
    [RequireComponent(typeof(ShastraCombatController))]
    public sealed class PlayerPropInteraction : MonoBehaviour
    {
        public float pickupRange = 2, throwSpeed = 14;
        [Range(0, 1)] public float aimProgress = .5f;
        [Range(0, 1)] public float releaseProgress = .56f;
        public const string AnimationLayer = "Object Upper Body", SpeedParameter = "ObjectPlaybackSpeed";
        public enum Phase { Idle, Preparing, Aiming, Throwing }
        public Phase CurrentPhase { get; private set; }
        public LightThrowable Held { get; private set; }
        public bool IsThrowing => CurrentPhase == Phase.Throwing;
        public bool IsAiming => CurrentPhase == Phase.Preparing || CurrentPhase == Phase.Aiming;
        public bool ThrowRequested => throwRequested || IsThrowing;
        public bool CanBeginAim => CurrentPhase == Phase.Idle && CanAim();
        public float AnimationProgress => objectLayer >= 0 && bridge && bridge.animator ?
            IsThrowing ? bridge.MoveAnimationProgress(objectLayer, bridge.animator.GetCurrentAnimatorStateInfo(objectLayer).normalizedTime) :
                Mathf.Clamp01(bridge.animator.GetCurrentAnimatorStateInfo(objectLayer).normalizedTime) : 0;
        public bool IsPendingPickup => pending;
        ShastraCombatController combat;
        CombatAnimatorBridge bridge;
        CombatMove throwMove;
        LightThrowable pending;
        bool released;
        bool throwRequested, clipObserved;
        int objectLayer = -1, requestedFrame, stateHash;
        float aimStarted;
        PlayerInput input;
        Transform chest;
        void Awake()
        {
            combat = GetComponent<ShastraCombatController>(); bridge = combat.animationBridge;
            throwMove = Resources.Load<CombatMove>("Interaction/ThrowObject");
            input = GetComponent<PlayerInput>();
            if (bridge && bridge.animator) chest = bridge.animator.GetBoneTransform(HumanBodyBones.Chest);
        }
        public LightThrowable Nearest()
        {
            LightThrowable best = null; float distance = pickupRange * pickupRange;
            Vector3 eye = transform.position + Vector3.up;
            foreach (var prop in LightThrowable.Available)
            {
                if (!prop || !prop.isActiveAndEnabled || !prop.CanPickup) continue;
                Vector3 center = prop.WorldBounds.center, delta = center - eye;
                if (Vector3.Dot(transform.forward, Vector3.ProjectOnPlane(delta, Vector3.up).normalized) < -.1f || delta.sqrMagnitude > distance) continue;
                bool obstructed = false;
                foreach (var hit in Physics.RaycastAll(eye, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(prop.transform)) { obstructed = true; break; }
                if (obstructed) continue;
                best = prop; distance = delta.sqrMagnitude;
            }
            return best;
        }
        public bool Interact()
        {
            var recall = GetComponent<ParashuRecall>();
            if (recall && recall.IsAnimating) return false;
            var motor = GetComponent<StarterAssets.ThirdPersonController>();
            if ((motor && !motor.Grounded) || combat.IsParryCounterProtected) return false;
            if (!isActiveAndEnabled || !combat.Health || combat.Health.IsDead || combat.IsBusy || combat.IsBlocking || combat.IsGuardBroken || IsThrowing || (combat.Bow && combat.Bow.IsActive) || Time.timeScale <= 0) return false;
            if (Held) return false;
            if (pending) return false;
            var candidate = Nearest(); if (!candidate) return false;
            if (!combat.IsUnarmed)
            {
                if (!combat.RequestToggleWeapon()) return false;
                pending = candidate; return true;
            }
            return Pickup(candidate);
        }
        bool Pickup(LightThrowable candidate)
        {
            if (!candidate || Vector3.Distance(transform.position + Vector3.up, candidate.WorldBounds.center) > pickupRange) return false;
            var hand = bridge.animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (!candidate.Hold(hand)) return false;
            Held = candidate; return true;
        }
        bool CanAim()
        {
            var recall = GetComponent<ParashuRecall>();
            if (recall && recall.IsAnimating) return false;
            var motor = GetComponent<StarterAssets.ThirdPersonController>();
            return combat.AxeCombatAvailable && isActiveAndEnabled && Held && input && input.inputIsActive && input.currentActionMap != null && input.currentActionMap.name == "Player" && Time.timeScale > 0 &&
                (!motor || motor.Grounded) && combat.Health && !combat.Health.IsDead && !combat.IsBusy && !combat.IsBlocking && !combat.IsGuardBroken && !combat.IsParryCounterProtected && !(combat.Bow && combat.Bow.IsActive);
        }
        public bool BeginAim()
        {
            if (CurrentPhase != Phase.Idle || !CanAim() || !throwMove || !bridge || !bridge.animator) return false;
            var animator = bridge.animator;
            objectLayer = animator.GetLayerIndex(AnimationLayer);
            stateHash = Animator.StringToHash(AnimationLayer + ".HoldObject");
            if (objectLayer < 0 || !animator.HasState(objectLayer, stateHash)) return false;
            animator.SetFloat(SpeedParameter, 1);
            animator.SetLayerWeight(objectLayer, 0);
            animator.Play(stateHash, objectLayer, 0);
            requestedFrame = Time.frameCount; clipObserved = false; aimStarted = Time.time;
            CurrentPhase = Phase.Preparing; throwRequested = released = false;
            GetComponent<StarterAssets.ThirdPersonController>()?.FaceCombatTarget(null);
            return true;
        }
        public bool ToggleAim()
        {
            if (IsThrowing) return false;
            if (IsAiming) { CancelAim(); return true; }
            return BeginAim();
        }
        public bool RequestThrow()
        {
            if (IsThrowing || throwRequested || !Held) return false;
            if (CurrentPhase == Phase.Idle && !BeginAim()) return false;
            throwRequested = true;
            return true;
        }
        public void CancelAim()
        {
            CurrentPhase = Phase.Idle; throwRequested = false;
            if (objectLayer >= 0 && bridge && bridge.animator)
            {
                bridge.animator.SetLayerWeight(objectLayer, 0);
                bridge.animator.SetFloat(SpeedParameter, 1);
                bridge.animator.Play(AnimationLayer + ".Empty", objectLayer);
            }
            var targeting = GetComponent<CombatTargeting>();
            GetComponent<StarterAssets.ThirdPersonController>()?.FaceCombatTarget(targeting && targeting.Target ? targeting.Target.transform : null);
        }
        void Update()
        {
            if (Held && !Held.gameObject.activeInHierarchy) { Cancel(); return; }
            if (combat.Health.IsDead) { Cancel(); return; }
            if (!input || !input.inputIsActive || input.currentActionMap == null || input.currentActionMap.name != "Player" || Time.timeScale <= 0)
            { pending = null; if (IsAiming) CancelAim(); else if (IsThrowing) Cancel(); return; }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && IsAiming) CancelAim();
            if (pending && !combat.IsBusy)
            {
                var candidate = pending; pending = null;
                if (combat.IsUnarmed) Pickup(candidate);
            }
            if (CurrentPhase == Phase.Idle) return;
            if (combat.IsBusy || combat.IsBlocking || combat.IsGuardBroken || combat.IsParryCounterProtected) { Cancel(); return; }
            var animator = bridge.animator;
            var state = animator.GetCurrentAnimatorStateInfo(objectLayer);
            if (state.fullPathHash != stateHash || animator.GetCurrentAnimatorClipInfoCount(objectLayer) == 0)
            {
                if (!animator.IsInTransition(objectLayer) && (clipObserved || Time.frameCount > requestedFrame + 2)) CancelAim();
                return;
            }
            clipObserved = true;
            if (CurrentPhase == Phase.Preparing && Time.time - aimStarted >= .18f) CurrentPhase = Phase.Aiming;
            if (CurrentPhase == Phase.Aiming && throwRequested)
            {
                if (!bridge.TryBeginMoveAnimation(throwMove, objectLayer))
                {
                    CancelAim();
                    return;
                }
                CurrentPhase = Phase.Throwing;
                stateHash = Animator.StringToHash(AnimationLayer + ".ThrowObject");
                animator.CrossFadeInFixedTime(stateHash, .08f, objectLayer, 0);
                requestedFrame = Time.frameCount; clipObserved = false;
                animator.SetFloat(SpeedParameter, throwMove.playbackSpeed);
                return;
            }
            if (!IsThrowing) return;
            if (!bridge.TryAdvanceMoveAnimation(objectLayer, stateHash, state.normalizedTime, out float progress, out bool restarted))
            {
                CancelAim();
                return;
            }
            if (restarted) { requestedFrame = Time.frameCount; clipObserved = false; }
            if (!released && progress >= releaseProgress)
            {
                released = true;
                var camera = Camera.main;
                Vector3 origin = Held ? Held.WorldBounds.center : transform.position + Vector3.up;
                bool isometric = GetComponent<StarterAssets.ThirdPersonController>()?.FixedViewHeading.HasValue == true;
                Ray ray = camera && !isometric ? camera.ViewportPointToRay(new Vector3(.5f, .5f)) : new Ray(origin, transform.forward);
                Vector3 aim = ray.GetPoint(20);
                float nearest = 30;
                foreach (var hit in Physics.RaycastAll(ray, 30, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(transform) && (!Held || !hit.transform.IsChildOf(Held.transform)) && hit.distance < nearest)
                    { nearest = hit.distance; aim = hit.point; }
                if (isometric && TryGetComponent<CombatTargeting>(out var targeting) &&
                    targeting.FindDirectionalTarget(origin, transform.forward, 20, out var assisted, Held ? Held.transform : null))
                    aim = assisted;
                float flight = Mathf.Clamp(Vector3.Distance(origin, aim) / Mathf.Max(1, throwSpeed), .12f, 2);
                Vector3 velocity = (aim - origin) / flight - Physics.gravity * (flight * .5f);
                if (Held) Held.Release(gameObject, velocity);
                Tapasya.Audio.GameAudio.Play("Swing", origin, .4f, pitch: .9f);
                GetComponent<CombatCameraShake>()?.ThrowKick(.025f);
                Held = null;
            }
            if (progress >= (bridge.HasClipSequence(objectLayer) ? 1 : .98f)) CancelAim();
        }
        void LateUpdate()
        {
            if (CurrentPhase == Phase.Idle || !bridge || !bridge.animator || objectLayer < 0) return;
            bridge.animator.SetLayerWeight(objectLayer, Mathf.SmoothStep(0, 1, (Time.time - aimStarted) / .18f));
            if (!IsAiming && released) return;
            var camera = Camera.main;
            if (!camera || GetComponent<StarterAssets.ThirdPersonController>()?.FixedViewHeading.HasValue == true) return;
            Vector3 facing = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            var movement = GetComponent<StarterAssets.ThirdPersonController>();
            var cameraTarget = movement ? movement.CinemachineCameraTarget : null;
            Quaternion cameraRotation = cameraTarget ? cameraTarget.transform.rotation : Quaternion.identity;
            if (facing.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(facing);
            if (cameraTarget) cameraTarget.transform.rotation = cameraRotation;
            if (chest)
            {
                float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(camera.transform.forward.y, -1, 1)) * Mathf.Rad2Deg, -45, 60);
                chest.rotation = Quaternion.AngleAxis(-pitch * .7f, transform.right) * chest.rotation;
            }
        }
        public void Cancel()
        {
            pending = null;
            if (Held) Held.Release(gameObject, Vector3.zero);
            Held = null;
            CancelAim();
        }
        void OnApplicationFocus(bool focused) { if (!focused && IsAiming) CancelAim(); }
        void OnDisable() { Cancel(); }
    }
}
