using UnityEngine;
using UnityEngine.Events;
using Unity.Cinemachine;
using StarterAssets;

namespace Tapasya.Combat
{
    [RequireComponent(typeof(CombatHealth), typeof(CharacterController))]
    public sealed class ShastraCombatController : MonoBehaviour, IDamageReceiver
    {
        public CombatStyle weaponStyle, unarmedStyle;
        public CombatMove sheathe, unsheathe;
        private bool changingWeapon;
        private CombatMove simpleLauncher;
        private CombatMove unarmedSecondJab, unarmedDrivingStrike, unarmedAdvancingHeavy;
        private CombatMove basicSpell;
        private int astraMoveVersion = -1;
        private NarayanastraCast narayanastra;
        private AstraCameraFraming astraCameraFraming;
        public bool IsAstraProtected => isActiveAndEnabled && (narayanastra != null || (active && astraMoveVersion == moveVersion) || (Bow && Bow.IsVolleyAstra));
        private readonly CombatMove[] airAstras = new CombatMove[4];
        private bool weaponHandedOff, pendingUnarmed;
        public bool IsUnarmed { get; private set; }
        // Chapter policy follows the scene when the player model is replaced.
        public bool AstrasAvailable => AxeCombatAvailable;
        public bool ArenaUnlocked => gameObject.scene.name == "ForestArena";
        public bool AxeCombatAvailable => gameObject.scene.name != "Chapter1JamadagnisAshram";
        public bool BowCombatAvailable => AxeCombatAvailable ||
            (GetComponent<Tapasya.NPC.NpcInteractor>() is Tapasya.NPC.NpcInteractor interactor &&
             interactor.journal && (interactor.journal.IsComplete("training") ||
                 (interactor.journal.IsActive("training") && interactor.journal.Count("training-route") > 0)));
        public void SetParashuAway(bool away, bool silent = false) { ApplyWeaponMode(away || !AxeCombatAvailable, !silent); }
        public CombatStyle CurrentStyle => IsUnarmed ? unarmedStyle : weaponStyle;
        public bool IsAirborne => GetComponent<ThirdPersonController>() is ThirdPersonController movement && movement.CombatAirborne;
        private CombatMove[] CurrentLights => IsAirborne && CurrentStyle ? CurrentStyle.airLightCombo : CurrentStyle ? CurrentStyle.lightCombo : IsUnarmed ? null : lightCombo;
        private CombatMove CurrentHeavy => IsAirborne && CurrentStyle ? CurrentStyle.airHeavy : CurrentStyle ? CurrentStyle.heavy : IsUnarmed ? null : heavy;
        private EnemyAI launchedTarget;
        private EnemyAI risingCleaveTarget;
        private float followLaunchUntil;
        public void OnEnemyLaunched(EnemyAI enemy)
        {
            if (active && active == simpleLauncher && !risingCleaveTarget)
                risingCleaveTarget = enemy;
            // In a group launch, retain the first target for the jump follow-up.
            if (launchedTarget && launchedTarget.IsAirborne && (Time.time < followLaunchUntil || IsAirborne)) return;
            launchedTarget = enemy; followLaunchUntil = Time.time + 1.1f;
            GetComponent<CombatTargeting>()?.FocusTarget(enemy.Health);
        }
        public void OnAirHit(EnemyAI enemy, float duration)
        {
            GetComponent<ThirdPersonController>()?.SuspendCombatFall(duration, enemy.transform);
            GetComponent<CombatTargeting>()?.FocusTarget(enemy.Health);
        }
        public AttackCombo[] AvailableCombos => CurrentStyle ? CurrentStyle.attackCombos : attackCombos;
        private AttackCombo[] CurrentCombos => AvailableCombos;
        public bool startWithAllCombosUnlocked = true;
        private CombatMove[] arenaInvocations;
        private GameObject reservedAstra;

        private GameObject TakeReservedAstra()
        {
            var reservation = reservedAstra;
            reservedAstra = null;
            return reservation;
        }

        internal void WarmArenaInvocations()
        {
            PrepareBasicSpell();
            arenaInvocations = new CombatMove[AstraComboInput.Sequences.Length];
            for (int index = 0; index < arenaInvocations.Length; index++)
            {
                var move = Resources.Load<CombatMove>("AstraInvocations/Astra" + index);
                arenaInvocations[index] = move;
                if (move && index < airAstras.Length)
                {
                    airAstras[index] = Instantiate(move);
                    airAstras[index].aerialAttack = true;
                }
            }
        }

        private bool PrepareBasicSpell()
        {
            if (basicSpell) return true;
            var source = Resources.Load<CombatMove>("AstraInvocations/BasicSpell");
            if (!source) return false;
            basicSpell = Instantiate(source);
            basicSpell.name = "Basic Spell Shot";
            basicSpell.aerialAttack = true;
            basicSpell.playbackSpeed *= 2f;
            return true;
        }

        private CombatMove AstraInvocation(int index) => arenaInvocations != null
            ? arenaInvocations[index]
            : Resources.Load<CombatMove>("AstraInvocations/Astra" + index);

