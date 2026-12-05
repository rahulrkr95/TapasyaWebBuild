using System;
using UnityEngine;
using Tapasya.Combat;

namespace Tapasya.NPC
{
    public sealed class ChapterOneClayTarget : MonoBehaviour
    {
        public GameObject Archer { private get; set; }
        public Action Hit { private get; set; }
        public Action TimeArrowHit { private get; set; }

        public bool TryHit(GameObject archer, BowArrowFinisher finisher)
        {
            if (!isActiveAndEnabled || archer != Archer) return false;
            if (TimeArrowHit != null)
            {
                if (finisher != BowArrowFinisher.Kalastambhanastra) return false;
                TimeArrowHit();
                return true;
            }
            if (Hit == null) return false;
            gameObject.SetActive(false);
            Tapasya.Audio.GameAudio.Play("AxeHit", transform.position, .45f);
            Hit();
            return true;
        }
    }
}
