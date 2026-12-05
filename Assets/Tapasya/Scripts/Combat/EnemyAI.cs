using UnityEngine;

namespace Tapasya.Combat
{
    [RequireComponent(typeof(CharacterController), typeof(CombatHealth), typeof(EnemyDamageReceiver))]
    public sealed class EnemyAI : MonoBehaviour
    {
        public enum State { Idle, Chase, Attack, Hit, Recover, Dead, KnockedDown, GettingUp, Airborne, Terrified }
        public bool IsAirborne => CurrentState == State.Airborne;
        public bool IsFrozen => frozenUntil > Time.time || stoneStopUntil > Time.unscaledTime;
        public bool IsNagapashaBound => nagapashaUntil > Time.timeAsDouble;
        internal bool IsTerrified => CurrentState == State.Terrified;
        internal uint SpawnVersion { get; private set; }
        private const float NagapashaDuration = 10;
        private const float NagapashaPoisonDamage = 3f;
        private double nagapashaUntil, nextNagapashaPoisonAt;
        private NagapashaCoils nagapashaCoils;
        private static readonly int TerrifiedHash = Animator.StringToHash("Base Layer.Combat.Terrified");
        private static readonly int LocomotionHash = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
        private Transform fearSource;
        private Vector3 fearOrigin;
        private float fearUntil, fearRunAt, fearHideAt;
        private bool fleeing, hiding;

        internal void BeginNarayanastraFear(Transform source, float until)
        {
            fearSource = source;
            fearUntil = until;
        }

        internal void EndNarayanastraFear(Transform source)
        {
            if (fearSource != source) return;
            ClearFear();
        }

        private void ClearFear()
        {
            fearSource = null;
            fearUntil = 0;
            if (!IsTerrified) return;
            CurrentState = State.Idle;
            nextThink = LocalTime + .2f;
            if (animator && animator.isActiveAndEnabled && animator.HasState(0, LocomotionHash))
                animator.CrossFadeInFixedTime(LocomotionHash, .12f, 0);
        }

        private void PlayTerrified(float offset)
        {
            if (animator && animator.isHuman && animator.HasState(0, TerrifiedHash))
                animator.CrossFadeInFixedTime(TerrifiedHash, .1f, 0, offset);
        }