        public bool RequestBasicSpell(bool cancelAttack = false)
        {
            if (!AstrasAvailable || !CanStartRanged(cancelAttack) || !AstraSphere.CanReleaseBasic || !PrepareBasicSpell()) return false;
            if (!StartMove(basicSpell, -1, false)) return false;
            reservedAstra = AstraSphere.ReserveBasic();
            MysticCastVfx.Burst(transform.position + Vector3.up * 1.2f + transform.forward * .6f, transform.forward, .35f, .2f, MysticCastVfx.SpellPurple);
            GetComponent<HandWeaponMount>()?.SetAstraHidden(true);
            StartCoroutine(ReleaseBasicSpell(moveVersion)); return true;
        }
        private System.Collections.IEnumerator ReleaseBasicSpell(int version)
        {
            while (active == basicSpell && version == moveVersion && progress < .35f) yield return null;
            if (active == basicSpell && version == moveVersion && !Health.IsDead)
                AstraSphere.ReleaseBasic(this, TakeReservedAstra());
        }
        public bool RequestRangedCombo(int index, float charge = 0, bool cancelAttack = false)
        {
            if (index < 0 || index >= SimpleCombatControls.ComboRecipes.Length) return false;
            switch (SimpleCombatControls.RecipeCategory(index))
            {
                case CombatComboCategory.Bow:
                    if (!Bow) return false;
                    return index switch
                    {
                        SimpleCombatControls.AgneyastraIndex => Bow.RequestAgneyastra(charge, cancelAttack),
                        SimpleCombatControls.HimaIndex => Bow.RequestHimastra(cancelAttack),
                        SimpleCombatControls.NagapashaIndex => Bow.RequestNagapasha(cancelAttack),
                        _ => Bow.RequestVolleyCombo(charge, cancelAttack)
                    };
                case CombatComboCategory.Astra:
                    return RequestAstra(index, charge, cancelAttack);
                default:
                    return false;
            }
        }
        public bool RequestAstra(int index, float charge = 0, bool cancelAttack = false)
        {
            if (index < 0 || index >= AstraComboInput.Sequences.Length || SimpleCombatControls.RecipeCategory(index) != CombatComboCategory.Astra || !Devotion.CanAfford(Devotion.AstraCost(index)) || !AstrasAvailable || !CanStartRanged(cancelAttack)) return false;
            bool isBhookamp = index == SimpleCombatControls.BhookampIndex;
            if (isBhookamp && !AstraGroundEffect.CanReserve) return false;
            if (index == 2 && !VarunaSurge.CanRelease) return false;
            bool isPashupata = index == PashupatastraAbility.Index;
            if (SimpleCombatControls.RequiresUnarmed(index) && !IsUnarmed) return false;
            if (isPashupata && (IsAirborne || !PashupatastraAbility.CanInvoke(this))) return false;
            if (index == NarayanastraCast.Index)
            {
                if (IsAirborne || !animationBridge || !NarayanastraCast.TryBegin(this, animationBridge,
                    AstraInvocation(index), out var cast)) return false;
                narayanastra = cast;
                (astraCameraFraming ??= new AstraCameraFraming()).Begin(transform, animationBridge.animator);
                progress = 0;
                Devotion.Spend(Devotion.AstraCost(index));
                GetComponent<HandWeaponMount>()?.SetAstraHidden(true);
                return true;
            }
            var move = AstraInvocation(index);
            if (IsAirborne && !isBhookamp && move && index < airAstras.Length)
            {
                if (!airAstras[index]) { airAstras[index] = Instantiate(move); airAstras[index].aerialAttack = true; }
                move = airAstras[index];
            }
            if (!move || !StartMove(move, -1, false, Devotion.AstraCost(index))) return false;
            if (index == 2) reservedAstra = VarunaSurge.Reserve();
            if (isBhookamp) reservedAstra = AstraGroundEffect.Reserve();
            astraMoveVersion = moveVersion;
            GetComponent<HandWeaponMount>()?.SetAstraHidden(true);
            if (isPashupata) PashupatastraAbility.BeginInvocation(this);
            StartCoroutine(isBhookamp ? GroundPoundAstra(move, charge, moveVersion) : ReleaseAstra(move, index, charge, moveVersion));
            return true;
        }
        private System.Collections.IEnumerator ReleaseAstra(CombatMove move, int index, float charge, int version)
        {
            float releaseAt = index == PashupatastraAbility.Index ? PashupatastraAbility.ReleaseProgress : .5f;
            while (active == move && version == moveVersion && progress < releaseAt)
            {
                if (index == PashupatastraAbility.Index)
                    GetComponent<PashupatastraAbility>()?.UpdateInvocation(progress / releaseAt);
                yield return null;
            }
            if (active != move || version != moveVersion || Health.IsDead) yield break;
            if (index == 2) VarunaSurge.Release(this, charge, TakeReservedAstra());
            else AstraSphere.Release(this, index, charge);
        }
        private System.Collections.IEnumerator GroundPoundAstra(CombatMove move, float charge, int version)
        {
            var library = Resources.Load<AstraVisualLibrary>("AstraVisuals");
            if (!library) yield break;
            (astraCameraFraming ??= new AstraCameraFraming()).Begin(transform, minimumDistance: library.bhookampFinalRadius + 2);
            // Use observed Animator progress, so pause, hit-stop and interruption also
            // pause or cancel the remaining impacts. A stalled clip cannot spawn damage.
            AstraGroundEffect effect = null;
            try
            {
                for (int strike = 0; strike < library.groundStrikeTimes.Length; strike++)
                {
                    while (active == move && version == moveVersion && isActiveAndEnabled && progress < library.groundStrikeTimes[strike]) yield return null;
                    if (active != move || version != moveVersion || !isActiveAndEnabled || Health.IsDead) yield break;
                    bool final = strike == library.groundStrikeTimes.Length - 1;
                    effect = AstraGroundEffect.Pound(this, library, strike, final, 1 + Mathf.Clamp01(charge), effect,
                        true, !effect ? TakeReservedAstra() : null);
                }
            }
            finally { if (effect) effect.FinishPounds(); }
        }
        public static bool IsAllowedCombo(AttackCombo combo) => combo != null &&
            !string.IsNullOrEmpty(combo.sequence) && combo.sequence.Length <= SimpleCombatControls.MaxComboTaps &&
            combo.moves != null && combo.moves.Length == combo.sequence.Length;
        public bool RequestToggleWeapon()
        {
            if (GetComponent<SimpleCombatControls>()) return false;
            if (!AxeCombatAvailable) return false;
            if (Props && (Props.Held || Props.IsThrowing)) return false;
            if ((Bow && Bow.IsActive) || !CanAct() || IsBlocking || pendingCounterTarget || blockHeld) return false;
            if (IsBusy)
            {
                if (!CanHitCancel || !active.cancelIntoWeaponSwitch) return false;
                // A confirmed-hit switch keeps the offensive flow instead of playing
                // the full noncombat draw/sheathe sequence.
                CommitWeaponChange();
                animationBridge.FinishRecovery(.05f);
                return true;
            }
            var transition = IsUnarmed ? unsheathe : sheathe;
            if (transition)
            {
                if (!StartMove(transition, -1, true, 0)) return false;
                weaponHandedOff = false; pendingUnarmed = !IsUnarmed;
                changingWeapon = true; return true;
            }
            CommitWeaponChange(); return true;
        }
        private void CommitWeaponChange()
        {
            ClearMove();
            SetWeaponMode(!IsUnarmed);
        }
        private void SetWeaponMode(bool unarmed) { ApplyWeaponMode(unarmed, true); }
        private void ApplyWeaponMode(bool unarmed, bool playSound)
        {
            if (IsUnarmed != (unarmed || !AxeCombatAvailable)) ClearUnarmedChainInput();
            IsUnarmed = unarmed || !AxeCombatAvailable;
            if (playSound) Tapasya.Audio.GameAudio.Play("Weapon", transform.position, .3f);
            GetComponent<HandWeaponMount>()?.SetWeaponDrawn(!IsUnarmed);
            if (animationBridge) animationBridge.blockState = CurrentStyle ? CurrentStyle.blockState : IsUnarmed ? "" : "Base Layer.Combat.Block";
            if (animationBridge) animationBridge.SetCombatStyle(IsUnarmed);
        }
        public CombatMove[] lightCombo = new CombatMove[3];
        public CombatMove heavy, dodge;
        public CombatMove forwardLight, backwardLight, leftLight, rightLight;
        public CombatMove forwardHeavy, backwardHeavy, leftHeavy, rightHeavy;
        public int UnlockedComboCount
        {
            get
            {
                int count = 0, index = 0;
                foreach (var combo in CurrentCombos ?? System.Array.Empty<AttackCombo>())
                    if (IsAllowedCombo(combo) && IsComboUnlocked(combo, index++)) count++;
                return count;
            }
        }
        private bool IsComboUnlocked(AttackCombo combo, int index)
        {
            if (ArenaUnlocked || startWithAllCombosUnlocked) return true;
            if (index < PlayerPrefs.GetInt("Tapasya.ComboUnlocks.v1", 0)) return true;
            if (!combo.requiredUpgrade) return false;
            try { return Tapasya.TechTree.TechProgression.LoadUnlockedIds(Tapasya.TechTree.TechProgression.ActivePlayerId).Contains(combo.requiredUpgrade.id); }
            catch (System.InvalidOperationException) { return false; }
        }
        public void UnlockNextCombo()
        {
            int index = 0;
            foreach (var combo in CurrentCombos ?? System.Array.Empty<AttackCombo>())
            {
                if (!IsAllowedCombo(combo)) continue;
                if (!IsComboUnlocked(combo, index))
                {
                    if (combo.requiredUpgrade) Tapasya.TechTree.TechProgression.RecordUnlocked(combo.requiredUpgrade);
                    PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1", Mathf.Max(index + 1, PlayerPrefs.GetInt("Tapasya.ComboUnlocks.v1", 0)));
                    PlayerPrefs.Save(); return;
                }
                index++;
            }
        }
        [Tooltip("Maximum forward movement per light or heavy attack, in metres.")]
        [Min(0)] public float attackLungeDistance = 2f;
        [Tooltip("Stop lunging once the target is this far from the player, in metres.")]
        [Min(.1f)] public float attackLungeReach = 1.5f;
        [Tooltip("Automatic riposte after a timed parry. Falls back to the first light attack when unset.")]
        public CombatMove counter;
        [UnityEngine.Serialization.FormerlySerializedAs("counterFollowUp")]
        [Tooltip("Alternative counter. One of the two moves is chosen randomly after a parry.")]
        public CombatMove counterAlternative;
        private bool isCounter;
        public bool IsCountering => isCounter;
        public bool IsParryCounterProtected { get; private set; }
        private Collider[] protectedColliders;
        private bool[] colliderStates;
        private CharacterController protectedMotor;
        private bool motorCollisionState;
        [System.Serializable]
        public sealed class AttackCombo
        {
            public string name, sequence;
            public CombatMove[] moves;
            public Tapasya.TechTree.TechUpgrade requiredUpgrade;
            [Tooltip("Seconds between the last two button presses. Use for delayed final branches; zero maximum means no limit.")]
            [Min(0)] public float minimumFinalInputDelay, maximumFinalInputDelay;
        }
        public AttackCombo[] attackCombos;
        private float lastAttackInputAt, attackInputAt;
        private bool HasRecentAttackInput => Time.time - lastAttackInputAt <= SimpleCombatControls.ComboTimeout;
        private bool HasExtendedAirTravel => active && active.aerialAttack && active.airSuspension > .65f &&
            active.forwardDisplacement?.length > 0;
        private bool holdsLightAirHeight;
        internal bool IsRecallFollowUp => active && recallFollowUp;
        private bool recallFollowUp;
        private bool IsArmedAirLight => active && weaponStyle &&
            weaponStyle.airLightCombo?.Length > 0 && active == weaponStyle.airLightCombo[0];
        private bool HasAerialRelaunchFollowUp => active && active.aerialAttack && active.launchSpeed > 0 &&
            attackSequence == "LL" && IsAirborne;
        public string AttackSequence => HasRecentAttackInput || HasExtendedAirTravel || HasAerialRelaunchFollowUp ? attackSequence : "";
        private string attackSequence = "";
        private CombatDevotion devotion;
        public CombatDevotion Devotion
        {
            get
            {
                if (!devotion) devotion = GetComponent<CombatDevotion>();
                if (!devotion) devotion = gameObject.AddComponent<CombatDevotion>();
                return devotion;
            }
        }
        public bool CanAffordLight => true;
        public bool CanAffordHeavy => true;
        public CombatAnimatorBridge animationBridge;
        public WeaponHitbox hitbox;
        private int nextSlashRelease;
        private CombatMove slashSettingsMove;

