using System;
using System.Reflection;
using Tapasya.Combat;
using Tapasya.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace Tapasya.Editor
{
    public static class ShastraMobileValidation
    {
        public static int LastCheckCount { get; private set; }
        private static void Check(bool value, string reason)
        { if (!value) throw new InvalidOperationException(reason); LastCheckCount++; }
        private static void Call(object obj, string method)
        { obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, null); }
        private static void ValidateJumpMode(StarterAssets.ThirdPersonController motor, StarterAssets.StarterAssetsInputs input, bool unarmed)
        {
            Check(motor.EnableJump == unarmed, "Jump should be enabled only while unarmed");
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var velocity = motor.GetType().GetField("_verticalVelocity", flags);
            var timeout = motor.GetType().GetField("_jumpTimeoutDelta", flags);
            object oldVelocity = velocity.GetValue(motor), oldTimeout = timeout.GetValue(motor);
            bool oldGrounded = motor.Grounded, oldJump = input.jump;
            try
            {
                motor.Grounded = true; velocity.SetValue(motor, 0f); timeout.SetValue(motor, 0f);
                input.JumpInput(true); Call(motor, "JumpAndGravity");
                Check(unarmed ? (float)velocity.GetValue(motor) > 0 : !input.jump && (float)velocity.GetValue(motor) <= 0, "Jump input did not respect the current weapon state");
            }
            finally
            {
                motor.Grounded = oldGrounded; input.jump = oldJump;
                velocity.SetValue(motor, oldVelocity); timeout.SetValue(motor, oldTimeout);
            }
        }
        [MenuItem("Tools/Tapasya/Validate HUD Mouse Routing in Play Mode")]
        public static void RunRouting()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            LastCheckCount = 0;
            var hud = UnityEngine.Object.FindFirstObjectByType<ShastraMobileHUD>();
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            var combat = hud.combatInput.GetComponent<ShastraCombatController>(); var mouse = Mouse.current;
            var oldPosition = mouse.position.ReadValue();
            var settings = InputSystem.settings;
            var oldFocus = settings.editorInputBehaviorInPlayMode; var oldBackground = settings.backgroundBehavior;
            try
            {
                // Tests execute from an Editor command; read gameplay buffers regardless of Editor-window focus.
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.Update();
                foreach (var name in new[] { "lightButton", "heavyButton", "dodgeButton", "blockButton" })
                {
                    hud.ReleaseAll(); combat.Interrupt(); combat.SetBlockHeld(false);
                    combat.GetComponent<StarterAssets.ThirdPersonController>().Grounded = true;
                    var element = root.Q(name); var point = element.worldBound.center;
                    var screen = new Vector2(point.x * Screen.width / root.worldBound.width, Screen.height - point.y * Screen.height / root.worldBound.height);
                    Check(hud.ContainsScreenPoint(screen) && root.panel.Pick(point) == element, name + " is not hittable at its center");
                    InputState.Change(mouse, new MouseState { position = screen });
                    InputState.Change(mouse, new MouseState { position = screen }.WithButton(MouseButton.Left));
                    Check(!hud.playerInput.actions.FindAction("Player/LightAttack").IsPressed(), "Mouse click activated keyboard-only melee");
                    Call(hud.combatInput, "Update"); Check(!combat.IsBusy, "HUD mouse click leaked a light attack before " + name);
                    InputState.Change(mouse, new MouseState { position = screen }); Call(hud.combatInput, "Update");
                    Check(!combat.IsBusy, "Quick mouse release leaked a light attack before " + name);
                    Pointer<PointerDownEvent>(element, 7, point); Call(hud.combatInput, "Update"); combat.animationBridge.animator.Update(0);
                    string expected = name == "lightButton" ? "AxeLight" : name == "heavyButton" ? "AxeHeavy" : "Dodge";
                    bool success = name == "blockButton" ? combat.IsBlocking : combat.IsBusy && combat.animationBridge.animator.GetCurrentAnimatorStateInfo(0).IsName(expected);
                    Check(success, name + " did not reach its actual gameplay action");
                    Pointer<PointerUpEvent>(element, 7, point);
                }
                hud.ReleaseAll(); combat.Interrupt(); combat.SetBlockHeld(false);
                var outside = new Vector2(Screen.width * .35f, Screen.height * .08f);
                Check(!hud.ContainsScreenPoint(outside), "Desktop test point overlaps controls");
                InputState.Change(mouse, new MouseState { position = outside });
                InputState.Change(mouse, new MouseState { position = outside }.WithButton(MouseButton.Left));
                Call(hud.combatInput, "Update"); Check(!combat.IsBusy, "Mouse click outside HUD triggered keyboard-only melee");
                Debug.Log("HUD mouse routing validation passed: " + LastCheckCount + " checks.");
            }
            finally { InputState.Change(mouse, new MouseState { position = oldPosition }); hud.ReleaseAll(); combat.Interrupt(); combat.SetBlockHeld(false); settings.editorInputBehaviorInPlayMode = oldFocus; settings.backgroundBehavior = oldBackground; }
        }
        private static void Pointer<T>(VisualElement element, int id, Vector2 position) where T : PointerEventBase<T>, new()
        {
            using (var evt = EventBase<T>.GetPooled())
            {
                // Inject independent finger events without adding fake devices to PlayerInput.
                typeof(T).GetProperty("pointerId").SetValue(evt, id);
                typeof(T).GetProperty("pointerType").SetValue(evt, UnityEngine.UIElements.PointerType.touch);
                typeof(T).GetProperty("button").SetValue(evt, 0);
                typeof(T).GetProperty("position").SetValue(evt, (Vector3)position);
                evt.target = element; element.SendEvent(evt);
            }
        }
        [MenuItem("Tools/Tapasya/Validate Mobile Controls in Play Mode")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            LastCheckCount = 0;
            var hud = UnityEngine.Object.FindFirstObjectByType<ShastraMobileHUD>();
            Check(hud != null, "Mobile HUD missing");
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            var combat = hud.combatInput.GetComponent<ShastraCombatController>();
            var animator = combat.animationBridge.animator;
            try
            {
                foreach (var name in new[] { "movePad", "moveThumb", "lookPad", "lightButton", "heavyButton", "dodgeButton", "blockButton" })
                {
                    var e = root.Q(name); Check(e != null && e.worldBound.width > 0 && root.worldBound.Contains(e.worldBound.center), name + " is missing or off screen");
                }
                var move = root.Q("movePad"); var block = root.Q("blockButton");
                Check(root.Q("jumpButton") != null && (root.Q("jumpButton").resolvedStyle.display != DisplayStyle.None) == combat.IsUnarmed, "Jump button visibility must follow the weapon state");
                Check(Mathf.Abs(move.worldBound.width - move.worldBound.height) < 2 && move.worldBound.width < root.worldBound.width * .5f, "Joystick must be a compact circle");
                Check(!root.Q("sprintButton").visible, "Sprint should be hidden before moving");
                Pointer<PointerDownEvent>(move, 1, move.worldBound.center);
                Check(hud.movementInput.move == Vector2.zero, "Touch down moved player before dragging");
                Pointer<PointerMoveEvent>(move, 1, move.worldBound.center + Vector2.right * 30);
                Pointer<PointerDownEvent>(block, 2, block.worldBound.center); Call(hud.combatInput, "Update");
                Check(hud.movementInput.move.x > 0 && combat.IsBlocking, "Move and block did not work together");
                Pointer<PointerUpEvent>(block, 2, block.worldBound.center); Call(hud.combatInput, "Update");
                Check(combat.IsBlocking && hud.movementInput.move.x > 0, "Block stays toggled on after release");
                Pointer<PointerDownEvent>(block, 2, block.worldBound.center); Call(hud.combatInput, "Update");
                Pointer<PointerUpEvent>(block, 2, block.worldBound.center); Call(hud.combatInput, "Update");
                Check(!combat.IsBlocking && hud.movementInput.move.x > 0, "Second press toggles guard off without affecting movement");
                Pointer<PointerCancelEvent>(move, 1, move.worldBound.center);
                Check(hud.movementInput.move == Vector2.zero, "Canceled movement finger remained active");
                Check(root.Q("moveThumb").style.left.value == Length.Percent(50) && root.Q("moveThumb").style.top.value == Length.Percent(50), "Joystick thumb did not recenter");
                var look = root.Q("lookPad");
                var swipeStart = new Vector2(root.worldBound.xMin + root.worldBound.width * .4f, root.worldBound.center.y);
                Check(root.panel.Pick(swipeStart) == look, "Open space on the left did not route to swipe look");
                Check(root.panel.Pick(move.worldBound.center) == move, "Swipe surface covered the joystick");
                Pointer<PointerDownEvent>(move, 1, move.worldBound.center);
                Pointer<PointerMoveEvent>(move, 1, move.worldBound.center + Vector2.right * 30);
                Pointer<PointerDownEvent>(look, 3, swipeStart);
                var swipeEnd = swipeStart + new Vector2(25, -25);
                Pointer<PointerMoveEvent>(look, 3, swipeEnd); Call(hud, "Update");
                Check(hud.movementInput.look.x > 0 && hud.movementInput.look.y > 0 && hud.movementInput.move.x > 0,
                    "Swipe look did not drive both camera axes while moving");
                Call(hud, "Update");
                Check(hud.movementInput.look == Vector2.zero, "Stationary look finger kept rotating camera");
                Pointer<PointerMoveEvent>(look, 3, swipeStart);
                Pointer<PointerUpEvent>(look, 3, swipeStart);
                Call(hud, "Update");
                Check(hud.movementInput.look.x < 0, "A swipe that ended between frames lost its final delta");
                Call(hud, "Update");
                Check(!hud.IsTouchLooking && hud.movementInput.look == Vector2.zero, "Camera input persisted after finger release");
                Pointer<PointerCancelEvent>(move, 1, move.worldBound.center);
                var sprint = root.Q("sprintButton");
                Vector2 center = move.LocalToWorld(move.contentRect.center);
                float radius = Mathf.Min(hud.movePadRadius, move.resolvedStyle.width * .38f);
                float sprintReach = radius * (ShastraMobileHUD.SprintRadiusMultiplier + .05f);
                Vector2 right = move.LocalToWorld(move.contentRect.center + Vector2.right * sprintReach);
                Vector2 down = move.LocalToWorld(move.contentRect.center + Vector2.down * sprintReach);
                Pointer<PointerDownEvent>(move, 4, center);
                Pointer<PointerMoveEvent>(move, 4, (center + right) * .5f);
                Check(sprint.visible && !hud.movementInput.sprint, "Walking should reveal sprint without engaging it");
                float rightX = sprint.style.left.value.value;
                Pointer<PointerMoveEvent>(move, 4, right);
                Check(hud.movementInput.sprint, "Dragging right to the sprint radius did not engage sprint");
                Pointer<PointerMoveEvent>(move, 4, down);
                Check(sprint.style.left.value.value < rightX && sprint.style.top.value.value < move.layout.y + move.contentRect.center.y,
                    "Sprint indicator did not follow the movement direction");
                Pointer<PointerUpEvent>(move, 4, down);
                Check(hud.movementInput.sprint && Vector2.Distance(hud.movementInput.move, Vector2.up) < .01f,
                    "Sprint did not retain the last movement direction after release");
                Pointer<PointerDownEvent>(sprint, 5, down);
                Pointer<PointerUpEvent>(sprint, 5, down);
                Check(!hud.movementInput.sprint && hud.movementInput.move == Vector2.zero && !sprint.visible, "Stop did not clear sprint");
                Pointer<PointerDownEvent>(move, 4, center);
                Pointer<PointerMoveEvent>(move, 4, right);
                Pointer<PointerCancelEvent>(move, 4, right);
                Check(!hud.movementInput.sprint && hud.movementInput.move == Vector2.zero && !sprint.visible, "Canceled touch retained sprint");
                hud.ReleaseAll(); Call(hud.combatInput, "Update");
                Check(!hud.movementInput.sprint && !hud.movementInput.jump && !combat.IsBlocking, "ReleaseAll left held controls active");
                ValidateJumpMode(hud.movementInput.GetComponent<StarterAssets.ThirdPersonController>(), hud.movementInput, combat.IsUnarmed);
                foreach (var pair in new[] { new[] { "lightButton", "touchLight" }, new[] { "heavyButton", "touchHeavy" }, new[] { "dodgeButton", "touchDodge" } })
                {
                    combat.animationBridge.animator = null;
                    var e = root.Q(pair[0]); Pointer<PointerDownEvent>(e, 6, e.worldBound.center);
                    var field = hud.combatInput.GetType().GetField(pair[1], BindingFlags.Instance | BindingFlags.NonPublic);
                    Check((bool)field.GetValue(hud.combatInput), pair[0] + " did not queue its combat input");
                    Call(hud.combatInput, "Update");
                    Check(!(bool)field.GetValue(hud.combatInput) && !combat.IsBusy, "Touch request repeated or bypassed missing-clip gate");
                    Pointer<PointerUpEvent>(e, 6, e.worldBound.center);
                }
                Debug.Log("Mobile controls validation passed: " + LastCheckCount + " checks.");
            }
            finally { combat.animationBridge.animator = animator; hud.ReleaseAll(); combat.SetBlockHeld(false); }
        }
    }
}


