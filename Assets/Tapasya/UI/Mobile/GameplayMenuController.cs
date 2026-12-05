using StarterAssets;
using Tapasya.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Tapasya.UI
{
    public sealed class GameplayMenuController : MonoBehaviour
    {
        private ShastraMobileHUD hud;
        private CombatHealth health;
        private Tapasya.NPC.ChildhoodStoryScene childhood;
        private ThirdPersonController motor;
        private GameplayCameraView cameraView;
        private VisualElement view, overlay, controls;
        private Button pause, resume, restart, mainMenu, techTree, cameraSwitch;
        private int techTreeClosedFrame = -1;
        private Label title, description, status;
        private bool opened, dead, loading, motorEnabled, inputEnabled;
        private float previousScale, deathTime;
        private CursorLockMode previousLock;
        private bool previousCursor;

        private void OnEnable()
        {
            var source = GetComponent<ShastraMobileHUD>();
            if (source && source.combatInput && source.playerInput) Initialize(source);
        }

        public void Initialize(ShastraMobileHUD source)
        {
            if (view != null) return;
            hud = source;
            health = hud.combatInput.GetComponent<CombatHealth>();
            motor = hud.combatInput.GetComponent<ThirdPersonController>();
            var root = GetComponent<UIDocument>().rootVisualElement;
            Tapasya.Audio.AudioMenu.Bind(root);
            controls = root.Q("safeArea");
            view = root.Q("gameplayMenu");
            if (view == null)
            {
                Debug.LogError("Gameplay menu is missing from the assigned UI layout.", this);
                return;
            }
            opened = dead = loading = false;
            overlay = view.Q("menuOverlay");
            pause = view.Q<Button>("pauseButton");
            resume = view.Q<Button>("resumeButton");
            restart = view.Q<Button>("restartButton");
            mainMenu = view.Q<Button>("mainMenuButton");
            techTree = view.Q<Button>("techTreeButton");
            cameraSwitch = view.Q<Button>("cameraSwitchButton");
            if (cameraSwitch != null)
            {
                foreach (var candidate in FindObjectsByType<GameplayCameraView>(FindObjectsSortMode.None))
                {
                    if (candidate.gameObject.scene != gameObject.scene) continue;
                    cameraView = candidate;
                    break;
                }
                cameraSwitch.clicked += SwitchCamera;
            }
            title = view.Q<Label>("menuTitle");
            description = view.Q<Label>("menuDescription");
            status = view.Q<Label>("menuStatus");
            overlay.AddToClassList("hidden");
            pause.RemoveFromClassList("hidden");
            resume.SetEnabled(true);
            restart.SetEnabled(true);
            mainMenu.SetEnabled(true);
            pause.clicked += Pause;
            resume.clicked += Resume;
            restart.clicked += Restart;
            mainMenu.clicked += MainMenu;
            if (techTree != null) techTree.clicked += OpenTechTree;
        }
        private void Update()
        {
            if (view == null || loading) return;
            if (!childhood && gameObject.scene.name == "Chapter1JamadagnisAshram")
                childhood = FindFirstObjectByType<Tapasya.NPC.ChildhoodStoryScene>();
            if (childhood && (childhood.InCinematic || (health.IsDead && childhood.HandlesDefeat))) return;
            if (hud.MissionsOpen || Time.frameCount == hud.MissionsClosedFrame) return;
            // The modal owns Back/Start while open. Do not also resume the arena on that frame.
            if (Tapasya.TechTree.TechTreeOverlay.IsOpen || Time.frameCount == techTreeClosedFrame || GameSettingsOverlay.IsOpen || Time.frameCount == GameSettingsOverlay.ClosedFrame) return;
            if (health.IsDead)
            {
                if (!dead)
                {
                    dead = true;
                    deathTime = Time.unscaledTime;
                    hud.ReleaseAll();
                    pause.AddToClassList("hidden");
                }
                // Let the death ragdoll settle before freezing the arena.
                if (Time.unscaledTime - deathTime >= .8f && (!opened || !resume.ClassListContains("hidden"))) Open(true);
                return;
            }
            if ((Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) ||
                (Gamepad.current?.startButton.wasPressedThisFrame ?? false))
            {
                if (opened) Resume(); else Pause();
            }
            if (opened) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        private EnemyWaveController arenaWaves;
        private bool ArenaTransitionActive
        {
            get
            {
                if (!arenaWaves && gameObject.scene.name == ArenaWarmup.SceneName)
                    arenaWaves = FindFirstObjectByType<EnemyWaveController>();
                return arenaWaves && arenaWaves.IsTransferring;
            }
        }

        public void Pause() { if (!ArenaTransitionActive && !ArenaWarmup.Blocks(gameObject) && health && !health.IsDead && !opened && !(childhood && childhood.InCinematic)) Open(false); }
        public void OpenTechTree()
        {
            if (loading || ArenaTransitionActive || ArenaWarmup.Blocks(gameObject) || !health || health.IsDead) return;
            Pause();
            Tapasya.TechTree.TechTreeOverlay.Show(GetComponent<UIDocument>().rootVisualElement,
                () => { if (this && isActiveAndEnabled) { techTreeClosedFrame = Time.frameCount; techTree?.Focus(); } }, combat: hud.combatInput.GetComponent<ShastraCombatController>());
        }
        private void Open(bool death)
        {
            if (!opened)
            {
                Tapasya.Combat.HeavyImpact.Release();
                previousScale = Time.timeScale;
                previousLock = Cursor.lockState;
                previousCursor = Cursor.visible;
                motorEnabled = motor && motor.enabled;
                inputEnabled = hud.playerInput.enabled;
                hud.ReleaseAll();
                hud.movementInput.MoveInput(Vector2.zero);
                hud.movementInput.LookInput(Vector2.zero);
                hud.movementInput.JumpInput(false);
                hud.movementInput.SprintInput(false);
                hud.playerInput.enabled = false;
                if (motor) motor.enabled = false;
                opened = true;
            }
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            controls?.AddToClassList("hidden");
            pause.AddToClassList("hidden");
            overlay.RemoveFromClassList("hidden");
            resume.EnableInClassList("hidden", death);
            techTree?.EnableInClassList("hidden", death);
            if (cameraSwitch != null)
            {
                cameraSwitch.EnableInClassList("hidden", death || !cameraView || !cameraView.CanSwitchView);
                UpdateCameraSwitchLabel();
            }
            title.text = death ? "YOU HAVE FALLEN" : "PAUSED";
            description.text = death ? "Rise again and begin a new run." : "Take a breath. Your battle will wait.";
            status.text = death ? "Restart begins a fresh run." : "ESC / START to resume";
            (death ? restart : resume).Focus();
        }

        private void SwitchCamera()
        {
            if (opened && !dead && !loading && cameraView && cameraView.TrySwitchView())
                UpdateCameraSwitchLabel();
        }

        private void UpdateCameraSwitchLabel()
        {
            if (cameraView)
                cameraSwitch.text = cameraView.IsIsometric ? "Switch to Third Person" : "Switch to Isometric";
        }

        public void Resume()
        {
            if (Tapasya.TechTree.TechTreeOverlay.IsOpen || GameSettingsOverlay.IsOpen) return;
            if (!opened || dead || loading) return;
            Restore();
            overlay.AddToClassList("hidden");
            pause.RemoveFromClassList("hidden");
            controls?.RemoveFromClassList("hidden");
        }
        private void Restore()
        {
            if (!opened) return;
            Time.timeScale = previousScale;
            if (hud && hud.playerInput) hud.playerInput.enabled = inputEnabled;
            if (motor && !dead) motor.enabled = motorEnabled;
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursor;
            opened = false;
        }
        public void Restart() => Load(SceneManager.GetActiveScene().name);
        public void MainMenu() => Load("MainMenu");
        private AsyncOperation sceneLoad;

        private void Load(string scene)
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded(scene)) { status.text = "Scene unavailable: " + scene; return; }
            loading = true;
            if (!opened) Open(dead);
            resume.SetEnabled(false);
            restart.SetEnabled(false);
            mainMenu.SetEnabled(false);
            cameraSwitch?.SetEnabled(false);
            status.text = scene == "MainMenu" ? "Returning to Main Menu…" : "Restarting the arena…";
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            try
            {
                sceneLoad = SceneManager.LoadSceneAsync(scene);
                loadingArena = scene == ArenaWarmup.SceneName;
                if (sceneLoad == null)
                    throw new System.InvalidOperationException("Scene loading did not start.");
            }
            catch (System.Exception exception)
            {
                loading = false;
                resume.SetEnabled(true);
                restart.SetEnabled(true);
                mainMenu.SetEnabled(true);
                cameraSwitch?.SetEnabled(true);
                status.text = "Could not load the scene. Please try again.";
                Debug.LogException(exception, this);
            }
        }
        private bool loadingArena;
        private void OnGUI()
        {
            if (loading && sceneLoad != null)
            {
                float progress = Mathf.Clamp01(sceneLoad.progress / .9f) * (loadingArena ? .65f : 1f);
                ArenaWarmup.DrawLoadingScreen(status.text, progress);
            }
        }

        private void OnApplicationFocus(bool focused) { if (!Application.isEditor && !focused && view != null) Pause(); }
        private void OnApplicationPause(bool paused) { if (!Application.isEditor && paused && view != null) Pause(); }
        private void OnDisable()
        {
            if (loading)
            {
                Time.timeScale = 1;
                opened = false;
            }
            else Restore();
            if (view == null) return;
            pause.clicked -= Pause;
            resume.clicked -= Resume;
            restart.clicked -= Restart;
            mainMenu.clicked -= MainMenu;
            if (techTree != null) techTree.clicked -= OpenTechTree;
            if (cameraSwitch != null) cameraSwitch.clicked -= SwitchCamera;
            controls?.RemoveFromClassList("hidden");
            overlay.AddToClassList("hidden");
            pause.RemoveFromClassList("hidden");
            view = null;
        }
    }
}
