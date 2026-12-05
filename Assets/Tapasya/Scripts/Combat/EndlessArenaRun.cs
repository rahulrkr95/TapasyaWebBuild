using System.Collections.Generic;
using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;

namespace Tapasya.Combat
{
    public sealed class EndlessArenaRun : MonoBehaviour
    {
        public const int WavesPerLocation = 10;
        private const int MaxTier = 5;

        [SerializeField] private Material cavernStone, terraceStone, terraceGround, mountainBackdrop;
        [SerializeField] private Material dryTreeBark;
        [SerializeField] private Mesh cliffMesh, mountainMesh;

        private readonly int[] rotation = { 0, 1, 2 };
        private readonly string[] locations = { "Forest Arena", "Patal Lok", "Himalayas" };
        private int rotationIndex, location, nextLocation;
        private EndlessArenaLayout[] layouts;
        private EnemyWaveController.Wave[] templates;
        private EnemyAI giant;
        private int waveCap;
        private ShastraCombatController player;
        private CombatHealth health;
        private CharacterController motor;
        private ThirdPersonController movement;
        private UnityEngine.InputSystem.PlayerInput input;
        private bool restoreInput, restoreMovement;
        private Texture2D portalTexture;
        private float portalProgress = -1;
        private Vector3 portalPosition;
        private string portalDestination;
        public bool IsTransferring => portalProgress >= 0;
        private Transform cameraTarget;
        private Vector3 forestEntry;
        private Quaternion forestRotation;

        public string LocationName => locations[location];
        public string NextLocationName => locations[nextLocation];
        public bool PlayerFallen => !health || health.IsDead;
        public bool IsAwayFromForest => location != 0;

        public bool Initialize(EnemyWaveController.Wave[] waves, EnemyWaveController.BossEncounter[] bosses)
        {
            player = FindFirstObjectByType<ShastraCombatController>();
            if (player)
            {
                health = player.GetComponent<CombatHealth>();
                motor = player.GetComponent<CharacterController>();
                movement = player.GetComponent<ThirdPersonController>();
                input = player.GetComponent<UnityEngine.InputSystem.PlayerInput>();
                if (movement && movement.CinemachineCameraTarget) cameraTarget = movement.CinemachineCameraTarget.transform;
            }
            if (bosses != null)
                foreach (var boss in bosses)
                    if (boss?.waveNumber == WavesPerLocation) giant = boss.phase?.PrefabAt(0);

            if (!health || !motor || !giant || waves.Length < WavesPerLocation ||
                !cavernStone || !terraceStone || !terraceGround || !mountainBackdrop || !cliffMesh || !mountainMesh)
            {
                Debug.LogError("Endless Arena requires the combat player, ten prefab waves, a milestone giant and arena materials.", this);
                return false;
            }
            for (int i = 0; i < WavesPerLocation; i++)
            {
                var wave = waves[i];
                if (wave == null || !wave.UsesPrefabs || wave.positions.Length == 0)
                {
                    Debug.LogError("Endless Arena requires at least one spawn in each of its ten wave templates.", this);
                    return false;
                }
                for (int j = 0; j < wave.positions.Length; j++)
                    if (!wave.PrefabAt(j))
                    {
                        Debug.LogError("Endless Arena wave has an unassigned enemy prefab.", this);
                        return false;
                    }
                waveCap = Mathf.Max(waveCap, wave.positions.Length);
            }

            templates = waves;
            forestEntry = player.transform.position;
            forestRotation = player.transform.rotation;
            layouts = new EndlessArenaLayout[locations.Length];
            ShuffleRotation();
            EnterLocation(rotation[0]);
            nextLocation = rotation[1];
            return true;
        }

        public IEnumerable<EnemyWaveController.Wave> PrewarmWaves()
        {
            for (int number = 1; number <= (MaxTier + 1) * WavesPerLocation; number++)
                yield return CreateWave(number);
        }

