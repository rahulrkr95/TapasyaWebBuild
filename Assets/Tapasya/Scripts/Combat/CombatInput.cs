using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace Tapasya.Combat
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(PlayerInput), typeof(ShastraCombatController))]
    public sealed class CombatInput : MonoBehaviour
    {
        private const string SaveKey = "Tapasya.CombatBindings.v1";
        private PlayerInput player;
        private ShastraCombatController combat;
        private InputAction lightAttack, heavy, dodge, block, toggleWeapon;
        private bool touchToggle, touchBlockHeld;
        public bool GuardToggled { get; private set; }
        public SimpleCombatControls Simple { get; private set; }
        private AstraComboInput astra;
        private bool touchCast;
        public void TouchCast() { if (AcceptsTouch) touchCast = true; }
        private bool touchInteract;
        private InputAction interact, jump;
        public void TouchInteract() { if (AcceptsTouch) touchInteract = true; }
        public void TouchToggleWeapon() { if (AcceptsTouch) touchToggle = true; }
        private InputActionRebindingExtensions.RebindingOperation rebinding;
        private bool touchLight, touchHeavy, touchDodge, touchBlock;
        private Tapasya.UI.ShastraMobileHUD hud;
        private readonly Dictionary<InputAction, InputDevice> lastDevices = new Dictionary<InputAction, InputDevice>();
        private void CaptureDevice(InputAction.CallbackContext context) { lastDevices[context.action] = context.control?.device; }
        private bool MouseOverHUD()
        {
            if (Mouse.current == null) return false;
            if (!hud) hud = Object.FindFirstObjectByType<Tapasya.UI.ShastraMobileHUD>();
            return hud && hud.isActiveAndEnabled && hud.playerInput == player && hud.ContainsScreenPoint(Mouse.current.position.ReadValue());
        }
        private bool PhysicalPressed(InputAction action, bool held, bool overHUD)
        {
            if (action == null) return false;
            bool pressed = held ? action.IsPressed() : action.WasPressedThisFrame();
            var device = action.activeControl?.device;
            if (device == null) lastDevices.TryGetValue(action, out device);
            return pressed && !(overHUD && device is Mouse);
        }
        public bool AcceptsTouch => isActiveAndEnabled && player && player.inputIsActive && lightAttack != null && player.currentActionMap == lightAttack.actionMap && rebinding == null && Time.timeScale > 0;
        public void TouchLight() { if (AcceptsTouch) touchLight = true; }
        public void TouchHeavy() { if (AcceptsTouch) touchHeavy = true; }
        public void TouchDodge() { if (AcceptsTouch) touchDodge = true; }
        public void TouchBlock(bool held)
        {
            if (held && !touchBlockHeld && AcceptsTouch) touchBlock = !touchBlock;
            touchBlockHeld = held;
        }
        public void ClearTouch() { GuardToggled = touchBlockHeld = false; if (combat) combat.SetBlockHeld(false); if (Simple) Simple.ResetPresses(); touchCast = touchInteract = touchToggle = touchLight = touchHeavy = touchDodge = touchBlock = false; }
        private void Start()
        {
            player = GetComponent<PlayerInput>(); combat = GetComponent<ShastraCombatController>();
            GetComponent<StarterAssets.StarterAssetsInputs>().externalJumpControl = true;
            Simple = GetComponent<SimpleCombatControls>();
            if (!Simple) Simple = gameObject.AddComponent<SimpleCombatControls>();
            astra = GetComponent<AstraComboInput>();
            if (!astra) astra = gameObject.AddComponent<AstraComboInput>();
            lightAttack = player.actions.FindAction("Player/LightAttack", true); heavy = player.actions.FindAction("Player/HeavyAttack", true);
            dodge = player.actions.FindAction("Player/Dodge", true); block = player.actions.FindAction("Player/Block", true);
            toggleWeapon = player.actions.FindAction("Player/ToggleWeapon");
            interact = player.actions.FindAction("Player/PickupThrow");
            jump = player.actions.FindAction("Player/Jump");
            if (toggleWeapon != null) toggleWeapon.performed += CaptureDevice;
            foreach (var action in new[] { lightAttack, heavy, dodge, block }) action.performed += CaptureDevice;
            if (PlayerPrefs.HasKey(SaveKey)) player.actions.LoadBindingOverridesFromJson(PlayerPrefs.GetString(SaveKey));
            // Older saved layouts may still override combat actions with mouse buttons.
            // Removing those overrides restores the keyboard defaults, preserving other rebinds.
            bool migrated = false;
            foreach (var action in new[] { lightAttack, heavy, dodge, block, toggleWeapon, interact, jump })
            {
                if (action == null) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    string path = action.bindings[i].effectivePath;
                    if (string.IsNullOrEmpty(path) || !path.StartsWith("<Mouse>/", System.StringComparison.OrdinalIgnoreCase)) continue;
                    action.RemoveBindingOverride(i);
                    migrated = true;
                }
            }
            if (migrated) PlayerPrefs.SetString(SaveKey, player.actions.SaveBindingOverridesAsJson());
        }
        private void Update()
        {
            if (!AcceptsTouch || combat.Health.IsDead) { ClearTouch(); return; }
            var npcInteraction = GetComponent<Tapasya.NPC.NpcInteractor>();
            if (npcInteraction && npcInteraction.IsTalking)
            {
                combat.SetBlockHeld(false);
                if (PhysicalPressed(interact, false, MouseOverHUD()) || touchInteract) npcInteraction.TryInteract();
                ClearTouch(); return;
            }
            bool overHUD = MouseOverHUD();
            bool toggleGuard = PhysicalPressed(block, false, overHUD) || touchBlock;
            if (toggleGuard) GuardToggled = !GuardToggled;
            touchBlock = false;
            combat.SetBlockHeld(GuardToggled && !Simple.SuspendsGuard, allowParry: toggleGuard);
            Simple.Tick(overHUD, GuardToggled);
            if (combat.ActiveTapasya)
            {
                touchInteract = touchCast = touchToggle = touchLight = touchHeavy = touchDodge = false;
                return;
            }
            if (PhysicalPressed(dodge, false, overHUD) || touchDodge) combat.RequestDodge();
            else if (PhysicalPressed(jump, false, overHUD)) combat.RequestJump();
            else if (touchHeavy) combat.RequestChargedParashu();
            else if (touchLight) combat.RequestLight();
            else if (touchToggle) Simple.ClearCombo();
            else if (PhysicalPressed(interact, false, overHUD) || touchInteract)
            { if (!npcInteraction || !npcInteraction.TryInteract()) combat.Props?.Interact(); }
            touchInteract = false;
            if (touchCast) Simple.PressCast();
            touchCast = false;
            touchToggle = touchLight = touchHeavy = touchDodge = false;
        }
        // Called by PlayerInput SendMessages; actions are polled once above so there are no double requests.
        public void OnLightAttack(InputValue value) { }
        public void OnHeavyAttack(InputValue value) { }
        public void OnDodge(InputValue value) { }
        public void OnBlock(InputValue value) { }
        public void OnToggleWeapon(InputValue value) { }
        public void OnPickupThrow(InputValue value) { }
        public void Rebind(string actionName, int bindingIndex)
        {
            if (player == null || rebinding != null) return;
            var action = player.actions.FindAction("Player/" + actionName, true);
            if (action != lightAttack && action != heavy && action != dodge && action != block && action != toggleWeapon) return;
            bool wasEnabled = action.enabled; action.Disable(); combat.SetBlockHeld(false);
            rebinding = action.PerformInteractiveRebinding(bindingIndex).WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Mouse>")
                .OnComplete(op => { PlayerPrefs.SetString(SaveKey, player.actions.SaveBindingOverridesAsJson()); FinishRebind(op, action, wasEnabled); })
                .OnCancel(op => FinishRebind(op, action, wasEnabled));
            rebinding.Start();
        }
        private void FinishRebind(InputActionRebindingExtensions.RebindingOperation op, InputAction action, bool enable)
        { op.Dispose(); rebinding = null; if (enable && player.inputIsActive) action.Enable(); }
        private void OnDisable() { ClearTouch(); if (rebinding != null) rebinding.Cancel(); if (combat) combat.SetBlockHeld(false); }
        private void OnDestroy() { foreach (var action in new[] { lightAttack, heavy, dodge, block, toggleWeapon }) if (action != null) action.performed -= CaptureDevice; }
        private void OnApplicationFocus(bool focused) { if (!focused) { ClearTouch(); if (combat) combat.SetBlockHeld(false); } }
    }
}
