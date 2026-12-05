using System;
using System.Linq;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class SlashComboValidation
    {
        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
        static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
        [MenuItem("Tools/Tapasya/Check Slash Combo And Trails")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            var playerObject = UnityEngine.Object.Instantiate(prefab, new Vector3(80, 25, 80), Quaternion.identity);
            GameObject target = null;
            try
            {
                var player = playerObject.GetComponent<ShastraCombatController>();
                playerObject.GetComponent<StarterAssets.ThirdPersonController>().Grounded = true;
                var animator = playerObject.GetComponent<Animator>();
                var mount = playerObject.GetComponent<HandWeaponMount>();
                Check(player.attackCombos.Any(c => c.sequence == "LHH"), "New combo missing from player prefab.");
                Check(player.RequestLight(), "Light opener failed."); animator.Update(.02f);
                Check(!mount.HasConjuredAxe, "Light attack conjured an axe.");
                Check(player.RequestHeavy(), "Heavy middle failed."); animator.Update(.02f);
                Check(player.RequestHeavy(), "Slash finisher failed."); animator.Update(.02f);
                Check(player.ActiveMoveName == "SlashAdvance" && player.AttackSequence == "LHH", "LHH did not select new attack.");
                Check(mount.HasConjuredAxe && player.hitbox.secondaryVolumeRoot, "Second axe did not appear.");
                Check(player.hitbox.secondaryVolumeRoot.IsChildOf(animator.GetBoneTransform(HumanBodyBones.LeftHand)), "Conjured axe is not in the left hand.");
                Check(mount.grip.IsChildOf(animator.GetBoneTransform(HumanBodyBones.RightHand)), "Original axe changed hands.");
                typeof(ShastraCombatController).GetMethod("AdvanceProgress", Flags).Invoke(player, new object[] { .1f });
                Check(playerObject.GetComponentsInChildren<AxeAttackTrail>().All(t => !t.IsEmitting), "Trail appears in windup.");
                typeof(ShastraCombatController).GetMethod("AdvanceProgress", Flags).Invoke(player, new object[] { .4f });
                Check(playerObject.GetComponentsInChildren<AxeAttackTrail>().Count(t => t.IsEmitting) == 2, "Both blades must slash during strike.");
                // Deliberately overlap both volumes to prove shared per-swing deduplication.
                player.hitbox.secondaryVolumeRoot = player.hitbox.volumeRoot;
                player.hitbox.TrackPose();
                target = new GameObject("Slash deduplication target", typeof(CombatHealth), typeof(EnemyDamageReceiver), typeof(SphereCollider));
                target.transform.position = player.hitbox.WorldCenter;
                target.GetComponent<SphereCollider>().radius = .07f;
                Physics.SyncTransforms();
                float before = target.GetComponent<CombatHealth>().Current;
                player.hitbox.Sample(); player.hitbox.Sample();
                Check(Mathf.Approximately(target.GetComponent<CombatHealth>().Current, before - 36), "Dual blades dealt duplicate damage.");
                player.Interrupt();
                Check(!mount.HasConjuredAxe && !player.hitbox.secondaryVolumeRoot && playerObject.GetComponentsInChildren<AxeAttackTrail>(true).All(t => !t.IsEmitting), "Interrupt left an axe, hitbox or slash active.");
                AxeTrailValidation.Validate();
                Debug.Log("SLASH_COMBO_PASS: LHH plays Slash Advance; axes remain in right/left hands; strike-only dual slashes; one damage per target; interrupt removes conjured axe.");
            }
            finally { if (target) UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(playerObject); }
        }
    }
}
