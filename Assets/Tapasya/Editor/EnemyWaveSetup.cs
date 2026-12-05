using System;
using Tapasya.Combat;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Tapasya.Editor
{
    public static class EnemyWaveSetup
    {
        [MenuItem("Tools/Tapasya/Configure Melee Arena Waves")]
        public static void Configure()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.isDirty) throw new InvalidOperationException("Save your current scene first.");
            if (scene.path != MeleeEnemySetup.ScenePath) scene = EditorSceneManager.OpenScene(MeleeEnemySetup.ScenePath);
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            if (!player) throw new InvalidOperationException("Combat player missing.");
            for (int i = 0; i < MeleeEnemySetup.Names.Length; i++)
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(i))) throw new InvalidOperationException("Enemy prefab missing.");
            var giant = GiantArenaSetup.LoadPrefab();
            if (!giant) throw new InvalidOperationException("Arena Giant prefab missing.");
            foreach (var controller in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(controller.gameObject);
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(enemy.gameObject);
            var root = new GameObject("Arena Enemy Waves");
            var waves = root.AddComponent<EnemyWaveController>();
            waves.groupSize = 2; waves.initialDelay = 3; waves.spawnDelay = 1.5f; waves.waveDelay = 5;
            foreach (var hud in UnityEngine.Object.FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!hud.GetComponent<Tapasya.UI.ArenaWaveHUD>()) hud.gameObject.AddComponent<Tapasya.UI.ArenaWaveHUD>();
            // Spawn order also mixes the two-enemy reinforcement groups.
            var compositions = new[]
            {
                new[] { 4, 0, 4 },
                new[] { 0, 4, 0, 2 },
                new[] { 2, 0, 4, 2 },
                new[] { 1, 4, 0, 2, 0 },
                new[] { 3, 0, 2, 4, 1 },
                new[] { 0, 2, 1, 4, 3, 0 },
                new[] { 2, 3, 0, 1, 4, 2 },
                new[] { 1, 0, 3, 2, 4, 1, 0 },
                new[] { 3, 2, 1, 0, 4, 3, 2, 1 },
                new[] { 4, 3, 0, 1, 2, 4, 3, 0, 1, 2 }
            };
            var names = new[] { "First Contact", "Crossed Blades", "Reach and Rush", "Heavy Company", "Combined Arms", "Pressure Rising", "Iron Formation", "Relentless Assault", "Elite Vanguard", "Final Onslaught" };
            waves.waves = new EnemyWaveController.Wave[compositions.Length];
            for (int wave = 0; wave < compositions.Length; wave++)
            {
                string name = names[wave];
                var group = new GameObject("Wave " + (wave + 1) + " - " + name); group.transform.SetParent(root.transform);
                var positions = new Vector3[compositions[wave].Length];
                var rotations = new Quaternion[positions.Length];
                var prefabs = new EnemyAI[positions.Length];
                for (int member = 0; member < positions.Length; member++)
                {
                    float angle = (member * 360f / positions.Length + 45) * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Sin(angle) * 6, 0, Mathf.Cos(angle) * 6);
                    positions[member] = player.transform.position + offset;
                    rotations[member] = Quaternion.LookRotation(-offset);
                    prefabs[member] = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(compositions[wave][member])).GetComponent<EnemyAI>();
                }
                waves.waves[wave] = new EnemyWaveController.Wave { name = name, enemies = new EnemyAI[0], prefabs = prefabs, positions = positions, rotations = rotations };
                if (wave == 0)
                {
                    waves.waves[wave].groupSize = 1;
                    waves.waves[wave].spawnInterval = 10;
                }
            }
            GiantArenaSetup.AssignEncounters(waves, giant);
            EditorUtility.SetDirty(waves); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("Arena configured: 10 mixed waves with timed reinforcements and giant encounters on waves 5 and 10.");
        }
    }
}
