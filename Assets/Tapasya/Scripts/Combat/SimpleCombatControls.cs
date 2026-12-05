using UnityEngine;
using UnityEngine.InputSystem;

namespace Tapasya.Combat
{
    public enum CombatComboCategory { Parashu, Bow, Astra }

    public sealed class SimpleCombatControls : MonoBehaviour
    {
        public const float HoldThreshold = .25f, FullChargeTime = 1.8f, ComboTimeout = .25f;
        public const float RecipeInputWindow = .5f;
        public const float VajraPauseMin = .25f, VajraPauseMax = .6f;
        public const string VajraInputs = "BB-B";
        public const int MaxComboTaps = 4;
        private const float TapasyaHoldTime = .45f;
        public const int BhookampIndex = 4, NagapashaIndex = 6;
        internal const string BhookampRequiresUnarmed = "Bhookamp requires unarmed combat";
        public static readonly string[] ComboNames = { "Agneyastra", "Himastra", "Varunastra", "Bhargavastra", "Bhookamp", NarayanastraCast.MoveName, "Nagapasha", "Pashupatastra" };
        public const int AgneyastraIndex = 0, HimaIndex = 1;
        public static readonly string[] ComboRecipes = { "CPB", "CCB", "PPCP", "PPB", "CCPP", "PCCP", "PCB", "CCCP" };
        public static bool RequiresUnarmed(int index) => index == BhookampIndex || index == PashupatastraAbility.Index;
        internal static string UnarmedMessage(int index) => ComboNames[index] + " requires unarmed combat";
        // Category is authored per recipe; P/B/C are shared gestures, not attack types.
        static readonly CombatComboCategory[] recipeCategories = {
            CombatComboCategory.Bow,   // CPB: Agneyastra
            CombatComboCategory.Bow,   // CCB: Himastra
            CombatComboCategory.Astra, // PPCP: Varunastra
            CombatComboCategory.Bow,   // PPB: Bhargavastra
            CombatComboCategory.Astra, // CCPP: Bhookamp
            CombatComboCategory.Astra, // PCCP: Narayanastra
            CombatComboCategory.Bow,   // PCB: Nagapasha
            CombatComboCategory.Astra  // CCCP: Pashupatastra (unarmed only)
        };
        public static CombatComboCategory RecipeCategory(int index) => recipeCategories[index];
        // Invocation strength belongs to the power, independently of its input recipe.
        public static float RecipeCharge(int index) => index == BhookampIndex ? 1 : index == 3 ? .5f : index == 2 ? .25f : 0;
        public string Sequence { get; private set; } = "";
        public string Feedback { get; private set; } = "";
        public int ReadyCombo => FindRecipe(Sequence);
        public int ReadyAstra => ReadyCombo >= 0 && RecipeCategory(ReadyCombo) == CombatComboCategory.Astra ? ReadyCombo : -1;
        public bool CastPending => pendingCast != -2;
        public float BowCharge => bowDown ? Mathf.Clamp01((Time.time - bowAt) / FullChargeTime) : 0;
        public bool WeaponAway => recall && recall.IsAway;
        CombatInput input;
        ShastraCombatController combat;
        PlayerInput player;
        ParashuRecall recall;
        HavanTapasya meditation;
        bool meleeDown, meleeConsumed, bowDown;
        int bowTaps;
        float bowTapUntil, bowTapCharge, vajraReadyAt;
        float meleeAt, bowAt, comboUntil, pendingUntil;
        bool deferredUnarmedPress;
        float castAt;
        bool castArmed;
        int pendingCast = -2;
        int deferredRecipe = -1;
        float pendingCharge;
        bool touchMelee, touchBow, touchAstra, previousMelee, previousBow, previousAstra;
        void Awake()
        {
            input = GetComponent<CombatInput>(); combat = GetComponent<ShastraCombatController>();
            player = GetComponent<PlayerInput>(); recall = GetComponent<ParashuRecall>();
            if (!recall) recall = gameObject.AddComponent<ParashuRecall>();
            combat.onHit.AddListener(ClearCombo);
        }
        public bool IsRecallFollowUpReady => recall && recall.IsFollowUpWindowOpen;
        public static int FindRecipe(string sequence)
        {
            if (string.IsNullOrEmpty(sequence)) return -1;
            int found = -1, length = 0;
            for (int i = 0; i < ComboRecipes.Length; i++)
                if (ComboRecipes[i].Length > length && sequence == ComboRecipes[i])
                { found = i; length = ComboRecipes[i].Length; }
            return found;
        }
        public void TouchMelee(bool held) { touchMelee = held; }
        public void TouchBow(bool held) { touchBow = held; }
        public void CancelBowPress()
        {
            touchBow = bowDown = false;
            bowTaps = 0;
            if (combat && combat.Bow) combat.Bow.CancelCharge();
        }
        public void TouchAstra(bool held)
        {
            if (held && !touchAstra && input.AcceptsTouch && recall && recall.TryQueueFollowUp())
            {
                ClearCombo();
                castArmed = false;
                return;
            }
            touchAstra = held;
        }
        public void CancelCastPress() { touchAstra = castArmed = false; }
        public void ClearCombo() { Sequence = ""; deferredRecipe = -1; pendingCast = -2; Feedback = ""; ClearBowCombo(); }
        void ClearBowCombo()
        {
            if (bowTaps > 0 && !bowDown && combat && combat.Bow)
                combat.Bow.CancelCharge();
            bowTaps = 0;
        }