        public void OnSlashRelease(AnimationEvent marker)
        {
            if (!isActiveAndEnabled || !Health || Health.IsDead || IsUnarmed || !AxeCombatAvailable ||
                !active || isDodge || isCounter || IsParryCounterProtected || changingWeapon ||
                active.useBodyHitbox || active.groundImpactRadius > 0 || active.damage <= 0) return;
            if (marker != null && marker.isFiredByAnimator &&
                marker.animatorStateInfo.fullPathHash != Animator.StringToHash(active.stateName)) return;
            var releases = (slashSettingsMove ? slashSettingsMove : active).slashReleases;
            if (releases == null || nextSlashRelease >= releases.Length) return;
            var release = releases[nextSlashRelease++];
            var wave = IsRecallFollowUp
                ? SlashingWave.SpawnRecallImpact(gameObject, release.collisionLayers)
                : SlashingWave.Spawn(gameObject, release);
            Tapasya.Audio.GameAudio.Play("Swing", wave.transform.position, .55f);
        }
        private bool pendingSlamImpact;

        public void OnGroundImpact()
        {
            if (!isActiveAndEnabled || !active || isDodge || isCounter || changingWeapon ||
                active.groundImpactRadius <= 0 || swingSoundPlayed || !hitbox) return;
            if (active.slamToGround)
            {
                pendingSlamImpact = true;
                TryFinishSlamImpact();
                return;
            }

            swingSoundPlayed = true;
            if (AstraGroundEffect.GroundPoint(hitbox.WorldCenter, out var ground)) ApplyGroundImpact(ground);
        }

        private void TryFinishSlamImpact()
        {
            if (!pendingSlamImpact || !TryGetComponent<CharacterController>(out var motor) || !motor.isGrounded ||
                !AstraGroundEffect.GroundPoint(transform.position, out var ground)) return;

            pendingSlamImpact = false;
            swingSoundPlayed = true;
            ApplyGroundImpact(ground);
        }

        private void ApplyGroundImpact(Vector3 ground)
        {
            float radius = active.groundImpactRadius;
            AstraGroundEffect.Crater(this, ground, radius);
            hitbox.SampleGroundImpact(ground, radius);
        }
        [Min(0)] public float parryWindow = .28f, parryCooldown = .6f;
        [Min(0)] public float parryImpactHold = .16f;
        [Range(0, 180)] public float blockHalfAngle = 65;
        [Range(0, 1)] public float blockedDamageFraction = .15f;
        [Min(0)] public float blockPushDistance = .22f;
        [Min(.01f)] public float blockImpactDuration = .22f, guardBreakDuration = .8f;
        public bool IsGuardBroken => Time.time < guardBrokenUntil;
        public UnityEvent onParry = new UnityEvent(), onBlock = new UnityEvent(), onHit = new UnityEvent();
        public UnityEvent onCounterStarted = new UnityEvent();
        public CombatHealth Health { get; private set; }
        public HavanTapasya ActiveTapasya { get; internal set; }
        public bool IsBusy => active != null || narayanastra != null;
        public bool IsDodging => active && isDodge && !changingWeapon;
        public string ActiveMoveName => narayanastra != null ? NarayanastraCast.MoveName : active ? active.name : string.Empty;
        public float ActionProgress => progress;
        public float CooldownRemaining => 0;
        public bool IsBlocking { get; private set; }
        public BowCombat Bow { get; private set; }
        public PlayerPropInteraction Props { get; private set; }
        public bool CanBeginRanged => CanStartRanged(false);
        internal bool CanStartRanged(bool replaceAttack) => CanStartAttack(true) &&
            !IsBlocking && !blockHeld && (replaceAttack || !IsBusy && !(Bow && Bow.IsActive));

        internal void EndAttackForRangedTransition()
        {
            if (IsBusy) ClearMove();
            else attackSequence = "";
            if (Bow && Bow.IsActive) Bow.CancelForAttack();
        }
        // Upper-body aim, shooting and guard leave locomotion (including air control) free.
        public bool LocksMovement => Health && (Health.IsDead || ActiveTapasya || (IsBusy && !changingWeapon) || (GetComponent<ParashuRecall>() is ParashuRecall recall && recall.IsAnimating) || IsParryCounterProtected || pendingCounterTarget || Time.time < impactUntil || IsGuardBroken);
        private CombatMove active;
        private int moveVersion;
        private bool CanHitCancel => active && !isDodge && !isCounter && !changingWeapon &&
            hitbox && hitbox.HasConfirmedHit && active.HitCancelActive(progress);
        private bool swingSoundPlayed;
        private bool pendingArmedAirLightFollowUp;
        private CombatMove pendingGroundChainStrike;
        private AnimationClip pendingGroundChainClip;
        private CombatMove parashuLungingJab;
        private bool bufferedParashuJab;
        private bool delayedParashuOpener;
        private CombatMove bufferedParashuStrike, bufferedUnarmedStrike;
        private CombatHealth bufferedKickTarget, jabTarget;
        private bool unarmedPressPending, unarmedFinisherPress, unarmedDelayedTap;
        private bool UnarmedGroundLights => IsUnarmed && !IsAirborne && unarmedStyle &&
            unarmedStyle.lightCombo?.Length >= 2 && unarmedStyle.groundChainFinisher;
        private bool DuringSecondJab => UnarmedGroundLights && active && active == unarmedSecondJab;
        [Min(0)] public float hitGracePeriod = .35f;
        [Min(0)] public float postCounterRecovery = 2.5f;
        private float damageProtectedUntil, nextEnemyAttackAt;
        public bool CanEnemyAttack()
        {
            if (Health.IsDead || IsParryCounterProtected || Time.time < nextEnemyAttackAt) return false;
            foreach (var enemy in EnemyAI.ActiveEnemies)
                if (enemy && enemy.target == this && enemy.CurrentState == EnemyAI.State.Attack) return false;
            return true;
        }
        public void EnemyAttackEnded() { nextEnemyAttackAt = Mathf.Max(nextEnemyAttackAt, Time.time + .35f); }
        private int comboIndex = -1;
        private bool blockHeld, isDodge;
        private float progress, blockStarted, parryReadyAt;
        private Vector3 dodgeDirection;
        private bool parryArmed;
        private CombatHealth pendingCounterTarget;
        private float counterReadyAt;
        private BlockImpactEffects blockEffects;
        private float guardBrokenUntil, impactUntil, pushRemaining;
        private Vector3 pushDirection;
        private float pushSpeed;
        private bool guardBreakReaction;
        private CombatHealth lungeTarget;
        private Vector3 lungeDirection;
        private float lungeDistance;
        private float counterContactReach;
        private void Awake()
        {
            if (TryGetComponent<ThirdPersonController>(out var movement))
                movement.AnimatedCombatLiftFilter = UsesAnimatedAttackHeight;
            if (!unarmedStyle) unarmedStyle = Resources.Load<CombatStyle>("CombatStyles/BareFists");
            if (animationBridge && weaponStyle) animationBridge.blockState = weaponStyle.blockState;
            _ = Devotion;
            Health = GetComponent<CombatHealth>();
            Bow = GetComponent<BowCombat>(); if (!Bow) Bow = gameObject.AddComponent<BowCombat>();
            Props = GetComponent<PlayerPropInteraction>(); if (!Props) Props = gameObject.AddComponent<PlayerPropInteraction>();
            Health.Died += Interrupt;
            blockEffects = GetComponent<BlockImpactEffects>();
            if (!blockEffects) blockEffects = gameObject.AddComponent<BlockImpactEffects>();
            if (!GetComponent<DeathRagdoll>()) gameObject.AddComponent<DeathRagdoll>();
            if (!sheathe) sheathe = Resources.Load<CombatMove>("CombatStyles/SheatheAxe");
            if (!unsheathe) unsheathe = Resources.Load<CombatMove>("CombatStyles/DrawAxe");
            if (!GetComponent<Tapasya.Audio.CombatAudio>()) gameObject.AddComponent<Tapasya.Audio.CombatAudio>();
            if (!AxeCombatAvailable) SetWeaponMode(true);
            if (!GetComponent<AstraComboInput>()) gameObject.AddComponent<AstraComboInput>();
            if (!GetComponent<Tapasya.TechTree.PhysicalAbilityProgression>()) gameObject.AddComponent<Tapasya.TechTree.PhysicalAbilityProgression>();
        }
        private bool CanAct(bool allowAirAttack = false)
        {
            var movement = GetComponent<ThirdPersonController>();
            var recall = GetComponent<ParashuRecall>();
            return enabled && !ArenaWarmup.Blocks(gameObject) && !ActiveTapasya && narayanastra == null && !(recall && recall.IsAnimating) && !changingWeapon && !(Props && Props.IsThrowing) && !Health.IsDead && !IsParryCounterProtected && !IsGuardBroken && Time.time >= impactUntil && (!movement || !movement.CombatAirborne || allowAirAttack);
        }
        private bool CanStartAttack(bool allowAirAttack) => CanAct(allowAirAttack) &&
            !isDodge && !isCounter && !pendingCounterTarget && !(Props && Props.Held);

        public bool RequestLight()
        {
            if (UnarmedGroundLights && isCounter && active && active == unarmedStyle.counter &&
                progress <= active.comboEnd && !bufferedUnarmedStrike)
            {
                bufferedUnarmedStrike = unarmedStyle.lightCombo[1];
                return true;
            }
            return CanAffordLight && RequestMelee('L');
        }

