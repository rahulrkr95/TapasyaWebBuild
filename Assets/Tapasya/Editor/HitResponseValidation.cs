using System;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class HitResponseValidation
    {
        private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
        private static void Check(bool result, string message) { if (!result) throw new InvalidOperationException(message); }
        [MenuItem("Tools/Tapasya/Check Hit Push And Heavy Stagger")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(0));
            var playerObject = UnityEngine.Object.Instantiate(playerPrefab, new Vector3(60, 25, 60), Quaternion.identity);
            var enemyObject = UnityEngine.Object.Instantiate(enemyPrefab, new Vector3(60, 25, 61), Quaternion.identity);
            try
            {
                var player = playerObject.GetComponent<ShastraCombatController>();
                var enemy = enemyObject.GetComponent<EnemyAI>();
                enemy.target = player;
                Physics.SyncTransforms();
                var hit = new DamageInfo(enemyObject, enemyObject.transform.position, 12);
                Check(player.ReceiveDamage(hit) == DamageResult.Hit, "Light hit ignored by player");
                var start = player.transform.position;
                typeof(ShastraCombatController).GetMethod("LateUpdate", Flags).Invoke(player, null);
                Check(player.transform.position.z < start.z, "Player light hit did not move away from attacker");
                Check(player.LocksMovement, "Player can cancel push with locomotion");
                var receiver = enemyObject.GetComponent<EnemyDamageReceiver>();
                Check(receiver.ReceiveDamage(new DamageInfo(playerObject, player.transform.position, 12)) == DamageResult.Hit, "Enemy light hit ignored");
                start = enemy.transform.position;
                typeof(EnemyAI).GetMethod("Update", Flags).Invoke(enemy, null);
                Check(enemy.transform.position.z > start.z, "Enemy light hit did not move away from attacker");
                receiver.ReceiveDamage(new DamageInfo(playerObject, player.transform.position, 35));
                Check(enemy.CurrentState == EnemyAI.State.Hit, "Heavy hit did not stagger enemy");
                player.ReceiveDamage(new DamageInfo(enemyObject, enemy.transform.position, 35));
                Check(player.IsGuardBroken && !player.IsBusy, "Heavy hit did not stagger player");
                typeof(GuardDeflectionValidation).GetMethod("PrepareBlock", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { player, false });
                Check(player.ReceiveDamage(new DamageInfo(enemyObject, enemy.transform.position, 35)) == DamageResult.Blocked && player.IsGuardBroken && !player.IsBlocking,
                    "Blockable heavy hit did not break raised guard");
                Debug.Log("HIT_RESPONSE_PASS: light hits push player and enemy away; heavy hits stagger both and break guard.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(enemyObject);
                UnityEngine.Object.DestroyImmediate(playerObject);
            }
        }
    }
}