        public EnemyWaveController.Wave CreateWave(int number)
        {
            int slot = (number - 1) % WavesPerLocation;
            int tier = Mathf.Min(MaxTier, (number - 1) / WavesPerLocation);
            bool boss = IsMilestoneBossWave(number);
            var source = templates[slot];
            var reinforcements = templates[(slot + tier) % WavesPerLocation];
            int giants = boss ? (tier >= 3 ? 2 : 1) : 0;
            int count = boss ? Mathf.Min(waveCap, giants + tier) : Mathf.Min(waveCap, source.positions.Length + tier);
            var wave = new EnemyWaveController.Wave
            {
                name = boss ? (giants == 2 ? "Twin Giants" : "Arena Giant") : source.name,
                prefabs = new EnemyAI[count],
                positions = new Vector3[count],
                rotations = new Quaternion[count],
                groupSize = boss ? giants : source.groupSize,
                spawnInterval = tier == 0 && !boss ? source.spawnInterval :
                    Mathf.Max(.8f, (boss ? 4f : 2.4f) - tier * .32f)
            };
            for (int i = 0; i < count; i++)
            {
                wave.prefabs[i] = i < giants ? giant :
                    !boss && i < source.positions.Length ? source.PrefabAt(i) :
                    reinforcements.PrefabAt((i - giants) % reinforcements.positions.Length);
                if (location == 0)
                {
                    int point = (i + (boss ? source.positions.Length / 2 : 0)) % source.positions.Length;
                    var spawnTemplate = count > source.positions.Length ? templates[WavesPerLocation - 1] : source;
                    point = count > source.positions.Length ? i % spawnTemplate.positions.Length : point;
                    wave.positions[i] = spawnTemplate.positions[point];
                    wave.rotations[i] = spawnTemplate.rotations != null && point < spawnTemplate.rotations.Length
                        ? spawnTemplate.rotations[point] : Quaternion.identity;
                }
                else
                {
                    (wave.positions[i], wave.rotations[i]) = GetLocationSpawn(i);
                }
            }
            return wave;
        }

        internal static bool IsMilestoneBossWave(int number) =>
            number > WavesPerLocation && number % WavesPerLocation == 0;

        internal (Vector3 position, Quaternion rotation) GetLocationSpawn(int index)
        {
            var layout = layouts[location];
            Vector3 position = layout.Spawn(index);
            return (position, Quaternion.LookRotation(Vector3.ProjectOnPlane(layout.Entry - position, Vector3.up)));
        }

        internal bool IsGiant(EnemyAI prefab) => prefab == giant;

        public void Transfer()
        {
            EnterLocation(nextLocation);
            health.Heal(health.maximum * .2f);

            if (++rotationIndex == rotation.Length - 1)
            {
                ShuffleRotation(location);
                rotationIndex = -1;
            }
            nextLocation = rotation[rotationIndex + 1];
        }

        private void EnterLocation(int destination)
        {
            if (destination == location) return;
            layouts[location]?.SetActive(false);
            location = destination;
            if (location != 0)
            {
                layouts[location] ??= new EndlessArenaLayout(transform, location, cavernStone, terraceStone, terraceGround,
                    cliffMesh, mountainMesh, mountainBackdrop, dryTreeBark);
                layouts[location].SetActive(true);
                UpdateCeiling();
            }

            Relocate(location == 0 ? forestEntry : layouts[location].Entry,
                location == 0 ? forestRotation : Quaternion.identity);
        }

        private void ShuffleRotation(int previousLocation = -1)
        {
            for (int i = rotation.Length - 1; i > 0; i--) Swap(i, Random.Range(0, i + 1));
            if (rotation[0] == previousLocation) Swap(0, Random.Range(1, rotation.Length));
        }

        public void ConfigureEnemy(EnemyAI enemy)
        {
            var routing = enemy.GetComponent<CliffsideCombatant>();
            if (location == 0)
            {
                if (routing) routing.enabled = false;
                return;
            }
            if (!routing) routing = enemy.gameObject.AddComponent<CliffsideCombatant>();
            routing.enabled = true;
        }

        internal System.Collections.IEnumerator Travel()
        {
            portalDestination = NextLocationName;
            portalPosition = player.transform.position + player.transform.forward * 2.5f + Vector3.up * 1.4f;
            portalProgress = 0;
            restoreMovement = movement && movement.enabled;
            restoreInput = input && input.inputIsActive;
            player.GetComponent<CombatInput>()?.ClearTouch();
            if (input) input.DeactivateInput();
            if (movement) movement.enabled = false;
            ClearMovementInput();

            float entered = Time.unscaledTime;
            while (!PlayerFallen && Time.unscaledTime - entered < .9f)
            {
                portalProgress = (Time.unscaledTime - entered) / .9f;
                yield return null;
            }
            if (!PlayerFallen)
            {
                portalProgress = 1;
                yield return null;
                if (!PlayerFallen)
                {
                    Transfer();
                    float arrived = Time.unscaledTime;
                    while (!PlayerFallen && Time.unscaledTime - arrived < 1.1f)
                    {
                        portalProgress = 1 + (Time.unscaledTime - arrived) / 1.1f;
                        yield return null;
                    }
                }
            }
            EndTravel();
        }