        internal bool BeginUnarmedMeleePress()
        {
            if (!UnarmedGroundLights || !CanStartAttack(false) || IsBlocking || bufferedUnarmedStrike ||
                (active && (!DuringSecondJab || progress > active.comboEnd))) return false;
            unarmedPressPending = true;
            unarmedFinisherPress = DuringSecondJab;
            unarmedDelayedTap = unarmedFinisherPress && progress >= active.comboStart;
            if (unarmedFinisherPress) CaptureTurningKickTarget();
            return true;
        }

        internal void ResolveUnarmedMeleePress(bool held)
        {
            if (!unarmedPressPending) return;
            unarmedPressPending = false;
            if (!UnarmedGroundLights || !CanStartAttack(false) || IsBlocking ||
                (unarmedFinisherPress ? !DuringSecondJab : active != null)) return;
            if (!unarmedFinisherPress)
            {
                if (held) RequestChargedParashu();
                else RequestLight();
                return;
            }
            if (held)
            {
                if (!unarmedDrivingStrike)
                    unarmedDrivingStrike = Resources.Load<CombatMove>("CombatStyles/UnarmedDrivingStrike");
                bufferedUnarmedStrike = unarmedDrivingStrike;
                bufferedKickTarget = null;
            }
            else bufferedUnarmedStrike = unarmedDelayedTap ? unarmedStyle.lightCombo[1] : unarmedStyle.heavy;
        }

        internal void CancelUnarmedMeleePress()
        {
            unarmedPressPending = false;
            bufferedKickTarget = null;
        }

        private void ClearUnarmedChainInput()
        {
            CancelUnarmedMeleePress();
            bufferedUnarmedStrike = null;
            jabTarget = null;
        }

        private void CaptureTurningKickTarget()
        {
            bufferedKickTarget = null;
            var input = GetComponent<StarterAssetsInputs>();
            if (!input || input.move.sqrMagnitude < .25f || !TryGetComponent<CombatTargeting>(out var targeting)) return;
            var movement = GetComponent<ThirdPersonController>();
            Vector3 facing = Quaternion.Euler(0, movement ? movement.MovementHeading : transform.eulerAngles.y, 0) *
                new Vector3(input.move.x, 0, input.move.y);
            bufferedKickTarget = targeting.FindDirectionalTarget(transform.position + Vector3.up, facing,
                3, out _, excluded: jabTarget);
        }
        public bool RequestHeavy() => CanAffordHeavy && RequestMelee('H');

        private bool RequestMelee(char button)
        {
            if (!CanStartAttack(true)) return false;
            if (IsAirborne || CurrentStyle || CurrentCombos != null && CurrentCombos.Length > 0)
            {
                attackInputAt = Time.time;
                return RequestAttack(button);
            }
            if (button == 'H') return StartMove(CurrentHeavy, -1, false);
            if (CurrentLights == null || CurrentLights.Length == 0) return false;
            int chainLength = Mathf.Min(CurrentLights.Length, SimpleCombatControls.MaxComboTaps);
            int index = active && HasRecentAttackInput && comboIndex >= 0 ? (comboIndex + 1) % chainLength : 0;
            if (!StartMove(CurrentLights[index], index, false)) return false;
            lastAttackInputAt = Time.time;
            return true;
        }

        public bool RequestChargedParashu()
        {
            if (IsAirborne) return false;
            if (!CanStartAttack(false) || !CanAffordHeavy || IsBlocking) return false;
            if (IsUnarmed)
            {
                if (!unarmedAdvancingHeavy)
                    unarmedAdvancingHeavy = Resources.Load<CombatMove>("CombatStyles/UnarmedAdvancingHeavy");
                return StartMove(unarmedAdvancingHeavy, -1, false, allowUnarmedAdvance: true);
            }
            if (!simpleLauncher)
            {
                var source = backwardHeavy;
                if (!source) return false;
                simpleLauncher = Instantiate(source); simpleLauncher.name = "Parashu Uppercut";
                var risingCleave = Resources.Load<CombatMove>("CombatStyles/AxeCounter");
                if (!risingCleave) { Destroy(simpleLauncher); simpleLauncher = null; return false; }
                simpleLauncher.CopyAnimationFrom(risingCleave);
                simpleLauncher.hitStart = risingCleave.hitStart;
                simpleLauncher.hitEnd = risingCleave.hitEnd;
                simpleLauncher.slashReleases = risingCleave.slashReleases;
                simpleLauncher.name = "Parashu Rising Cleave";
                simpleLauncher.launchSpeed = 9; simpleLauncher.dualAxes = false;
            }
            return StartMove(simpleLauncher, -1, false);
        }
        private bool UsesAnimatedAttackHeight(AnimatorStateInfo state)
        {
            if (!isActiveAndEnabled || !active || !state.IsName(active.stateName)) return false;
            // The authored push-off is frame 40 of the 1–60 export.
            return active == simpleLauncher ? state.normalizedTime >= 38f / 59f :
                active.aerialAttack && active.groundImpactRadius > 0 && !active.slamToGround;
        }

        private void FinishRisingCleave()
        {
            var enemy = risingCleaveTarget;
            ClearMove();
            followLaunchUntil = 0;
            if (enemy && enemy.IsAirborne && !enemy.Health.IsDead)
            {
                enemy.SustainAir(.4f);
                GetComponent<ThirdPersonController>()?.SetCombatAirApproach(enemy.transform);
            }
            if (IsAirborne) animationBridge.PlayAirFall();
            else animationBridge.FinishRecovery(.05f);
        }
        private CombatMove FindAttack(string sequence)
        {
            if (string.IsNullOrEmpty(sequence) || sequence.Length > SimpleCombatControls.MaxComboTaps) return null;
            // The basic light chain is available in either stance without an unlock.
            if (CurrentLights != null && sequence.Length <= CurrentLights.Length)
            {
                bool allLight = true;
                foreach (char button in sequence) if (button != 'L') { allLight = false; break; }
                if (allLight)
                {
                    if (sequence.Length == 3 && !IsAirborne && CurrentStyle && CurrentStyle.groundChainFinisher)
                        return CurrentStyle.groundChainFinisher;
                    return CurrentLights[sequence.Length - 1];
                }
            }
            if (IsAirborne) return null;
            int comboNumber = 0;
            foreach (var combo in CurrentCombos ?? System.Array.Empty<AttackCombo>())
            {
                if (!IsAllowedCombo(combo)) continue;
                bool unlocked = IsComboUnlocked(combo, comboNumber++);
                if (sequence.Length > 1 && !unlocked) continue;
                if (combo != null && combo.sequence != null && combo.sequence.StartsWith(sequence, System.StringComparison.Ordinal) && combo.moves != null && combo.moves.Length >= sequence.Length && combo.moves[sequence.Length - 1])
                {
                    float delay = attackInputAt - lastAttackInputAt;
                    if (sequence.Length > 1 && sequence.Length == combo.sequence.Length &&
                        (delay < combo.minimumFinalInputDelay || (combo.maximumFinalInputDelay > 0 && delay > combo.maximumFinalInputDelay))) continue;
                    return combo.moves[sequence.Length - 1];
                }
            }
            return null;
        }
        private bool RequestAttack(char button)
        {
            if (IsArmedAirLight)
            {
                if (button != 'L' || attackSequence != "L") return false;
                pendingArmedAirLightFollowUp = true;
                return true;
            }
            if (button == 'L' && !IsUnarmed && !IsAirborne && weaponStyle &&
                weaponStyle.lightCombo?.Length >= 2 && weaponStyle.groundChainFinisher && weaponStyle.recallFollowUp)
                return RequestParashuGroundLight();
            if (button == 'L' && UnarmedGroundLights) return RequestUnarmedGroundLight();

            string prefix = AttackSequence;
            string sequence = prefix + button;
            var move = FindAttack(sequence);
            if (!move && active && prefix.Length > 0) return false;
            if (!move) { sequence = button.ToString(); move = FindAttack(sequence); }
            if (!move) move = button == 'H' ? CurrentHeavy : CurrentLights != null && CurrentLights.Length > 0 ? CurrentLights[0] : null;
            return StartChainStrike(move, sequence, button == 'L' && IsAirborne);
        }

        private bool RequestParashuGroundLight()
        {
            var lights = weaponStyle.lightCombo;
            var secondSlash = lights.Length >= 3 && lights[2] ? lights[2] : lights[1];
            var sweep = weaponStyle.recallFollowUp;
            if (bufferedParashuStrike == sweep ||
                active == sweep && attackSequence == "LLL" && progress <= active.comboEnd)
            {
                if (bufferedParashuJab) return false;
                if (!parashuLungingJab)
                    parashuLungingJab = Resources.Load<CombatMove>("CombatStyles/ParashuLungingJab");
                bufferedParashuJab = parashuLungingJab != null;
                return bufferedParashuJab;
            }
            bool opening = active == lights[0] && active && attackSequence == "L";
            bool secondHit = active && attackSequence == "LL" &&
                (active == secondSlash || active == secondSlash.groundFollowUp);
            if (bufferedParashuStrike) return false;
            if (active && (attackSequence == "LLL" || attackSequence == "LLLL")) return false;
            if ((opening || secondHit) && progress <= active.comboEnd)
            {
                if (opening)
                {
                    delayedParashuOpener = progress >= active.comboStart;
                    bufferedParashuStrike = secondSlash;
                }
                else if (delayedParashuOpener)
                    bufferedParashuStrike = lights[1];
                else
                    bufferedParashuStrike = progress < active.comboStart ? weaponStyle.groundChainFinisher : sweep;
                return true;
            }

            return StartChainStrike(lights[0], "L", false);
        }

