using UnityEngine;

namespace Tapasya.Combat
{
    public sealed class AstraSphere : MonoBehaviour
    {
        public static readonly Color[] Colors = { new Color(1,.18f,.025f), new Color(.05f,.4f,1), new Color(1,.8f,.08f), new Color(.7f,.15f,1) };
        public static event System.Action<Vector3, Vector3, float, float> DebugSweep;
        ShastraCombatController owner;
        AstraVisualLibrary visuals;
        int astraIndex;
        float power = 1;
        bool basicShot;
        public bool IsBasicShot => basicShot;
        public float Damage => basicShot ? 0 : (astraIndex == 0 ? visuals.agniDamage : 25) * power;
        Vector3 velocity;
        float distanceTravelled;
        float remaining = 3;
        const float ArrowFlightDistance = 1f;
        GameObject arrowVisual, fireballVisual;
        Material arrowGlow;
        GameObject projectileVisual;
        Vector3 visualScale;
        TrailRenderer[] trails;
        ParticleSystem[] particles;
        bool arrowInFlight;
        GameObject reservedImpact;
        const string BasicKey = "Basic magic shot";
        internal bool IsAgneyastraArrow => arrowInFlight;
        internal static bool CanReleaseBasic => !ArenaWarmup.Current || ArenaWarmup.Current.HasSpace(BasicKey);
        internal static bool CanReleaseAgni => (!ArenaWarmup.Current || ArenaWarmup.Current.HasSpace(0)) &&
            AstraGroundEffect.CanReserve;
        internal static GameObject ReserveBasic() => ArenaWarmup.Current?.Rent(BasicKey, Vector3.zero, Quaternion.identity);
        internal static GameObject ReserveAgni()
        {
            var rental = ArenaWarmup.Current?.Rent(0, Vector3.zero, Quaternion.identity);
            if (rental) rental.GetComponent<AstraSphere>().reservedImpact = AstraGroundEffect.Reserve();
            return rental;
        }

        internal static void CancelAgni(GameObject reservation)
        {
            if (reservation) reservation.GetComponent<AstraSphere>().Finish();
        }

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena, AstraVisualLibrary library)
        {
            foreach (var step in arena.WarmPool(BasicKey, 8, () => BuildBasic().gameObject)) yield return step;
            if (library.projectiles == null || library.projectiles.Length == 0 || !library.projectiles[0])
                throw new System.InvalidOperationException("Arena requires the Agneyastra projectile.");
            foreach (var step in arena.WarmPool(0, 8, () => BuildProjectile(library, 0).gameObject)) yield return step;
        }

        static AstraSphere BuildBasic()
        {
            var projectile = new GameObject(BasicKey);
            var sphere = projectile.AddComponent<AstraSphere>();
            sphere.basicShot = true;
            MysticCastVfx.Projectile(projectile);
            sphere.trails = projectile.GetComponentsInChildren<TrailRenderer>(true);
            return sphere;
        }
        public static bool Cast(ShastraCombatController owner, int index)
        {
            return owner && owner.RequestAstra(index);
        }
        public static void Release(ShastraCombatController owner, int index, float charge = 0)
        {
            if (index == PashupatastraAbility.Index) { PashupatastraAbility.Release(owner); return; }
            if (index == 1) { HimaSnowBurst.Release(owner); return; }
            if (index == 2) { VarunaSurge.Release(owner, charge); return; }
            if (index == 3) { Volley(owner); return; }
            if (!owner || owner.Health.IsDead) return;
            Spawn(owner, index, 0, charge);
        }
        static void Volley(ShastraCombatController owner)
        {
            if (!owner || owner.Health.IsDead) return;
            var pool = owner.Bow ? owner.Bow.ProjectilePool : null;
            Vector3 direction = Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
            Vector3 origin = owner.transform.position + Vector3.up * 1.3f + direction * .7f;
            var targeting = owner.GetComponent<CombatTargeting>();
            var enemy = targeting ? targeting.Target : null;
            if (targeting && IsIsometric(owner))
                enemy = targeting.FindDirectionalTarget(origin, direction, 35, out _);
            Vector3 target = enemy ? enemy.transform.position : owner.transform.position + direction * 18;
            if (pool) pool.TryLaunch(owner.gameObject, origin, Quaternion.LookRotation(direction + Vector3.up), 36, 6, true, ballisticTarget: target, rainSeed: true);
        }
        public static void ReleaseBasic(ShastraCombatController owner) => ReleaseBasic(owner, null);

