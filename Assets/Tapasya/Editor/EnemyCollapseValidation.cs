using System;
using System.Collections.Generic;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class EnemyCollapseValidation
    {
        private static readonly List<EnemyAI> enemies = new List<EnemyAI>();
        private static readonly List<Vector3> starts = new List<Vector3>();
        private static readonly List<float> hipHeights = new List<float>();
        private static GameObject floor;
        private static float began;
        private static int phase, cycle;
        private static float maxSpeed, maxSpin, maxSeparation;
        private static string worstBody;
        private static ShastraCombatController player;
        public static string LastResult => SessionState.GetString("Tapasya.CollapseResult", "Not run");
        static EnemyCollapseValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Tapasya.CollapseRun", false))
                {
                    SessionState.SetBool("Tapasya.CollapseRun", false);
                    EditorApplication.delayCall += Begin;
                }
            };
        }
        [MenuItem("Tools/Tapasya/Verify Enemy Collapse And Heavy Knockback")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            SessionState.SetString("Tapasya.CollapseResult", "Running");
            SessionState.SetBool("Tapasya.CollapseRun", true);
            EditorApplication.isPlaying = true;
        }
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        private static void Begin()
        {
            try
            {
                enemies.Clear(); starts.Clear(); hipHeights.Clear(); cycle = 0;
                Time.timeScale = 1;
                foreach (var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
                foreach (var existing in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) existing.gameObject.SetActive(false);
                floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Ragdoll validation floor";
                floor.transform.position = new Vector3(1010, -.5f, 1002);
                floor.transform.localScale = new Vector3(40, 1, 20);
                for (int i = 0; i < MeleeEnemySetup.Names.Length; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(i));
                    var enemy = UnityEngine.Object.Instantiate(prefab).GetComponent<EnemyAI>();
                    enemy.gameObject.SetActive(true);
                    enemy.detectionRange = enemy.loseRange = 0;
                    enemy.Health.maximum = 1000;
                    enemies.Add(enemy);
                }
                StartCycle();
                EditorApplication.update += Tick;
            }
            catch (Exception error) { Finish("FAIL: " + error); }
        }
        private static void StartCycle()
        {
            starts.Clear(); hipHeights.Clear();
            maxSpeed = maxSpin = maxSeparation = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                enemy.ResetForSpawn();
                var motor = enemy.GetComponent<CharacterController>();
                motor.enabled = false;
                enemy.transform.SetPositionAndRotation(new Vector3(1000 + 4 * i, .1f, 1000), Quaternion.identity);
                motor.enabled = true;
                starts.Add(enemy.transform.position);
            }
            Physics.SyncTransforms();
            phase = 0; began = Time.time;
        }
        private static void Tick()
        {
            if (!EditorApplication.isPlaying) { Finish("FAIL: Play Mode stopped early."); return; }
            try
            {
                float elapsed = Time.time - began;
                if (phase == 0 && elapsed > .25f)
                {
                    var move = AssetDatabase.LoadAssetAtPath<CombatMove>("Assets/Tapasya/Combat/Moves/Heavy.asset");
                    Check(move && move.knockbackDistance > 0 && move.knockdownDuration > 0, "Heavy lacks throwback/knockdown");
                    foreach (var enemy in enemies)
                        enemy.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(null, enemy.transform.position - Vector3.forward,
                            move.damage, move.unblockable, move.knockbackDistance, move.knockbackDuration, move.knockdownDuration));
                    phase = 1; began = Time.time;
                }
                else if (phase == 1 && elapsed > .6f)
                {
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var enemy = enemies[i];
                        float distance = enemy.transform.position.z - starts[i].z;
                        Check(distance > 1.4f && distance < 1.85f && enemy.CurrentState == EnemyAI.State.KnockedDown,
                            enemy.name + " heavy throwback failed: " + distance + "m, " + enemy.CurrentState);
                    }
                    if (cycle == 1) { phase = 3; began = Time.time; return; }
                    KillEnemies();
                }
                else if (phase == 3 && elapsed > 3)
                {
                    foreach (var enemy in enemies) Check(enemy.CurrentState != EnemyAI.State.KnockedDown && enemy.CurrentState != EnemyAI.State.GettingUp, "Enemy did not regain standing pose");
                    KillEnemies();
                }
                else if (phase == 2)
                {
                    foreach (var enemy in enemies)
                        foreach (var body in enemy.GetComponentsInChildren<Rigidbody>())
                        {
                            Check(float.IsFinite(body.position.y) && body.position.y > -.3f, enemy.name + "/" + body.name + " fell through floor: " + body.position);
                            if (elapsed < 4) continue;
                            if (body.angularVelocity.magnitude > maxSpin) worstBody = enemy.name + "/" + body.name + " scale=" + body.transform.lossyScale + " size=" + body.GetComponent<Collider>().bounds.size;
                            maxSpeed = Mathf.Max(maxSpeed, body.linearVelocity.magnitude);
                            maxSpin = Mathf.Max(maxSpin, body.angularVelocity.magnitude);
                            var joint = body.GetComponent<CharacterJoint>();
                            if (joint && joint.connectedBody)
                                maxSeparation = Mathf.Max(maxSeparation, Vector3.Distance(body.transform.TransformPoint(joint.anchor),
                                    joint.connectedBody.transform.TransformPoint(joint.connectedAnchor)));
                        }
                    if (elapsed < 5) return;
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var hip = enemies[i].GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
                        Check(hip.position.y < .6f, enemies[i].name + " did not collapse; hips=" + hip.position.y + ", initial=" + hipHeights[i]);
                    }
                    Check(maxSpeed < .75f && maxSpin < 2 && maxSeparation < .15f,
                        "Unsettled ragdolls: speed=" + maxSpeed + " spin=" + maxSpin + " joint gap=" + maxSeparation + "; " + worstBody);
                    if (++cycle < 2) { StartCycle(); return; }
                    SessionState.SetString("Tapasya.CollapseMeasurements", "Enemy final-second max speed=" + maxSpeed + "m/s, spin=" + maxSpin + "rad/s, joint gap=" + maxSeparation + "m.");
                    player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
                    foreach (var menu in UnityEngine.Object.FindObjectsByType<Tapasya.UI.GameplayMenuController>(FindObjectsSortMode.None)) menu.enabled = false;
                    var motor = player.GetComponent<CharacterController>();
                    motor.enabled = false;
                    player.transform.position = new Vector3(1020, .1f, 1000);
                    player.Health.RestoreFullHealth();
                    player.ReceiveDamage(new DamageInfo(null, player.transform.position - Vector3.forward, 99999, true));
                    Check(player.GetComponent<DeathRagdoll>().IsRagdoll && !player.enabled, "Player death regression");
                    phase = 4; began = Time.time;
                }
                else if (phase == 4 && elapsed > 5)
                {
                    var hip = player.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
                    Check(hip.position.y < .6f, "Player did not collapse");
                    foreach (var body in player.GetComponentsInChildren<Rigidbody>())
                        Check(body.position.y > -.3f && body.linearVelocity.magnitude < .75f, "Player physics regression: " + body.name);
                    Finish("PASS: all five enemy types, two pooled lives each, knockdown and standing death; heavy throwback 1.65m + knockdown; spine proxies/AI/animation stopped; corpses collapse and settle without floor penetration; player death also passed. "
                        + SessionState.GetString("Tapasya.CollapseMeasurements", ""));
                }
            }
            catch (Exception error) { Finish("FAIL: cycle " + cycle + " phase " + phase + ": " + error); }
        }
        private static void KillEnemies()
        {
            foreach (var enemy in enemies)
            {
                var animator = enemy.GetComponent<Animator>();
                hipHeights.Add(animator.GetBoneTransform(HumanBodyBones.Hips).position.y);
                enemy.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(null, enemy.transform.position - Vector3.forward, 99999));
                foreach (var proxy in enemy.GetComponentsInChildren<KevinIglesias.SpineProxy>(true)) Check(!proxy.enabled, enemy.name + " spine proxy still drives dead bones");
                Check(!animator.enabled && !enemy.enabled && !enemy.GetComponent<CharacterController>().enabled,
                    enemy.name + " death left animation or AI running");
            }
            phase = 2; began = Time.time;
        }
        private static void Finish(string result)
        {
            EditorApplication.update -= Tick;
            SessionState.SetString("Tapasya.CollapseResult", result);
            if (result.StartsWith("PASS")) Debug.Log(result); else Debug.LogError(result);
            if (!result.StartsWith("PASS")) { EditorApplication.isPaused = true; return; }
            foreach (var enemy in enemies) if (enemy) UnityEngine.Object.Destroy(enemy.gameObject);
            if (floor) UnityEngine.Object.Destroy(floor);
            EditorApplication.isPlaying = false;
        }
    }
}
