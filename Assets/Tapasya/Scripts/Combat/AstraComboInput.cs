using UnityEngine;
using UnityEngine.InputSystem;
namespace Tapasya.Combat
{
    public sealed class AstraComboInput : MonoBehaviour
    {
        public static readonly string[] Sequences = { "", "LH", "HL", "HH", "LLL", "LHL", "", "HHLH" };
        public string Sequence { get; private set; } = "";
        public string Feedback { get; private set; } = "";
        public bool HasValidSequence => Sequence.Length > 0 && System.Array.IndexOf(Sequences, Sequence) >= 0;
        float expires;
        ShastraCombatController combat;
        CombatInput input;
        Tapasya.NPC.NpcInteractor npc;
        void Awake() { combat = GetComponent<ShastraCombatController>(); input = GetComponent<CombatInput>(); npc = GetComponent<Tapasya.NPC.NpcInteractor>(); }
        bool Ready => combat && combat.AstrasAvailable && input && input.AcceptsTouch && !combat.Health.IsDead && (!npc || !npc.IsTalking);
        public void Press(char key)
        {
            if (!Ready || (key != 'L' && key != 'H')) return;
            if (Time.time > expires || Sequence.Length >= SimpleCombatControls.MaxComboTaps) Sequence = "";
            Sequence += key; expires = Time.time + SimpleCombatControls.ComboTimeout; Feedback = "";
        }
        public bool Cast()
        {
            if (!Ready) return false;
            if (Time.time > expires) Sequence = "";
            int index = Sequence.Length == 0 ? -1 : System.Array.IndexOf(Sequences, Sequence);
            bool accepted = index >= 0 && combat.RequestAstra(index, cancelAttack: true);
            Feedback = accepted ? "Invoking…" : index < 0 ? "Enter an Astra sequence, then CAST" : "Wait until ready";
            if (accepted || index < 0) Sequence = "";
            return accepted;
        }
        void Update()
        {
            if (!Ready || Time.time > expires) Sequence = "";
            if (GetComponent<SimpleCombatControls>()) return;
            if (!Ready || Keyboard.current == null) return;
            if (Keyboard.current.enterKey.wasPressedThisFrame) Cast();
        }
        void OnDisable() { Sequence = ""; Feedback = ""; }
    }
}
