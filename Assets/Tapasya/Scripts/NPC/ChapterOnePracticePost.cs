using Tapasya.Audio;
using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.NPC
{
    public sealed class ChapterOnePracticePost : MonoBehaviour, IDamageReceiver
    {
        ShastraCombatController student;
        ChapterOneQuests journal;
        string objective;
        bool heavy;

        public void Initialize(ShastraCombatController player, ChapterOneQuests quests, string id, bool requiresHeavy)
        {
            student = player;
            journal = quests;
            objective = id;
            heavy = requiresHeavy;
        }

        public DamageResult ReceiveDamage(DamageInfo hit)
        {
            if (!student || hit.source != student.gameObject || !student.IsUnarmed || !hit.meleeMove)
                return DamageResult.Ignored;
            bool heavyStrike = hit.meleeMove.heavyAttack || hit.IsHeavy;
            if (heavyStrike == heavy)
            {
                journal.RecordObjective(objective);
                GameAudio.Play(heavy ? "HeavyHit" : "PunchHit", transform.position);
            }
            return DamageResult.Hit;
        }
    }
}
