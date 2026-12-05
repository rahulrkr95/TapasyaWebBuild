using System;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ArrowPoolSetup
    {
        const string Folder = "Assets/Tapasya/Resources/Archery/";
        const int Capacity = 32;

        [MenuItem("Tools/Tapasya/Prepare Arrow Pools")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var arrowVisual = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "ArrowVisual.prefab");
            var bowVisual = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "EquippedBow.prefab");
            if (!arrowVisual || !bowVisual) throw new InvalidOperationException("Archery model prefabs are missing.");
            var poolAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "ArrowPool.prefab");
            if (!poolAsset)
            {
                var root = new GameObject("Arrow Pool");
                try
                {
                    var pool = root.AddComponent<ArrowPool>();
                    pool.arrows = new ArrowProjectile[Capacity];
                    for (int i = 0; i < Capacity; i++)
                    {
                        var slot = new GameObject("Arrow " + i.ToString("00"));
                        slot.transform.SetParent(root.transform, false);
                        slot.SetActive(false);
                        var projectile = slot.AddComponent<ArrowProjectile>();
                        UnityEngine.Object.Instantiate(arrowVisual, slot.transform, false);
                        var trail = slot.AddComponent<TrailRenderer>();
                        trail.time = .12f; trail.startWidth = .025f; trail.endWidth = 0;
                        trail.emitting = false; trail.autodestruct = false;
                        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        trail.receiveShadows = false;
                        var flame = ArrowProjectile.AddFlame(slot.transform);
                        var particles = flame.GetComponent<ParticleSystem>();
                        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        var main = particles.main; main.playOnAwake = false; main.maxParticles = 32;
                        main.stopAction = ParticleSystemStopAction.None;
                        flame.GetComponent<Light>().shadows = LightShadows.None;
                        flame.SetActive(false);
                        projectile.Configure(trail, particles,
                            AssetDatabase.LoadAssetAtPath<Material>(Folder + "Bow.mat"),
                            AssetDatabase.LoadAssetAtPath<Material>(Folder + "Fire.mat"));
                        pool.arrows[i] = projectile;
                    }
                    poolAsset = PrefabUtility.SaveAsPrefabAsset(root, Folder + "ArrowPool.prefab");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Tapasya" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset.GetComponentInChildren<BowCombat>(true)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var bow in root.GetComponentsInChildren<BowCombat>(true))
                        Prepare(bow, poolAsset, bowVisual, arrowVisual);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool changed = false;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var bow in root.GetComponentsInChildren<BowCombat>(true))
                    changed |= Prepare(bow, poolAsset, bowVisual, arrowVisual);
            if (changed) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            AssetDatabase.SaveAssets();
        }

        static bool Prepare(BowCombat bow, GameObject poolAsset, GameObject bowVisual, GameObject arrowVisual)
        {
            bool changed = false;
            var mount = bow.GetComponent<HandWeaponMount>();
            if (mount && !mount.StowedWeapon && mount.weaponPrefab)
            {
                var animator = bow.GetComponent<Animator>();
                var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                if (!chest) chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                var socket = new GameObject("StowedAxeGrip").transform;
                socket.SetPositionAndRotation(chest.position + bow.transform.right * .16f - bow.transform.forward * .22f,
                    bow.transform.rotation * Quaternion.Euler(0, 0, -25));
                socket.SetParent(chest, true);
                var stowed = UnityEngine.Object.Instantiate(mount.weaponPrefab, socket, false);
                stowed.name = "Stowed Axe"; stowed.SetActive(false);
                mount.ConfigureStowedWeapon(stowed); EditorUtility.SetDirty(mount);
                if (PrefabUtility.IsPartOfPrefabInstance(mount)) PrefabUtility.RecordPrefabInstancePropertyModifications(mount);
                changed = true;
            }
            if (bow.ProjectilePool)
            {
                var serialized = new SerializedObject(bow);
                var existingFlame = serialized.FindProperty("nockedFlame").objectReferenceValue as GameObject;
                if (existingFlame)
                {
                    var existingParticles = existingFlame.GetComponent<ParticleSystem>();
                    var existingMain = existingParticles.main;
                    if (!existingMain.playOnAwake)
                    {
                        existingMain.playOnAwake = true; EditorUtility.SetDirty(existingParticles);
                        if (PrefabUtility.IsPartOfPrefabInstance(existingParticles)) PrefabUtility.RecordPrefabInstancePropertyModifications(existingParticles);
                        changed = true;
                    }
                }
                return changed;
            }
            var pool = ((GameObject)PrefabUtility.InstantiatePrefab(poolAsset, bow.transform)).GetComponent<ArrowPool>();
            var equipped = UnityEngine.Object.Instantiate(bowVisual, bow.transform, false);
            equipped.name = "Equipped bow"; equipped.SetActive(false);
            var nocked = UnityEngine.Object.Instantiate(arrowVisual, bow.transform, false);
            nocked.name = "Nocked arrow"; nocked.SetActive(false);
            var flame = ArrowProjectile.AddFlame(nocked.transform);
            var particles = flame.GetComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main; main.playOnAwake = true;
            flame.SetActive(false);
            bow.ConfigurePreparedObjects(equipped, nocked, flame, pool);
            EditorUtility.SetDirty(bow);
            if (PrefabUtility.IsPartOfPrefabInstance(bow)) PrefabUtility.RecordPrefabInstancePropertyModifications(bow);
            return true;
        }
    }
}
