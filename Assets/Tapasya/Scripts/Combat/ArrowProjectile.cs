using UnityEngine;

namespace Tapasya.Combat
{
    public sealed class ArrowProjectile : MonoBehaviour
    {
        public const float VisualHalfLength = .44f;
        private GameObject owner;
        private float speed, damage, distance;
        private bool burning, binding;
        private EnemyAI bindTarget;
        private uint bindTargetSpawnVersion;
        private Color normalTrailColor;
        private bool splitVolley, piercing;
        private bool ballistic, rainSeed;
        private Vector3 ballisticVelocity, rainTarget;
        private CombatHealth rainFollowTarget;
        private ArrowPool.RainEllipse? rainArea;
        private System.Action<Vector3> rainLanded;
        private const float RainGravity = 20;
        public static float RainFallTime(Vector3 origin, Vector3 target) => Mathf.Max(.3f, Mathf.Sqrt(Mathf.Max(.1f, 2 * (origin.y - target.y) / RainGravity)));
        public static Vector3 PredictRainTarget(CombatHealth target, Vector3 fallback, float flightTime)
        {
            if (!target || target.IsDead || !target.isActiveAndEnabled) return fallback;
            Vector3 point = PredictRainMotion(target, flightTime);
            float nearest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up * 8, Vector3.down, 40, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.GetComponentInParent<CombatHealth>() && hit.distance < nearest) { nearest = hit.distance; point.y = hit.point.y; }
            return point;
        }
        internal static Vector3 PredictRainMotion(CombatHealth target, float flightTime)
        {
            var motor = target.GetComponent<CharacterController>();
            Vector3 velocity = motor && motor.enabled ? motor.velocity : Vector3.zero;
            velocity.y = 0;
            // Ignore vertical motion and bound prediction after extreme knockbacks.
            return target.transform.position + Vector3.ClampMagnitude(velocity * Mathf.Clamp(flightTime, 0, 3), 20);
        }