        private Vector3 PanicVelocity()
        {
            if (Time.time < fearRunAt || hiding || !motor.enabled) return Vector3.zero;
            Vector3 away = Vector3.ProjectOnPlane(transform.position - fearSource.position, Vector3.up).normalized;
            if (away == Vector3.zero) away = -fearSource.forward;
            Vector3 retreat = obstacleSteering.GetDirection(motor, fearSource, away, .9f, obstacleLayers);
            if (cliffside) retreat = cliffside.KeepWalkingOnLedge(retreat);
            Vector3 ahead = transform.position + retreat * .75f;
            Vector3 groundProbe = motor.bounds.center + retreat * .75f;
            groundProbe.y = motor.bounds.min.y + .4f;
            bool sheltered = Physics.Linecast(fearSource.position + Vector3.up * 1.4f,
                transform.position + Vector3.up * .9f, obstacleLayers & ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
            if (Time.time >= fearHideAt || (ahead - fearOrigin).sqrMagnitude > 9f || retreat == Vector3.zero ||
                (fleeing && sheltered) || !Physics.Raycast(groundProbe, Vector3.down, out var floor, 1f, obstacleLayers,
                    QueryTriggerInteraction.Ignore) || floor.normal.y < .65f)
            {
                hiding = true;
                fleeing = false;
                PlayTerrified(.65f);
                return Vector3.zero;
            }
            if (!fleeing)
            {
                fleeing = true;
                if (animator && animator.HasState(0, LocomotionHash))
                    animator.CrossFadeInFixedTime(LocomotionHash, .1f, 0);
            }
            Face(retreat);
            return retreat * Mathf.Clamp(moveSpeed * 1.65f, 2.5f, 5f);
        }

        public bool BindNagapasha()
        {
            if (!isActiveAndEnabled || !health || health.IsDead || !motor.enabled) return false;
            double now = Time.timeAsDouble;
            if (!IsNagapashaBound) nextNagapashaPoisonAt = now + 1;
            nagapashaUntil = now + NagapashaDuration;
            if (!nagapashaCoils)
                nagapashaCoils = NagapashaCoils.Create(motor);
            CancelAttack();
            if (!(IsAirborne || CurrentState == State.KnockedDown || CurrentState == State.GettingUp))
            {
                CurrentState = State.Idle;
                if (animator)
                {
                    animator.SetFloat(Speed, 0);
                    animator.CrossFadeInFixedTime("Base Layer.Idle Walk Run Blend", .08f, 0);
                }
            }
            direction = Vector3.zero;
            knockbackRemaining = 0;
            if (IsAirborne) { airHoldUntil = 0; verticalSpeed = Mathf.Min(0, verticalSpeed); }
            return true;
        }

        private void ClearNagapasha(bool dissolve = false)
        {
            nagapashaUntil = 0;
            nextNagapashaPoisonAt = 0;
            if (!nagapashaCoils) return;
            if (dissolve) nagapashaCoils.Dissolve();
            else
            {
                nagapashaCoils.gameObject.SetActive(false);
                ArenaWarmup.ReleaseAfterDisable(nagapashaCoils.gameObject);
            }
            nagapashaCoils = null;
        }

        private const float SlowedRate = 1f / 3f;
        private const float FrostSlowedRate = .55f;
        private const float TimeStopSeconds = 10f;
        private float stoneStopUntil;
        private float slowdownUntil, frostSlowUntil, elapsedSlowdown, localRate = 1;
        private float LocalTime => Time.time - elapsedSlowdown;
        private float LocalDelta => Time.deltaTime * localRate;
        internal bool IsFrostSlowed => frostSlowUntil > Time.time;

        internal void ApplyKalastambhana(bool directHit)
        {
            if (!isActiveAndEnabled || !Health || Health.IsDead) return;
            float expires = Time.unscaledTime + TimeStopSeconds;
            if (directHit)
            {
                stoneStopUntil = expires;
                PauseForFreeze();
            }
            else
            {
                slowdownUntil = expires;
                UpdateLocalRate();
            }
            UpdateStoneAppearance();
        }

        static Material stoneMaterial;
        bool showingStone;
        readonly System.Collections.Generic.Dictionary<Renderer, Material[]> beforeStone = new();

        void UpdateStoneAppearance()
        {
            float now = Time.unscaledTime;
            bool solid = stoneStopUntil > now;
            bool pulse = frozenUntil <= Time.time && slowdownUntil > now &&
                Mathf.Repeat(now - (slowdownUntil - TimeStopSeconds), 1.2f) < .6f;
            if ((solid || pulse) == showingStone) return;
            if (!solid && !pulse)
            {
                RestoreStoneAppearance();
                return;
            }

            if (!stoneMaterial) stoneMaterial = Resources.Load<Material>("Archery/Time Stop Stone");
            if (!stoneMaterial) return;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is SkinnedMeshRenderer || renderer is MeshRenderer)) continue;
                var original = renderer.sharedMaterials;
                if (original.Length == 0) continue;
                beforeStone.Add(renderer, (Material[])original.Clone());
                for (int i = 0; i < original.Length; i++)
                    if (original[i]) original[i] = stoneMaterial;
                renderer.sharedMaterials = original;
            }
            showingStone = true;
        }

        void RestoreStoneAppearance()
        {
            foreach (var entry in beforeStone)
                if (entry.Key) entry.Key.sharedMaterials = entry.Value;
            beforeStone.Clear();
            showingStone = false;
        }

        internal void ApplyHimaFrost(float seconds)
        {
            if (!isActiveAndEnabled || !Health || Health.IsDead) return;
            frostSlowUntil = Mathf.Max(frostSlowUntil, Time.time + seconds);
            UpdateLocalRate();
        }

        private void UpdateLocalRate() =>
            SetLocalRate(slowdownUntil > Time.unscaledTime ? SlowedRate : IsFrostSlowed ? FrostSlowedRate : 1);

        private void SetLocalRate(float rate)
        {
            if (rate == localRate) return;
            if (animationBridge) animationBridge.SetPlaybackTimeScale(rate);
            else if (animator) animator.speed *= rate / localRate;
            localRate = rate;
        }

        private void ClearSlowdown()
        {
            RestoreStoneAppearance();
            slowdownUntil = frostSlowUntil = 0;
            SetLocalRate(1);
        }

        float frozenUntil, animationSpeedBeforeFreeze = 1;
        bool freezeActive;
        GameObject frozenMist;
        RealSpellsDemo.SpellPlayer frozenSpell;
        readonly System.Collections.Generic.Dictionary<Renderer, Material[]> unfrozenMaterials = new();
        public void Freeze(float seconds)
        {
            if (!isActiveAndEnabled || !Health || Health.IsDead || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            if (frozenUntil <= 0)
            {
                RestoreStoneAppearance();
                var visuals = HimaSnowBurst.Visuals;
                if (visuals && visuals.himaFrozenMaterial)
                {
                    foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                    {
                        if (!(renderer is SkinnedMeshRenderer || renderer is MeshRenderer)) continue;
                        var original = renderer.sharedMaterials;
                        if (original.Length == 0) continue;
                        var frozen = new Material[original.Length];
                        for (int i = 0; i < frozen.Length; i++)
                            if (original[i]) frozen[i] = visuals.himaFrozenMaterial;
                        unfrozenMaterials.Add(renderer, original);
                        renderer.sharedMaterials = frozen;
                    }
                }
            }
            frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);
            PauseForFreeze();
            UpdateStoneAppearance();
            if (!frozenSpell)
            {
                var visuals = HimaSnowBurst.Visuals;
                if (visuals) frozenSpell = AstraSpellVfx.FollowStatus(visuals.himaFrozenSpell, transform);
                if (frozenMist) Destroy(frozenMist);
                frozenMist = frozenSpell || ArenaWarmup.Current ? null : HimaSnowBurst.FrozenMist(transform, frozenUntil - Time.time);
            }
        }
        void PauseForFreeze()
        {
            if (!freezeActive && animator) animationSpeedBeforeFreeze = animator.speed / localRate;
            freezeActive = true;
            CancelAttack(); CurrentState = State.Recover; direction = Vector3.zero;
            knockbackRemaining = verticalSpeed = 0; recoverUntil = LocalTime + .2f;
            if (animator) animator.speed = 0;
        }

        void ClearIce()
        {
            RestoreStoneAppearance();
            frozenUntil = 0;
            if (frozenMist) Destroy(frozenMist);
            frozenMist = null;
            if (frozenSpell) RealSpellsDemo.SpellPool.Release(frozenSpell);
            frozenSpell = null;
            foreach (var entry in unfrozenMaterials)
                if (entry.Key) entry.Key.sharedMaterials = entry.Value;
            unfrozenMaterials.Clear();
        }

        void ClearFreeze()
        {
            ClearIce();
            if (freezeActive && animator) animator.speed = animationSpeedBeforeFreeze * localRate;
            freezeActive = false;
            stoneStopUntil = 0;
        }

        internal bool TryShatterIce()
        {
            if (frozenUntil <= Time.time) return false;
            if (stoneStopUntil > Time.unscaledTime) ClearIce();
            else ClearFreeze();
            return true;
        }

        private float blindUntil, blindTurnAt, blindSwingAt, blindRecoilUntil;
        private Vector3 blindDirection;
        private GameObject blindGlow;
        internal bool IsBlinded => Time.time < blindUntil;

        internal void Blind()
        {
            if (!isActiveAndEnabled || health.IsDead) return;
            bool alreadyBlinded = IsBlinded;
            blindUntil = Time.time + 3f;
            if (alreadyBlinded) return;
            if (blindGlow) Destroy(blindGlow);
            float eyeHeight = motor.center.y + motor.height * .4f;
            blindGlow = ArrowElementImpact.StatusGlow(transform,
                new Vector3(0, eyeHeight, motor.radius * .55f), ArrowElementImpact.Radiant, .18f);
            EndGuard();
            if (CurrentState == State.Attack)
            {
                CancelAttack();
                CurrentState = State.Recover;
                recoverUntil = LocalTime + .15f;
                if (animator) animator.CrossFadeInFixedTime("Base Layer.Idle Walk Run Blend", .08f, 0);
            }
            blindTurnAt = blindRecoilUntil = 0;
            blindSwingAt = !rangedAttack && Random.value < .25f ? Time.time + Random.Range(.5f, 1.3f) : 0;
        }

        private void ClearBlind()
        {
            bool swinging = blindUntil > 0 && CurrentState == State.Attack;
            blindUntil = blindSwingAt = 0;
            if (blindGlow) { blindGlow.SetActive(false); Destroy(blindGlow); }
            blindGlow = null;
            if (swinging)
            {
                CancelAttack();
                CurrentState = State.Recover;
                recoverUntil = LocalTime + .15f;
                if (animator) animator.CrossFadeInFixedTime("Base Layer.Idle Walk Run Blend", .08f, 0);
            }
            nextThink = 0;
        }

        private Vector3 BlindedVelocity()
        {
            if (Time.time < blindRecoilUntil) return Vector3.zero;
            if (Time.time >= blindTurnAt)
            {
                blindDirection = Quaternion.Euler(0, Random.Range(65f, 295f), 0) * transform.forward;
                blindTurnAt = Time.time + Random.Range(.7f, 1.2f);
            }
            Face(blindDirection);
            if (blindSwingAt > 0 && Time.time >= blindSwingAt)
            {
                blindSwingAt = 0;
                BeginAttack(false, .45f);
                return Vector3.zero;
            }
            Vector3 heading = cliffside ? cliffside.KeepWalkingOnLedge(blindDirection) : blindDirection;
            return heading * moveSpeed * .55f;
        }
        private float airStartedAt, airHoldUntil, airReactionUntil, launchFloor;
        private bool leftLaunchGround, airApexHeld;
        private static readonly int AirPoseHash = Animator.StringToHash("Base Layer.InAir");
        private static readonly int JugglePoseHash = Animator.StringToHash("Base Layer.EnemyJuggle");
        private int airbornePose;
        public bool Launch(float speed)
        {
            if (IsNagapashaBound || health.IsDead || !motor.enabled || float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0) return false;
            if (stoneStopUntil > Time.unscaledTime) return false;
            if (freezeActive) ClearFreeze();
            if (!IsAirborne) { airStartedAt = LocalTime; launchFloor = transform.position.y; }
            CancelAttack(); CurrentState = State.Airborne;
            verticalSpeed = Mathf.Clamp(speed, 1, 12); airHoldUntil = 0;
            knockbackRemaining = 0; leftLaunchGround = airApexHeld = false; airReactionUntil = 0;
            airbornePose = animator && animator.isHuman && animator.HasState(0, JugglePoseHash)
                ? JugglePoseHash : AirPoseHash;
            PlayAirPose();
            return true;
        }
        public void SustainAir(float duration, bool playHitReaction = false)
        {
            if (IsNagapashaBound || !IsAirborne || health.IsDead || LocalTime - airStartedAt >= 6) return;
            verticalSpeed = 0;
            airHoldUntil = LocalTime + Mathf.Clamp(duration, 0, .65f);
            if (!playHitReaction || !animator || !animator.HasState(0, StaggerHash)) return;
            airReactionUntil = LocalTime + .12f;
            animator.CrossFadeInFixedTime(StaggerHash, .03f, 0, 0);
        }
        private void PlayAirPose()
        {
            if (animator && animator.HasState(0, airbornePose)) animator.CrossFadeInFixedTime(airbornePose, .05f, 0, 0);
        }
        private void TickAir()
        {
            float dt = LocalDelta;
            bool expired = LocalTime - airStartedAt >= 6;
            float previousSpeed = verticalSpeed;
            if (LocalTime >= airHoldUntil || expired) verticalSpeed = Mathf.Max(-25, verticalSpeed - 20 * dt);
            if (!airApexHeld && previousSpeed > 0 && verticalSpeed <= 0 && !expired)
            { airApexHeld = true; verticalSpeed = 0; airHoldUntil = LocalTime + .65f; }
            if (transform.position.y > launchFloor + 5) verticalSpeed = Mathf.Min(0, verticalSpeed);
            var flags = motor.Move(Vector3.up * (verticalSpeed * dt) + TakeKnockbackStep(dt));
            if ((flags & CollisionFlags.Above) != 0) verticalSpeed = Mathf.Min(0, verticalSpeed);
            if (!motor.isGrounded) leftLaunchGround = true;
            if (airReactionUntil > 0 && LocalTime >= airReactionUntil) { airReactionUntil = 0; PlayAirPose(); }
            if (animator) { animator.SetBool(Grounded, motor.isGrounded); animator.SetFloat(Speed, 0); }
            if (verticalSpeed <= 0 && motor.isGrounded && (leftLaunchGround || LocalTime - airStartedAt > .25f))
            {
                CurrentState = State.Recover; verticalSpeed = -2;
                if (IsNagapashaBound)
                {
                    LightThrowable.ShatterNear(motor);
                    recoverUntil = LocalTime;
                    if (animator) animator.CrossFadeInFixedTime("Base Layer.Idle Walk Run Blend", .08f, 0);
                }
                else KnockDown(transform.position + transform.forward, 0, .2f, 1.5f);
            }
        }
        public ShastraCombatController target;
        public CombatMove attack;
        [Tooltip("Ranged enemies release a pooled arrow at the attack contact frame.")]
        public bool rangedAttack;
        public ArrowPool arrowPoolPrefab;
        private ArrowPool arrowPool;
        public CombatMove heavyAttack;
        [Range(0, 1)] public float heavyAttackProbability = .2f;
        [Range(0, 1)] public float heavyGuardBreakChance = .5f;
        [SerializeField] private bool guardsAfterAttacking;
        private float guardUntil, nextGuardAt;
        private int guardPoints;
        internal bool IsGuarding => guardsAfterAttacking && guardPoints > 0 && LocalTime < guardUntil &&
            CurrentState == State.Recover && !IsFrozen && !IsNagapashaBound && !health.IsDead;
        [Min(1)] public float heavyDamageMultiplier = 1.75f;
        public bool CommittedHeavy { get; private set; }
        CombatMove committedMove;
        public CombatAnimatorBridge animationBridge;
        [Min(0)] public float detectionRange = 14, loseRange = 20, attackRange = 1.7f;
        [Min(0)] public float moveSpeed = 2.4f, turnSpeed = 360, damage = 12, cooldown = 1.4f;
        [Range(0, 1)] public float hitTiming = .35f;
        [Range(0, 180)] public float attackHalfAngle = 65;
        [Min(.01f)] public float nearUpdate = .1f, farUpdate = .5f;
        [Min(0)] public float hitRecovery = .45f, parryRecovery = 1.2f;
        [Min(.1f)] public float getUpDuration = 1.1f;
        [Min(0)] public float getUpRecovery = 1;
        [Min(.1f)] public float minimumAttackWindup = .85f;
        public bool avoidObstacles = true;
        [System.NonSerialized] public CliffsideCombatant cliffside;
        [Min(.2f)] public float obstacleLookAhead = 1.5f;
        public LayerMask obstacleLayers = Physics.DefaultRaycastLayers;
        private readonly EnemyObstacleSteering obstacleSteering = new EnemyObstacleSteering();
        public State CurrentState { get; private set; }
        public CombatHealth Health => health ? health : GetComponent<CombatHealth>();
        internal float DiedAt { get; private set; }
        internal bool ManagedByWave { get; set; }
        private float bossEntranceUntil;
        private float committedHitTiming;
        public void HoldBossEntranceUntil(float time) => bossEntranceUntil = time;
        public static readonly System.Collections.Generic.List<EnemyAI> ActiveEnemies = new System.Collections.Generic.List<EnemyAI>();
        private void OnEnable() { if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this); }
        public void ResetForSpawn()
        {
            SpawnVersion++;
            bossEntranceUntil = 0;
            ClearFreeze();
            ClearSlowdown();
            ClearNagapasha();
            ClearFear();
            ClearBlind();
            receiver.ClearBurn();
            var ragdoll = GetComponent<DeathRagdoll>();
            if (ragdoll) ragdoll.ResetPose();
            health.RestoreFullHealth(); receiver.enabled = true;
            motor.enabled = true; enabled = true;
            CurrentState = State.Idle; direction = Vector3.zero;
            airStartedAt = airHoldUntil = airReactionUntil = 0; leftLaunchGround = false;
            obstacleSteering.Reset();
            recoverUntil = verticalSpeed = progress = knockbackRemaining = getUpProgress = 0; delivered = engaged = false;
            guardPoints = 0;
            guardUntil = nextGuardAt = 0;
            nextThink = LocalTime + (GetInstanceID() & 15) * .013f;
            if (animator) { animator.enabled = true; animator.Rebind(); if (gameObject.activeInHierarchy) animator.Update(0); animator.SetFloat(MotionSpeed, 1); }
        }
        private Tapasya.NPC.ChapterOneGuardian chapterGuardian;
        public void SetChapterGuardian(Tapasya.NPC.ChapterOneGuardian guardian) => chapterGuardian = guardian;
        private CharacterController motor;
        private CombatHealth health;
        private EnemyDamageReceiver receiver;
        private Animator animator;
        private TigerEnemyVisuals animalVisuals;
        private bool hasAnimatedAnimalRecovery;
        private float knockdownStartedAt;
        private static readonly int RecoveryTime = Animator.StringToHash("EnemyRecoveryTime");
        private Vector3 direction;
        private Vector3 knockbackDirection;
        private float knockbackRemaining, knockbackSpeed;
        private float getUpProgress;
        private float nextThink, recoverUntil, verticalSpeed, progress;
        private bool delivered, engaged;
        private static readonly int KnockdownHash = Animator.StringToHash("Base Layer.Combat.Knockdown"), GetUpHash = Animator.StringToHash("Base Layer.Combat.GetUp"), StaggerHash = Animator.StringToHash("Base Layer.Combat.Stagger");
        private static readonly int Speed = Animator.StringToHash("Speed"), MotionSpeed = Animator.StringToHash("MotionSpeed"), Grounded = Animator.StringToHash("Grounded");

        private void Awake()
        {
            motor = GetComponent<CharacterController>(); health = GetComponent<CombatHealth>();
            if (!GetComponent<DeathRagdoll>()) gameObject.AddComponent<DeathRagdoll>();
            receiver = GetComponent<EnemyDamageReceiver>(); animator = GetComponent<Animator>();
            animalVisuals = GetComponent<TigerEnemyVisuals>();
            hasAnimatedAnimalRecovery = animalVisuals && animator && animator.HasState(0, KnockdownHash) && animator.HasState(0, GetUpHash);
            if (rangedAttack && arrowPoolPrefab) arrowPool = Instantiate(arrowPoolPrefab, transform);
            if (animator && !GetComponent<EnemyAttackContact>()) gameObject.AddComponent<EnemyAttackContact>();
            if (!animationBridge) animationBridge = GetComponent<CombatAnimatorBridge>();
            // One lookup at spawn only; arena assigns an explicit reference.
            if (!target) target = FindFirstObjectByType<ShastraCombatController>();
            health.Died += Die; receiver.onHit.AddListener(OnHit);
            if (!GetComponent<Tapasya.Audio.CombatAudio>()) gameObject.AddComponent<Tapasya.Audio.CombatAudio>();
            nextThink = LocalTime + (GetInstanceID() & 15) * .013f;
            if (animator) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.SetFloat(MotionSpeed, 1); }
        }
        private void Update()
        {
            if (CurrentState == State.Dead) return;
            if (health.IsDead) { Die(); return; }
            if (blindUntil > 0 && !IsBlinded) ClearBlind();
            if (guardPoints > 0 && !IsGuarding) EndGuard();
            if (slowdownUntil > 0 && Time.unscaledTime >= slowdownUntil)
            {
                slowdownUntil = 0;
                UpdateLocalRate();
            }
            if (frostSlowUntil > 0 && Time.time >= frostSlowUntil)
            {
                frostSlowUntil = 0;
                UpdateLocalRate();
            }
            if (frozenUntil > 0 && Time.time >= frozenUntil) ClearIce();
            if (showingStone || slowdownUntil > 0 || stoneStopUntil > 0) UpdateStoneAppearance();
            elapsedSlowdown += Time.deltaTime - LocalDelta;
            if (IsFrozen) recoverUntil = LocalTime + .2f;
            if (nagapashaUntil > 0)
            {
                double poisonThrough = System.Math.Min(Time.timeAsDouble, nagapashaUntil);
                if (nextNagapashaPoisonAt <= poisonThrough)
                {
                    double ticks = System.Math.Floor(poisonThrough - nextNagapashaPoisonAt) + 1;
                    nextNagapashaPoisonAt += ticks;
                    float multiplier = chapterGuardian ? chapterGuardian.DamageMultiplier : 1f;
                    health.ApplyDamage((float)ticks * NagapashaPoisonDamage * multiplier);
                    if (health.IsDead || !isActiveAndEnabled) return;
                }
                if (!IsNagapashaBound) ClearNagapasha(dissolve: true);
            }
            if (IsFrozen) return;
            if (freezeActive) ClearFreeze();
            if (chapterGuardian && chapterGuardian.Tick(LocalDelta)) return;
            if (IsNagapashaBound)
            {
                if (IsAirborne) TickAir();
                else if (motor.enabled && !motor.isGrounded)
                {
                    verticalSpeed = Mathf.Max(-30, verticalSpeed - 20 * LocalDelta);
                    MoveWithLanding(Vector3.zero);
                }
                return;
            }
            if (IsAirborne) { TickAir(); return; }
            if (fearUntil > 0 && (!fearSource || Time.time >= fearUntil)) ClearFear();
            if (fearSource && CurrentState != State.KnockedDown && CurrentState != State.GettingUp)
            {
                if (!IsTerrified)
                {
                    CancelAttack();
                    CurrentState = State.Terrified;
                    knockbackRemaining = 0;
                    fearOrigin = transform.position;
                    fearRunAt = Time.time + .55f;
                    fearHideAt = fearRunAt + 1.1f;
                    fleeing = hiding = false;
                    obstacleSteering.Reset();
                    PlayTerrified(0);
                }
            }
            else if (!IsBlinded && (!target || !target.isActiveAndEnabled || !target.Health || target.Health.IsDead))
            { CancelAttack(); CurrentState = State.Idle; direction = Vector3.zero; engaged = false; }
            else if (CurrentState == State.KnockedDown)
            {
                if (hasAnimatedAnimalRecovery)
                    animator.SetFloat(RecoveryTime, Mathf.Clamp01((LocalTime - knockdownStartedAt) / .45f));
                if (LocalTime >= recoverUntil)
                {
                    CurrentState = State.GettingUp;
                    getUpProgress = 0;
                    if (animator && animator.HasState(0, GetUpHash))
                    { animator.SetFloat(RecoveryTime, 1); animator.Play(GetUpHash, 0, 0); }
                    else { CurrentState = State.Recover; recoverUntil = LocalTime + getUpRecovery; nextThink = 0; }
                }
            }
            else if (CurrentState == State.GettingUp)
            {
                getUpProgress = Mathf.Min(1, getUpProgress + LocalDelta / Mathf.Max(.1f, getUpDuration));
                if (animator) animator.SetFloat(RecoveryTime, 1 - getUpProgress);
                if (getUpProgress >= 1)
                {
                    CurrentState = State.Recover; recoverUntil = Mathf.Max(recoverUntil, LocalTime + getUpRecovery); nextThink = 0;
                    animator.Play("Base Layer.Idle Walk Run Blend", 0, 0);
                }
            }
            else if (CurrentState == State.Hit || CurrentState == State.Recover)
            {
                if (LocalTime >= recoverUntil)
                {
                    if (animator && (hasAnimatedAnimalRecovery || CurrentState == State.Hit))
                        animator.CrossFadeInFixedTime("Base Layer.Idle Walk Run Blend", .08f, 0);
                    CurrentState = State.Idle; nextThink = 0;
                }
            }
            else if (!IsBlinded && CurrentState != State.Attack && LocalTime >= nextThink) Think();

            Vector3 velocity = Vector3.zero;
            if (IsTerrified)
                velocity = PanicVelocity();
            else if (knockbackRemaining > 0)
            {
                velocity = TakeKnockbackStep(LocalDelta) / Mathf.Max(LocalDelta, .0001f);
            }
            else if (IsBlinded && motor.enabled && motor.isGrounded &&
                     (CurrentState == State.Idle || CurrentState == State.Chase))
                velocity = BlindedVelocity();
            else if (!IsBlinded && CurrentState == State.Chase && target && (!hasAnimatedAnimalRecovery || motor.isGrounded))
            {
                direction = target.transform.position - transform.position; direction.y = 0;
                float distance = direction.magnitude;
                if (distance > .001f) direction /= distance;
                if (cliffside) direction = cliffside.ChaseDirection(target.transform.position);
                if (avoidObstacles)
                    direction = obstacleSteering.GetDirection(motor, target.transform, direction,
                        Mathf.Min(distance, Mathf.Max(obstacleLookAhead, moveSpeed * LocalDelta + .2f)), obstacleLayers);
                if (cliffside) direction = cliffside.KeepWalkingOnLedge(direction);
                velocity = direction * Mathf.Min(moveSpeed, Mathf.Max(0, distance - attackRange * .9f) / Mathf.Max(LocalDelta, .001f));
                Face(direction);
            }
            verticalSpeed = motor.isGrounded && verticalSpeed < 0 ? -2 : Mathf.Max(-30, verticalSpeed - 20 * LocalDelta);
            if (motor.enabled)
            {
                if (CurrentState == State.KnockedDown && velocity.sqrMagnitude > 0) LightThrowable.ShatterNear(motor);
                var flags = MoveWithLanding(velocity);
                if (IsBlinded && (flags & CollisionFlags.Sides) != 0 && velocity.sqrMagnitude > 0 &&
                    (CurrentState == State.Idle || CurrentState == State.Chase))
                {
                    blindRecoilUntil = Time.time + .16f;
                    blindTurnAt = 0;
                }
            }
            if (animator)
            {
                Vector3 actual = motor.enabled ? motor.velocity : Vector3.zero; actual.y = 0;
                float walkingSpeed = CurrentState == State.Chase || IsTerrified && fleeing ||
                    IsBlinded && CurrentState == State.Idle ? actual.magnitude : 0;
                // The shared tree's walk threshold is 2 m/s. Use the full walk pose,
                // and scale its cadence to the enemy's measured travel speed.
                bool animal = !animator.isHuman;
                float blendReference = IsTerrified ? 5 : 2;
                float blendSpeed = animal ? walkingSpeed : walkingSpeed > .05f ? blendReference : 0;
                float cadence = animal ? 1 : walkingSpeed > .05f ? walkingSpeed / blendReference : 1;
                if (hasAnimatedAnimalRecovery && walkingSpeed > .05f)
                {
                    blendSpeed = Mathf.Max(moveSpeed, walkingSpeed);
                    cadence = walkingSpeed / Mathf.Max(.05f, moveSpeed);
                }
                animator.SetFloat(Speed, blendSpeed, .08f, LocalDelta);
                animator.SetFloat(MotionSpeed, cadence);
                animator.SetBool(Grounded, motor.isGrounded);
            }
        }
        private void Think()
        {
            if (Time.time < bossEntranceUntil) return;
            if (target && target.IsParryCounterProtected) { SuspendAttackForParry(); return; }
            Vector3 delta = target.transform.position - transform.position;
            float distanceSquared = delta.sqrMagnitude;
            nextThink = LocalTime + (distanceSquared <= detectionRange * detectionRange ? nearUpdate : farUpdate);
            engaged = distanceSquared <= (engaged ? loseRange * loseRange : detectionRange * detectionRange);
            if (!engaged) { CurrentState = State.Idle; return; }
            delta.y = 0; Face(delta);
            if (distanceSquared > attackRange * attackRange) { CurrentState = State.Chase; return; }
            if (LocalTime < recoverUntil) { CurrentState = State.Recover; return; }
            if (!target.CanEnemyAttack()) { CurrentState = State.Idle; return; }
            if (Vector3.Angle(transform.forward, delta) > attackHalfAngle) { CurrentState = State.Chase; return; }
            // Sample guard only at commitment; the chosen attack stays fixed during windup.
            BeginAttack(target.IsBlocking || Random.value < heavyAttackProbability);
        }

        private void BeginAttack(bool heavy, float windupFloor = 0)
        {
            CommittedHeavy = heavy;
            committedMove = CommittedHeavy && heavyAttack ? heavyAttack : attack;
            float slamRadius = CommittedHeavy && committedMove ? committedMove.groundImpactRadius : 0;
            committedHitTiming = slamRadius > 0 ? committedMove.hitStart : hitTiming;
            if (!committedMove || !animationBridge || !animationBridge.TryPlay(committedMove, true,
                CommittedHeavy ? Mathf.Max(1.25f, minimumAttackWindup * 1.4f) : Mathf.Max(windupFloor, minimumAttackWindup), committedHitTiming))
            { CurrentState = State.Recover; recoverUntil = LocalTime + cooldown; return; }
            CurrentState = State.Attack; progress = 0; delivered = false;
        }
        private void LateUpdate()
        {
            if (IsFrozen || IsNagapashaBound) return;
            if (!IsBlinded && target && target.IsParryCounterProtected) { SuspendAttackForParry(); return; }
            if (CurrentState != State.Attack) return;
            // Ranged enemies track throughout the draw; released arrows keep their heading.
            if (rangedAttack && !delivered && target)
            {
                var aimDirection = target.transform.position - transform.position;
                aimDirection.y = 0;
                Face(aimDirection);
            }
            if (!animationBridge.TryReadProgress(out float next, out bool interrupted))
            { if (interrupted) Recover(); return; }
            progress = Mathf.Max(progress, next);
            if (!delivered && progress >= committedHitTiming)
            {
                delivered = true;
                float slamRadius = CommittedHeavy ? committedMove.groundImpactRadius : 0;
                Vector3 slamCenter = transform.position + transform.forward * 1.6f;
                if (slamRadius > 0) Tapasya.Audio.GameAudio.Play("HeavyHit", slamCenter, .75f, pitch: .75f);
                else Tapasya.Audio.GameAudio.Play("UnarmedSwing", transform.position, .24f);
                if (target && target.Health && !target.Health.IsDead)
                {
                    Vector3 delta = target.transform.position - transform.position;
                    // Long weapons can contact the player while clearance keeps the enemy root outside attackRange.
                    bool weaponContact = GetComponent<EnemyAttackContact>()?.HasRecentWeaponContact == true;
                    if (rangedAttack && arrowPool && delta.sqrMagnitude <= attackRange * attackRange && Vector3.Angle(transform.forward, delta) <= attackHalfAngle)
                    {
                        Vector3 origin = transform.position + Vector3.up * 1.3f + transform.forward * .65f;
                        Vector3 aim = target.transform.position + Vector3.up - origin;
                        if (aim.sqrMagnitude > .01f) arrowPool.TryLaunch(gameObject, origin, Quaternion.LookRotation(aim), 18, damage, false, maxDistance: attackRange);
                    }
                    else if (!rangedAttack && (slamRadius > 0
                        ? (target.transform.position - slamCenter).sqrMagnitude <= slamRadius * slamRadius
                        : (delta.sqrMagnitude <= attackRange * attackRange || weaponContact) &&
                          Vector3.Angle(transform.forward, delta) <= attackHalfAngle))
                    {
                        var outcome = target.ReceiveDamage(new DamageInfo(gameObject, transform.position, damage * (CommittedHeavy ? heavyDamageMultiplier : 1), false, Mathf.Max(committedMove.knockbackDistance, CommittedHeavy ? .8f : .25f), committedMove.knockbackDuration, 0, CommittedHeavy, heavyGuardBreakChance, false));
                        if (outcome == DamageResult.Parried) { Stagger(parryRecovery); return; }
                        if (outcome == DamageResult.Blocked && !target.IsGuardBroken) { Stagger(hitRecovery); return; }
                    }
                }
            }
            if (CurrentState == State.Attack && progress >= 1) Recover();
        }
        private void Face(Vector3 delta)
        { if (delta.sqrMagnitude > .001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), turnSpeed * LocalDelta); }
        private CollisionFlags MoveWithLanding(Vector3 velocity)
        {
            bool wasGrounded = motor.isGrounded;
            var flags = motor.Move((velocity + Vector3.up * verticalSpeed) * LocalDelta);
            if (!wasGrounded && verticalSpeed < -2.5f && (flags & CollisionFlags.Below) != 0)
                LightThrowable.ShatterNear(motor);
            return flags;
        }

        private void CancelAttack() { if (CurrentState == State.Attack && target) target.EnemyAttackEnded(); if (animationBridge) animationBridge.Cancel(); delivered = true; }
        public void SuspendAttackForParry()
        {
            if (health.IsDead) return;
            if (CurrentState == State.Attack || CurrentState == State.Chase || CurrentState == State.Idle || CurrentState == State.Recover)
            {
                bool wasAttacking = CurrentState == State.Attack;
                CancelAttack(); CurrentState = State.Recover;
                recoverUntil = Mathf.Max(recoverUntil, LocalTime + cooldown);
                if (animator)
                {
                    animator.SetFloat(Speed, 0);
                    if (wasAttacking) animator.CrossFadeInFixedTime("Base Layer.Idle Walk Run Blend", .08f, 0);
                }
            }
        }
        private void Recover()
        {
            bool guard = !IsBlinded && guardsAfterAttacking && CurrentState == State.Attack && LocalTime >= nextGuardAt &&
                target && !target.Health.IsDead && (target.transform.position - transform.position).sqrMagnitude <= attackRange * attackRange;
            CancelAttack();
            CurrentState = State.Recover;
            recoverUntil = LocalTime + cooldown;
            if (!guard) return;
            guardPoints = 2;
            guardUntil = LocalTime + .8f;
            nextGuardAt = LocalTime + 2f;
            recoverUntil = Mathf.Max(recoverUntil, guardUntil);
            FaceGuardTarget();
        }

        private void FaceGuardTarget()
        {
            Vector3 facing = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
            if (facing.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(facing);
            int block = Animator.StringToHash("Base Layer.Combat.Block");
            if (animator && animator.HasState(0, block)) animator.CrossFadeInFixedTime(block, .06f, 0);
        }

        private void EndGuard()
        {
            guardPoints = 0;
            if (CurrentState == State.Recover && animator)
                animator.CrossFadeInFixedTime("Base Layer.Idle Walk Run Blend", .08f, 0);
        }

        internal DamageResult ResolveMeleeGuard(DamageInfo info)
        {
            if (!IsGuarding || !info.meleeMove || !info.source ||
                !info.source.GetComponent<ShastraCombatController>()) return DamageResult.Ignored;
            Vector3 incoming = Vector3.ProjectOnPlane(info.source.transform.position - transform.position, Vector3.up);
            if (Vector3.Angle(transform.forward, incoming) > 50f) return DamageResult.Ignored;
            guardPoints -= Mathf.Max(1, info.meleeMove.enemyGuardDamage);
            if (guardPoints > 0 && !info.meleeMove.breaksEnemyGuard) return DamageResult.Blocked;
            EndGuard();
            recoverUntil = LocalTime;
            return DamageResult.Hit;
        }

        internal void ApplyGroundedStagger(Vector3 origin, float distance, float pushDuration, float staggerDuration)
        {
            if (!health.IsDead && !IsFrozen && !IsNagapashaBound && !IsTerrified && !IsAirborne &&
                CurrentState != State.KnockedDown && CurrentState != State.GettingUp)
                KnockBack(origin, distance, pushDuration, minimumStaggerDuration: staggerDuration);
        }
        private void OnHit() { if (!IsTerrified && !IsFrozen && !IsNagapashaBound && !health.IsDead && !IsAirborne && CurrentState != State.KnockedDown && CurrentState != State.GettingUp) Stagger(CurrentState == State.Hit ? Mathf.Max(hitRecovery, recoverUntil - LocalTime) : hitRecovery); }
        private Vector3 TakeKnockbackStep(float dt)
        {
            float step = Mathf.Min(knockbackRemaining, knockbackSpeed * dt);
            knockbackRemaining -= step;
            return knockbackDirection * step;
        }
        internal void PushFromAirContact(Vector3 origin)
        {
            if (knockbackRemaining <= .01f)
                KnockBack(origin, .75f, .2f, preserveAirborne: true);
        }

        public void KnockBack(Vector3 origin, float distance, float duration, bool preserveAirborne = false,
            bool preserveGuard = false, float minimumStaggerDuration = 0)
        {
            if (IsFrozen || IsNagapashaBound || health.IsDead || distance <= 0 || float.IsNaN(distance) || float.IsInfinity(distance) || float.IsNaN(duration) || float.IsInfinity(duration)) return;
            knockbackDirection = transform.position - origin; knockbackDirection.y = 0;
            knockbackDirection = knockbackDirection.sqrMagnitude > .001f ? knockbackDirection.normalized : -transform.forward;
            if (hasAnimatedAnimalRecovery)
            {
                if (CurrentState == State.KnockedDown || CurrentState == State.GettingUp) return;
                distance = Mathf.Min(distance, .25f);
                duration = Mathf.Min(duration, .14f);
            }
            knockbackRemaining = Mathf.Max(knockbackRemaining, distance);
            duration = Mathf.Max(.01f, duration);
            knockbackSpeed = knockbackRemaining / duration;
            if (CurrentState != State.KnockedDown && CurrentState != State.GettingUp &&
                !(preserveAirborne && IsAirborne) && !(preserveGuard && IsGuarding))
                Stagger(Mathf.Max(Mathf.Max(hitRecovery, duration, recoverUntil - LocalTime), minimumStaggerDuration));
        }
        public void KnockDown(Vector3 origin, float distance, float pushDuration, float duration)
        {
            if (IsFrozen || IsNagapashaBound || health.IsDead || float.IsNaN(duration) || float.IsInfinity(duration) || duration <= 0) return;
            bool alreadyDown = CurrentState == State.KnockedDown;
            KnockBack(origin, distance, pushDuration);
            CancelAttack(); CurrentState = State.KnockedDown;
            recoverUntil = LocalTime + Mathf.Max(1.5f, duration);
            if (!alreadyDown) LightThrowable.ShatterNear(motor);
            if (!alreadyDown && animator && animator.HasState(0, KnockdownHash))
            {
                knockdownStartedAt = LocalTime;
                if (hasAnimatedAnimalRecovery) animator.SetFloat(RecoveryTime, 0);
                animator.CrossFadeInFixedTime(KnockdownHash, .05f, 0, 0);
            }
        }
        private void Stagger(float duration)
        {
            guardPoints = 0;
            CancelAttack(); CurrentState = State.Hit; recoverUntil = Mathf.Max(recoverUntil, LocalTime + duration);
            if (hasAnimatedAnimalRecovery) animalVisuals.Flinch();
            if (animator && animator.HasState(0, StaggerHash)) animator.CrossFadeInFixedTime(StaggerHash, .05f, 0, 0);
            else if (animator && animator.HasState(0, Animator.StringToHash("Base Layer.Combat.Block"))) animator.Play("Base Layer.Combat.Block", 0, 0);
        }
        private void Die()
        {
            bool airborne = motor.enabled && (IsAirborne || !motor.isGrounded);
            Vector3 fallVelocity = motor.enabled ? motor.velocity : Vector3.zero;
            if (IsAirborne)
                fallVelocity.y = verticalSpeed;
            DiedAt = Time.time;
            ClearFreeze();
            ClearSlowdown();
            ClearNagapasha();
            CancelAttack(); CurrentState = State.Dead; direction = Vector3.zero; knockbackRemaining = 0;
            receiver.enabled = false;
            var ragdoll = GetComponent<DeathRagdoll>();
            if (animalVisuals) animalVisuals.PlayDeath();
            else ragdoll.Activate(airborne, fallVelocity);
            if (!ragdoll.IsRagdoll)
            {
                if (!animalVisuals && animator) animator.enabled = false;
                foreach (var collider in GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            }
            if (!ManagedByWave) StartCoroutine(VanishAfterDeath());
            enabled = false;
        }
        private System.Collections.IEnumerator VanishAfterDeath()
        {
            yield return new WaitForSeconds(3);
            if (health.IsDead) gameObject.SetActive(false);
        }
        private void OnDisable() { SpawnVersion++; ClearBlind(); ClearFreeze(); ClearSlowdown(); ClearNagapasha(); ClearFear(); ActiveEnemies.Remove(this); CancelAttack(); }
        // Starter Assets locomotion clips retain these animation events.
        // Enemies do not need a per-foot audio source or player movement component.
        private void OnFootstep(AnimationEvent animationEvent) { }
        private void OnLand(AnimationEvent animationEvent) { }
        private void OnDestroy() { if (health) health.Died -= Die; if (receiver) receiver.onHit.RemoveListener(OnHit); }
        private void OnValidate()
        { loseRange = Mathf.Max(detectionRange, loseRange); nearUpdate = Mathf.Max(.01f, nearUpdate); farUpdate = Mathf.Max(nearUpdate, farUpdate); }
    }
}