        bool aerialBowTaps;
        public bool SuspendsGuard => recall && (recall.IsAnimating || recall.IsReturning) || combat && combat.IsRecallFollowUp;

        void TickBow(bool held)
        {
            var bow = combat.Bow;
            if (!bow || !bow.IsCharging) { bowDown = false; bowTaps = 0; }
            if (!bowDown && bowTaps > 0 && Time.time > bowTapUntil)
            {
                ReleaseBowTaps();
                return;
            }

            if (held && !previousBow)
            {
                RecordAttack('B');
                bowAt = Time.time;
                if (pendingCast >= 0)
                {
                    ClearBowCombo();
                    TryPendingCast();
                    return;
                }
                if (bowTaps > 0) bowDown = true;
                else if (bow && !bow.HasUnfiredBowTap && bow.BeginCharge(cancelAttack: true))
                {
                    bowDown = true;
                    aerialBowTaps = combat.IsAirborne;
                }
            }

            if (!held && previousBow && bowDown)
            {
                bowDown = false;
                float duration = Time.time - bowAt;
                float charge = Mathf.Clamp01(duration / FullChargeTime);
                if (aerialBowTaps && bowTaps == 1 && duration < HoldThreshold)
                {
                    bowTaps = 0;
                    if (bow.ReleaseCharge(0, BowArrowFinisher.Kalastambhanastra))
                        Feedback = BowArrowImpact.KalastambhanastraName;
                    return;
                }
                if (duration >= HoldThreshold || !aerialBowTaps && !combat.AstrasAvailable)
                {
                    bowTaps = 0;
                    bow.ReleaseCharge(charge);
                    return;
                }

                if (bowTaps == 2)
                {
                    ReleaseBowTaps(bowAt >= vajraReadyAt ? BowArrowFinisher.Vajra : BowArrowFinisher.Vayavyastra);
                    return;
                }

                bowTapCharge = charge;
                if (++bowTaps == 2)
                {
                    vajraReadyAt = Time.time + VajraPauseMin;
                    bowTapUntil = Time.time + VajraPauseMax;
                }
                else bowTapUntil = bowAt + ComboTimeout;
            }
        }

        void ReleaseBowTaps(BowArrowFinisher finisher = BowArrowFinisher.None)
        {
            if (finisher == BowArrowFinisher.None && bowTaps == 2) finisher = BowArrowFinisher.Vayavyastra;
            bowTaps = 0;
            bool released = combat.Bow.ReleaseCharge(finisher == BowArrowFinisher.None && !aerialBowTaps ? bowTapCharge : 0, finisher);
            if (released && finisher != BowArrowFinisher.None) Feedback = finisher.ToString();
        }