        private bool RequestUnarmedGroundLight()
        {
            var lights = unarmedStyle.lightCombo;
            if (bufferedUnarmedStrike || unarmedPressPending) return false;
            if (DuringSecondJab && progress <= active.comboEnd)
            {
                CaptureTurningKickTarget();
                bufferedUnarmedStrike = progress >= active.comboStart ? lights[1] : unarmedStyle.heavy;
                return bufferedUnarmedStrike != null;
            }
            if (active && active == lights[0] && progress <= active.comboEnd)
            {
                if (!unarmedSecondJab)
                    unarmedSecondJab = Resources.Load<CombatMove>("CombatStyles/UnarmedBodyHook");
                bufferedUnarmedStrike = unarmedSecondJab;
                return bufferedUnarmedStrike != null;
            }
            if (active && attackSequence == "LLL") return false;
            return StartChainStrike(lights[0], "L", false);
        }

        private bool StartChainStrike(CombatMove move, string sequence, bool holdAirHeight)
        {
            var style = CurrentStyle;
            bool startsDoubleStrike = sequence == "LL" && !IsAirborne && style && move && move.groundFollowUp;
            float playbackMultiplier = startsDoubleStrike ? style.groundChainDoubleStrikeSpeed : 1;
            if (!StartMove(move, -1, false, playbackMultiplier: playbackMultiplier,
                holdLightAirHeight: holdAirHeight)) return false;
            attackSequence = sequence;
            if (DuringSecondJab) jabTarget = GetComponent<CombatTargeting>()?.ActiveTarget;
            lastAttackInputAt = attackInputAt;
            if (startsDoubleStrike)
            {
                pendingGroundChainStrike = move.groundFollowUp;
                pendingGroundChainClip = move.groundFollowUpClip;
            }
            return true;
        }
        public bool RequestDodge()
        {
            if (IsDodging) return false;
            if (IsBusy && (!CanHitCancel || !active.cancelIntoDodge)) return false;
            if (Props) Props.Cancel();
            if (Bow) Bow.Cancel();
            if (!CanAct()) return false;
            var input = GetComponent<StarterAssetsInputs>(); var camera = Camera.main;
            var v = input ? input.move : Vector2.zero;
            var style = CurrentStyle;
            var evadeMove = style && style.evade ? style.evade : dodge;
            if (!evadeMove) return false;
            var direction = Vector3.forward;
            var clip = evadeMove.animationClip;
            if (v.sqrMagnitude > .01f)
            {
                var motor = GetComponent<ThirdPersonController>();
                float yaw = (motor ? motor.MovementHeading : camera ? camera.transform.eulerAngles.y : transform.eulerAngles.y) - transform.eulerAngles.y;
                var localInput = Quaternion.Euler(0, yaw, 0) * new Vector3(v.x, 0, v.y);
                if (evadeMove.inPlace)
                {
                    direction = localInput.normalized;
                }
                else if (Mathf.Abs(localInput.x) > Mathf.Abs(localInput.z))
                {
                    direction = localInput.x < 0 ? Vector3.left : Vector3.right;
                    clip = localInput.x < 0 ? evadeMove.dodgeLeftClip : evadeMove.dodgeRightClip;
                }
                else if (localInput.z < 0)
                {
                    direction = Vector3.back;
                    clip = evadeMove.dodgeBackwardClip;
                }
            }
            if (!StartMove(evadeMove, -1, true, clipOverride: clip)) return false;
            dodgeDirection = transform.TransformDirection(direction);
            Tapasya.Audio.GameAudio.Play("Roll", transform.position, .32f);
            return true;
        }
        public bool RequestJump()
        {
            if (launchedTarget && launchedTarget.IsAirborne && !launchedTarget.Health.IsDead && Time.time < followLaunchUntil && CanAct() &&
                (launchedTarget.transform.position - transform.position).sqrMagnitude < 36)
            {
                var movement = GetComponent<ThirdPersonController>();
                if (!movement || isCounter || changingWeapon) return false;
                var enemy = launchedTarget;
                if (enemy.transform.position.y > transform.position.y + .5f) enemy.SustainAir(.4f);
                ClearMove();
                animationBridge.FinishRecovery(.04f);
                float height = Mathf.Clamp(enemy.transform.position.y - transform.position.y + .6f, 1.5f, 4);
                movement.BeginCombatRise(Mathf.Sqrt(2 * Mathf.Abs(movement.Gravity) * height), enemy.transform);
                followLaunchUntil = 0;
                return true;
            }
            if (!CanAct(true) || IsBlocking || blockHeld || (Bow && Bow.IsActive) || (Props && Props.IsAiming)) return false;
            if (IsBusy && (!CanHitCancel || !active.cancelIntoJump)) return false;
            var input = GetComponent<StarterAssetsInputs>();
            if (!input) return false;
            if (IsBusy)
            {
                ClearMove();
                animationBridge.FinishRecovery(.05f);
            }
            var motor = GetComponent<ThirdPersonController>();
            if (motor && motor.CombatAirborne)
            {
                if (motor.EnableJump && FindEnemyStepTarget())
                {
                    lastAttackInputAt = float.NegativeInfinity;
                    followLaunchUntil = 0;
                    motor.BeginEnemyStep();
                    return true;
                }
                bool jumped = motor.TryDoubleJump();
                if (jumped) JumpPlatform.Spawn(transform.position);
                return jumped;
            }
            input.JumpInput(true);
            return true;
        }

        private EnemyAI FindEnemyStepTarget()
        {
            const float horizontalReach = .75f;
            const float reachBelowTop = .35f;
            const float reachAboveTop = .75f;

            var playerBounds = GetComponent<CharacterController>().bounds;
            var feet = new Vector3(playerBounds.center.x, playerBounds.min.y, playerBounds.center.z);
            EnemyAI closest = null;
            float closestDistanceSquared = float.PositiveInfinity;
            foreach (var enemy in EnemyAI.ActiveEnemies)
            {
                if (!enemy || !enemy.Health || enemy.Health.IsDead ||
                    !enemy.TryGetComponent(out CharacterController enemyMotor) || !enemyMotor.enabled) continue;

                var bounds = enemyMotor.bounds;
                float height = feet.y - bounds.max.y;
                if (height < -reachBelowTop || height > reachAboveTop) continue;

                var horizontalOffset = feet - bounds.center;
                horizontalOffset.y = 0;
                float reach = Mathf.Min(bounds.extents.x, bounds.extents.z) + horizontalReach;
                float horizontalDistanceSquared = horizontalOffset.sqrMagnitude;
                if (horizontalDistanceSquared > reach * reach) continue;

                float distanceSquared = horizontalDistanceSquared + height * height;
                if (distanceSquared >= closestDistanceSquared) continue;
                closest = enemy;
                closestDistanceSquared = distanceSquared;
            }
            return closest;
        }

        internal bool HasRecallFollowUp => AxeCombatAvailable && weaponStyle && weaponStyle.recallFollowUp;
        internal bool RequestRecallFollowUp() => HasRecallFollowUp && !IsUnarmed && !IsBusy &&
            CanAct() && StartMove(weaponStyle.recallFollowUp, -1, false, fromRecall: true);

