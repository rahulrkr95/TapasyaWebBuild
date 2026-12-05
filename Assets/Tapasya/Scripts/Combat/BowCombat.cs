using Unity.Cinemachine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tapasya.Combat
{
    public sealed class BowCombat : MonoBehaviour
    {
        public const string AnimationLayer = "Bow Upper Body", SpeedParameter = "BowPlaybackSpeed";
        private int bowLayer = -1, activeState, requestedFrame;
        private bool clipObserved;
        private float requestedAt;
        private float drawStarted;
        private Quaternion heldAimCorrection = Quaternion.identity;
        private Quaternion shotStance, returnFacing, recoveryFrom;
        private bool recoveringFacing;
        private float recoveryStarted;
        public float AnimationProgress => bowLayer >= 0 && bridge && bridge.animator ?
            bridge.MoveAnimationProgress(bowLayer, bridge.animator.GetCurrentAnimatorStateInfo(bowLayer).normalizedTime) : 0;
        private bool CanPlayBow(CombatMove move)
        {
            if (!bridge || !bridge.animator || !bridge.animator.isActiveAndEnabled || !move ||
                string.IsNullOrEmpty(move.stateName)) return false;
            var animator = bridge.animator;
            int layer = animator.GetLayerIndex(AnimationLayer);
            return layer >= 0 && animator.HasState(layer, Animator.StringToHash(move.stateName));
        }

        private bool PlayBow(CombatMove move)
        {
            if (!CanPlayBow(move)) return false;
            var animator = bridge.animator;
            bowLayer = animator.GetLayerIndex(AnimationLayer);
            if (!bridge.TryBeginMoveAnimation(move, bowLayer)) return false;
            activeState = Animator.StringToHash(move.stateName);
            animator.SetFloat(SpeedParameter, BowPlaybackSpeed(move));
            if (!IsActive)
            {
                // Seat the bow before the animator can evaluate its first equip frame.
                SeatBowInHand();
                if (bow) bow.SetActive(true);
                drawStarted = Time.time;
                animator.SetLayerWeight(bowLayer, 0);
                animator.Play(activeState, bowLayer, 0);
            }
            else animator.CrossFadeInFixedTime(activeState, .12f, bowLayer, 0);
            requestedFrame = Time.frameCount; requestedAt = Time.time; clipObserved = false;
            return true;
        }
        private bool ReadBow(out float progress, out bool interrupted)
        {
            progress = 0; interrupted = false;
            var animator = bridge.animator;
            var state = animator.GetCurrentAnimatorStateInfo(bowLayer);
            if (animator.IsInTransition(bowLayer))
            {
                var next = animator.GetNextAnimatorStateInfo(bowLayer);
                if (next.fullPathHash == activeState)
                    return ReadBowSequence(next.normalizedTime, out progress, out interrupted);
            }
            if (state.fullPathHash != activeState || animator.GetCurrentAnimatorClipInfoCount(bowLayer) == 0)
            {
                interrupted = (clipObserved || Time.frameCount > requestedFrame + 2) && Time.time - requestedAt > .25f;
                return false;
            }
            return ReadBowSequence(state.normalizedTime, out progress, out interrupted);
        }
        private bool ReadBowSequence(float normalized, out float progress, out bool interrupted)
        {
            interrupted = !bridge.TryAdvanceMoveAnimation(bowLayer, activeState, normalized, out progress, out bool restarted);
            clipObserved = !restarted;
            if (restarted) { requestedFrame = Time.frameCount; requestedAt = Time.time; }
            return !interrupted;
        }
        public enum Phase { Idle, Drawing, Aiming, Shooting, Equipping, Unequipping, Praying }
        private const float PrayerDuration = .55f;
        private float prayerStarted;
        private GameObject astraArrowTip;
        public Phase CurrentPhase { get; private set; }
        public bool IsActive => CurrentPhase != Phase.Idle;
        public bool IsVolleyAstra => isActiveAndEnabled && IsActive && volleyAstra;
        public bool ShotRequested => released || CurrentPhase == Phase.Shooting;
        public bool FireArrow { get; private set; }
        public float ignitionRadius = 3, arrowSpeed = 45, damage = 12;
        [Tooltip("Optional bow model. Leave empty for invisible bow combat.")]
        public GameObject bowPrefab;
        public Vector3 bowGripEuler = new Vector3(-28.1f, -71.64f, -94.24f);
        private ShastraCombatController combat;
        private CombatAnimatorBridge bridge;
        private CombatMove draw, shoot, aimHold, unequip;
        private PlayerInput input;
        private HandWeaponMount weapon;
        [SerializeField] private GameObject bow, nockedArrow, nockedFlame;
        [SerializeField] private ArrowPool arrowPool;
        public ArrowPool ProjectilePool => arrowPool;
        public void ConfigurePreparedObjects(GameObject preparedBow, GameObject arrow, GameObject flame, ArrowPool pool)
        {
            bow = preparedBow; nockedArrow = arrow; nockedFlame = flame; arrowPool = pool;
        }
        private Transform leftHand, rightHand, chest, stringBone;
        private Transform leftKnuckle, rightIndex, rightThumb;
        private Vector3 stringRest;
        private Vector3 bowGripLocalPosition;
        private bool released, fired, weaponWasDrawn;
        private bool touchShootHeld, directShot;
        private bool charging;
        private SimpleCombatControls chargeControls;
        private static readonly (ArrowElement element, Color color)[] ArrowCharges =
        {
            (ArrowElement.Fire, new Color(1f, .08f, .06f)),
            (ArrowElement.Frost, new Color(.15f, .45f, 1f)),
            (ArrowElement.Poison, new Color(.2f, 1f, .25f)),
            (ArrowElement.Shadow, new Color(.68f, .2f, 1f)),
            (ArrowElement.Radiance, ArrowElementImpact.Radiant)
        };
        private Color chargeColor;
        private ArrowElement chargeElement, releasedElement;
        private ParticleSystem chargeGlow;
        private Light chargeLight;
        private bool carryChargeLight;
        internal float ChargeEffectStrength => isActiveAndEnabled && IsActive && charging && chargeControls && Time.timeScale > 0
            ? Mathf.InverseLerp(SimpleCombatControls.HoldThreshold / SimpleCombatControls.FullChargeTime, 1, chargeControls.BowCharge)
            : 0;
        private BowArrowFinisher arrowFinisher;
        internal bool IsKalastambhanastra => IsActive && arrowFinisher == BowArrowFinisher.Kalastambhanastra;
        private bool holdsAirHeight;
        private float shotCharge;
        public bool IsCharging => charging;
        internal string ChargeLabel(float charge)
        {
            string element = charge >= SimpleCombatControls.HoldThreshold / SimpleCombatControls.FullChargeTime
                ? chargeElement.ToString().ToUpperInvariant() : "CHARGE";
            return $"{element} {Mathf.RoundToInt(charge * 100)}%";
        }
#if UNITY_EDITOR
        internal void SetShowcaseChargeElement(ArrowElement element)
        {
            foreach (var charge in ArrowCharges)
            {
                if (charge.element != element) continue;
                (chargeElement, chargeColor) = charge;
                return;
            }
        }
#endif
        internal bool HasUnfiredBowTap => IsActive && directShot && released && !fired;
        public bool BeginCharge(bool cancelAttack = false)
        {
            if (!BeginDraw(cancelAttack)) return false;
            charging = true; shotCharge = 0; directShot = true;
            (chargeElement, chargeColor) = ArrowCharges[Random.Range(0, ArrowCharges.Length)];
            chargeControls = GetComponent<SimpleCombatControls>();
            var camera = Camera.main;
            if (camera && camera.TryGetComponent<CinemachineBrain>(out var brain) &&
                brain.ActiveVirtualCamera is CinemachineVirtualCameraBase rig && rig)
            {
                if (!rig.TryGetComponent<BowChargeCamera>(out var effect))
                    effect = rig.gameObject.AddComponent<BowChargeCamera>();
                effect.Bow = this;
            }
            return true;
        }
        public bool ReleaseCharge(float amount, BowArrowFinisher finisher = BowArrowFinisher.None)
        {
            if (!charging || !IsActive) return false;
            if (finisher == BowArrowFinisher.Himastra && !HimaSnowBurst.CanReserve)
            {
                CancelCharge();
                return false;
            }
            if (finisher == BowArrowFinisher.Vajra && !CanPlayBow(draw))
            {
                CancelCharge();
                return false;
            }
            if (finisher != BowArrowFinisher.None && !combat.Devotion.Spend(CombatDevotion.BowFinisherCost(finisher)))
            {
                CancelCharge();
                return false;
            }
            carryChargeLight = chargeLight && chargeLight.isActiveAndEnabled;
            if (finisher == BowArrowFinisher.Himastra) reservedHima = HimaSnowBurst.Reserve();
            charging = false; shotCharge = Mathf.Clamp01(amount);
            if (finisher == BowArrowFinisher.None &&
                shotCharge >= SimpleCombatControls.HoldThreshold / SimpleCombatControls.FullChargeTime)
                releasedElement = chargeElement;
            arrowFinisher = finisher;
            shotTarget = FindShotTarget(); released = true;
            if (finisher == BowArrowFinisher.Vajra)
            {
                if (!PlayBow(draw)) { Cancel(); return false; }
                CurrentPhase = Phase.Drawing;
                if (nockedArrow) astraArrowTip = AstraArrowTip.Create(nockedArrow.transform, false);
            }
            return true;
        }
        public void CancelCharge() { if (charging) Cancel(); }
        public bool IsAgneyastra => isActiveAndEnabled && IsActive && agneyastra;
        private GameObject reservedAgneyastra;
        private GameObject reservedHima;
        internal IEnumerable WarmArenaArrowAnchors()
        {
            if (nockedArrow)
            {
                AstraArrowTip.GetAnchor(nockedArrow.transform);
                PrepareChargeGlow();
            }
            if (!arrowPool || arrowPool.arrows == null) yield break;
            int prepared = 0;
            foreach (var arrow in arrowPool.arrows)
                if (arrow)
                {
                    AstraArrowTip.GetAnchor(arrow.transform);
                    arrow.PrepareChargeLight();
                    if (++prepared % 8 == 0) yield return null;
                }
        }
        private bool volleyAstra, nagapasha, agneyastra;
        private const float NagapashaRange = 20;
        private Vector3 volleyDirection, volleyTarget;
        private CombatHealth volleyEnemy;
        private System.Action practiceVolleyLanded;
        private Transform practiceTimeTarget;
        private CombatHealth shotTarget;
        private bool ShootHeld => !GetComponent<SimpleCombatControls>() && (touchShootHeld || (Keyboard.current != null && Keyboard.current.tKey.isPressed) ||
            (Gamepad.current != null && Gamepad.current.dpad.right.isPressed));
        private float BowPlaybackSpeed(CombatMove move) =>
            move.playbackSpeed * ((move == draw || move == shoot) && ShootHeld ? 2f : 1f);
        public void SetShootHeld(bool held)
        {
            touchShootHeld = held;
            if (held) RequestShoot();
        }
        private float nextFireScan;
        private ParticleSystem[] fires;
        private void Awake()
        {
            combat = GetComponent<ShastraCombatController>(); bridge = combat.animationBridge;
            input = GetComponent<PlayerInput>(); weapon = GetComponent<HandWeaponMount>();
            draw = Resources.Load<CombatMove>("Archery/Draw"); shoot = Resources.Load<CombatMove>("Archery/Shoot");
            aimHold = Resources.Load<CombatMove>("Archery/Hold");
            unequip = Resources.Load<CombatMove>("Archery/Unequip");
            if (!bowPrefab) bowPrefab = Resources.Load<GameObject>("Archery/EquippedBow");
            BindBow();
        }
        public bool BeginDraw(bool cancelAttack = false)
        {
            if (!isActiveAndEnabled || !combat.BowCombatAvailable || !input || !input.inputIsActive ||
                Time.timeScale <= 0 || !combat.CanStartRanged(cancelAttack) || !CanPlayBow(draw)) return false;
            if (cancelAttack) combat.EndAttackForRangedTransition();
            if (!PlayBow(draw)) return false;
            recoveringFacing = false;
            returnFacing = transform.rotation;
            UpdateIsometricHeading();
            GetComponent<StarterAssets.ThirdPersonController>()?.FaceCombatTarget(null);
            CurrentPhase = Phase.Drawing; released = fired = false; FireArrow = false;
            if (GetComponent<StarterAssets.ThirdPersonController>() is { CombatAirborne: true } movement)
            {
                movement.HoldCombatAirHeight();
                holdsAirHeight = true;
            }
            arrowFinisher = BowArrowFinisher.None;
            releasedElement = ArrowElement.None;
            weaponWasDrawn = combat.AxeCombatAvailable && !combat.IsUnarmed;
            if (weapon) weapon.SetWeaponDrawn(false);
            if (nockedArrow) nockedArrow.SetActive(false);
            return true;
        }
        public bool ToggleAim()
        {
            if (combat.Props && (combat.Props.Held || combat.Props.IsThrowing)) return combat.Props.ToggleAim();
            if (IsActive) { CancelAim(); return true; }
            return BeginDraw();
        }
        public bool RequestShoot()
        {
            if (combat.Props && (combat.Props.Held || combat.Props.IsThrowing)) return combat.Props.RequestThrow();
            if (CurrentPhase == Phase.Shooting || CurrentPhase == Phase.Unequipping || released) return false;
            bool fromIdle = CurrentPhase == Phase.Idle;
            if (fromIdle && !BeginDraw()) return false;
            if (fromIdle) directShot = true;
            shotTarget = FindShotTarget();
            released = true;
            return true;
        }
        public bool RequestVolleyAstra(float charge = 0, bool cancelAttack = false) => RequestVolleyCombo(charge, cancelAttack);
        public bool RequestVolleyCombo(float charge = 0, bool cancelAttack = false)
        {
            if(!combat.BowCombatAvailable || !combat.AstrasAvailable || !combat.Devotion.CanAfford(combat.Devotion.BowVolleyCost))return false;
            if (!BeginDraw(cancelAttack)) return false;
            combat.Devotion.Spend(combat.Devotion.BowVolleyCost);
            volleyTarget = AimVolleyTarget();
            volleyDirection = SkywardHeading(volleyTarget);
            volleyAstra = true; shotCharge = Mathf.Clamp01(charge);
            GetComponent<HandWeaponMount>()?.SetAstraHidden(true);
            directShot = true;
            shotTarget = null;
            released = true;
            return true;
        }
        internal bool RequestBhargavastraPractice(Vector3 target, System.Action landed)
        {
            if (combat.AstrasAvailable || !combat.BowCombatAvailable || !BeginDraw(false)) return false;
            practiceVolleyLanded = landed;
            volleyEnemy = null;
            volleyTarget = target;
            volleyDirection = SkywardHeading(target);
            volleyAstra = directShot = released = true;
            shotCharge = 0;
            return true;
        }

        internal bool RequestKalastambhanastraPractice(Transform target)
        {
            if (!target || combat.AstrasAvailable || !combat.BowCombatAvailable || !BeginDraw(false)) return false;
            practiceTimeTarget = target;
            arrowFinisher = BowArrowFinisher.Kalastambhanastra;
            directShot = released = true;
            shotCharge = 0;
            return true;
        }

        public bool RequestAgneyastra(float charge = 0, bool cancelAttack = false)
        {
            float cost = combat.Devotion.AstraCost(SimpleCombatControls.AgneyastraIndex);
            if (!combat.AstrasAvailable || !combat.Devotion.CanAfford(cost) || !AstraSphere.CanReleaseAgni || !BeginDraw(cancelAttack)) return false;
            reservedAgneyastra = AstraSphere.ReserveAgni();
            combat.Devotion.Spend(cost);
            agneyastra = directShot = released = true;
            shotCharge = Mathf.Clamp01(charge);
            shotTarget = FindShotTarget();
            return true;
        }
        public bool RequestHimastra(bool cancelAttack = false)
        {
            float cost = combat.Devotion.AstraCost(SimpleCombatControls.HimaIndex);
            if (!combat.AstrasAvailable || !combat.Devotion.CanAfford(cost) || !HimaSnowBurst.CanReserve || !BeginDraw(cancelAttack)) return false;
            reservedHima = HimaSnowBurst.Reserve();
            combat.Devotion.Spend(cost);
            arrowFinisher = BowArrowFinisher.Himastra;
            shotTarget = FindShotTarget();
            directShot = released = true;
            return true;
        }

        public bool RequestNagapasha(bool cancelAttack = false)
        {
            float cost = combat.Devotion.AstraCost(SimpleCombatControls.NagapashaIndex);
            if (!combat.BowCombatAvailable || !combat.AstrasAvailable || !combat.Devotion.CanAfford(cost)) return false;
            var target = FindNagapashaTarget(transform.position + Vector3.up * 1.2f);
            if ((!target && !IsIsometric) || !BeginDraw(cancelAttack)) return false;
            combat.Devotion.Spend(cost);
            nagapasha = directShot = released = true;
            shotTarget = target ? target.Health : null;
            BeginPrayer();
            return true;
        }

        private void BeginPrayer()
        {
            CurrentPhase = Phase.Praying;
            prayerStarted = Time.time;
            bridge.animator.SetFloat(SpeedParameter, 0);
            if (nockedArrow) astraArrowTip = AstraArrowTip.Create(nockedArrow.transform, nagapasha);
        }

        private EnemyAI FindNagapashaTarget(Vector3 origin)
        {
            if (IsIsometric)
            {
                var target = FindDirectionalShot(origin, NagapashaRange, out _);
                return target ? target.GetComponent<EnemyAI>() : null;
            }
            EnemyAI closest = null;
            float closestDistanceSquared = NagapashaRange * NagapashaRange;
            Vector3 playerOrigin = transform.position + Vector3.up * 1.2f;
            foreach (var enemy in EnemyAI.ActiveEnemies)
            {
                if (!enemy || enemy.gameObject.scene != gameObject.scene || !enemy.Health || enemy.Health.IsDead) continue;
                var capsule = enemy.GetComponent<CharacterController>();
                if (!capsule || !capsule.enabled) continue;
                Vector3 offset = capsule.bounds.center - origin;
                float distance = offset.magnitude;
                float playerDistanceSquared = (capsule.bounds.center - playerOrigin).sqrMagnitude;
                if (distance < .001f || distance > NagapashaRange || playerDistanceSquared > closestDistanceSquared) continue;
                bool blocked = false;
                foreach (var hit in Physics.SphereCastAll(origin, .06f, offset / distance, distance, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(enemy.transform)) continue;
                    blocked = true;
                    break;
                }
                if (blocked) continue;
                closest = enemy;
                closestDistanceSquared = playerDistanceSquared;
            }
            return closest;
        }

        private Vector3 AimVolleyTarget()
        {
            var enemy = FindShotTarget(30);
            volleyEnemy = enemy;
            return enemy ? enemy.transform.position : AimGroundPoint();
        }

        private bool IsIsometric => GetComponent<StarterAssets.ThirdPersonController>()?.FixedViewHeading.HasValue == true;
        private bool UsesIsometricArrowAim => IsIsometric && !volleyAstra && !nagapasha && !agneyastra &&
            arrowFinisher != BowArrowFinisher.Vajra;
        private Vector3 IsometricHeading => Quaternion.Euler(0, returnFacing.eulerAngles.y, 0) * Vector3.forward;
        private Vector3 ArrowOrigin => nockedArrow ? nockedArrow.transform.position :
            leftHand ? leftHand.position : transform.position + Vector3.up * 1.4f + transform.forward * .65f;

        private void UpdateIsometricHeading()
        {
            if (!IsIsometric || !TryGetComponent<StarterAssets.StarterAssetsInputs>(out var controls) ||
                controls.move.sqrMagnitude <= .01f) return;

            var motor = GetComponent<StarterAssets.ThirdPersonController>();
            Vector3 heading = Quaternion.Euler(0, motor.MovementHeading, 0) *
                new Vector3(controls.move.x, 0, controls.move.y);
            returnFacing = Quaternion.LookRotation(heading);
        }

        private CombatHealth FindDirectionalShot(Vector3 origin, float range, out Vector3 point)
        {
            Vector3 facing = IsActive ? IsometricHeading : Quaternion.Euler(0, transform.eulerAngles.y, 0) * Vector3.forward;
            var targeting = GetComponent<CombatTargeting>();
            if (targeting) return targeting.FindDirectionalTarget(origin, facing, range, out point);
            point = origin + facing * range;
            return null;
        }

        private CombatHealth ResolveIsometricArrowAim(Vector3 origin, out Vector3 point)
        {
            var targeting = GetComponent<CombatTargeting>();
            var locked = targeting ? targeting.ActiveTarget : null;
            if (locked)
            {
                point = locked.TryGetComponent<CharacterController>(out var body) && body.enabled
                    ? body.bounds.center : locked.transform.position + Vector3.up;
                if ((point - origin).sqrMagnitude > .0001f) return locked;
            }

            point = origin + IsometricHeading * 35f;
            return null;
        }

        private Vector3 AimGroundPoint()
        {
            var camera = Camera.main;
            var ray = camera && !IsIsometric ? camera.ViewportPointToRay(new Vector3(.5f, .5f)) :
                new Ray(transform.position + Vector3.up, IsIsometric ? IsometricHeading : transform.forward);
            Vector3 point = transform.position + Vector3.ProjectOnPlane(ray.direction, Vector3.up).normalized * 18;
            float nearest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(ray, 40, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && hit.distance < nearest) { nearest = hit.distance; point = hit.point; }
            nearest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up * 5, Vector3.down, 30, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.collider.GetComponentInParent<CombatHealth>() && hit.distance < nearest) { nearest = hit.distance; point = hit.point; }
            return point;
        }
        private CombatHealth FindShotTarget(float maximumAngle = 65)
        {
            if (UsesIsometricArrowAim) return ResolveIsometricArrowAim(ArrowOrigin, out _);
            if (IsIsometric) return FindDirectionalShot(ArrowOrigin, 35, out _);
            var camera = Camera.main;
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            Vector3 forward = camera ? camera.transform.forward : transform.forward;
            var targeting = GetComponent<CombatTargeting>();
            CombatHealth best = null;
            float bestScore = float.MaxValue;
            foreach (var enemy in EnemyAI.ActiveEnemies)
            {
                if (!enemy || !enemy.Health || enemy.Health.IsDead) continue;
                var collider = enemy.GetComponent<CharacterController>();
                if (!collider || !collider.enabled) continue;
                Vector3 point = collider.bounds.center;
                Vector3 offset = point - origin;
                float angle = Vector3.Angle(forward, offset);
                if (offset.sqrMagnitude > 35 * 35 || angle > maximumAngle) continue;
                bool blocked = false;
                foreach (var hit in Physics.RaycastAll(origin, offset.normalized, offset.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(enemy.transform) && !hit.transform.IsChildOf(transform)) { blocked = true; break; }
                if (blocked) continue;
                float score = angle + offset.magnitude * .15f;
                if (targeting && targeting.Target == enemy.Health) score -= 20;
                if (score < bestScore) { bestScore = score; best = enemy.Health; }
            }
            return best;
        }
        private Vector3 ShotPoint => shotTarget && !shotTarget.IsDead && shotTarget.isActiveAndEnabled && shotTarget.GetComponent<CharacterController>()
            ? shotTarget.GetComponent<CharacterController>().bounds.center : Vector3.zero;
        private void Update()
        {
            if(!combat.BowCombatAvailable){if(IsActive)Cancel();return;}
            if (!input || !input.inputIsActive || input.currentActionMap == null || input.currentActionMap.name != "Player" || Time.timeScale <= 0)
            { Cancel(); return; }
            if (!GetComponent<SimpleCombatControls>() && (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.dpad.down.wasPressedThisFrame)) ToggleAim();
            if (!GetComponent<SimpleCombatControls>() && (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.dpad.right.wasPressedThisFrame)) RequestShoot();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CancelAim();
            if (ShootHeld && !IsActive) RequestShoot();
            if (!IsActive) return;
            if (combat.Health.IsDead || combat.IsGuardBroken || combat.IsBusy || combat.IsBlocking) { Cancel(); return; }
            if (!fired && !volleyAstra && !nagapasha && !agneyastra &&
                (CurrentPhase == Phase.Drawing || CurrentPhase == Phase.Aiming || CurrentPhase == Phase.Shooting))
                UpdateIsometricHeading();
            // Respond to holding/releasing shoot even partway through a draw or shot.
            if (CurrentPhase == Phase.Drawing || CurrentPhase == Phase.Shooting)
                bridge.animator.SetFloat(SpeedParameter, BowPlaybackSpeed(CurrentPhase == Phase.Drawing ? draw : shoot));
            if (!nagapasha && !FireArrow && CurrentPhase != Phase.Shooting && NearFire()) FireArrow = true;
            if (!ReadBow(out float progress, out bool interrupted)) { if (interrupted) Cancel(); return; }
            if (CurrentPhase == Phase.Praying)
            {
                if (Time.time - prayerStarted >= PrayerDuration)
                {
                    if (!PlayBow(draw)) { Cancel(); return; }
                    CurrentPhase = Phase.Drawing;
                }
                return;
            }
            bool sequence = bridge.HasClipSequence(bowLayer);
            float completion = sequence ? 1 : .98f;
            if (CurrentPhase == Phase.Equipping)
            {
                if (progress >= completion) { if (!PlayBow(draw)) { Cancel(); return; } CurrentPhase = Phase.Drawing; }
                return;
            }
            if (CurrentPhase == Phase.Unequipping)
            {
                if (progress >= completion) Cancel();
                return;
            }
            if (CurrentPhase == Phase.Drawing && progress >= (sequence ? 1 : .96f))
            {
                if (aimHold)
                {
                    if (!PlayBow(aimHold)) { Cancel(); return; }
                }
                else bridge.animator.SetFloat(SpeedParameter, 0);
                CurrentPhase = Phase.Aiming;
            }
            if (CurrentPhase == Phase.Aiming && released)
            {
                if (!PlayBow(shoot)) { Cancel(); return; }
                CurrentPhase = Phase.Shooting; return;
            }
            if (CurrentPhase == Phase.Shooting)
            {
                if (!fired && progress >= .2f) { fired = true; Fire(); }
                if (progress >= completion)
                {
                    if (volleyAstra || nagapasha || agneyastra) { Cancel(); return; }
                    if (directShot && !ShootHeld) { Cancel(); return; }
                    if (!PlayBow(draw)) { Cancel(); return; }
                    CurrentPhase = Phase.Drawing;
                    released = ShootHeld; fired = false; FireArrow = false;
                    shotTarget = ShootHeld ? FindShotTarget() : null;
                }
            }
        }
        public bool NearFire()
        {
            if (fires == null || Time.time >= nextFireScan)
            { fires = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None); nextFireScan = Time.time + 1; }
            foreach (var fire in fires)
            {
                if (!fire || !fire.gameObject.activeInHierarchy || !fire.isPlaying || fire.GetComponentInParent<ArrowProjectile>()) continue;
                string name = fire.name.ToLowerInvariant();
                if (!name.Contains("flame") && !name.Contains("fire")) continue;
                Vector3 delta = fire.transform.position - (transform.position + Vector3.up);
                if (delta.sqrMagnitude > ignitionRadius * ignitionRadius) continue;
                if (!Physics.Linecast(transform.position + Vector3.up, fire.transform.position, out var hit, ~0, QueryTriggerInteraction.Ignore) || Vector3.Distance(hit.point, fire.transform.position) < .6f || hit.transform.IsChildOf(transform)) return true;
            }
            return false;
        }
        private void Fire()
        {
            var flightLight = carryChargeLight ? chargeLight : null;
            carryChargeLight = false;
            HideChargeGlow();
            if (nockedArrow) nockedArrow.SetActive(false);
            var camera = Camera.main;
            shotStance = transform.rotation;
            bool isometric = IsIsometric;
            Vector3 aimForward = isometric ? IsometricHeading :
                camera ? camera.transform.forward : agneyastra ? returnFacing * Vector3.forward : transform.forward;
            Vector3 facing = Vector3.ProjectOnPlane(aimForward, Vector3.up);
            if (facing.sqrMagnitude > .001f) returnFacing = Quaternion.LookRotation(facing);
            if (volleyAstra)
            {
                Vector3 seedOrigin = nockedArrow ? nockedArrow.transform.position : leftHand ? leftHand.position : transform.position + Vector3.up * 1.3f + volleyDirection * .7f;
                if (isometric && practiceVolleyLanded == null)
                {
                    volleyEnemy = FindDirectionalShot(seedOrigin, 35, out _);
                    volleyTarget = volleyEnemy ? volleyEnemy.transform.position :
                        AstraGroundEffect.GroundPoint(transform.position + IsometricHeading * 5f, out var ground)
                            ? ground : AimGroundPoint();
                    volleyDirection = SkywardHeading(volleyTarget);
                }
                volleyTarget = ArrowProjectile.PredictRainTarget(volleyEnemy, volleyTarget, 2.4f);
                var landing = practiceVolleyLanded;
                System.Action<Vector3> onLand = landing == null ? null : _ => landing();
                if (arrowPool) arrowPool.TryLaunch(gameObject, seedOrigin, Quaternion.LookRotation(volleyDirection), 36,
                    4 * (1 + shotCharge), true, ballisticTarget: volleyTarget, rainSeed: true, rainFollowTarget: volleyEnemy,
                    rainLanded: onLand);
                practiceVolleyLanded = null;
                return;
            }
            if (nagapasha)
            {
                Vector3 launchPoint = nockedArrow ? nockedArrow.transform.position : leftHand ? leftHand.position : transform.position + Vector3.up * 1.4f;
                var enemy = FindNagapashaTarget(launchPoint);
                if (enemy && arrowPool)
                {
                    Vector3 heading = enemy.GetComponent<CharacterController>().bounds.center - launchPoint;
                    arrowPool.TryLaunch(gameObject, launchPoint, Quaternion.LookRotation(heading), arrowSpeed, 0, false,
                        maxDistance: NagapashaRange, bindTarget: enemy, astraTip: astraArrowTip);
                }
                else if (isometric && arrowPool)
                    arrowPool.TryLaunch(gameObject, launchPoint, Quaternion.LookRotation(aimForward), arrowSpeed, 0, false,
                        maxDistance: NagapashaRange, astraTip: astraArrowTip);
                ClearNockedAstraTip();
                return;
            }
            Vector3 origin = ArrowOrigin;
            if (practiceTimeTarget)
            {
                if (arrowPool)
                    arrowPool.TryLaunch(gameObject, origin, Quaternion.LookRotation(practiceTimeTarget.position - origin),
                        arrowSpeed * 2f, damage, false, maxDistance: 20, finisher: arrowFinisher);
                return;
            }
            Vector3 target;
            if (UsesIsometricArrowAim)
                shotTarget = ResolveIsometricArrowAim(origin, out target);
            else if (isometric)
                shotTarget = FindDirectionalShot(origin, 35, out target);
            else
            {
                var ray = camera ? camera.ViewportPointToRay(new Vector3(.5f, .5f)) : new Ray(transform.position + Vector3.up * 1.4f, aimForward);
                target = ray.GetPoint(100);
                foreach (var hit in Physics.RaycastAll(ray, 100, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(transform) && Vector3.Distance(ray.origin, hit.point) < Vector3.Distance(ray.origin, target)) target = hit.point;
                if (directShot)
                {
                    shotTarget = FindShotTarget();
                    if (shotTarget) target = ShotPoint;
                }
            }
            if (agneyastra)
            {
                if (isometric && !shotTarget &&
                    AstraGroundEffect.GroundPoint(transform.position + IsometricHeading * 5f, out var ground))
                    target = ground;
                var reservation = reservedAgneyastra;
                reservedAgneyastra = null;
                AstraSphere.ReleaseAgneyastra(combat, origin, target - origin, shotCharge, reservation);
                return;
            }
            if (arrowFinisher == BowArrowFinisher.Vajra)
            {
                Vector3 strikePoint = ResolveVajraAim(out var strikeTarget);
                Vector3 launchDirection = SkywardHeading(strikePoint);
                if (arrowPool)
                    arrowPool.TryLaunch(gameObject, origin, Quaternion.LookRotation(launchDirection), arrowSpeed, 0,
                        false, maxDistance: 18, astraTip: astraArrowTip);
                ClearNockedAstraTip();
                StartCoroutine(StrikeVajra(strikeTarget, strikePoint));
                return;
            }
            if (arrowFinisher == BowArrowFinisher.Himastra && isometric && !shotTarget &&
                AstraGroundEffect.GroundPoint(transform.position + IsometricHeading * 12f, out var frostLanding))
                target = frostLanding;
            if (!arrowPool) return;
            var headingToTarget = Quaternion.LookRotation((target - origin).normalized);
            if (arrowFinisher != BowArrowFinisher.None)
            {
                if (arrowPool.TryLaunch(gameObject, origin, headingToTarget, arrowSpeed, damage, false,
                    maxDistance: 35, finisher: arrowFinisher, chargeLight: flightLight, impactReservation: reservedHima))
                    reservedHima = null;
            }
            else if (arrowPool.TryLaunch(gameObject, origin, headingToTarget, arrowSpeed * Mathf.Lerp(1, 1.6f, shotCharge),
                    damage * Mathf.Lerp(1, 2.5f, shotCharge), FireArrow, false, shotCharge >= .95f,
                    chargeLight: flightLight, element: releasedElement,
                    elementCharge: Mathf.InverseLerp(SimpleCombatControls.HoldThreshold / SimpleCombatControls.FullChargeTime, 1, shotCharge))
                && shotCharge >= SimpleCombatControls.HoldThreshold / SimpleCombatControls.FullChargeTime)
            {
                AstraSpellVfx.BowRelease(releasedElement, origin);
            }
        }
        private Vector3 ResolveVajraAim(out CombatHealth target)
        {
            var targeting = GetComponent<CombatTargeting>();
            target = targeting ? targeting.ActiveTarget : null;
            if (!target && shotTarget && shotTarget.isActiveAndEnabled && !shotTarget.IsDead)
                target = shotTarget;
            if (!target) return AimGroundPoint();
            return target.TryGetComponent<CharacterController>(out var body) && body.enabled
                ? body.bounds.center : target.transform.position + Vector3.up;
        }

        private Vector3 SkywardHeading(Vector3 target) =>
            ((target - transform.position) / 2.4f + Vector3.up * 24).normalized;

        private IEnumerator StrikeVajra(CombatHealth target, Vector3 center)
        {
            var victims = new HashSet<EnemyDamageReceiver>();
            var targetMotor = target ? target.GetComponent<CharacterController>() : null;
            var enemy = target ? target.GetComponent<EnemyAI>() : null;
            var targetSpawn = enemy ? enemy.SpawnVersion : 0;
            yield return new WaitForSeconds(.38f);
            for (int i = 0; i < 5 && !combat.Health.IsDead; i++)
            {
                if (target && !target.IsDead && targetMotor && targetMotor.enabled && (!enemy || enemy.SpawnVersion == targetSpawn))
                    center = targetMotor.bounds.center;
                float angle = (i - 1) * Mathf.PI * .5f;
                Vector3 offset = i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 1.5f;
                BowArrowImpact.StrikeVajra(gameObject, center + offset, damage, victims);
                if (i < 4) yield return new WaitForSeconds(.09f);
            }
        }

        private void BindBow()
        {
            if (!bow || !bridge || !bridge.animator) return;
            leftHand = bridge.animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = bridge.animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftKnuckle = bridge.animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            rightIndex = bridge.animator.GetBoneTransform(HumanBodyBones.RightIndexDistal);
            rightThumb = bridge.animator.GetBoneTransform(HumanBodyBones.RightThumbDistal);
            chest = bridge.animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (!chest) chest = bridge.animator.GetBoneTransform(HumanBodyBones.Chest);
            bow.transform.SetParent(leftHand, true);
            // Prepared visuals are baked into both chapter and arena player assets.
            // Resize here so those copies receive the same reduction as new instances.
            bow.transform.localScale *= .7f;
            bowGripLocalPosition = leftHand.InverseTransformPoint(leftKnuckle
                ? Vector3.Lerp(leftHand.position, leftKnuckle.position, .8f) : leftHand.position);
            SeatBowInHand();
            foreach (var bone in bow.GetComponentsInChildren<Transform>(true))
                if (bone.name == "StringBone") { stringBone = bone; stringRest = bone.localPosition; }
            if (nockedArrow)
            {
                nockedArrow.transform.SetParent(rightHand, true);
            }
            bow.SetActive(false);
            if (nockedArrow) nockedArrow.SetActive(false);
            if (nockedFlame) nockedFlame.SetActive(false);
        }
        private void LateUpdate()
        {
            if (recoveringFacing)
            {
                var movementInput = GetComponent<StarterAssets.StarterAssetsInputs>();
                // Hand rotation back to locomotion or combat as soon as either takes over.
                if (IsActive || !input || !input.inputIsActive || combat.IsBusy || combat.IsBlocking || combat.Health.IsDead ||
                    (movementInput && movementInput.move.sqrMagnitude > .001f)) recoveringFacing = false;
                else
                {
                    float t = Mathf.Clamp01((Time.time - recoveryStarted) / .25f);
                    RotateBody(Quaternion.Slerp(recoveryFrom, returnFacing, Mathf.SmoothStep(0, 1, t)));
                    if (t >= 1) recoveringFacing = false;
                }
            }
            if (IsActive && bridge && bridge.animator && bowLayer >= 0)
                bridge.animator.SetLayerWeight(bowLayer, Mathf.SmoothStep(0, 1, (Time.time - drawStarted) / .18f));
            if (!IsActive || !bow || !leftHand || !rightHand) return;
            if (weapon) weapon.ApplyBowGrip();
            if (CurrentPhase == Phase.Equipping || CurrentPhase == Phase.Unequipping)
            {
                SeatBowInHand();
                return;
            }
            var camera = Camera.main;
            bool isometric = IsIsometric;
            Vector3 direction = isometric ? IsometricHeading :
                camera ? camera.transform.forward : agneyastra ? returnFacing * Vector3.forward : transform.forward;
            bool praying = CurrentPhase == Phase.Praying;
            if (volleyAstra) direction = volleyDirection;
            else if (practiceTimeTarget) direction = (practiceTimeTarget.position - ArrowOrigin).normalized;
            else if (isometric && !fired && !nagapasha)
            {
                Vector3 origin = ArrowOrigin;
                shotTarget = UsesIsometricArrowAim
                    ? ResolveIsometricArrowAim(origin, out var point)
                    : FindDirectionalShot(origin, 35, out point);
                direction = (point - origin).normalized;
            }
            else if ((directShot || isometric) && shotTarget && !shotTarget.IsDead)
                direction = (ShotPoint - NockPosition).normalized;
            if (arrowFinisher == BowArrowFinisher.Vajra) direction = SkywardHeading(ResolveVajraAim(out _));
            if (praying)
                direction = (Vector3.ProjectOnPlane(direction, Vector3.up).normalized * .3f + Vector3.up).normalized;
            bool atFullDraw = CurrentPhase == Phase.Aiming || (CurrentPhase == Phase.Shooting && !fired);
            float drawProgress = CurrentPhase == Phase.Drawing ? AnimationProgress : 1;
            float alignment = praying ? Mathf.SmoothStep(0, 1, (Time.time - prayerStarted) / .15f)
                : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .92f, drawProgress));
            float releaseAlignment = CurrentPhase == Phase.Shooting && fired
                ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .6f, AnimationProgress)) : 1;
            if (CurrentPhase == Phase.Shooting && fired)
            {
                // Unwind the temporary archery stance during the release recovery,
                // before removing the upper-body layer exposes the normal idle pose.
                // Keep the archery stance between arrows while aim is toggled on.
                RotateBody(shotStance);
            }
            if (CurrentPhase == Phase.Drawing || atFullDraw || praying)
            {
                Vector3 handAxis = Vector3.ProjectOnPlane(GripPosition - NockPosition, Vector3.up);
                Vector3 aimAxis = Vector3.ProjectOnPlane(direction, Vector3.up);
                if (aimAxis.sqrMagnitude > .001f)
                {
                    // The draw starts in a side-on archery stance. Neither hand is a
                    // stable aim reference while the right hand reaches for an arrow.
                    // Establish that stance first; solve the hand axis at full draw.
                    Quaternion facing = Quaternion.LookRotation(aimAxis) * Quaternion.Euler(0, 90, 0);
                    if (atFullDraw && handAxis.sqrMagnitude > .001f)
                        facing = Quaternion.AngleAxis(Vector3.SignedAngle(handAxis, aimAxis, Vector3.up), Vector3.up) * transform.rotation;
                    float turnWeight = (1 - Mathf.Exp(-20 * Time.deltaTime)) * bridge.animator.GetLayerWeight(bowLayer);
                    RotateBody(Quaternion.Slerp(transform.rotation, facing, turnWeight));
                }
                if (chest)
                {
                    heldAimCorrection = Quaternion.FromToRotation(GripPosition - NockPosition, direction);
                    chest.rotation = Quaternion.Slerp(Quaternion.identity, heldAimCorrection, alignment) * chest.rotation;
                }
            }
            else if (chest && CurrentPhase == Phase.Shooting)
                chest.rotation = Quaternion.Slerp(Quaternion.identity, heldAimCorrection, releaseAlignment) * chest.rotation;
            Vector3 side = Vector3.Cross(-direction, Vector3.up).normalized;
            if (side.sqrMagnitude < .01f) side = transform.right;
            float bowAlignment = alignment * releaseAlignment;
            Quaternion bowRotation = Quaternion.Slerp(leftHand.rotation * Quaternion.Euler(bowGripEuler), Quaternion.LookRotation(side, Vector3.up), bowAlignment);
            // The hand owns translation; aim correction changes only orientation.
            bow.transform.localPosition = bowGripLocalPosition;
            bow.transform.rotation = bowRotation;
            if (stringBone)
            {
                stringBone.localPosition = stringRest;
                float stringDraw = atFullDraw ? 1 : CurrentPhase == Phase.Drawing ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, .96f, drawProgress)) : 0;
                stringBone.position = Vector3.Lerp(stringBone.position, NockPosition, stringDraw);
            }
            if (nockedArrow)
            {
                float charge = ChargeEffectStrength;
                bool showAstraTip = astraArrowTip &&
                    (arrowFinisher != BowArrowFinisher.Vajra || drawProgress >= .65f);
                nockedArrow.SetActive(praying || showAstraTip || atFullDraw || charge > 0 || carryChargeLight);
                nockedArrow.transform.SetPositionAndRotation(NockPosition + direction * ArrowProjectile.VisualHalfLength, Quaternion.LookRotation(direction));
                if (nockedFlame) nockedFlame.SetActive(FireArrow);
                if (!carryChargeLight) UpdateChargeGlow(charge);
            }
        }

        private void UpdateChargeGlow(float strength)
        {
            if (strength <= 0)
            {
                HideChargeGlow();
                return;
            }

            PrepareChargeGlow();

            var main = chargeGlow.main;
            main.startColor = chargeColor;
            main.startSize = Mathf.Lerp(.06f, .27f, strength);
            var emission = chargeGlow.emission;
            emission.rateOverTime = Mathf.Lerp(20f, 95f, strength);
            var shape = chargeGlow.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .025f;
            chargeLight.color = chargeColor;
            chargeLight.range = Mathf.Lerp(.35f, 2f, strength);
            chargeLight.intensity = Mathf.Lerp(.25f, 4f, strength);
            chargeLight.enabled = true;
            if (!chargeGlow.gameObject.activeSelf)
            {
                chargeGlow.gameObject.SetActive(true);
                chargeGlow.Play();
            }
        }

        private void PrepareChargeGlow()
        {
            if (chargeGlow) return;
            var anchor = AstraArrowTip.GetAnchor(nockedArrow.transform);
            var glow = new GameObject("Arrow Charge Glow");
            glow.transform.SetParent(anchor, false);
            glow.SetActive(false);
            chargeGlow = glow.AddComponent<ParticleSystem>();
            var settings = chargeGlow.main;
            settings.simulationSpace = ParticleSystemSimulationSpace.Local;
            settings.startLifetime = .18f;
            settings.startSpeed = .12f;
            settings.maxParticles = 48;
            var renderer = glow.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Archery/ArrowEmbers");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tip = new GameObject("Arrow Charge Light");
            tip.transform.SetParent(anchor, false);
            chargeLight = tip.AddComponent<Light>();
            chargeLight.type = LightType.Point;
            chargeLight.shadows = LightShadows.None;
            chargeLight.enabled = false;
        }

        private void HideChargeGlow()
        {
            if (chargeGlow) chargeGlow.gameObject.SetActive(false);
            if (chargeLight) chargeLight.enabled = false;
        }

        private void SeatBowInHand()
        {
            if (!bow || !leftHand) return;
            bow.transform.localPosition = bowGripLocalPosition;
            bow.transform.localRotation = Quaternion.Euler(bowGripEuler);
        }
        private Vector3 GripPosition => leftHand.TransformPoint(bowGripLocalPosition);
        private Vector3 NockPosition => rightIndex && rightThumb ? (rightIndex.position + rightThumb.position) * .5f : rightHand.position;
        private void RotateBody(Quaternion rotation)
        {
            var movement = GetComponent<StarterAssets.ThirdPersonController>();
            var target = movement ? movement.CinemachineCameraTarget : null;
            Quaternion cameraRotation = target ? target.transform.rotation : Quaternion.identity;
            transform.rotation = rotation;
            if (target) target.transform.rotation = cameraRotation;
        }
        public void CancelAim()
        {
            if (!IsActive || CurrentPhase == Phase.Unequipping) return;
            if (unequip && PlayBow(unequip))
            {
                CurrentPhase = Phase.Unequipping; released = false; charging = false;
                ClearNockedAstraTip();
                if (nockedArrow) nockedArrow.SetActive(false);
                if (nockedFlame) nockedFlame.SetActive(false);
            }
            else Cancel();
        }
        public void Cancel() => Cancel(restoreFacing: true);

        private void ClearNockedAstraTip()
        {
            if (astraArrowTip && nockedArrow && astraArrowTip.transform.IsChildOf(nockedArrow.transform))
            {
                astraArrowTip.SetActive(false);
                ArenaWarmup.Release(astraArrowTip);
            }
            astraArrowTip = null;
        }

        internal void CancelForAttack() => Cancel(restoreFacing: false);

        private void Cancel(bool restoreFacing)
        {
            AstraSphere.CancelAgni(reservedAgneyastra);
            reservedAgneyastra = null;
            if (reservedHima) ArenaWarmup.Release(reservedHima);
            reservedHima = null;
            if (!IsActive) return;
            bool completedShot = CurrentPhase == Phase.Shooting && fired && AnimationProgress >= .98f;
            if (!restoreFacing) recoveringFacing = false;
            else if (completedShot) RotateBody(returnFacing);
            else
            {
                var camera = Camera.main;
                Vector3 facing = Vector3.ProjectOnPlane(camera && !IsIsometric ? camera.transform.forward : returnFacing * Vector3.forward, Vector3.up);
                if (facing.sqrMagnitude > .001f) returnFacing = Quaternion.LookRotation(facing);
                recoveryFrom = transform.rotation; recoveryStarted = Time.time; recoveringFacing = true;
            }
            if (holdsAirHeight)
            {
                GetComponent<StarterAssets.ThirdPersonController>()?.ReleaseCombatAirHeight();
                holdsAirHeight = false;
            }
            CurrentPhase = Phase.Idle; FireArrow = false; released = false;
            practiceVolleyLanded = null;
            practiceTimeTarget = null;
            charging = false; shotCharge = 0; directShot = false; shotTarget = null; touchShootHeld = false; volleyAstra = nagapasha = agneyastra = false;
            carryChargeLight = false;
            ClearNockedAstraTip();
            HideChargeGlow();
            if (bow) bow.SetActive(false);
            if (nockedArrow) nockedArrow.SetActive(false);
            if (bridge && bridge.animator && bowLayer >= 0)
            { bridge.animator.SetLayerWeight(bowLayer, 0); bridge.animator.SetFloat(SpeedParameter, 1); bridge.animator.Play(AnimationLayer + ".Empty", bowLayer); }
            if (weapon) weapon.SetWeaponDrawn(combat.AxeCombatAvailable && !combat.IsUnarmed);
            var targeting = GetComponent<CombatTargeting>();
            GetComponent<StarterAssets.ThirdPersonController>()?.FaceCombatTarget(targeting && targeting.Target ? targeting.Target.transform : null);
        }
        private void OnApplicationFocus(bool focused)
        {
#if UNITY_EDITOR
            if (Time.captureFramerate > 0) return;
#endif
            if (!focused) Cancel();
        }
        private void OnDisable() { Cancel(); }
    }
}



