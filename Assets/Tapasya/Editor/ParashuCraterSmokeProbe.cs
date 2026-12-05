using System;
using System.Collections;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ParashuCraterSmokeProbe
{
    static ParashuCraterSmokeProbe()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("ParashuCraterProbe", false))
            {
                SessionState.SetBool("ParashuCraterProbe", false);
                EditorApplication.update += Observe;
                routine = Run();
                deadline = EditorApplication.timeSinceStartup + 35;
            }
        };
    }

    static IEnumerator routine;
    static double deadline;

    [MenuItem("Tools/Verify Parashu Crater")]
    public static void Begin()
    {
        if (Application.isBatchMode)
            EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
        else if (EditorSceneManager.GetActiveScene().name != "ForestArena") return;
        SessionState.SetBool("ParashuCraterProbe", true);
        EditorApplication.isPlaying = true;
    }

    static void Observe()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Timed out waiting for game frames");
            if (routine.MoveNext()) return;
            Debug.Log("CRATER PROBE PASS");
            Finish("PASS");
        }
        catch (Exception error)
        {
            Debug.LogError("CRATER PROBE FAIL: " + error);
            Finish("FAIL: " + error);
        }
    }

    static void Finish(string result)
    {
        System.IO.File.WriteAllText("Logs/ParashuCraterProbe.result.txt", result);
        EditorApplication.update -= Observe;
        if (Application.isBatchMode) { EditorApplication.Exit(result == "PASS" ? 0 : 1); return; }
        EditorApplication.isPlaying = false;
    }

    static void Require(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
        Debug.Log("CRATER PROBE CHECK: " + message);
    }

    static IEnumerator Run()
    {
        Application.runInBackground = true;
        Time.timeScale = 1;
        float start = Time.time;
        while (Time.time < start + 1) yield return null;
        var player = Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None).First(p => p.ArenaUnlocked);
        foreach (var wave in Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
        foreach (var activeEnemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) activeEnemy.gameObject.SetActive(false);
        player.SetParashuAway(false, true);
        player.Interrupt();
        for (int tap = 0; tap < 3; tap++)
        {
            Require(player.RequestLight(), "Light input accepted, tap " + (tap + 1));
            if (tap < 2)
            {
                start = Time.time;
                string sequence = new string('L', tap + 1);
                while ((player.AttackSequence != sequence || player.ActionProgress < .25f) && Time.time < start + 2) yield return null;
            }
        }
        start = Time.time;
        while (player.ActiveMoveName != "Right heavy sweep" && Time.time < start + 3) yield return null;
        Require(player.ActiveMoveName == "Right heavy sweep", "PPP entered configured finisher");
        Require(!GameObject.Find("Parashu impact crater"), "No crater at finisher startup");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Swordsman.prefab");
        var enemy = Object.Instantiate(prefab).GetComponent<EnemyAI>();
        enemy.moveSpeed = 0; enemy.attack = enemy.heavyAttack = null;
        enemy.Health.maximum = 2000; enemy.Health.RestoreFullHealth();
        var motor = enemy.GetComponent<CharacterController>();
        motor.enabled = false;
        var ahead = player.transform.position + player.transform.forward * 1.2f;
        Require(AstraGroundEffect.GroundPoint(ahead, out var ground), "Ground found in front of finisher");
        enemy.transform.position = ground + Vector3.up * .05f;
        motor.enabled = true;
        Physics.SyncTransforms();
        start = Time.time;
        GameObject crater;
        while (!(crater = GameObject.Find("Parashu impact crater")) && Time.time < start + 3) yield return null;
        Require(crater, "Finisher created crater");
        Require(AstraGroundEffect.GroundPoint(crater.transform.position, out var surface)
            && Mathf.Abs(surface.y - crater.transform.position.y) < .03f, "Crater is on ground");
        Require(crater.transform.childCount >= 6, "Crater has a visible rock rim");
        Require(enemy.IsAirborne && Mathf.Abs(enemy.Health.Current - 1971.2f) < .05f, "Enemy took one hit and entered airborne state");
        start = Time.time;
        while (Time.time < start + .2f) yield return null;
        Require(enemy.transform.position.y > ground.y + .3f, "Enemy gained height after impact");
        Require(!crater.GetComponentsInChildren<Collider>().Any(c => c.enabled), "Crater has no live colliders");
        start = Time.time;
        while (crater && Time.time < start + 4) yield return null;
        Require(!crater, "Crater cleaned itself up");
    }
}