        private bool StartMove(CombatMove move, int index, bool rolling, float devotionCost = 0, bool automaticCounter = false, float playbackMultiplier = 1, float entryBlendOverride = 0, AnimationClip clipOverride = null, bool allowUnarmedAdvance = false, bool holdLightAirHeight = false, bool fromRecall = false)
        {
            if (narayanastra != null || !rolling && IsAirborne && (!move || !move.aerialAttack)) return false;
            float cost = rolling ? 0 : devotionCost;
            bool spell = move && (move == basicSpell || move.stateName.StartsWith("Base Layer.Combat.Astra", System.StringComparison.Ordinal));
            if (!rolling && IsUnarmed && !spell && move && (!move.useBodyHitbox || move.dualAxes)) return false;
            var armedAirLights = IsAirborne && !IsUnarmed && weaponStyle ? weaponStyle.airLightCombo : null;
            bool isArmedAirComboMove = move && armedAirLights != null && System.Array.IndexOf(armedAirLights, move) >= 0;
            if (!move || !Devotion.CanAfford(cost) || !animationBridge ||
                !animationBridge.TryPlay(move, playbackMultiplier: Mathf.Max(1, playbackMultiplier), entryBlendOverride: entryBlendOverride > 0 ? entryBlendOverride :
                    !rolling && IsBusy ? Mathf.Max(.06f, move.entryBlendDuration) : 0, clipOverride: clipOverride,
                    playbackSpeedOverride: isArmedAirComboMove ? 2f : (float?)null)) return false;
            risingCleaveTarget = null;
            pendingArmedAirLightFollowUp = false;
            pendingGroundChainStrike = null;
            pendingGroundChainClip = null;
            bufferedParashuStrike = null;
            bufferedParashuJab = false;
            delayedParashuOpener = false;
            ClearUnarmedChainInput();
            if (Bow && Bow.IsActive) Bow.CancelForAttack();
            pendingCounterTarget = null;
            if (!automaticCounter) EndParryProtection();
            if (hitbox) hitbox.EndSwing();
            Devotion.Spend(cost);
            isCounter = false; attackSequence = "";
            EndAttackAirMotion();
            if (!rolling) GetComponent<CombatTargeting>()?.AlignImmediately();
            moveVersion++;
            active = move; comboIndex = index; isDodge = rolling; progress = 0;
            recallFollowUp = fromRecall;
            nextSlashRelease = 0;
            slashSettingsMove = move;
            swingSoundPlayed = false;
            lungeTarget = null; lungeDistance = 0;
            advanceAttack = !rolling && (!IsUnarmed || allowUnarmedAdvance || automaticCounter);
            holdsLightAirHeight = holdLightAirHeight && !move.slamToGround;
            if (move.slamToGround)
                GetComponent<ThirdPersonController>()?.BeginCombatSlam();
            else if (holdsLightAirHeight)
                GetComponent<ThirdPersonController>()?.HoldCombatAirHeight();
            else if (!rolling && move.aerialAttack && move.forwardDisplacement != null && move.forwardDisplacement.length > 0)
                GetComponent<ThirdPersonController>()?.SuspendCombatFall(move.airSuspension, null, Mathf.Max(.65f, move.airSuspension));
            if (!rolling && move.aerialAttack && move.groundImpactRadius > 0 && !move.slamToGround)
                GetComponent<ThirdPersonController>()?.EndCombatAirControl();
            if (advanceAttack) PrepareAttackLunge();
            IsBlocking = false; parryArmed = false; animationBridge.SetBlock(false);
            if (hitbox) hitbox.BeginSwing(gameObject, move);
            GetComponent<HandWeaponMount>()?.BeginAttack(move);
            GetComponent<HandWeaponMount>()?.SetAttackTrail(false);
            return true;
        }
        private void PrepareAttackLunge()
        {
            if (active && active.aerialAttack) return;
            if (active && (active.inPlace || active.forwardDisplacement != null && active.forwardDisplacement.length > 0)) return;
            var targeting = GetComponent<CombatTargeting>();
            var target = targeting ? targeting.Target : null;
            if (!target || !target.isActiveAndEnabled || target.IsDead) return;
            Vector3 offset = target.transform.position - transform.position;
            offset.y = 0;
            float gap = offset.magnitude - Mathf.Max(.1f, (CurrentStyle ? CurrentStyle.lungeReach : attackLungeReach));
            if (gap <= 0 || attackLungeDistance <= 0) return;
            lungeTarget = target;
            lungeDirection = offset.normalized;
            lungeDistance = Mathf.Min(gap, active == unarmedAdvancingHeavy ? 1.5f : attackLungeDistance);
        }
        private bool advanceAttack;
        internal bool AllowsAutomaticAirApproach => (!IsUnarmed || advanceAttack) &&
            (!active || !active.aerialAttack || (active.groundImpactRadius <= 0 &&
                (active.forwardDisplacement == null || active.forwardDisplacement.length == 0)));
        private void AdvanceAttackLunge(float previous)
        {
            if (!isCounter && active && active.forwardDisplacement != null && active.forwardDisplacement.length > 0)
            {
                float motionStep = active.forwardDisplacement.Evaluate(progress) - active.forwardDisplacement.Evaluate(previous);
                var motionMotor = GetComponent<CharacterController>();
                if (motionMotor && motionMotor.enabled) motionMotor.Move(transform.forward * (motionStep * animationBridge.animator.humanScale));
                return;
            }
            if (!lungeTarget || !lungeTarget.isActiveAndEnabled || lungeTarget.IsDead || lungeDistance <= 0) return;
            // Finish closing the gap by the start of the hit window; never teleport.
            float windup = Mathf.Max(.05f, active.hitStart);
            float currentApproach = Mathf.Clamp01(progress / windup);
            float previousApproach = Mathf.Clamp01(previous / windup);
            if (isCounter && !IsUnarmed)
            {
                currentApproach = Mathf.SmoothStep(0, 1, currentApproach);
                previousApproach = Mathf.SmoothStep(0, 1, previousApproach);
            }
            float step = lungeDistance * (currentApproach - previousApproach);
            Vector3 offset = lungeTarget.transform.position - transform.position;
            offset.y = 0;
            // Keep the original forward direction and stop short of a moving target.
            float gap = Mathf.Min(offset.magnitude, Vector3.Dot(offset, lungeDirection)) - (isCounter ? counterContactReach : Mathf.Max(.1f, (CurrentStyle ? CurrentStyle.lungeReach : attackLungeReach)));
            var motor = GetComponent<CharacterController>();
            if (step > 0 && gap > 0 && motor && motor.enabled)
                motor.Move(lungeDirection * Mathf.Min(step, gap));
        }
        public void SetBlockHeld(bool held, bool allowParry = true)
        {
            if (held && ArenaWarmup.Blocks(gameObject)) return;
            var recall = GetComponent<ParashuRecall>();
            if (held && recall && recall.IsAnimating) held = false;
            if (held && Props && (Props.Held || Props.IsThrowing)) held = false;
            if (held && Bow) Bow.Cancel();
            if (held && (IsUnarmed && (!CurrentStyle || string.IsNullOrEmpty(CurrentStyle.blockState)))) held = false;
            if (held == blockHeld) return;
            blockHeld = held;
            if (!held) { IsBlocking = pendingCounterTarget; parryArmed = false; }
            else if (CanAct()) { if (Bow) Bow.Cancel(); pendingCounterTarget = null; ClearMove(); EnterBlock(allowParry); }
            if (animationBridge) animationBridge.SetBlock(IsBlocking);
        }
        private void EnterBlock(bool allowParry)
        {
            IsBlocking = true; blockStarted = Time.time;
            parryArmed = allowParry && Time.time >= parryReadyAt;
            if (parryArmed) parryReadyAt = Time.time + parryCooldown;
        }
        private void Update() => astraCameraFraming?.Tick(transform, Time.unscaledDeltaTime);

        internal void RestoreAstraCamera() => astraCameraFraming?.Restore();

