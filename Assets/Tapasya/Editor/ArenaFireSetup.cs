using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Editor
{
    public static class ArenaFireSetup
    {
        [MenuItem("Tools/Tapasya/Preview Arena Lamp Fire")]
        public static void Preview()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Arena lamp fire") continue;
                Selection.activeGameObject = t.gameObject;
                if (!Application.isPlaying)
                    foreach (var particle in t.GetComponentsInChildren<ParticleSystem>()) particle.Simulate(2, false, true);
                SceneView.lastActiveSceneView.LookAtDirect(t.position + Vector3.up * .3f, Quaternion.Euler(15, -35, 0), 3);
                SceneView.lastActiveSceneView.Focus();
                return;
            }
        }

        [MenuItem("Tools/Tapasya/Add Arena Lamp Fires")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode before placing arena fires.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MeleeEnemySetup.ScenePath)
                throw new InvalidOperationException("Open the melee arena first.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vefects/Free Fire VFX URP/Particles/VFX_Fire_01_Small_Simple.prefab");
            if (!prefab) throw new InvalidOperationException("Small fire prefab is missing.");
            int count = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var bowl in root.GetComponentsInChildren<Transform>(true))
            {
                if (bowl.name != "Brass lamp bowl") continue;
                if (bowl.Find("Arena lamp fire")) { count++; continue; }
                var fire = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Undo.RegisterCreatedObjectUndo(fire, "Add arena lamp fire");
                fire.name = "Arena lamp fire";
                fire.transform.SetParent(bowl, true);
                fire.transform.position = bowl.position + Vector3.up * .09f;
                fire.transform.rotation = Quaternion.identity;
                // Bowls use nonuniform scale; keep flames upright and uniformly sized in world space.
                var scale = bowl.lossyScale;
                fire.transform.localScale = new Vector3(.55f / scale.x, .55f / scale.y, .55f / scale.z);
                foreach (var ps in fire.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.playOnAwake = true;
                    main.loop = true;
                    main.prewarm = true;
                }
                foreach (var source in fire.GetComponentsInChildren<AudioSource>(true))
                {
                    source.spatialBlend = 1;
                    source.volume = .12f;
                    source.minDistance = 1;
                    source.maxDistance = 7;
                    source.rolloffMode = AudioRolloffMode.Linear;
                    source.loop = true;
                }
                foreach (var glow in bowl.parent.GetComponentsInChildren<Transform>(true))
                    if (glow.name == "Glowing lamp" && Vector3.Distance(glow.position, bowl.position) < .3f)
                    { Undo.RecordObject(glow.gameObject, "Replace lamp glow with fire"); glow.gameObject.SetActive(false); }
                PrefabUtility.RecordPrefabInstancePropertyModifications(fire.transform);
                foreach (var component in fire.GetComponentsInChildren<Component>(true))
                    if (component) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                count++;
            }
            if (count != 4) throw new InvalidOperationException("Expected four arena lamp fires, found " + count);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("ARENA_FIRE_PASS: four looping fires installed in entrance lamp bowls; combat floor clear.");
        }

        public static void RunBatch()
        {
            EditorSceneManager.OpenScene(MeleeEnemySetup.ScenePath);
            Apply();
        }
    }
}