        internal static void ReleaseBasic(ShastraCombatController owner, GameObject reservation)
        {
            if (!owner || owner.Health.IsDead)
            {
                if (reservation) ArenaWarmup.Release(reservation);
                return;
            }
            Vector3 position = owner.transform.position + Vector3.up * 1.2f + owner.transform.forward;
            var projectile = reservation ? reservation : ArenaWarmup.Current
                ? ArenaWarmup.Current.Rent(BasicKey, position, Quaternion.identity)
                : BuildBasic().gameObject;
            if (!projectile) return;
            projectile.transform.position = position;
            var sphere = projectile.GetComponent<AstraSphere>();
            sphere.owner = owner;
            sphere.remaining = 3;
            sphere.distanceTravelled = 0;
            MysticCastVfx.Burst(sphere.transform.position, owner.transform.forward, .45f, .22f, MysticCastVfx.SpellPurple);
            var target = owner.GetComponent<CombatTargeting>()?.Target;
            Vector3 point = target ? target.transform.position + Vector3.up : Camera.main
                ? Camera.main.ViewportPointToRay(new Vector3(.5f, .5f)).GetPoint(50)
                : owner.transform.position + owner.transform.forward * 50 + Vector3.up;
            if (IsIsometric(owner)) point = DirectionalPoint(owner, sphere.transform.position, 50);
            sphere.velocity = (point - sphere.transform.position).normalized * 45;
            sphere.transform.rotation = Quaternion.LookRotation(sphere.velocity);
            projectile.SetActive(true);
            sphere.ClearTrails();
        }
        private static bool IsIsometric(ShastraCombatController owner) =>
            owner.GetComponent<StarterAssets.ThirdPersonController>()?.FixedViewHeading.HasValue == true;

        private static Vector3 DirectionalPoint(ShastraCombatController owner, Vector3 origin, float range)
        {
            var targeting = owner.GetComponent<CombatTargeting>();
            if (targeting)
            {
                targeting.FindDirectionalTarget(origin, owner.transform.forward, range, out var point);
                return point;
            }
            return origin + owner.transform.forward * range;
        }

        internal static void ReleaseAgneyastra(ShastraCombatController owner, Vector3 origin, Vector3 heading, float charge,
            GameObject reservation = null)
        {
            const int index = SimpleCombatControls.AgneyastraIndex;
            var sphere = Spawn(owner, index, 0, charge, true, reservation);
            if (!sphere) return;
            Vector3 direction = heading.sqrMagnitude > .0001f ? heading.normalized : owner.transform.forward;
            sphere.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            sphere.velocity = direction * sphere.velocity.magnitude;

        }

        void BuildArrowVisual()
        {
            var arrowPrefab = Resources.Load<GameObject>("Archery/ArrowVisual");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!arrowPrefab || !shader) return;
            arrowGlow = new Material(shader);
            arrowGlow.SetColor("_BaseColor", new Color(.9f, .025f, .01f));
            arrowGlow.SetColor("_EmissionColor", new Color(4f, .045f, .01f));
            arrowGlow.EnableKeyword("_EMISSION");
            arrowVisual = Instantiate(arrowPrefab, transform, false);
            foreach (var renderer in arrowVisual.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = arrowGlow;
            arrowVisual.SetActive(false);
        }
        static AstraSphere Spawn(ShastraCombatController owner, int index, int shot, float charge, bool asArrow = false,
            GameObject reservation = null)
        {
            if (!owner || owner.Health.IsDead)
            {
                CancelAgni(reservation);
                return null;
            }
            Vector3 position = owner.transform.position + Vector3.up * 1.2f + owner.transform.forward;
            AstraSphere sphere;
            if (ArenaWarmup.Current)
            {
                var rental = reservation ? reservation : ArenaWarmup.Current.Rent(index, position, Quaternion.identity);
                if (!rental) return null;
                sphere = rental.GetComponent<AstraSphere>();
            }
            else
            {
                var library = Resources.Load<AstraVisualLibrary>("AstraVisuals");
                if (!library || library.projectiles == null || index >= library.projectiles.Length || !library.projectiles[index]) return null;
                sphere = BuildProjectile(library, index);
            }
            sphere.transform.position = position;
            sphere.owner = owner;
            sphere.remaining = 3;
            sphere.distanceTravelled = 0;
            sphere.power = 1 + Mathf.Clamp01(charge);
            sphere.projectileVisual.transform.localScale = sphere.visualScale * Mathf.Lerp(1, 1.5f, charge);
            sphere.arrowInFlight = asArrow && sphere.arrowVisual;
            if (sphere.arrowVisual) sphere.arrowVisual.SetActive(sphere.arrowInFlight);
            sphere.projectileVisual.SetActive(!sphere.arrowInFlight);
            Vector3 direction = IsIsometric(owner)
                ? (DirectionalPoint(owner, position, 39) - position).normalized
                : owner.transform.forward;
            sphere.velocity = Quaternion.AngleAxis(index == 3 ? (shot - 1) * 8 : 0, Vector3.up) * direction * 13;
            sphere.transform.rotation = Quaternion.LookRotation(sphere.velocity);
            sphere.gameObject.SetActive(true);
            sphere.ClearTrails();
            if (!sphere.arrowInFlight) sphere.RestartParticles();
            return sphere;
        }