        public void ConfigureBallistic(Vector3 target, bool seed, CombatHealth followTarget = null,
            ArrowPool.RainEllipse? area = null, System.Action<Vector3> onLand = null)
        {
            ballistic = true; rainSeed = seed; rainTarget = target;
            rainFollowTarget = followTarget;
            rainArea = area;
            rainLanded = onLand;
            float duration = seed ? 2.4f : RainFallTime(transform.position, target);
            ballisticVelocity = (target - transform.position) / duration + Vector3.up * (RainGravity * duration * .5f);
            transform.rotation = Quaternion.LookRotation(ballisticVelocity);
            expiresAt = Time.time + 8;
        }
        private void UpdateBallistic()
        {
            var health = owner ? owner.GetComponent<CombatHealth>() : null;
            if (!owner || !pool || !pool.isActiveAndEnabled || (health && health.IsDead)) { ReturnToPool(); return; }
            Vector3 delta = ballisticVelocity * Time.deltaTime + Vector3.down * (.5f * RainGravity * Time.deltaTime * Time.deltaTime);
            ballisticVelocity += Vector3.down * (RainGravity * Time.deltaTime);
            if (rainSeed && ballisticVelocity.y <= 0)
            {
                var source = owner; var origin = transform.position; var target = rainTarget; var follow = rainFollowTarget; var arrows = pool; float amount = damage;
                var onLand = rainLanded;
                ReturnToPool();
                arrows.BeginRain(source, origin, target, follow, amount, onLand);
                return;
            }
            var results = Physics.SphereCastAll(transform.position, .06f, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(results, (a,b) => a.distance.CompareTo(b.distance));
            foreach (var hit in results)
            {
                if (hit.transform.IsChildOf(owner.transform)) continue;
                if (!rainSeed) RainImpact(hit.point);
                ReturnToPool(); return;
            }
            transform.position += delta;
            if (ballisticVelocity.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(ballisticVelocity);
        }
        private void RainImpact(Vector3 point)
        {
#if UNITY_EDITOR
            DebugRainImpact?.Invoke(point, 1.4f, damage);
#endif
            var seen = new System.Collections.Generic.HashSet<CombatHealth>();
            foreach (var c in Physics.OverlapSphere(point, 1.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                var health = c.GetComponentInParent<CombatHealth>();
                if (!health || health.IsDead || health.gameObject == owner || !seen.Add(health)) continue;
                if (rainArea.HasValue && !rainArea.Value.Contains(health.transform.position)) continue;
                Vector3 target = health.transform.position + Vector3.up * .7f;
                bool blocked = false;
                foreach (var wall in Physics.RaycastAll(point + Vector3.up * .1f, (target - point).normalized, Vector3.Distance(point, target), ~0, QueryTriggerInteraction.Ignore))
                    if (!wall.transform.IsChildOf(owner.transform) && !wall.collider.GetComponentInParent<CombatHealth>()) { blocked = true; break; }
                if (!blocked) health.GetComponent<IDamageReceiver>()?.ReceiveDamage(new DamageInfo(owner, point, damage, styleId: "Bhargavastra"));
            }
            if (AstraGroundEffect.GroundPoint(point, out var ground, .2f, 40))
            {
                rainLanded?.Invoke(ground);
                MysticCastVfx.Burst(ground + Vector3.up * .05f, Vector3.up, .3f, .15f);
            }
        }
        private readonly System.Collections.Generic.HashSet<CombatHealth> pierced = new System.Collections.Generic.HashSet<CombatHealth>();
        private const float SplitDistance = 2.5f;
        private bool firstStep = true;
        [SerializeField] private TrailRenderer trail;
        [SerializeField, Min(0)] private float isometricMinimumTrailPixels = 2;
        private float authoredTrailWidth;
        private Camera trailCamera;
        [SerializeField] private ParticleSystem flame;
        private Light flightChargeLight;
        private ArrowElement element;
        private bool spreadFireOnFlight;
        private float elementCharge;

        internal void SetElement(ArrowElement value, float strength)
        {
            element = value;
            elementCharge = Mathf.Clamp01(strength);
        }
        [SerializeField] private Material normalTrail, fireTrail;
        private ArrowPool pool;
        private float expiresAt;
        private float maximumDistance = 120;
        private readonly RaycastHit[] hits = new RaycastHit[64];
        public bool IsFlying { get; private set; }

        public void SetPool(ArrowPool value) { pool = value; }

        private GameObject astraTip;
        internal GameObject ImpactReservation { private get; set; }

        internal void AttachAstraTip(GameObject tip)
        {
            astraTip = tip;
            tip.transform.SetParent(AstraArrowTip.GetAnchor(transform), false);
            tip.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        internal void SetChargeLight(Light source)
        {
            if (source)
            {
                PrepareChargeLight();
                flightChargeLight.color = source.color;
                flightChargeLight.range = source.range;
                flightChargeLight.intensity = source.intensity;
            }
            if (flightChargeLight) flightChargeLight.enabled = source != null;
        }

        internal void PrepareChargeLight()
        {
            if (flightChargeLight) return;
            var lightObject = new GameObject("Arrow Charge Light");
            lightObject.transform.SetParent(AstraArrowTip.GetAnchor(transform), false);
            flightChargeLight = lightObject.AddComponent<Light>();
            flightChargeLight.type = LightType.Point;
            flightChargeLight.shadows = LightShadows.None;
            flightChargeLight.enabled = false;
        }

        // Called by editor setup when building the saved projectile slots.
        public void Configure(TrailRenderer preparedTrail, ParticleSystem preparedFlame, Material normal, Material fire)
        {
            trail = preparedTrail; flame = preparedFlame; normalTrail = normal; fireTrail = fire;
        }
#if UNITY_EDITOR
        public static event System.Action<Vector3, Vector3, float, float> DebugSweep;
#if UNITY_EDITOR
        internal static event System.Action<Vector3, float, float> DebugRainImpact;
#endif
#endif
        private BowArrowFinisher finisher;
        private Vector3? strikePoint;

        public void Launch(GameObject source, float velocity, float amount, bool fire, bool splitVolley = false, bool piercing = false, float maxDistance = 120, EnemyAI bindTarget = null, BowArrowFinisher finisher = BowArrowFinisher.None, Vector3? strikePoint = null)
        {
            this.finisher = finisher;
            this.strikePoint = strikePoint;
            ballistic = rainSeed = false;
            rainFollowTarget = null;
            rainArea = null;
            rainLanded = null;
            this.bindTarget = bindTarget;
            binding = bindTarget != null;
            bindTargetSpawnVersion = binding ? bindTarget.SpawnVersion : 0;
            this.splitVolley = splitVolley; this.piercing = piercing; pierced.Clear();
            spreadFireOnFlight = false;
            owner = source; speed = velocity; damage = amount; burning = fire;
            maximumDistance = Mathf.Max(0, maxDistance);
            distance = 0; firstStep = true; expiresAt = Time.time + 5; IsFlying = true;
            if (trail)
            {
                trail.emitting = false; trail.Clear();
                trail.startWidth = fire ? .1f : .025f;
                trail.sharedMaterial = binding ? NagapashaCoils.Glow : fire ? fireTrail : normalTrail;
                normalTrailColor = trail.startColor;
                if (binding)
                {
                    trail.startWidth = .12f;
                    trail.startColor = NagapashaCoils.Color;
                }
                else if (finisher != BowArrowFinisher.None)
                {
                    trail.sharedMaterial = MysticCastVfx.Material;
                    trail.startWidth = .12f;
                    trail.startColor = BowArrowImpact.Tint(finisher);
                }
            }
            if (flame)
            {
                if (fire && flame.TryGetComponent<Light>(out var flameLight))
                    flameLight.enabled = !source || source.scene.name != "ForestArena";
                flame.gameObject.SetActive(fire);
            }
            gameObject.SetActive(true);
            if (finisher == BowArrowFinisher.Vayavyastra)
                MysticCastVfx.WindGust(transform.position, transform.forward, 1.8f, bowRelease: true);
            if (trail)
            {
                authoredTrailWidth = trail.startWidth;
                UpdateTrailWidth();
                trail.Clear();
                trail.emitting = true;
            }
            if (flame && fire)
            {
                flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                flame.Play(true);
                flame.Emit(6);
            }
        }

        public void ReturnToPool()
        {
            IsFlying = false;
            gameObject.SetActive(false);
            // Unity forbids reparenting into a hierarchy while it is being disabled.
            // The pool retains ownership through its slots and can reuse detached idle arrows.
            if (pool && pool.isActiveAndEnabled) transform.SetParent(pool.transform, false);
        }

        private void OnDisable()
        {
            if (ImpactReservation) ArenaWarmup.ReleaseAfterDisable(ImpactReservation);
            ImpactReservation = null;
            if (astraTip)
            {
                astraTip.SetActive(false);
                ArenaWarmup.ReleaseAfterDisable(astraTip);
            }
            astraTip = null;
            SetChargeLight(null);
            SetElement(ArrowElement.None, 0);
            rainFollowTarget = null;
            rainArea = null;
            ballistic = rainSeed = false;
            splitVolley = binding = false;
            bindTarget = null;
            bindTargetSpawnVersion = 0;
            IsFlying = false; owner = null; distance = 0; firstStep = true; burning = false;
            if (trail)
            {
                trail.emitting = false;
                trail.Clear();
                trail.startColor = normalTrailColor;
                if (authoredTrailWidth > 0) trail.startWidth = authoredTrailWidth;
            }
            if (flame)
            {
                flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                flame.gameObject.SetActive(false);
            }
        }
#if UNITY_EDITOR
        // Authoring and editor recording only; gameplay uses the saved effect children.
        public static GameObject AddFlame(Transform parent)
        {
            var flame = new GameObject("Arrow embers", typeof(ParticleSystem));
            flame.transform.SetParent(parent, false); flame.transform.localPosition = Vector3.forward * VisualHalfLength;
            var particles = flame.GetComponent<ParticleSystem>(); particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ConfigureFlame(particles, true);
            particles.Play();
            return flame;
        }
        public static void ConfigureFlame(ParticleSystem particles, bool playOnAwake)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true; main.playOnAwake = playOnAwake; main.maxParticles = 64;
            main.stopAction = ParticleSystemStopAction.None;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.18f, .3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.08f, .22f);
            main.startSize = new ParticleSystem.MinMaxCurve(.11f, .17f);
            main.startColor = new Color(1, .65f, .12f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = particles.emission; emission.enabled = true; emission.rateOverTime = 80;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 6) });
            var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .025f;
            var color = particles.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(1, .8f, .15f), 0), new GradientColorKey(new Color(1, .2f, .015f), 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var size = particles.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.15f, 1), new Keyframe(1, .05f)));
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.enabled = true; renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = Resources.Load<Material>("Archery/ArrowEmbers");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
#endif
        private void LateUpdate()
        {
            if (IsFlying && trail) UpdateTrailWidth();
        }

        private void UpdateTrailWidth()
        {
            if (!trailCamera || !trailCamera.isActiveAndEnabled) trailCamera = Camera.main;
            float width = authoredTrailWidth;
            if (trailCamera && trailCamera.orthographic && trailCamera.pixelHeight > 0)
                width = Mathf.Max(width, isometricMinimumTrailPixels * 2 * trailCamera.orthographicSize / trailCamera.pixelHeight);
            if (!Mathf.Approximately(trail.startWidth, width)) trail.startWidth = width;
        }

        private void Update()
        {
            if (!IsFlying) return;
            if (Time.time >= expiresAt) { ReturnToPool(); return; }
            if (ballistic) { UpdateBallistic(); return; }
            if (distance >= maximumDistance) { ReturnToPool(); return; }
            float step = Mathf.Min(speed * Time.deltaTime, maximumDistance - distance);
            if (splitVolley) step = Mathf.Min(step, Mathf.Max(0, SplitDistance - distance));
            Vector3 start = transform.position + transform.forward * (firstStep ? 0 : VisualHalfLength);
            float reach = Mathf.Min(step + (firstStep ? VisualHalfLength : 0), Mathf.Max(0, maximumDistance - distance - (firstStep ? 0 : VisualHalfLength)));
            firstStep = false;
#if UNITY_EDITOR
            DebugSweep?.Invoke(start, start + transform.forward * reach, .06f, damage + (burning ? 12 : 0));
#endif
            int count = Physics.SphereCastNonAlloc(start, .06f, transform.forward, hits, reach, ~0, QueryTriggerInteraction.Ignore);
            // Preserve nearest-hit correctness in unusually dense collider clusters.
            var results = count == hits.Length ? Physics.SphereCastAll(start, .06f, transform.forward, reach, ~0, QueryTriggerInteraction.Ignore) : hits;
            if (results != hits) count = results.Length;
            System.Array.Sort(results, 0, count, System.Collections.Generic.Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance)));
            for (int i = 0; i < count; i++)
            {
                var hit = results[i];
                if (owner && hit.transform.IsChildOf(owner.transform)) continue;
                if (flightChargeLight && flightChargeLight.enabled)
                    ArrowElementImpact.PlayChargedContact(hit.point, hit.normal, flightChargeLight.color, elementCharge);
                SetChargeLight(null);
                var target = hit.collider.GetComponentInParent<Tapasya.NPC.ChapterOneClayTarget>();
                bool timeStop = finisher == BowArrowFinisher.Kalastambhanastra;
                if (target && owner && target.TryHit(owner, finisher))
                {
                    if (timeStop) BowArrowImpact.StopTime(hit.point, hit.normal, null, false);
                    ReturnToPool();
                    return;
                }
                var health = hit.collider.GetComponentInParent<CombatHealth>();
                if (finisher != BowArrowFinisher.None && finisher != BowArrowFinisher.Kalastambhanastra)
                {
                    var reservation = ImpactReservation;
                    ImpactReservation = null;
                    BowArrowImpact.Resolve(finisher, owner, strikePoint ?? (hit.point - transform.forward * .07f),
                        transform.forward, damage, reservation);
                    ReturnToPool();
                    return;
                }
                if (binding)
                {
                    if (bindTarget && bindTarget.SpawnVersion == bindTargetSpawnVersion &&
                        health == bindTarget.Health && bindTarget.BindNagapasha())
                    {
                        var visuals = HimaSnowBurst.Visuals;
                        if (!visuals || !AstraSpellVfx.Impact(visuals.nagapashaBindSpell, bindTarget.transform.position,
                            phase: RealSpellsDemo.SpellPhaseKind.Cast))
                            MysticCastVfx.Burst(hit.point, hit.normal, .65f, .25f);
                    }
                    ReturnToPool();
                    return;
                }
                if (piercing && health && !pierced.Add(health)) continue;
                bool landed = false;
                var enemy = health ? health.GetComponent<EnemyDamageReceiver>() : null;
                bool canDetonate = !spreadFireOnFlight && !timeStop && enemy && enemy.IsBurning &&
                    owner && owner.TryGetComponent<ShastraCombatController>(out _);
                if (health && !health.IsDead)
                {
                    var receiver = health.GetComponent<IDamageReceiver>();
                    var info = new DamageInfo(owner, transform.position, damage + (burning ? 12 : 0),
                        styleId: timeStop ? BowArrowImpact.KalastambhanastraName : null);
                    if (receiver != null)
                    {
                        if (receiver.ReceiveDamage(info) == DamageResult.Hit)
                        {
                            landed = true;
                            if (owner) owner.GetComponent<CombatCameraShake>()?.Hit(info.IsHeavy);
                        }
                    }
                    else
                    {
                        health.ApplyDamage(info.amount);
                        landed = true;
                        if (owner) owner.GetComponent<CombatCameraShake>()?.Hit(info.IsHeavy);
                    }
                }
                if (landed && canDetonate)
                {
                    enemy.ConsumeBurn();
                    ArrowElementImpact.Detonate(owner, hit.point, damage * .5f);
                }
                if (landed && element != ArrowElement.None && enemy)
                {
                    var impactElement = element;
                    float bonus = (damage + (burning ? 12 : 0)) * Mathf.Lerp(.1f, .25f, elementCharge);
                    SetElement(ArrowElement.None, 0);
                    spreadFireOnFlight = impactElement == ArrowElement.Fire;
                    ArrowElementImpact.Resolve(impactElement, owner, hit.point, enemy, bonus);
                }
                if (timeStop)
                    BowArrowImpact.StopTime(hit.point, hit.normal, health ? health.GetComponent<EnemyAI>() : null, landed);
                if (!piercing || !health) { ReturnToPool(); return; }
            }
            transform.position += transform.forward * step; distance += step;
            if (splitVolley && distance >= SplitDistance)
            {
                SplitIntoCone();
                return;
            }
            if (distance >= maximumDistance)
            {
                if (finisher != BowArrowFinisher.None && finisher != BowArrowFinisher.Kalastambhanastra &&
                    finisher != BowArrowFinisher.Himastra)
                    BowArrowImpact.Resolve(finisher, owner, strikePoint ?? transform.position, transform.forward, damage);
                ReturnToPool();
            }
        }

        private void SplitIntoCone()
        {
            var source = owner;
            var origin = transform.position;
            var rotation = transform.rotation;
            var volleyPool = pool;
            float amount = damage;
            bool fire = burning;
            // Return the seed first so its slot is available to the fan.
            ReturnToPool();
            if (!source || !volleyPool || !volleyPool.isActiveAndEnabled) return;
            var health = source.GetComponent<CombatHealth>();
            if (health && health.IsDead) return;
            // Centre-out order preserves an even spread when the pool is nearly full.
            for (int column = 0; column < 7; column++)
            {
                int offset = column == 0 ? 0 : ((column + 1) / 2) * (column % 2 == 1 ? -1 : 1);
                for (int row = 0; row < 3; row++)
                {
                    float pitch = row == 0 ? 0 : (row == 1 ? -4 : 4);
                    var heading = rotation * Quaternion.Euler(pitch, offset * 10, 0);
                    if (!volleyPool.TryLaunch(source, origin, heading, 48, amount, fire)) return;
                }
            }
        }
    }
}