        internal void EndTravel()
        {
            if (!IsTransferring) return;
            portalProgress = -1;
            ClearMovementInput();
            if (restoreMovement && movement) movement.enabled = true;
            if (restoreInput && input && !PlayerFallen) input.ActivateInput();
        }

        private void ClearMovementInput()
        {
            if (!player || !player.TryGetComponent<StarterAssetsInputs>(out var controls)) return;
            controls.MoveInput(Vector2.zero);
            controls.LookInput(Vector2.zero);
            controls.JumpInput(false);
            controls.SprintInput(false);
        }

        private void OnGUI()
        {
            if (!IsTransferring || Event.current.type != EventType.Repaint) return;
            GUI.depth = -900;
            float approach = Mathf.Clamp01(portalProgress);
            float reveal = Mathf.Clamp01(portalProgress - 1);
            var screen = new Vector2(Screen.width, Screen.height);
            var center = screen * .5f;
            var view = Camera.main;
            if (portalProgress < 1 && view)
            {
                var point = view.WorldToScreenPoint(portalPosition);
                if (point.z > 0)
                    center = Vector2.Lerp(new Vector2(point.x, screen.y - point.y), center, approach);
            }
            float cover = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, 1, approach)) * (1 - reveal);
            var previous = GUI.color;
            GUI.color = new Color(.035f, .018f, .09f, cover);
            GUI.DrawTexture(new Rect(0, 0, screen.x, screen.y), Texture2D.whiteTexture);

            if (!portalTexture) portalTexture = CreatePortalTexture();
            float size = Mathf.Lerp(screen.y * .2f, screen.magnitude * 1.5f, approach * approach);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Time.unscaledTime * 105, center);
            GUI.color = new Color(.78f, .62f, 1f, (1 - reveal) * Mathf.SmoothStep(0, 1, approach * 4));
            GUI.DrawTexture(new Rect(center.x - size / 2, center.y - size / 2, size, size), portalTexture);
            GUI.matrix = matrix;
            if (portalProgress >= 1)
            {
                var title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.height / 18, 24, 62) };
                GUI.color = new Color(1f, .86f, .6f, Mathf.Sin(reveal * Mathf.PI));
                GUI.Label(new Rect(0, screen.y * .22f, screen.x, title.fontSize * 2), portalDestination, title);
            }
            GUI.color = previous;
        }

        private static Texture2D CreatePortalTexture()
        {
            const int size = 192;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2((x + .5f) * 2 / size - 1, (y + .5f) * 2 / size - 1);
                float radius = point.magnitude;
                float angle = Mathf.Atan2(point.y, point.x);
                float ring = Mathf.Exp(-Mathf.Pow((radius - .65f) * 14, 2));
                float streak = Mathf.Pow(.5f + .5f * Mathf.Sin(angle * 9 + radius * 33), 3);
                float falloff = Mathf.Clamp01((1 - radius) * 5);
                pixels[y * size + x] = new Color(.43f + ring * .57f, .28f + ring * .59f, 1,
                    Mathf.Clamp01(ring * .85f + streak * .55f) * falloff);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void UpdateCeiling()
        {
            if (location == 1) layouts?[location]?.SetCeilingVisible(!movement || !movement.FixedViewHeading.HasValue);
        }

        private void LateUpdate() => UpdateCeiling();

        private void Update()
        {
            if (IsTransferring || location == 0 || PlayerFallen) return;
            var layout = layouts[location];
            if (player.transform.position.y >= layout.FallHeight) return;
            Relocate(layout.Entry, Quaternion.identity);
            health.ApplyDamage(health.maximum * .25f);
        }

        private void Relocate(Vector3 position, Quaternion rotation)
        {
            var target = player.transform;
            Vector3 delta = position - target.position;
            bool motorEnabled = motor.enabled;
            motor.enabled = false;
            target.SetPositionAndRotation(position, rotation);
            motor.enabled = motorEnabled;
            Physics.SyncTransforms();
            CinemachineCore.OnTargetObjectWarped(target, delta);
            if (cameraTarget && cameraTarget != target) CinemachineCore.OnTargetObjectWarped(cameraTarget, delta);
        }

        private void Swap(int a, int b) => (rotation[a], rotation[b]) = (rotation[b], rotation[a]);

        private void OnDestroy()
        {
            EndTravel();
            if (portalTexture) Destroy(portalTexture);
            if (layouts == null) return;
            foreach (var layout in layouts) layout?.Dispose();
        }
    }
}
