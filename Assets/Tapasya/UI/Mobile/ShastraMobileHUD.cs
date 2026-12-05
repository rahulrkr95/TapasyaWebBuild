using System;
using System.Collections.Generic;
using StarterAssets;
using Tapasya.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ShastraMobileHUD : MonoBehaviour
    {
        public StarterAssetsInputs movementInput;
        public CombatInput combatInput;
        public PlayerInput playerInput;
        public bool showPropControls;
        [Min(1)] public float movePadRadius = 90;
        [Min(0)] public float lookPadSensitivity = .2f;
        private Tapasya.NPC.NpcInteractor storyInteractor;
        private Tapasya.NPC.ChapterOneQuests journal;
        private Button missionToggle;
        private VisualElement missionBody;
        private bool missionsOpen;
        private string missionSnapshot;
        public bool MissionsOpen => missionsOpen;
        public int MissionsClosedFrame { get; private set; } = -1;
        private Button missionClose;
        private void ToggleMissions()
        {
            if (missionsOpen) { CloseMissions(); return; }
            if (Time.timeScale <= 0 || (storyInteractor && storyInteractor.IsTalking)) return;
            var menu = GetComponent<GameplayMenuController>();
            if (!menu) return;
            menu.Pause();
            missionsOpen = true;
            root.Q("menuOverlay")?.AddToClassList("hidden");
            missionBody.BringToFront();
            missionBody.EnableInClassList("mission-closed", !missionsOpen);
            missionClose?.Focus();
        }
        private void CloseMissions()
        {
            if (!missionsOpen) return;
            missionsOpen = false;
            MissionsClosedFrame = Time.frameCount;
            missionBody?.AddToClassList("mission-closed");
            GetComponent<GameplayMenuController>()?.Resume();
        }
        private void UpdateMissions()
        {
            if (!journal || missionToggle == null) return;
            string snapshot = journal.ObjectiveText;
            foreach (var entry in journal.chapter.quests)
                foreach (var objective in entry.objectives) snapshot += "|" + journal.Count(objective.id);
            if (snapshot == missionSnapshot) return;
            missionSnapshot = snapshot;
            root.Q<Label>("missionTitle").text = journal.chapter.title;
            var list = root.Q("missionObjectives");
            list.Clear();
            foreach (var quest in journal.chapter.quests)
            {
                var heading = new Label((journal.IsComplete(quest.id) ? "✓  " : journal.IsActive(quest.id) ? "•  " : "LOCKED  ") + quest.title);
                heading.AddToClassList("mission-quest-heading");
                list.Add(heading);
                foreach (var objective in quest.objectives)
                {
                    int count = Mathf.Min(journal.Count(objective.id), objective.requiredCount);
                    var label = new Label($"{(count >= objective.requiredCount ? "✓" : "•")}  {objective.description}  {count}/{objective.requiredCount}");
                    label.AddToClassList("mission-objective");
                    label.EnableInClassList("complete", count >= objective.requiredCount);
                    list.Add(label);
                }
            }
        }
        private bool lookTouch, appliedTouchLook;
        public bool IsTouchLooking => lookTouch;
        private VisualElement root, safeArea;
        private readonly List<TouchControl> controls = new List<TouchControl>();
        private TouchControl swipeControl;
        private VisualElement controlsRoot;
        private static readonly string[] AbilityNames = { "lightButton", "heavyButton", "dodgeButton", "blockButton" };
        private bool movementTouch, sprintLocked;
        private VisualElement movePad, sprintButton;
        private Vector2 sprintDirection;
        public const float SprintRadiusMultiplier = 2.5f;
        private Label sprintLabel;
        private InputAction physicalMove;
        private float JoystickRadius => Mathf.Max(1, Mathf.Min(movePadRadius, movePad.resolvedStyle.width * .38f));
        private Vector2 look;
        private Rect lastSafeArea;
        private Vector2Int lastSize;
        private bool bound;
        private ShastraCombatController combat;
        private VisualElement healthFill, devotionFill;
        private Label healthText, devotionText, combatStatus;
        private float displayedHealth;
        private int lastHealth = -1, lastMaximum = -1, lastDevotion = -1, lastMaximumDevotion = -1;
        private Label flowRank, flowChain, flowFeat, devotionFeedback;
        private VisualElement flowFill, chainFill;
        private int lastStatus = -1;
        private string lastMove, lastSequence;
        private readonly Dictionary<string, CombatIcon> abilityIcons = new Dictionary<string, CombatIcon>();
        private readonly Dictionary<string, VisualElement> abilities = new Dictionary<string, VisualElement>();
        public bool ContainsScreenPoint(Vector2 screenPosition)
        {
            if (!bound || root?.panel == null) return false;
            var point = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            var missionPanel = root.Q("missionJournal");
            if (missionPanel != null && missionPanel.worldBound.Contains(point)) return true;
            if (GetComponent<CombatAbilityHUD>() is CombatAbilityHUD extra && extra.Contains(point)) return true;
            foreach (var control in controls)
                if (control != swipeControl && control.Contains(point)) return true;
            return false;
        }
        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            // Fill the panel; an absolute-only UXML tree otherwise has no intrinsic height.
            root.style.position = Position.Absolute;
            root.style.left = root.style.right = root.style.top = root.style.bottom = 0;
            // The Starter Assets mobile theme has no text font; use Unity's bundled runtime font.
            root.style.unityFontDefinition = FontDefinition.FromFont(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            safeArea = root.Q("safeArea");
            root.pickingMode = PickingMode.Ignore;
            var pauseLabel = root.Q<Button>("pauseButton");
            if (pauseLabel != null) pauseLabel.text = "II";
            if (!movementInput || !combatInput || !playerInput || safeArea == null) return;
            combat = combatInput.GetComponent<ShastraCombatController>();
            missionToggle = root.Q<Button>("missionToggle");
            missionBody = root.Q("missionBody");
            storyInteractor = combatInput.GetComponent<Tapasya.NPC.NpcInteractor>();
            journal = storyInteractor ? storyInteractor.journal : null;
            if (missionToggle != null && missionBody != null)
            {
                missionToggle.clicked += ToggleMissions;
                root.Q("gameplayRoot").Add(missionBody);
                missionClose = missionBody.Q<Button>("missionClose");
                if (missionClose != null) missionClose.clicked += CloseMissions;
                missionBody.EnableInClassList("mission-closed", !missionsOpen);
                missionToggle.text = "MISSIONS";
                if (storyInteractor) storyInteractor.MissionJournalVisible = true;
                missionSnapshot = null;
            }
            healthFill = root.Q("healthFill"); healthText = root.Q<Label>("healthText"); combatStatus = root.Q<Label>("combatStatus");
            flowRank = root.Q<Label>("flowRank"); flowChain = root.Q<Label>("flowChain"); flowFeat = root.Q<Label>("flowFeat"); devotionFeedback = root.Q<Label>("devotionFeedback");
            flowFill = root.Q("flowFill"); chainFill = root.Q("chainFill");
            devotionFill = root.Q("devotionFill"); devotionText = root.Q<Label>("devotionText");
            displayedHealth = combat.GetComponent<CombatHealth>().maximum;
            movePad = root.Q("movePad"); sprintButton = root.Q("sprintButton"); sprintLabel = root.Q<Label>("sprintLabel");
            physicalMove = playerInput.actions.FindAction("Player/Move");
            sprintButton.style.visibility = Visibility.Hidden;
            sprintButton.BringToFront();
            root.Q("dodgeButton").style.display = DisplayStyle.Flex;
            foreach (var name in AbilityNames)
                if (root.Q(name) is VisualElement ability) abilities[name] = ability;
            foreach (var pair in abilities) abilityIcons[pair.Key] = pair.Value.Q<CombatIcon>();
            UpdateChapterTargetButton();
            if (controlsRoot != root)
            {
                foreach (var control in controls) control.Dispose();
                controls.Clear();
                controlsRoot = root;
                controls.Add(new TouchControl(movePad, root.Q("moveThumb"), MoveJoystick,
                    () => { movementTouch = true; movementInput.analogMovement = true; SetSprintLock(false); },
                    () => movementTouch = false, () => combatInput.AcceptsTouch, 1, () => JoystickRadius,
                    () => SetSprintLock(false)));
                swipeControl = new TouchControl(root.Q("lookPad"), null, delta => look += delta,
                    () => lookTouch = true,
                    () => { lookTouch = false; appliedTouchLook = false; movementInput.LookInput(Vector2.zero); },
                    () => combatInput.AcceptsTouch, 2, cancelled: () => look = Vector2.zero);
                controls.Add(swipeControl);
                Button("lightButton", () => combatInput.Simple?.TouchMelee(true), () => combatInput.Simple?.TouchMelee(false));
                Button("heavyButton", () => combatInput.Simple?.TouchAstra(true), () => combatInput.Simple?.TouchAstra(false), () => combatInput.Simple?.CancelCastPress());
                if (root.Q("castButton") != null) Button("castButton", combatInput.TouchCast, null);
                Button("targetButton", () => combatInput.GetComponent<CombatTargeting>()?.SwitchTarget(), null);
                Button("dodgeButton", combatInput.TouchDodge, null);
                Button("jumpButton", () => combat.RequestJump(), () => movementInput.JumpInput(false));
                Button("weaponButton", () => combatInput.Simple?.ClearCombo(), null);
                Button("interactButton", combatInput.TouchInteract, null);
                Button("blockButton", () => combatInput.TouchBlock(true), () => combatInput.TouchBlock(false));
                Button("bowButton", () => combat.Bow?.ToggleAim(), null);
                Button("shootButton", () => combatInput.Simple?.TouchBow(true), () => combatInput.Simple?.TouchBow(false), () => combatInput.Simple?.CancelBowPress());
                Button("sprintButton", () => SetSprintLock(false), null);
            }
            else foreach (var control in controls) control.Bind();
            root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            bound = true; UpdateSafeArea();
            var oldAbilities = GetComponent<CombatAbilityHUD>();
            if (oldAbilities) oldAbilities.enabled = false;
            var menus = GetComponent<GameplayMenuController>();
            if (menus)
            {
                if (menus.isActiveAndEnabled) menus.Initialize(this);
            }
            else Debug.LogError("Attach a GameplayMenuController to the HUD in the scene.", this);
        }
        private void Button(string name, Action press, Action release, Action cancel = null)
        {
            if (root.Q(name) is VisualElement button)
                controls.Add(new TouchControl(button, null, null, press, release, () => combatInput.AcceptsTouch, cancelled: cancel));
        }

        private void UpdateChapterTargetButton()
        {
            if (combat.AxeCombatAvailable) return;
            if (root.Q("targetButton") is VisualElement target)
            {
                var targeting = combatInput.GetComponent<CombatTargeting>();
                target.style.display = combat.BowCombatAvailable && targeting && targeting.CanSwitchTarget
                    ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
        private void SetSprintLock(bool locked)
        {
            sprintLocked = locked && combatInput.AcceptsTouch && !combat.LocksMovement;
            movementInput.SprintInput(sprintLocked);
            if (!movementTouch)
            {
                if (!sprintLocked) StopTouchMovement();
                else movementInput.MoveInput(sprintDirection);
            }
            sprintButton.EnableInClassList("locked", sprintLocked);
            movePad.EnableInClassList("sprinting", sprintLocked);
            sprintLabel.text = sprintLocked ? "STOP" : "SPRINT";
            if (!sprintLocked) sprintButton.style.visibility = Visibility.Hidden;
        }
        private void StopTouchMovement()
        {
            movementInput.GetComponent<StarterCombatMovementAdapter>()?.ClearMovementInput();
            movementInput.MoveInput(Vector2.zero); movementInput.SprintInput(false);
        }
        private void MoveJoystick(Vector2 direction)
        {
            if (combat.LocksMovement || !movementTouch)
            {
                SetSprintLock(sprintLocked && !combat.LocksMovement);
                if (!sprintLocked) movementInput.MoveInput(Vector2.zero);
                return;
            }

            float magnitude = direction.magnitude;
            if (magnitude < .85f && sprintLocked) SetSprintLock(false);
            if (magnitude > 0)
            {
                sprintDirection = direction / magnitude;
                var center = movePad.layout.position + movePad.contentRect.center;
                float radius = JoystickRadius * SprintRadiusMultiplier;
                sprintButton.style.left = center.x + sprintDirection.x * radius;
                sprintButton.style.top = center.y - sprintDirection.y * radius;
                sprintButton.style.visibility = Visibility.Visible;
                if (magnitude >= SprintRadiusMultiplier && !sprintLocked) SetSprintLock(true);
            }
            else sprintButton.style.visibility = Visibility.Hidden;

            movementInput.MoveInput(Vector2.ClampMagnitude(direction, 1));
            movementInput.SprintInput(sprintLocked);
        }
        private void OnGeometryChanged(GeometryChangedEvent evt) { UpdateSafeArea(); }
        private void UpdateSafeArea()
        {
            if (safeArea == null || root.resolvedStyle.width <= 0 || root.resolvedStyle.height <= 0) return;
            Rect area = Screen.safeArea;
            float sx = root.resolvedStyle.width / Mathf.Max(1, Screen.width), sy = root.resolvedStyle.height / Mathf.Max(1, Screen.height);
            // Safe-area insets depend on the current device and orientation.
            safeArea.style.left = area.xMin * sx; safeArea.style.right = (Screen.width - area.xMax) * sx;
            safeArea.style.top = (Screen.height - area.yMax) * sy; safeArea.style.bottom = area.yMin * sy;
            safeArea.EnableInClassList("compact", area.width * sx < 700);
            lastSafeArea = area; lastSize = new Vector2Int(Screen.width, Screen.height);
        }
        private void Update()
        {
            if (!bound) return;
            UpdateChapterTargetButton();
            UpdateFeedback();
            UpdateMissions();
            if (missionsOpen && ((Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) || (Gamepad.current?.startButton.wasPressedThisFrame ?? false))) CloseMissions();
            root.Q("targetButton")?.EnableInClassList("active", combatInput.GetComponent<CombatTargeting>()?.Target != null);
            var bow = combat.Bow; var aim = root.Q<Label>("bowAim");
            var propInteraction = combat.Props;
            bool objectMode = propInteraction && (propInteraction.Held || propInteraction.IsThrowing);
            var bowButton = root.Q("bowButton");
            if (bowButton != null) bowButton.style.display = objectMode && showPropControls ? DisplayStyle.Flex : DisplayStyle.None;
            var bowIcon = bowButton?.Q<CombatIcon>();
            if (bowIcon != null)
            {
                string symbol = objectMode ? "throw" : bow && bow.FireArrow ? "bow-fire" : "bow";
                if (bowIcon.Symbol != symbol) bowIcon.Symbol = symbol;
                bowIcon.Progress = objectMode ? (propInteraction.CurrentPhase == PlayerPropInteraction.Phase.Aiming ? 1 : 0) : 0;
                bowButton.EnableInClassList("active", objectMode ? propInteraction.IsAiming : bow && bow.IsActive);
                var label = bowButton.Q<Label>("bowLabel");
                string text = objectMode ? (propInteraction.IsAiming ? "AIMING" : "AIM THROW") : bow && bow.CurrentPhase == BowCombat.Phase.Aiming ? "AIMING" : "AIM";
                if (label != null && label.text != text) label.text = text;
            }
            bool shooting = objectMode ? propInteraction.ThrowRequested : bow && bow.ShotRequested;
            bowButton?.SetEnabled(objectMode ? propInteraction.IsAiming || propInteraction.CanBeginAim : bow && (bow.IsActive || combat.CanBeginRanged));
            var shootButton = root.Q("shootButton");
            bool aiming = objectMode ? propInteraction.CurrentPhase == PlayerPropInteraction.Phase.Aiming : bow && bow.CurrentPhase == BowCombat.Phase.Aiming;
            if (shootButton != null) shootButton.style.display = (objectMode ? aiming && showPropControls : combat.BowCombatAvailable) ? DisplayStyle.Flex : DisplayStyle.None;
            shootButton?.SetEnabled(objectMode ? aiming && !shooting : bow && combat.BowCombatAvailable);
            shootButton?.EnableInClassList("active", shooting);
            var shootLabel = shootButton?.Q<Label>("shootLabel");
            if (shootLabel != null) shootLabel.text = bow && bow.IsKalastambhanastra ? BowArrowImpact.KalastambhanastraName : bow && combatInput.Simple && combatInput.Simple.BowCharge > 0 ? bow.ChargeLabel(combatInput.Simple.BowCharge) : objectMode ? (shooting ? "THROWING" : "THROW") : shooting ? "SHOOTING" : bow && bow.FireArrow ? "FIRE ARROW" : "SHOOT";
            var shootIcon = shootButton?.Q<CombatIcon>();
            if (shootIcon != null) { string symbol = objectMode ? "throw" : bow && bow.FireArrow ? "bow-fire" : "bow"; if (shootIcon.Symbol != symbol) shootIcon.Symbol = symbol; }
            if (aim != null)
                aim.style.display = objectMode && (propInteraction.IsAiming || propInteraction.IsThrowing)
                    ? DisplayStyle.Flex : DisplayStyle.None;
            if (lastSafeArea != Screen.safeArea || lastSize != new Vector2Int(Screen.width, Screen.height)) UpdateSafeArea();
            if (!combatInput.AcceptsTouch) { ReleaseAll(); return; }
            if (sprintLocked && combat.LocksMovement) SetSprintLock(false);
            if (sprintLocked && physicalMove != null && physicalMove.WasPerformedThisFrame() && physicalMove.ReadValue<Vector2>().sqrMagnitude > .01f)
            {
                var direction = physicalMove.ReadValue<Vector2>();
                SetSprintLock(false);
                movementInput.MoveInput(direction);
                movementInput.SprintInput(playerInput.actions.FindAction("Player/Sprint")?.IsPressed() == true);
            }
            if (lookTouch || look != Vector2.zero)
            {
                float timeScale = playerInput.currentControlScheme == "KeyboardMouse"
                    ? 1 : 1 / Mathf.Max(.0001f, Time.deltaTime);
                movementInput.LookInput(look * lookPadSensitivity * timeScale);
                look = Vector2.zero;
                appliedTouchLook = true;
            }
            else if (appliedTouchLook)
            {
                movementInput.LookInput(Vector2.zero);
                appliedTouchLook = false;
            }
        }
        private void UpdateFeedback()
        {
            if (!combat || !combat.Health) return;
            var astra = combatInput.GetComponent<AstraComboInput>();
            var castButton = root.Q("castButton");
            if (castButton != null)
            {
                castButton.style.display = DisplayStyle.None;
                castButton.SetEnabled(combatInput.AcceptsTouch && !combat.Health.IsDead);
                castButton.EnableInClassList("active", astra && astra.HasValidSequence);
            }
            var astraSequence = root.Q<Label>("astraSequence");
            if (astraSequence != null)
            {
                astraSequence.style.display = combat.AstrasAvailable ? DisplayStyle.Flex : DisplayStyle.None;
                var simple = combatInput.Simple;
                astraSequence.text = !simple ? "" :
                    simple.CastPending ? "QUEUED: " + simple.Feedback :
                    simple.Sequence.Length > 0 ? "COMBO: " + simple.Sequence :
                    simple.Feedback == SimpleCombatControls.BhookampRequiresUnarmed ? simple.Feedback :
                    "P=MELEE B=BOW C=ASTRA | " + string.Join(" / ", SimpleCombatControls.ComboRecipes);
            }
            var props = combat.Props;
            if (root.Q("interactButton") is VisualElement interact)
            {
                interact.style.display = showPropControls ? DisplayStyle.Flex : DisplayStyle.None;
                interact.Q<Label>("interactLabel").text = props && props.IsPendingPickup ? "PICKING UP" : props && props.Held ? "HOLDING" : "PICK UP";
                interact.SetEnabled(props && !props.Held && !props.IsThrowing && !props.IsPendingPickup);
                interact.EnableInClassList("unavailable", !props || (!props.Held && !props.Nearest()) || props.IsThrowing || combat.IsBusy);
            }
            root.Q("jumpButton").style.display = DisplayStyle.Flex;
            foreach (var name in new[] { "lightButton", "blockButton" })
                if (root.Q(name) != null) root.Q(name).style.display = DisplayStyle.Flex;
            if (root.Q("heavyButton") is VisualElement heavy) heavy.style.display = DisplayStyle.Flex;
            var meleeIcon = root.Q("lightButton")?.Q<CombatIcon>();
            if (meleeIcon != null) meleeIcon.Symbol = combat.IsUnarmed ? "fist" : "axe";
            var meleeText = root.Q("lightButton")?.Q<Label>();
            if (meleeText != null) meleeText.text = "ATTACK";
            if (root.Q<Label>("comboGuide") is Label comboGuide)
                comboGuide.text = combat.IsUnarmed ? "UNARMED: TAP COMBO / HOLD RISING STRIKE / AIR HOLD DIVE" : "PARASHU: TAP / HOLD · GUARD ON + ATTACK: THROW / RECALL";
            if (combatInput.Simple)
            {
                var magicText = root.Q("heavyButton")?.Q<Label>();
                if (magicText != null) magicText.text = "CAST";
            }
            displayedHealth = Mathf.MoveTowards(displayedHealth, combat.Health.Current, Time.unscaledDeltaTime * 100);
            if (healthFill != null) healthFill.style.width = Length.Percent(100 * displayedHealth / Mathf.Max(1, combat.Health.maximum));
            int current = Mathf.CeilToInt(combat.Health.Current), maximum = Mathf.CeilToInt(combat.Health.maximum);
            if (healthText != null && (current != lastHealth || maximum != lastMaximum))
            { healthText.text = $"{current} / {maximum}"; lastHealth = current; lastMaximum = maximum; }
            if (devotionFill != null) devotionFill.style.width = Length.Percent(100 * combat.Devotion.Current / Mathf.Max(1, combat.Devotion.maximum));
            int devotion = Mathf.CeilToInt(combat.Devotion.Current), maximumDevotion = Mathf.CeilToInt(combat.Devotion.maximum);
            if (devotionText != null && (devotion != lastDevotion || maximumDevotion != lastMaximumDevotion))
            { devotionText.text = $"{devotion} / {maximumDevotion}"; lastDevotion = devotion; lastMaximumDevotion = maximumDevotion; }
            var flow = combat.Devotion;
            if (flowRank != null) flowRank.text = flow.RankName;
            if (flowChain != null) flowChain.text = flow.Hits > 0 ? $"{flow.Hits} HITS  ·  {flow.ChainScore} STYLE" : "Build your offering";
            if (flowFeat != null) flowFeat.text = flow.LastFeat;
            if (devotionFeedback != null) devotionFeedback.text = flow.Feedback;
            if (flowFill != null) flowFill.style.width = Length.Percent(flow.RankProgress * 100);
            if (chainFill != null) chainFill.style.width = Length.Percent(flow.ChainRemaining * 100);
            int status = combat.Health.IsDead ? 0 : combat.IsBusy && combat.ActiveMoveName == "Dodge" ? 1
                : !combat.AxeCombatAvailable ? combat.BowCombatAvailable ? 7 : 6
                : combat.IsBusy ? 2 : combat.IsBlocking ? 3 : !combat.CanAffordLight ? 4 : 5;
            if (combatStatus != null && (status != lastStatus || (status == 2 && (lastMove != combat.ActiveMoveName || lastSequence != combat.AttackSequence))))
            {
                combatStatus.text = status == 0 ? "Fallen" : status == 1 ? "Rolling" : status == 2 ? combat.AttackSequence + " · " + combat.ActiveMoveName : status == 3 ? "Guard raised · timed BLOCK parries and counters" : status == 4 ? "Earn Devotion with stylish kills" : status == 6 ? "Complete your brothers' training to earn the bow" : status == 7 ? "Tap Shoot for a quick shot · Hold and release for a charged shot" : "Free melee · Stylish kills grant Devotion · Aim + move toward airborne foes";
                lastStatus = status; lastMove = combat.ActiveMoveName; lastSequence = combat.AttackSequence;
            }
            foreach (var pair in abilities)
            {
                bool active = pair.Key == "blockButton" ? combatInput.GuardToggled : pair.Key == "dodgeButton" ? combat.IsDodging : pair.Key == "lightButton" ? combat.ActiveMoveName.IndexOf("light", StringComparison.OrdinalIgnoreCase) >= 0 : combat.ActiveTapasya || combat.ActiveMoveName.IndexOf("heavy", StringComparison.OrdinalIgnoreCase) >= 0;
                bool unavailable = combat.Health.IsDead || (pair.Key == "dodgeButton" && combat.IsDodging) || (pair.Key == "lightButton" && !combat.CanAffordLight);
                if (pair.Key == "dodgeButton") pair.Value.SetEnabled(!combat.IsDodging && !combat.Health.IsDead);
                pair.Value.EnableInClassList("active", active); pair.Value.EnableInClassList("unavailable", unavailable);
                var icon = abilityIcons[pair.Key]; if (icon != null) icon.Progress = pair.Key == "dodgeButton" && active ? combat.ActionProgress : 0;
            }
        }
        public void ReleaseAll()
        {
            sprintLocked = false; movementTouch = false;
            foreach (var control in controls) control.Release(true);
            if (movementInput)
            {
                StopTouchMovement(); movementInput.LookInput(Vector2.zero);
                movementInput.SprintInput(false); movementInput.JumpInput(false);
            }
            sprintButton?.RemoveFromClassList("locked"); movePad?.RemoveFromClassList("sprinting");
            if (sprintButton != null) sprintButton.style.visibility = Visibility.Hidden;
            if (sprintLabel != null) sprintLabel.text = "SPRINT";
            look = Vector2.zero;
            appliedTouchLook = false;
            if (combatInput) combatInput.ClearTouch();
        }
        private void OnApplicationFocus(bool focused) { if (!focused) ReleaseAll(); }
        private void OnApplicationPause(bool paused) { if (paused) ReleaseAll(); }
        private void OnDisable()
        {
            CloseMissions();
            if (missionClose != null) missionClose.clicked -= CloseMissions;
            if (missionToggle != null) missionToggle.clicked -= ToggleMissions;
            if (storyInteractor) storyInteractor.MissionJournalVisible = false;
            ReleaseAll(); foreach (var control in controls) control.Dispose();
            if (root != null) root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            bound = false;
            abilities.Clear();
            abilityIcons.Clear(); lastHealth = lastMaximum = lastDevotion = lastMaximumDevotion = lastStatus = -1;
            lastMove = lastSequence = null;
        }
        private sealed class TouchControl : IDisposable
        {
            private readonly VisualElement element, thumb;
            private readonly Action<Vector2> changed;
            private readonly Action pressed, released, cancelled;
            private readonly Func<bool> allowed;
            private readonly int padMode;
            private readonly Func<float> radius;
            private Vector2 origin, lastPosition;
            private bool bound;
            private int pointer = -1;
            public bool Contains(Vector2 panelPosition) => element.resolvedStyle.display != DisplayStyle.None && element.visible && element.worldBound.Contains(panelPosition);
            public TouchControl(VisualElement element, VisualElement thumb, Action<Vector2> changed, Action pressed, Action released, Func<bool> allowed, int padMode = 0, Func<float> radius = null, Action cancelled = null)
            {
                this.element = element; this.thumb = thumb; this.changed = changed; this.pressed = pressed; this.released = released;
                this.allowed = allowed;
                this.cancelled = cancelled;
                this.padMode = padMode; this.radius = radius;
                Bind();
            }
            public void Bind()
            {
                if (bound) return;
                element.RegisterCallback<PointerDownEvent>(Down); element.RegisterCallback<PointerMoveEvent>(Move);
                element.RegisterCallback<PointerUpEvent>(Up); element.RegisterCallback<PointerCancelEvent>(Cancel);
                element.RegisterCallback<PointerCaptureOutEvent>(Lost);
                bound = true;
            }
            private void Down(PointerDownEvent evt)
            {
                if (pointer != -1 || evt.button != 0 || !allowed()) return;
                if (padMode == 2 && evt.pointerType != UnityEngine.UIElements.PointerType.touch) return;
                pointer = evt.pointerId; element.CapturePointer(pointer);
                if (padMode == 0) element.AddToClassList("pressed");
                origin = padMode == 1 ? element.contentRect.center : (Vector2)evt.localPosition;
                lastPosition = (Vector2)evt.localPosition;
                pressed?.Invoke();
                if (padMode == 1) Drag(evt.localPosition);
                evt.StopPropagation();
            }
            private void Move(PointerMoveEvent evt) { if (pointer == evt.pointerId && padMode != 0) { Drag(evt.localPosition); evt.StopPropagation(); } }
            private void Drag(Vector3 position)
            {
                Vector2 delta = (Vector2)position - (padMode == 1 ? origin : lastPosition);
                lastPosition = (Vector2)position;
                if (padMode == 1)
                {
                    delta /= Mathf.Max(1, radius());
                    if (delta.sqrMagnitude < .01f) delta = Vector2.zero;
                    if (thumb != null)
                    {
                        var offset = Vector2.ClampMagnitude(delta, 1) * radius();
                        thumb.style.left = element.contentRect.center.x + offset.x;
                        thumb.style.top = element.contentRect.center.y + offset.y;
                    }
                }
                changed?.Invoke(new Vector2(delta.x, -delta.y));
            }
            private void Up(PointerUpEvent evt) { if (evt.pointerId == pointer) { Release(); evt.StopPropagation(); } }
            private void Cancel(PointerCancelEvent evt) { if (evt.pointerId == pointer) Release(true); }
            private void Lost(PointerCaptureOutEvent evt) { if (evt.pointerId == pointer) Release(true); }
            public void Release(bool cancel = false)
            {
                if (pointer == -1) return;
                int oldPointer = pointer; pointer = -1;
                if (element.HasPointerCapture(oldPointer)) element.ReleasePointer(oldPointer);
                if (cancel) cancelled?.Invoke();
                element.RemoveFromClassList("pressed"); released?.Invoke(); changed?.Invoke(Vector2.zero);
                if (thumb != null) { thumb.style.left = Length.Percent(50); thumb.style.top = Length.Percent(50); }
            }
            public void Dispose()
            {
                if (!bound) return;
                Release(true); element.UnregisterCallback<PointerDownEvent>(Down); element.UnregisterCallback<PointerMoveEvent>(Move);
                element.UnregisterCallback<PointerUpEvent>(Up); element.UnregisterCallback<PointerCancelEvent>(Cancel);
                element.UnregisterCallback<PointerCaptureOutEvent>(Lost);
                bound = false;
            }
        }
    }
}
