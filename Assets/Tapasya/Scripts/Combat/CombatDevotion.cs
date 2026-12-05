using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    // Devotion is earned on kills; Flow measures confirmed combat, never button presses.
    public sealed class CombatDevotion : MonoBehaviour
    {
        [Min(1)] public float maximum = 100;
        [Min(0)] public float startingDevotion = 30;
        private static readonly float[] DefaultAstraCosts = { 15, 20, 25, 30, 0, 60, 20, 80 };
        public float[] astraCosts = { DefaultAstraCosts[0], DefaultAstraCosts[1], DefaultAstraCosts[2], DefaultAstraCosts[3], DefaultAstraCosts[4] };
        [Min(0)] public float narayanastraCost = DefaultAstraCosts[NarayanastraCast.Index];
        [Min(0)] public float pashupatastraCost = DefaultAstraCosts[PashupatastraAbility.Index];
        internal static float DefaultAstraCost(int index) => DefaultAstraCosts[index];
        public float Current { get; private set; }
        public float Flow { get; private set; }
        public int Hits { get; private set; }
        public int ChainScore { get; private set; }
        public string LastFeat { get; private set; } = "Vary your attacks";
        public string Feedback { get; private set; } = "";
        public int Rank => Flow >= 600 ? 5 : Flow >= 400 ? 4 : Flow >= 250 ? 3 : Flow >= 130 ? 2 : Flow >= 50 ? 1 : 0;
        static readonly string[] RankNames = { "Awakening", "Resolve", "Fervor", "Radiance", "Divine", "Transcendent" };
        public string RankName => RankNames[Rank];
        public float RankProgress => Mathf.InverseLerp(Threshold(Rank), Threshold(Rank + 1), Flow);
        public float ChainRemaining => Mathf.Clamp01((chainUntil - Time.time) / 5);
        float chainUntil, decayAt;
        string lastMove;
        int repeats;
        readonly HashSet<string> variety = new HashSet<string>();
        ShastraCombatController combat;
        static float Threshold(int rank) => rank == 0 ? 0 : rank == 1 ? 50 : rank == 2 ? 130 : rank == 3 ? 250 : rank == 4 ? 400 : rank == 5 ? 600 : 800;
        void Awake() { combat = GetComponent<ShastraCombatController>(); Current = Mathf.Clamp(startingDevotion, 0, maximum); }
        void OnEnable() { combat.onHit.AddListener(BreakChain); combat.onParry.AddListener(Parry); }
        void OnDisable() { combat.onHit.RemoveListener(BreakChain); combat.onParry.RemoveListener(Parry); BreakChain(); }
        [Min(0)] public float nagapashaCost = DefaultAstraCosts[SimpleCombatControls.NagapashaIndex];
        public float AstraCost(int index) => index == PashupatastraAbility.Index ? Mathf.Max(0, pashupatastraCost) :
            index == SimpleCombatControls.NagapashaIndex ? Mathf.Max(0, nagapashaCost) :
            index == SimpleCombatControls.BhookampIndex ? 0 :
            index == NarayanastraCast.Index ? Mathf.Max(0, narayanastraCost) :
            astraCosts != null && index >= 0 && index < astraCosts.Length ? Mathf.Max(0, astraCosts[index]) : float.PositiveInfinity;
        // Preserve the existing serialized cost slot when moving arrow rain to Bow.
        public float BowVolleyCost => AstraCost(3);
        internal static float BowFinisherCost(BowArrowFinisher finisher) => finisher switch
        {
            BowArrowFinisher.Vayavyastra => 15,
            BowArrowFinisher.Kalastambhanastra => 20,
            BowArrowFinisher.Vajra => 25,
            _ => 0
        };
        public bool CanAfford(float cost)
        {
            bool valid = !float.IsNaN(cost) && !float.IsInfinity(cost) && cost >= 0 && Current >= cost;
            if (!valid) Feedback = $"Need {cost:0} Devotion";
            return valid;
        }
        public bool Spend(float cost) { if (!CanAfford(cost)) return false; Current -= cost; Feedback = ""; return true; }
        public void Add(float amount)
        {
            if (amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            Current = Mathf.Min(maximum, Current + amount); Feedback = $"+{amount:0} Devotion";
        }
        public void SetMaximum(float value) { maximum = Mathf.Max(1, value); Current = Mathf.Min(Current, maximum); }
        void Parry() { if (Time.time > chainUntil) ResetChain(); Award(35, "Perfect parry"); }
        void Award(int points, string feat)
        {
            ChainScore += points; Flow = Mathf.Min(800, Flow + points);
            LastFeat = feat; chainUntil = Time.time + 5; decayAt = Time.time + 2;
        }
        public void ConfirmHit(DamageInfo info, bool killed, bool airborneVictim, Vector3 deathPosition)
        {
            if (!combat || combat.Health.IsDead) return;
            if (Time.time > chainUntil) ResetChain();
            string move = string.IsNullOrEmpty(info.styleId) ? combat.ActiveMoveName : info.styleId;
            if (string.IsNullOrEmpty(move)) move = combat.IsUnarmed ? "Unarmed" : "Parashu";
            repeats = move == lastMove ? repeats + 1 : 0; lastMove = move;
            bool fresh = variety.Add(move);
            bool aerial = airborneVictim || info.aerialAttack || combat.IsAirborne;
            int points = Mathf.Max(2, Mathf.RoundToInt((12 + (fresh ? 12 : 0) + (aerial ? 15 : 0) + (info.launchSpeed > 0 ? 15 : 0) + (info.IsHeavy ? 8 : 0)) / (1 + repeats * .65f)));
            Hits++; Award(points, aerial ? "Sky offering" : info.launchSpeed > 0 ? "Rising offering" : fresh ? "Flowing arts" : "Strike");
            if (!killed) return;
            Award(25 + (aerial ? 25 : 0), aerial ? "Aerial liberation" : "Liberation");
            int reward = Mathf.RoundToInt((8 + Mathf.Min(6, variety.Count) * 2 + (aerial ? 6 : 0) + (info.IsHeavy ? 3 : 0)) * (1 + Rank * .3f));
            DevotionPickup.Drop(this, deathPosition, reward);
        }
        void ResetChain() { Hits = ChainScore = repeats = 0; lastMove = null; variety.Clear(); }
        public void BreakChain() { ResetChain(); Flow *= .5f; chainUntil = 0; LastFeat = "Flow interrupted"; }
        void Update()
        {
            if (combat.Health.IsDead) { Flow = 0; ResetChain(); return; }
            if (Time.time > chainUntil && Hits > 0) ResetChain();
            if (Time.time > decayAt) Flow = Mathf.Max(0, Flow - 18 * Time.deltaTime);
        }
    }
}
