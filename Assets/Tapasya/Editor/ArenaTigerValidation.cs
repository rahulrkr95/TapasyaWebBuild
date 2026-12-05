using System;
using System.Linq;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ArenaTigerValidation
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Set(object o, string name, object value) => o.GetType().GetField(name, Flags).SetValue(o, value);
        static void Call(object o, string name) => o.GetType().GetMethod(name, Flags).Invoke(o, null);
        static int checks;
        static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); checks++; }
        public static string LastResult { get; private set; }

        [MenuItem("Tools/Tapasya/Validate Arena Tiger In Play Mode")]
        public static string Run()
        {
            Check(Application.isPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == MeleeEnemySetup.ScenePath, "Enter Arena Play mode.");
            checks = 0;
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var waves = UnityEngine.Object.FindFirstObjectByType<EnemyWaveController>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaTigerSetup.PrefabPath);
            var tiger = UnityEngine.Object.Instantiate(prefab).GetComponent<EnemyAI>();
            var originalPosition = player.transform.position; var originalRotation = player.transform.rotation;
            var movement = player.GetComponent<StarterAssets.ThirdPersonController>();
            bool grounded = movement.Grounded;
            try
            {
                var camera = Camera.main;
                var feet = camera.WorldToViewportPoint(player.transform.position + Vector3.up * .1f);
                var head = camera.WorldToViewportPoint(player.transform.position + Vector3.up * 1.8f);
                Check(feet.z > 0 && feet.x > .1f && feet.x < .9f && feet.y > .02f && head.y < .95f, "Starting player outside camera frame.");
                Check(GameObject.Find("Arena playable stones").transform.childCount >= 8, "Playable stones missing.");
                Check(waves.waves[0].prefabs[0].name == "BareFistBrawler" && waves.waves[0].prefabs[1].name == "Tiger", "Tiger must follow brawler in opening wave.");
                Check(waves.waves.All(w => w.prefabs.Any(e => e && e.name == "Tiger")), "Tiger missing from mixed waves.");
                Check(!tiger.GetComponent<ithappy.Animals_FREE.CreatureMover>() && !tiger.GetComponent<ithappy.Animals_FREE.MovePlayerInput>(), "Tiger still responds to player input.");
                Check(tiger.Health.maximum > 55 && tiger.damage > 7 && tiger.Health.maximum < 70 && tiger.damage < 12, "Tiger difficulty should sit just above brawler.");
                tiger.target = player;
                movement.Grounded = true;
                void Prepare()
                {
                    player.Interrupt(); player.SetBlockHeld(false); player.Health.RestoreFullHealth();
                    Set(player, "damageProtectedUntil", 0f); Set(player, "impactUntil", 0f); Set(player, "guardBrokenUntil", 0f);
                    Set(player, "nextEnemyAttackAt", 0f); Set(player, "parryReadyAt", 0f);
                    player.Devotion.Add(10000);
                    tiger.ResetForSpawn();
                    tiger.transform.SetPositionAndRotation(player.transform.position + player.transform.forward * 1.7f, Quaternion.LookRotation(-player.transform.forward));
                }
                void Bite()
                {
                    Call(tiger, "Think"); Check(tiger.CurrentState == EnemyAI.State.Attack, "Tiger did not begin animated bite.");
                    tiger.animationBridge.animator.Update(.9f); Call(tiger, "LateUpdate");
                }
                Prepare(); Bite();
                Check(player.Health.Current == player.Health.maximum - tiger.damage, "Bite did not damage player at contact.");
                float hp = player.Health.Current; Call(tiger, "LateUpdate");
                Check(player.Health.Current == hp, "Bite dealt damage twice.");
                Prepare();
                player.SetBlockHeld(true);
                var animator = player.animationBridge.animator;
                animator.Update(0); animator.Update(.16f);
                Check(player.animationBridge.IsBlockPoseReady, "Player guard pose missing.");
                player.transform.rotation *= Quaternion.Euler(0, 180, 0);
                Bite();
                Check(player.IsParryCounterProtected && player.Health.Current == player.Health.maximum, "Tiger bite could not be parried from behind.");
                Check(player.GetComponent<CombatTargeting>().Target == tiger.Health, "Parry did not focus tiger.");
                Check(tiger.CurrentState == EnemyAI.State.Hit, "Parried tiger did not stagger.");
                player.SetBlockHeld(false); Set(player, "counterReadyAt", Time.time - 1); Call(player, "LateUpdate");
                Check(player.IsBusy && player.IsParryCounterProtected, "Counter against tiger did not begin.");
                player.Interrupt();
                tiger.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(player.gameObject, player.transform.position, 999));
                Check(tiger.Health.IsDead && !tiger.enabled && !tiger.GetComponent<CharacterController>().enabled, "Dead tiger continued combat.");
                Call(tiger.GetComponent<TigerEnemyVisuals>(), "LateUpdate");
                tiger.gameObject.SetActive(false); tiger.ResetForSpawn(); tiger.gameObject.SetActive(true);
                Check(!tiger.Health.IsDead && tiger.enabled && tiger.GetComponent<CharacterController>().enabled, "Tiger did not reset for pooling.");
                LastResult = "PASS: " + checks + " Arena checks; player framing, stones, tiger wave order and difficulty, animated bite, one hit per attack, rear parry, counter, stagger, death and respawn.";
                Debug.Log(LastResult); return LastResult;
            }
            finally
            {
                player.Interrupt(); player.SetBlockHeld(false); player.Health.RestoreFullHealth(); movement.Grounded = grounded;
                player.transform.SetPositionAndRotation(originalPosition, originalRotation);
                UnityEngine.Object.DestroyImmediate(tiger.gameObject);
            }
        }
    }
}