        static AstraSphere BuildProjectile(AstraVisualLibrary library, int index)
        {
            var orb = new GameObject("Astra projectile");
            orb.SetActive(false);
            var visual = Instantiate(library.projectiles[index], orb.transform);
            visual.transform.localPosition = Vector3.zero;
            if (index == 0)
            {
                visual.transform.localScale *= library.agniVisualScale;
                foreach (var ps in visual.GetComponentsInChildren<ParticleSystem>(true))
                { var main = ps.main; main.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            }
            orb.name = new[] { "Agneyastra", "Hima Astra", "Varunastra", "Bhargavastra" }[index];
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) { collider.enabled = false; Destroy(collider); }
            var sphere = orb.AddComponent<AstraSphere>();
            sphere.projectileVisual = visual;
            sphere.visualScale = visual.transform.localScale;
            if (index == SimpleCombatControls.AgneyastraIndex)
            {
                sphere.fireballVisual = visual;
                sphere.BuildArrowVisual();
            }
            sphere.visuals = library; sphere.astraIndex = index;
            sphere.trails = orb.GetComponentsInChildren<TrailRenderer>(true);
            sphere.particles = visual.GetComponentsInChildren<ParticleSystem>(true);
            return sphere;
        }

        void ClearTrails()
        {
            foreach (var trail in trails) trail.Clear();
        }

        void RestartParticles()
        {
            foreach (var system in particles)
            {
                system.Clear(false);
                system.Play(false);
            }
        }
        void Update()
        {
            if (!owner || owner.Health.IsDead) { Finish(); return; }
            float distance = velocity.magnitude * Time.deltaTime;
            Vector3 direction = velocity.normalized;
            float arrowDistanceRemaining = ArrowFlightDistance - distanceTravelled;
            if (arrowInFlight && distance >= arrowDistanceRemaining)
            {
                if (!Advance(direction, arrowDistanceRemaining)) return;
                arrowVisual.SetActive(false);
                arrowInFlight = false;
                fireballVisual.SetActive(true);
                RestartParticles();
                distance -= arrowDistanceRemaining;
            }
            if (distance > 0 && !Advance(direction, distance)) return;
            remaining -= Time.deltaTime; if (remaining <= 0) Finish();
        }

        bool Advance(Vector3 direction, float distance)
        {
            float radius = basicShot ? .22f : arrowInFlight ? .08f : astraIndex == 0 ? .45f : .22f;
            Vector3 end = transform.position + direction * distance;
            DebugSweep?.Invoke(transform.position, end, radius, Damage);
            var hits = Physics.SphereCastAll(transform.position, radius, direction, distance, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(owner.transform)) continue;
                if (basicShot)
                {
                    MysticCastVfx.Burst(hit.point + hit.normal * .03f, hit.normal, .65f, .3f, MysticCastVfx.SpellPurple);
                    Finish();
                    return false;
                }
                if (astraIndex == 0)
                {
                    Vector3 point = hit.distance > 0 ? hit.point + hit.normal * .08f : transform.position;
                    var impact = reservedImpact;
                    reservedImpact = null;
                    AstraGroundEffect.Explode(owner, visuals, point, power, impact);
                    Finish(); return false;
                }
                var receiver = hit.collider.GetComponentInParent<IDamageReceiver>();
                if (receiver?.ReceiveDamage(new DamageInfo(owner.gameObject, transform.position, Damage, styleId: "Astra " + astraIndex)) == DamageResult.Hit)
                    owner.GetComponent<CombatCameraShake>()?.Hit(true);
                Finish(); return false;
            }
            transform.position = end;
            distanceTravelled += distance;
            return true;
        }
        void Finish()
        {
            if (reservedImpact) ArenaWarmup.Release(reservedImpact);
            reservedImpact = null;
            ArenaWarmup.Release(gameObject);
        }
        void OnDestroy()
        {
            if (arrowGlow) Destroy(arrowGlow);
        }
    }
}
