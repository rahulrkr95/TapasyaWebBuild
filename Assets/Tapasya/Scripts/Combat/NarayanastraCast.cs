using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    internal sealed class NarayanastraCast
    {
        public const int Index = 5;
        public const string MoveName = "Narayanastra";
        public const float Duration = 5f;
        const float FallTime = .34f, MinRepeatPause = .5f, MaxRepeatPause = 1f;
        const float DamagePerWeapon = 30f;
        static readonly Color Gold = new Color(1f, .65f, .16f);
        static readonly Color LightGold = new Color(1f, .94f, .62f);
        const string PoolKey = "Narayanastra effects";
        static int arenaWeaponCapacity;

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena, int enemies)
        {
            arenaWeaponCapacity = Mathf.Max(1, enemies) + 4;
            return arena.WarmPool(PoolKey, 1, () => BuildEffects(arenaWeaponCapacity).gameObject);
        }

        static Transform BuildEffects(int weaponCount)
        {
            var root = new GameObject(PoolKey).transform;
            var chakra = Shape(root, "Divine chakra");
            CreateChakra(chakra);
            chakra.gameObject.SetActive(false);
            for (int i = 0; i < weaponCount; i++) CreateWeapon(root, out _);
            return root;
        }

        sealed class Target
        {
            public EnemyAI Enemy;
            public CombatHealth Health;
            public EnemyDamageReceiver Receiver;
            public uint SpawnVersion;
            public Transform Weapon;
            public Transform[] Shapes;
            public int Shape = -1;
            public Vector3 Origin;
            public float LaunchedAt, NextLaunch;
        }

        readonly ShastraCombatController owner;
        readonly CombatCameraShake cameraShake;
        readonly Transform hand, indexTip, indexMiddle, effects, chakra;
        readonly List<Target> targets = new List<Target>();
        readonly float startedAt;
        readonly float releaseAt;
        bool disposed;

        public float Progress => Mathf.Clamp01((Time.time - startedAt) / Duration);

        public static bool TryBegin(ShastraCombatController owner, CombatAnimatorBridge bridge, CombatMove move,
            out NarayanastraCast cast)
        {
            cast = null;
            var animator = bridge.animator;
            if (!move || !move.animationClip || !animator || !animator.isHuman || !animator.isActiveAndEnabled ||
                !animator.HasState(bridge.layer, Animator.StringToHash(move.stateName))) return false;
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (!hand) return false;
            var arena = ArenaWarmup.Current;
            GameObject rental = null;
            if (arena)
            {
                int activeCount = 0;
                foreach (var enemy in EnemyAI.ActiveEnemies)
                    if (enemy && enemy.gameObject.scene == owner.gameObject.scene && enemy.Health && !enemy.Health.IsDead)
                        activeCount++;
                if (activeCount > arenaWeaponCapacity) return false;
                rental = arena.Rent(PoolKey, owner.transform.position, owner.transform.rotation);
                if (!rental) return false;
            }
            owner.EndAttackForRangedTransition();
            if (!bridge.TryPlay(move))
            {
                if (rental) ArenaWarmup.Release(rental);
                return false;
            }
            cast = new NarayanastraCast(owner, animator, hand, move.animationClip.length, rental);
            return true;
        }

        NarayanastraCast(ShastraCombatController owner, Animator animator, Transform hand, float releaseAt, GameObject rental)
        {
            this.owner = owner;
            cameraShake = owner.GetComponent<CombatCameraShake>();
            this.hand = hand;
            indexTip = animator.GetBoneTransform(HumanBodyBones.RightIndexDistal);
            indexMiddle = animator.GetBoneTransform(HumanBodyBones.RightIndexIntermediate);
            startedAt = Time.time;
            this.releaseAt = releaseAt;
            effects = rental ? rental.transform : BuildEffects(0);
            effects.SetParent(owner.transform, false);
            chakra = effects.GetChild(0);
            chakra.gameObject.SetActive(false);
            effects.gameObject.SetActive(true);

            foreach (var enemy in EnemyAI.ActiveEnemies)
            {
                if (!enemy || enemy.gameObject.scene != owner.gameObject.scene) continue;
                var health = enemy.Health;
                if (!health || health.IsDead || !enemy.TryGetComponent<EnemyDamageReceiver>(out var receiver)) continue;
                var target = new Target
                {
                    Enemy = enemy, Health = health, Receiver = receiver,
                    SpawnVersion = enemy.SpawnVersion, NextLaunch = releaseAt
                };
                if (rental)
                {
                    target.Weapon = effects.GetChild(targets.Count + 1);
                    target.Shapes = new Transform[target.Weapon.childCount - 1];
                    for (int i = 0; i < target.Shapes.Length; i++)
                    {
                        var shape = target.Weapon.GetChild(i + 1);
                        shape.gameObject.SetActive(false);
                        target.Shapes[i] = shape;
                    }
                    target.Weapon.gameObject.SetActive(false);
                }
                else target.Weapon = CreateWeapon(effects, out target.Shapes);
                targets.Add(target);
                enemy.BeginNarayanastraFear(owner.transform, startedAt + Duration);
            }
        }

        public bool Tick()
        {
            if (!hand) return false;
            float age = Mathf.Min(Time.time - startedAt, Duration);
            if (age >= releaseAt && age < Duration)
            {
                float visibility = Mathf.SmoothStep(0, 1, Mathf.Min((age - releaseAt) / .15f, (Duration - age) / .22f));
                Vector3 tip = indexTip && indexMiddle
                    ? indexTip.position + (indexTip.position - indexMiddle.position)
                    : hand.position + Vector3.up * .12f;
                chakra.gameObject.SetActive(true);
                chakra.SetPositionAndRotation(tip + Vector3.up * .04f,
                    Quaternion.AngleAxis(age * 560, Vector3.up) * Quaternion.Euler(90, 0, 0));
                chakra.localScale = Vector3.one * (.65f * visibility);
            }

            bool landedHit = false;
            foreach (var target in targets)
            {
                if (!IsLiving(target))
                {
                    target.Weapon.gameObject.SetActive(false);
                    continue;
                }
                if (!target.Weapon.gameObject.activeSelf)
                {
                    if (age >= target.NextLaunch && age + FallTime <= Duration)
                        LaunchWeapon(target, age);
                    continue;
                }

                float fall = Mathf.Clamp01((age - target.LaunchedAt) / FallTime);
                Vector3 impact = AimPoint(target);
                if (fall < 1)
                {
                    target.Weapon.SetPositionAndRotation(Vector3.Lerp(target.Origin, impact, fall),
                        Quaternion.LookRotation(impact - target.Origin) * Quaternion.AngleAxis(fall * 540f, Vector3.forward));
                    continue;
                }

                target.Weapon.gameObject.SetActive(false);
                target.NextLaunch = age + Random.Range(MinRepeatPause, MaxRepeatPause);
                landedHit |= target.Receiver.ReceiveDamage(new DamageInfo(owner.gameObject, target.Origin, DamagePerWeapon,
                    classifyByDamage: false, styleId: MoveName)) == DamageResult.Hit;
                if (disposed) return false;
            }
            if (landedHit && cameraShake) cameraShake.Hit(true);
            return age < Duration;
        }

        static void LaunchWeapon(Target target, float age)
        {
            Vector2 offset = Random.insideUnitCircle * 2.2f;
            Vector3 impact = AimPoint(target);
            target.Origin = impact + new Vector3(offset.x, 14, offset.y);
            target.LaunchedAt = age;
            int shapeCount = target.Shapes.Length;
            int nextShape = target.Shape < 0 ? Random.Range(0, shapeCount) :
                (target.Shape + Random.Range(1, shapeCount)) % shapeCount;
            if (target.Shape >= 0) target.Shapes[target.Shape].gameObject.SetActive(false);
            target.Shape = nextShape;
            target.Shapes[nextShape].gameObject.SetActive(true);
            target.Weapon.SetPositionAndRotation(target.Origin, Quaternion.LookRotation(impact - target.Origin));
            target.Weapon.gameObject.SetActive(true);
        }

        static bool IsLiving(Target target) => target.Enemy && target.Enemy.isActiveAndEnabled &&
            target.Enemy.SpawnVersion == target.SpawnVersion &&
            target.Health && !target.Health.IsDead && target.Receiver && target.Receiver.isActiveAndEnabled;

        static Vector3 AimPoint(Target target) => target.Enemy.transform.position + Vector3.up * 1.15f;

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var target in targets)
            {
                if (IsLiving(target)) target.Enemy.EndNarayanastraFear(owner.transform);
                if (target.Weapon) target.Weapon.gameObject.SetActive(false);
            }
            if (!effects) return;
            ArenaWarmup.Release(effects.gameObject);
        }

        static void CreateChakra(Transform chakra)
        {
            const int teeth = 24;
            var rim = new Vector3[teeth * 3];
            var inner = new Vector3[rim.Length];
            for (int i = 0; i < rim.Length; i++)
            {
                float angle = i * 2 * Mathf.PI / rim.Length;
                var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                rim[i] = radial * (i % 3 == 1 ? 1.36f : 1.12f);
                inner[i] = radial * .91f;
            }
            AddLine(chakra, "Serrated rim", Gold, .085f, rim, true);
            AddLine(chakra, "Inner ring", LightGold, .055f, inner, true);
            for (int i = 0; i < teeth; i += 3)
                AddLine(chakra, "Spoke", Gold, .06f, new[] { inner[i] * .24f, inner[i] * .62f, inner[i + 2] }, false);
        }

        static Transform CreateWeapon(Transform effects, out Transform[] shapes)
        {
            var weapon = new GameObject("Falling divine shastra").transform;
            weapon.SetParent(effects, false);
            var streak = AddLine(weapon, "Golden streak", Gold, .18f, new[] { Vector3.back * .7f, Vector3.back * 4.5f }, false);
            streak.endWidth = 0;
            streak.endColor = new Color(1, .65f, .16f, 0);

            var sword = Shape(weapon, "Sword");
            Outline(sword, true, P(0, .35f), P(.18f, -.12f), P(.13f, -1.12f), P(-.13f, -1.12f), P(-.18f, -.12f));
            Outline(sword, false, P(-.35f, -1.12f), P(.35f, -1.12f));
            Handle(sword, -1.07f, -1.62f);

            var axe = Shape(weapon, "Parashu");
            Handle(axe, .05f, -1.55f);
            Outline(axe, true, P(-.08f, -.05f), P(.32f, .22f), P(.66f, .35f), P(.8f, .03f),
                P(.78f, -.31f), P(.52f, -.62f), P(.29f, -.36f), P(-.08f, -.32f));

            var blade = Shape(weapon, "Curved blade");
            Outline(blade, true, P(.48f, .36f), P(.53f, .03f), P(.39f, -.41f), P(.11f, -.85f),
                P(-.18f, -1.12f), P(-.29f, -.99f), P(.02f, -.48f), P(.25f, -.08f));
            Handle(blade, -1.03f, -1.45f);

            var dagger = Shape(weapon, "Dagger");
            Outline(dagger, true, P(0, .35f), P(.23f, -.18f), P(.11f, -.56f), P(-.11f, -.56f), P(-.23f, -.18f));
            Outline(dagger, false, P(-.26f, -.56f), P(.26f, -.56f));
            Handle(dagger, -.56f, -.89f);

            var spear = Shape(weapon, "Spear");
            Handle(spear, -.31f, -2.1f);
            Outline(spear, true, P(0, .42f), P(.23f, -.22f), P(0, -.57f), P(-.23f, -.22f));

            var trident = Shape(weapon, "Trident");
            Handle(trident, -.38f, -1.75f);
            Outline(trident, false, P(-.4f, .29f), P(-.32f, -.21f), P(0, -.46f), P(.32f, -.21f), P(.4f, .29f));
            Outline(trident, false, P(0, -.46f), P(0, .57f));

            var mace = Shape(weapon, "Gada");
            Handle(mace, -.38f, -1.63f);
            Outline(mace, true, P(0, .43f), P(.28f, .32f), P(.43f, .02f), P(.28f, -.34f),
                P(0, -.5f), P(-.28f, -.34f), P(-.43f, .02f), P(-.28f, .32f));

            var disc = Shape(weapon, "Chakra");
            disc.localRotation = Quaternion.Euler(60, 0, 0);
            disc.localScale = Vector3.one * .56f;
            CreateChakra(disc);

            shapes = new[] { sword, axe, blade, dagger, spear, trident, mace, disc };
            foreach (var shape in shapes) shape.gameObject.SetActive(false);
            weapon.gameObject.SetActive(false);
            return weapon;
        }

        static Transform Shape(Transform parent, string name)
        {
            var shape = new GameObject(name).transform;
            shape.SetParent(parent, false);
            return shape;
        }

        static Vector3 P(float x, float z) => new Vector3(x, 0, z);

        static void Outline(Transform shape, bool loop, params Vector3[] points) =>
            AddLine(shape, "Blade edge", LightGold, .085f, points, loop);

        static void Handle(Transform shape, float start, float end) =>
            AddLine(shape, "Handle", Gold, .09f, new[] { P(0, start), P(0, end) }, false);

        static LineRenderer AddLine(Transform parent, string name, Color color, float width, Vector3[] points, bool loop)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.sharedMaterial = MysticCastVfx.Material;
            line.useWorldSpace = false;
            line.loop = loop;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.positionCount = points.Length;
            line.SetPositions(points);
            return line;
        }
    }
}