        private void LateUpdate()
        {
            if (Health.IsDead) return;
            if (narayanastra != null)
            {
                var cast = narayanastra;
                progress = cast.Progress;
                if (!cast.Tick() && narayanastra == cast) ClearMove();
                return;
            }
            if (IsParryCounterProtected && !pendingCounterTarget && !isCounter && Time.time >= counterReadyAt)
                EndParryProtection();
            if (guardBreakReaction && !IsGuardBroken)
            {
                guardBreakReaction = false;
                if (animationBridge) animationBridge.EndGuardBreak();
            }
            if (pushRemaining > 0)
            {
                float step = Mathf.Min(pushRemaining, pushSpeed * Time.deltaTime);
                pushRemaining -= step;
                var motor = GetComponent<CharacterController>();
                if (motor.enabled) motor.Move(pushDirection * step);
            }
            // Defer until the incoming attack has processed its Parried result and staggered.
            if (pendingCounterTarget)
            {
                if (Time.time < counterReadyAt || !animationBridge || !animationBridge.IsBlockPoseReady) return;
                var attacker = pendingCounterTarget; pendingCounterTarget = null;
                var targeting = GetComponent<CombatTargeting>();
                if (!IsBusy && attacker.isActiveAndEnabled && !attacker.IsDead && targeting && targeting.FocusTarget(attacker))
                {
                    var move = SelectCounter();
                    if (!move && CurrentLights != null && CurrentLights.Length > 0) move = CurrentLights[0];
                    if (!move && CurrentCombos != null)
                        foreach (var combo in CurrentCombos ?? System.Array.Empty<AttackCombo>())
                            if (combo != null && combo.sequence != null && combo.sequence.StartsWith("L", System.StringComparison.Ordinal) && combo.moves != null && combo.moves.Length > 0 && combo.moves[0])
                            { move = combo.moves[0]; break; }
                    if (StartMove(move, -1, false, automaticCounter: true))
                    {
                        isCounter = true;
                        if (!IsUnarmed) GetComponent<HandWeaponMount>()?.ShowCounterGlow();
                        // Close to the victim's capsule rather than the ordinary
                        // axe lunge distance; short ripostes otherwise stop too far away.
                        var victimMotor = attacker.GetComponent<CharacterController>();
                        var playerMotor = GetComponent<CharacterController>();
                        if (victimMotor && playerMotor)
                        {
                            counterContactReach = victimMotor.radius * Mathf.Max(Mathf.Abs(attacker.transform.lossyScale.x), Mathf.Abs(attacker.transform.lossyScale.z)) +
                                playerMotor.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z)) + .12f;
                            Vector3 delta = attacker.transform.position - transform.position; delta.y = 0;
                            lungeTarget = attacker; lungeDirection = delta.normalized;
                            lungeDistance = Mathf.Min(Mathf.Max(0, delta.magnitude - counterContactReach), attackLungeDistance);
                        }
                        var output = Camera.main;
                        if (output && output.TryGetComponent<CinemachineBrain>(out var brain) &&
                            brain.ActiveVirtualCamera is CinemachineVirtualCameraBase rig && rig &&
                            !rig.TryGetComponent<CounterCameraShift>(out _))
                            rig.gameObject.AddComponent<CounterCameraShift>();
                        onCounterStarted.Invoke(); return;
                    }
                }
                if (!blockHeld) { IsBlocking = false; if (animationBridge) animationBridge.SetBlock(false); }
                EndParryProtection();
            }
            if (!IsBusy)
            {
                if (!blockHeld && IsBlocking) { IsBlocking = false; if (animationBridge) animationBridge.SetBlock(false); }
                if (blockHeld && !IsBlocking && CanAct()) { EnterBlock(false); if (animationBridge) animationBridge.SetBlock(true); }
                return;
            }
            if (!animationBridge.TryReadProgress(out float next, out bool interrupted))
            {
                if (interrupted)
                {
                    string liveSequence = AttackSequence;
                    Interrupt();
                    attackSequence = liveSequence;
                }
                return;
            }
            AdvanceProgress(next);
            if (hitbox) hitbox.TrackPose();
        }
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!isActiveAndEnabled || !Health || Health.IsDead || !IsAirborne) return;
            var enemy = hit.collider.GetComponentInParent<EnemyAI>();
            if (enemy && enemy.isActiveAndEnabled)
                enemy.PushFromAirContact(transform.position);
        }

        private CombatMove SelectCounter()
        {
            var counter = CurrentStyle ? CurrentStyle.counter : IsUnarmed ? null : this.counter;
            var counterAlternative = CurrentStyle ? CurrentStyle.counterAlternative : IsUnarmed ? null : this.counterAlternative;
            if (counter && counterAlternative) return Random.value < .5f ? counter : counterAlternative;
            return counter ? counter : counterAlternative;
        }
        private void AdvanceProgress(float next)
        {
            float previous = progress; progress = Mathf.Max(progress, Mathf.Clamp01(next));
            if (changingWeapon)
            {
                if (!weaponHandedOff && progress >= .55f) { SetWeaponMode(pendingUnarmed); weaponHandedOff = true; }
                if (progress >= 1) ClearMove();
                return;
            }
            if (!isDodge && !swingSoundPlayed && active != basicSpell && active.useBodyHitbox && active.groundImpactRadius <= 0 && progress >= active.hitStart)
            {
                swingSoundPlayed = true;
                Tapasya.Audio.GameAudio.Play("UnarmedSwing", transform.position,
                    active.unblockable || active.damage >= 30 ? .55f : .38f);
            }
            GetComponent<HandWeaponMount>()?.SetAttackTrail(!isDodge && !active.useBodyHitbox && active.DamageActive(progress, .06f));
            if (advanceAttack) AdvanceAttackLunge(previous);
            if (IsUnarmed && !isDodge && hitbox && active.useBodyHitbox && active.damage > 0 &&
                previous < active.hitStart && progress >= active.hitStart)
            {
                bool stomp = active.groundImpactRadius > 0;
                SlashingWave.Spawn(gameObject, new SlashingWave.Settings
                {
                    travelSpeed = 11,
                    travelDistance = 2.8f,
                    damage = 6,
                    knockbackDistance = .65f,
                    spawnOffset = new Vector3(0, stomp ? .45f : 1f, .7f),
                    halfExtents = new Vector3(.55f, .4f, .25f),
                    collisionLayers = hitbox.damageLayers,
                    color = new Color(1, .04f, .08f, .95f)
                }, punchShockwave: true);
            }
            if (isDodge)
            {
                var motor = GetComponent<CharacterController>();
                LightThrowable.ShatterNear(motor);
                motor.Move(dodgeDirection * (active.dodgeDistance * (progress - previous)));
                LightThrowable.ShatterNear(motor);
            }
            else if (hitbox && UnarmedGroundLights && active == unarmedStyle.lightCombo[1])
            {
                if (previous < active.hitStart && progress >= active.hitStart)
                    OnGroundImpact();
            }
            else if (!IsRecallFollowUp && hitbox && active != basicSpell && active.groundImpactRadius <= 0)
            {
                float span = progress - previous;
                var sampledMove = active;
                SampleDamageWindow(sampledMove.hitStart, sampledMove.hitEnd, previous, span);
                foreach (var window in sampledMove.additionalDamageWindows ?? System.Array.Empty<CombatMove.DamageWindow>())
                {
                    if (active != sampledMove) break;
                    SampleDamageWindow(window.start, window.end, previous, span);
                }
            }
            if (pendingSlamImpact) TryFinishSlamImpact();
            if (!active) return; // Parry/hit callbacks can interrupt this action while sampling.
            if (IsUnarmed && IsAirborne) ClearUnarmedChainInput();
            if (bufferedUnarmedStrike && !isCounter && UnarmedGroundLights &&
                progress >= Mathf.Max(active.comboStart, active.LastDamageTime) && PlayBufferedUnarmedStrike()) return;
            if (unarmedPressPending && unarmedFinisherPress && DuringSecondJab) return;
            if (pendingGroundChainStrike)
            {
                // Complete damage sampling and let the outgoing pose follow through before blending.
                var style = CurrentStyle;
                float blendStart = style ? style.groundChainDoubleStrikeBlendStart : 0;
                if (progress < (animationBridge.IsPlayingSequence ? 1 : Mathf.Max(blendStart, Mathf.Max(active.comboStart, active.LastDamageTime)))) return;
                var followUpStrike = pendingGroundChainStrike;
                var followUpClip = pendingGroundChainClip;
                var sequenceOwner = active.groundFollowUp == followUpStrike ? slashSettingsMove : null;
                int slashIndex = nextSlashRelease;
                bool delayedOpener = delayedParashuOpener;
                pendingGroundChainStrike = null;
                pendingGroundChainClip = null;
                float playbackMultiplier = style ? style.groundChainDoubleStrikeSpeed : 1;
                float blendDuration = style ? style.groundChainDoubleStrikeBlendDuration : 0;
                if (CanAct() && StartMove(followUpStrike, -1, false, playbackMultiplier: playbackMultiplier, entryBlendOverride: blendDuration,
                    clipOverride: followUpClip))
                {
                    if (sequenceOwner)
                    {
                        slashSettingsMove = sequenceOwner;
                        nextSlashRelease = slashIndex;
                    }
                    attackSequence = "LL";
                    delayedParashuOpener = delayedOpener;
                    return;
                }
            }
            if (bufferedParashuStrike)
            {
                if (IsUnarmed || IsAirborne || !CanStartAttack(false))
                    bufferedParashuStrike = null;
                else
                {
                    if (progress < Mathf.Max(active.comboStart, active.LastDamageTime) ||
                        progress < 1 && (animationBridge.IsPlayingSequence ||
                            nextSlashRelease < (slashSettingsMove?.slashReleases?.Length ?? 0))) return;

                    var followUp = bufferedParashuStrike;
                    bool delayedOpener = attackSequence == "L" && delayedParashuOpener;
                    bool queueJab = bufferedParashuJab && weaponStyle && followUp == weaponStyle.recallFollowUp;
                    bufferedParashuStrike = null;
                    attackInputAt = Time.time;
                    if (StartChainStrike(followUp, attackSequence == "L" ? "LL" : "LLL", false))
                    {
                        bufferedParashuJab = queueJab;
                        delayedParashuOpener = delayedOpener;
                        return;
                    }
                }
            }
            if (bufferedParashuJab && attackSequence == "LLL" && CanStartAttack(false) &&
                progress >= Mathf.Max(active.comboStart, active.LastDamageTime))
            {
                bufferedParashuJab = false;
                if (StartChainStrike(parashuLungingJab, "LLLL", false)) return;
            }
            if (active == simpleLauncher)
            {
                if (progress >= 1) FinishRisingCleave();
                return;
            }
            bool armedAirLight = IsArmedAirLight;
            bool shortenedRecovery = !armedAirLight && !isDodge && !isCounter && active.recoveryEnd < 1 && !animationBridge.IsPlayingSequence;
            var movementInput = GetComponent<StarterAssetsInputs>();
            bool movementCancel = shortenedRecovery && progress >= Mathf.Max(active.RecoveryProgress, active.comboStart) &&
                movementInput && movementInput.move.sqrMagnitude > .16f;
            if (progress < (shortenedRecovery ? active.CompletionProgress : 1) && !movementCancel) return;
            float recoveryBlend = active.exitBlendDuration;
            string completedSequence = attackSequence;
            bool followWithAirLight = armedAirLight && pendingArmedAirLightFollowUp;
            bool followCounterWithStomp = isCounter && UnarmedGroundLights && bufferedUnarmedStrike;
            ClearMove();
            if (followCounterWithStomp && CanStartAttack(false) &&
                StartChainStrike(unarmedStyle.lightCombo[1], "LLL", false)) return;
            if (shortenedRecovery) animationBridge.FinishRecovery(recoveryBlend);
            attackSequence = completedSequence;
            if (armedAirLight && completedSequence == "L")
            {
                lastAttackInputAt = Time.time;
                if (followWithAirLight && IsAirborne) RequestLight();
            }
        }
        private bool PlayBufferedUnarmedStrike()
        {
            var followUp = bufferedUnarmedStrike;
            var target = bufferedKickTarget;
            bufferedUnarmedStrike = null;
            bufferedKickTarget = null;
            if (!CanStartAttack(false)) return false;
            if (followUp == unarmedStyle.heavy && target && target.isActiveAndEnabled &&
                !target.IsDead && target != jabTarget && (target.transform.position - transform.position).sqrMagnitude <= 9 &&
                TryGetComponent<CombatTargeting>(out var targeting) &&
                targeting.FindDirectionalTarget(transform.position + Vector3.up,
                    target.transform.position - transform.position, 3, out _, excluded: jabTarget) == target &&
                targeting.ActiveTarget != target) targeting.FocusTarget(target);
            attackInputAt = Time.time;
            return StartChainStrike(followUp, followUp == unarmedSecondJab
                ? "LL" : "LLL", false);
        }

        private void SampleDamageWindow(float start, float end, float previous, float span)
        {
            if (!active || !hitbox || previous > end || progress < start) return;
            hitbox.Sample(span > 0 ? Mathf.Clamp01((start - previous) / span) : 1,
                span > 0 ? Mathf.Clamp01((end - previous) / span) : 1);
            if (isCounter && active) hitbox.SampleCounterTarget(lungeTarget);
        }
        public DamageResult ReceiveDamage(DamageInfo info)
        {
            if (!enabled || Health.IsDead || info.amount <= 0 || float.IsNaN(info.amount) || float.IsInfinity(info.amount) || info.source == gameObject) return DamageResult.Ignored;
            if (isCounter || IsParryCounterProtected || IsAstraProtected) return DamageResult.Ignored;
            if (Time.time < damageProtectedUntil) return DamageResult.Ignored;
            if (isDodge && !changingWeapon && active && progress >= active.invulnerableStart && progress <= active.invulnerableEnd) return DamageResult.Ignored;
            Vector3 direction = info.origin - transform.position; direction.y = 0;
            if (IsBlocking && animationBridge && animationBridge.IsBlockPoseReady)
            {
                // Resolve defense against the incoming attacker, regardless of the current aim.
                var attacker = info.source ? info.source.GetComponentInParent<CombatHealth>() : null;
                var targeting = GetComponent<CombatTargeting>();
                if ((!targeting || !targeting.FocusTarget(attacker)) && direction.sqrMagnitude > .0001f)
                    transform.rotation = Quaternion.LookRotation(direction);
                if (!info.unblockable && parryArmed && Time.time - blockStarted <= parryWindow)
                {
                    parryArmed = false;
                    pendingCounterTarget = attacker;
                    counterReadyAt = Time.time + parryImpactHold;
                    BeginParryProtection();
                    if (blockEffects) blockEffects.Emit(info.origin, true);
                    onParry.Invoke(); return DamageResult.Parried;
                }
                if (blockEffects) blockEffects.Emit(info.origin, false);
                parryArmed = false;
                bool broken = info.unblockable || (info.IsHeavy && Random.value < info.guardBreakChance);
                impactUntil = Time.time + blockImpactDuration;
                pushDirection = -direction.normalized;
                pushRemaining = broken ? Mathf.Max(blockPushDistance * 2, info.HitPushDistance) : blockPushDistance;
                pushSpeed = pushRemaining / Mathf.Max(.01f, blockImpactDuration);
                if (broken)
                {
                    Interrupt();
                    guardBrokenUntil = Time.time + guardBreakDuration;
                    guardBreakReaction = true;
                    animationBridge.PlayGuardBreak();
                }
                else animationBridge.RecoilGuard(blockImpactDuration);
                if (broken) Health.ApplyDamage(info.amount * (info.unblockable ? 1 : blockedDamageFraction));
                onBlock.Invoke();
                if (broken) onHit.Invoke();
                return DamageResult.Blocked;
            }
            Interrupt(); damageProtectedUntil = Time.time + hitGracePeriod; Health.ApplyDamage(info.amount);
            if (Health.IsDead)
                GetComponent<DeathRagdoll>()?.ApplyKnockback(info.origin, info.HitPushDistance, info.knockbackDuration);
            else
            {
                if (info.launchSpeed > 0) GetComponent<ThirdPersonController>()?.BeginCombatRise(info.launchSpeed, null);
                pushDirection = direction.sqrMagnitude > .0001f ? -direction.normalized : -transform.forward;
                pushRemaining = Mathf.Max(pushRemaining, info.HitPushDistance);
                float duration = float.IsNaN(info.knockbackDuration) || float.IsInfinity(info.knockbackDuration) ? .2f : Mathf.Max(.01f, info.knockbackDuration);
                pushSpeed = pushRemaining / duration;
                impactUntil = Mathf.Max(impactUntil, Time.time + (info.IsHeavy ? guardBreakDuration : duration));
                if (info.IsHeavy && animationBridge)
                {
                    guardBrokenUntil = Mathf.Max(guardBrokenUntil, impactUntil);
                    guardBreakReaction = true;
                    animationBridge.PlayGuardBreak();
                }
                else if (animationBridge) animationBridge.PlayHitReaction();
            }
            onHit.Invoke(); return DamageResult.Hit;
        }
        private void EndAttackAirMotion()
        {
            pendingSlamImpact = false;
            if (!active || !TryGetComponent<ThirdPersonController>(out var movement)) return;
            if (active == simpleLauncher || active.aerialAttack && active.groundImpactRadius > 0)
                movement.EndAnimatedCombatLift();
            if (holdsLightAirHeight) movement.ReleaseCombatAirHeight();
            holdsLightAirHeight = false;
            if (IsArmedAirLight || HasExtendedAirTravel)
                movement.EndCombatAirControl();
        }
        private void ClearMove()
        {
            if (reservedAstra) ArenaWarmup.Release(TakeReservedAstra());
            EndAttackAirMotion();
            risingCleaveTarget = null;
            astraCameraFraming?.End();
            if (narayanastra != null && Health && !Health.IsDead && isActiveAndEnabled && animationBridge)
                animationBridge.FinishRecovery(.25f);
            narayanastra?.Dispose();
            narayanastra = null;
            pendingArmedAirLightFollowUp = false;
            pendingGroundChainStrike = null;
            pendingGroundChainClip = null;
            bufferedParashuStrike = null;
            bufferedParashuJab = false;
            delayedParashuOpener = false;
            ClearUnarmedChainInput();
            slashSettingsMove = null;
            astraMoveVersion = -1;
            moveVersion++;
            changingWeapon = false; GetComponent<HandWeaponMount>()?.EndAttack(); active = null; lungeTarget = null; lungeDistance = 0; isCounter = false; EndParryProtection(); attackSequence = ""; comboIndex = -1; isDodge = false; if (hitbox) hitbox.EndSwing(); if (animationBridge) animationBridge.Cancel(); }
        private void BeginParryProtection()
        {
            if (IsParryCounterProtected) return;
            IsParryCounterProtected = true;
            protectedMotor = GetComponent<CharacterController>();
            motorCollisionState = protectedMotor.detectCollisions;
            // Keep Move/gravity and floor collision working; suppress incoming body collisions.
            protectedMotor.detectCollisions = false;
            protectedColliders = GetComponentsInChildren<Collider>(true);
            colliderStates = new bool[protectedColliders.Length];
            for (int i = 0; i < protectedColliders.Length; i++)
            {
                var c = protectedColliders[i]; colliderStates[i] = c.enabled;
                if (c != protectedMotor) c.enabled = false;
            }
            foreach (var enemy in EnemyAI.ActiveEnemies)
                if (enemy && enemy.target == this) enemy.SuspendAttackForParry();
        }
        private void EndParryProtection()
        {
            if (!IsParryCounterProtected) return;
            IsParryCounterProtected = false;
            // Start the breathing room after the entire counter, not at the initial parry.
            nextEnemyAttackAt = Mathf.Max(nextEnemyAttackAt, Time.time + postCounterRecovery);
            if (protectedMotor) protectedMotor.detectCollisions = motorCollisionState;
            for (int i = 0; i < protectedColliders.Length; i++)
                if (protectedColliders[i] && protectedColliders[i] != protectedMotor)
                    protectedColliders[i].enabled = colliderStates[i];
            protectedColliders = null; colliderStates = null;
        }
        public void Interrupt()
        { GetComponent<ThirdPersonController>()?.EndCombatAirControl(); if (ActiveTapasya) ActiveTapasya.Cancel(); launchedTarget = null; followLaunchUntil = 0; if (Bow) Bow.Cancel(); if (Props) Props.Cancel(); pendingCounterTarget = null; ClearMove(); IsBlocking = false; parryArmed = false; if (animationBridge) animationBridge.SetBlock(false); if (Health && Health.IsDead) pushRemaining = 0; }
        private void OnDisable()
        {
            Interrupt();
            RestoreAstraCamera();
            blockHeld = false;
        }
        private void OnDestroy() { if (simpleLauncher) Destroy(simpleLauncher); if (basicSpell) Destroy(basicSpell); foreach (var move in airAstras) if (move) Destroy(move); if (Health) Health.Died -= Interrupt; }
    }
}