        public static bool CanContinueRecipe(string sequence)
        {
            foreach (string recipe in ComboRecipes)
                if (recipe.Length > sequence.Length && recipe.StartsWith(sequence, System.StringComparison.Ordinal)) return true;
            return false;
        }
        void ResolveExpiredRecipe()
        {
            if (Time.time <= comboUntil) return;
            if (deferredRecipe >= 0) QueueCast(deferredRecipe, RecipeCharge(deferredRecipe));
            deferredRecipe = -1; Sequence = "";
        }
        public void RecordAttack(char key)
        {
            if (!input.AcceptsTouch || !combat.AstrasAvailable || combat.Health.IsDead || (key != 'P' && key != 'C' && key != 'B')) return;
            ResolveExpiredRecipe();
            Sequence += key;
            if (Sequence.Length > MaxComboTaps) Sequence = Sequence.Substring(Sequence.Length - MaxComboTaps);
            comboUntil = Time.time + RecipeInputWindow;
            // Retain the longest suffix that is a recipe or a recipe prefix.
            while (Sequence.Length > 0 && FindRecipe(Sequence) < 0 && !CanContinueRecipe(Sequence)) Sequence = Sequence.Substring(1);
            int match = -1;
            for (int i = 0; i < ComboRecipes.Length; i++) if (Sequence == ComboRecipes[i]) match = i;
            deferredRecipe = -1;
            pendingCast = -2; Feedback = "";
            if (match >= 0)
            {
                if (RequiresUnarmed(match) && !combat.IsUnarmed)
                {
                    Sequence = "";
                    Feedback = UnarmedMessage(match);
                    return;
                }
                if (CanContinueRecipe(Sequence))
                { deferredRecipe = match; Feedback = ComboNames[match] + " ready; continue combo or wait"; return; }
                QueueCast(match, RecipeCharge(match));
                Sequence = "";
            }
            else if (key == 'C' && Sequence.Length <= 1) QueueCast(-1, 0);
        }
        public bool PressCast()
        {
            if (!input.AcceptsTouch) return false;
            if (recall && recall.TryQueueFollowUp()) { ClearCombo(); return true; }
            if (!combat.AstrasAvailable || combat.Health.IsDead || combat.IsBlocking || combat.ActiveTapasya) return false;
            RecordAttack('C');
            TryPendingCast(); return true;
        }
        void QueueCast(int index, float charge)
        {
            pendingCast = index; pendingCharge = charge;
            pendingUntil = Time.time + ComboTimeout;
            Feedback = index < 0 ? "Spell shot" : ComboNames[index];
        }
        void TryPendingCast()
        {
            if (pendingCast == -2) return;
            if (RequiresUnarmed(pendingCast) && !combat.IsUnarmed)
            {
                pendingCast = -2;
                Feedback = UnarmedMessage(pendingCast);
                return;
            }
            if (Time.time > pendingUntil) { pendingCast = -2; Feedback = "Cast expired"; return; }
            if (pendingCast == PashupatastraAbility.Index && combat.TryGetComponent<PashupatastraAbility>(out var ultimate) && ultimate.CooldownRemaining > 0)
            {
                Feedback = $"Pashupatastra: {ultimate.CooldownRemaining:0.0}s cooldown";
                pendingCast = -2; return;
            }
            bool accepted = pendingCast < 0 ? combat.RequestBasicSpell(cancelAttack: true) : combat.RequestRangedCombo(pendingCast, pendingCharge, true);
            if (accepted) pendingCast = -2;
            else if (pendingCast >= 0 && !combat.Devotion.CanAfford(combat.Devotion.AstraCost(pendingCast)))
            { Feedback = combat.Devotion.Feedback; pendingCast = -2; }
        }
        public void ResetPresses()
        {
            deferredUnarmedPress = false;
            if (combat) combat.CancelUnarmedMeleePress();
            meleeDown = bowDown = false; touchMelee = touchBow = touchAstra = false;
            previousMelee = previousBow = previousAstra = castArmed = false; ClearCombo();
            if (combat && combat.Bow) combat.Bow.CancelCharge();
        }
        public void Tick(bool overHUD, bool blockHeld)
        {
            var npc = GetComponent<Tapasya.NPC.NpcInteractor>();
            if (!input.AcceptsTouch || combat.Health.IsDead || (npc && npc.IsTalking)) { ResetPresses(); return; }
            ResolveExpiredRecipe();
            var keys = Keyboard.current; var pad = Gamepad.current;
            var action = player.actions.FindAction("Player/LightAttack");
            bool melee = touchMelee || (action != null && action.IsPressed() && !(overHUD && action.activeControl?.device is Mouse));
            bool bow = touchBow || (keys != null && keys.tKey.isPressed) || (pad != null && pad.dpad.right.isPressed);
            var magic = player.actions.FindAction("Player/HeavyAttack");
            bool cast = touchAstra || (magic != null && magic.IsPressed() && !(overHUD && magic.activeControl?.device is Mouse));
            bool wasMeditating = combat.ActiveTapasya;
            if (!wasMeditating && melee && !previousMelee && blockHeld && combat.IsBlocking && combat.AxeCombatAvailable)
            {
                ClearCombo();
                if (WeaponAway) recall.Recall();
                else recall.Throw();
                castArmed = meleeDown = bowDown = false;
                previousMelee = melee; previousBow = bow; previousAstra = cast;
                return;
            }
            if (((cast && !previousAstra) || (magic != null && magic.WasPressedThisFrame() &&
                !(overHUD && magic.activeControl?.device is Mouse))) && recall && recall.TryQueueFollowUp())
            {
                castArmed = false;
                ClearCombo();
            }
            else TickCastHold(cast);
            if (wasMeditating || combat.ActiveTapasya)
            {
                previousMelee = melee; previousBow = bow; previousAstra = cast;
                return;
            }
            if (melee && !previousMelee)
            {
                if (recall && recall.TryQueueFollowUp())
                {
                    previousMelee = true;
                    meleeDown = false;
                    ClearCombo();
                    return;
                }
                ClearBowCombo();
                meleeAt = Time.time; meleeDown = true; meleeConsumed = false;
                RecordAttack('P');
                // A finisher ending in melee owns this press.
                if (pendingCast >= 0) { meleeConsumed = true; TryPendingCast(); }
                else
                {
                    deferredUnarmedPress = combat.BeginUnarmedMeleePress();
                    if (!deferredUnarmedPress) combat.RequestLight();
                }
            }
            if (melee && meleeDown && !meleeConsumed && Time.time - meleeAt >= HoldThreshold)
            {
                meleeConsumed = true;
                if (deferredUnarmedPress) combat.ResolveUnarmedMeleePress(true);
                else if (!combat.IsUnarmed) combat.RequestChargedParashu();
            }
            if (!melee && deferredUnarmedPress)
            {
                if (!meleeConsumed) combat.ResolveUnarmedMeleePress(Time.time - meleeAt >= HoldThreshold);
                deferredUnarmedPress = false;
            }
            if (!melee) meleeDown = false;
            if (blockHeld || combat.IsDodging) ClearBowCombo();
            TickBow(bow);
            if (!cast && previousAstra && castArmed)
            {
                castArmed = false;
                ClearBowCombo();
                PressCast();
            }
            TryPendingCast();
            previousMelee = melee; previousBow = bow; previousAstra = cast;
        }
        void TickCastHold(bool held)
        {
            if (held && !previousAstra)
            {
                castAt = Time.time;
                castArmed = true;
            }
            if (!castArmed || Time.time - castAt < TapasyaHoldTime) return;

            castArmed = false;
            if (combat.ActiveTapasya)
            {
                combat.ActiveTapasya.Cancel();
                ClearCombo();
            }
            else
            {
                if (!meditation) meditation = gameObject.AddComponent<HavanTapasya>();
                if (!meditation.TryBegin(combat)) return;
                ClearCombo();
                meleeDown = bowDown = false;
                if (combat.Bow) combat.Bow.CancelCharge();
            }
        }

        void OnDisable() { ResetPresses(); }
        void OnDestroy() { if (combat) combat.onHit.RemoveListener(ClearCombo); }
        void OnApplicationFocus(bool focused) { if (!focused) ResetPresses(); }
    }
}
